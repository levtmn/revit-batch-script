using System;
using System.Linq;
using System.Collections.Generic;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB.Events;
using RevitBatch.Core;

namespace RevitBatch.Addin;

// Fixed native failure probes leave a temporary detached model unsaved; read-only inspection never acts.
internal sealed class MessageInspectionProbe
{
    private readonly SessionManifest manifest;
    private readonly EventWriter log;
    private readonly Document[] before;
    private int cycle;
    private int observed;
    private readonly DimensionRuleDispatcher? dimension;
    private readonly CoordinationRuleDispatcher? coordination;
    private readonly HashSet<long> coordinationElements=[];
    private int coordinationActions;
    private readonly List<(string Resolution,long[] Ids)> resolved=[];
    public MessageInspectionProbe(UIApplication ui, SessionManifest manifest, EventWriter log)
    {
        this.manifest=manifest; this.log=log;
        if (manifest.Operation is DimensionResolution.Operation or CoordinationResolution.Operation) dimension=new DimensionRuleDispatcher(manifest.DimensionRules!);
        if (manifest.Operation==CoordinationResolution.Operation) coordination=new CoordinationRuleDispatcher(manifest.CoordinationRules!);
        before=ui.Application.Documents.Cast<Document>().ToArray();
        if (before.Length!=0) throw new InvalidOperationException("Исследование сообщений требует нового пустого Revit.");
    }
    public void Run(UIApplication ui, Action<string,Action> call)
    {
        var definitions = new[]
        {
            Definition("DimensionReferencesInvalid",BuiltInFailures.DimensionFailures.DimensionReferencesInvalid),
            Definition("LinkInstanceNeedsReconcile",BuiltInFailures.LinkFailures.LinkInstanceNeedsReconcile)
        };
        if (dimension!=null && definitions[0].FailureDefinitionId!=DimensionResolution.FailureId) throw new InvalidOperationException("GUID ошибки размеров не соответствует подтверждённой сборке.");
        if (coordination!=null && definitions[1].FailureDefinitionId!=CoordinationResolution.FailureId) throw new InvalidOperationException("GUID предупреждения координаций не соответствует подтверждённой сборке.");
        log.Write("messageInspectionCatalog","inspection",new { definitions, note="Это определения API, не доказательство появления сообщений в модели." });
        using var options=new OpenOptions { Audit=false, DetachFromCentralOption=DetachFromCentralOption.DetachAndPreserveWorksets };
        using var worksets=new WorksetConfiguration(WorksetConfigurationOption.OpenAllWorksets);
        options.SetOpenWorksetsConfiguration(worksets);
        var path=ModelPathUtils.ConvertUserVisiblePathToModelPath(manifest.SourcePath);
        if (!path.ServerPath) throw new InvalidOperationException("Источник исследования не является Revit Server моделью.");
        log.Write("messageInspectionOptions","inspection",new { sourcePath=manifest.SourcePath, detachFromCentral=options.DetachFromCentralOption.ToString(),
            audit=false, openAllWorksets=true, saveAllowed=false, automaticDialogActions=false, automaticFailureActions=dimension!=null, automaticCoordinationActions=coordination!=null });
        UIDocument? opened=null;
        call("OpenAndActivateDocument",()=>opened=ui.OpenAndActivateDocument(path,options,false));
        var doc=opened!.Document;
        var sets=new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Select(w=>new { w.Name,w.IsOpen,w.IsEditable,w.Owner }).ToArray();
        var mainDocuments=ui.Application.Documents.Cast<Document>().Count(d=>!d.IsLinked);
        if (dimension!=null) log.Write("dimensionPostcondition","inspection",new {sourcePath=manifest.SourcePath,
            actions=resolved.Select(a=>new {resolution=a.Resolution,elements=a.Ids.Select(id=>new {id,exists=doc.GetElement(new ElementId(id))!=null}).ToArray()}).ToArray()});
        if (coordination!=null) log.Write("coordinationPostcondition","inspection",new {sourcePath=manifest.SourcePath,acceptedActions=coordinationActions,
            elements=coordinationElements.Order().Select(id=>new {id,exists=doc.GetElement(new ElementId(id))!=null}).ToArray(),
            remainingWarnings=doc.GetWarnings().Where(f=>f.GetFailureDefinitionId().Guid==CoordinationResolution.FailureId)
                .Select(f=>new {failureDefinitionId=f.GetFailureDefinitionId().Guid,text=f.GetDescriptionText(),failingElementIds=f.GetFailingElements().Select(id=>id.Value).ToArray()}).ToArray()});
        log.Write("messageInspectionOpened","inspection",new { sourcePath=manifest.SourcePath, doc.IsDetached,doc.IsWorkshared,doc.IsModified,doc.IsReadOnly,
            mainDocuments,worksets=sets,note="Документ остаётся открытым без Save/SaveAs; ручные исправления не сохраняются программой." });
        if (!doc.IsDetached || !doc.IsWorkshared || mainDocuments!=1 || sets.Any(w=>!w.IsOpen))
            throw new InvalidOperationException("Не подтверждены отсоединение и загрузка всех пользовательских наборов.");
        log.Write("messageInspectionCompleted","finished",new { sourcePath=manifest.SourcePath,failureMessages=observed,saved=false,
            note=coordination!=null?"Действия размеров и предупреждения координаций записаны отдельно; Save/SaveAs и синхронизация не выполнялись.":dimension!=null?"Действия размеров записаны отдельно; Save/SaveAs и синхронизация не выполнялись.":observed==0?"События FailuresProcessing не получены; правила исправления не проверены.":"Получены сведения сообщений; автоматические исправления не выполнялись." });
    }
    private static FailureDefinitionInfo Definition(string key,FailureDefinitionId id)
    {
        try
        {
            using var d=Application.GetFailureDefinitionRegistry().FindFailureDefinition(id);
            return new(key,id.Guid,d.GetSeverity().ToString(),d.GetDescriptionText(),d.HasResolutions()?d.GetDefaultResolutionType().ToString():null,
                d.GetApplicableResolutionTypes().Select(r=>new FailureResolutionInfo(r.ToString(),d.GetResolutionCaption(r),null,null,null)).ToArray(),null);
        }
        catch(Exception ex) { return new(key,id.Guid,null,null,null,[],ex.ToString()); }
    }
    public void Observe(FailuresAccessor accessor,FailureObservationContext context,FailuresProcessingEventArgs args)
    {
        var doc=accessor.GetDocument();
        var valid=doc!=null && doc.IsValidObject;
        var linked=valid && doc!.IsLinked;
        var own=valid && !linked && !before.Any(d=>d.Equals(doc));
        var scoped=context with { NewMainDocument=own };
        if (dimension!=null && linked && (context with {NewMainDocument=true}).MayObserve)
        { log.Write("inspectionLinkedSkipped",context.Stage,new {sourcePath=manifest.SourcePath,isLinked=linked,validDocument=valid,ownedOpenContext=true});return; }
        if (!scoped.MayObserve)
        { log.Write("inspectionObserverSkipped","inspection",new { reason="Failure вне собственного текущего открытия; действие не выполнялось." }); return; }
        cycle++;
        foreach(var f in accessor.GetFailureMessages())
        {
            var id=f.GetFailureDefinitionId();
            var failureGuid=id.Guid;
            using var definition=Application.GetFailureDefinitionRegistry().FindFailureDefinition(id);
            var resolutions=definition.GetApplicableResolutionTypes().Select(r=>
            {
                try { return new FailureResolutionInfo(r.ToString(),definition.GetResolutionCaption(r),f.HasResolutionOfType(r),accessor.IsFailureResolutionPermitted(f,r),null); }
                catch(Exception ex) { return new FailureResolutionInfo(r.ToString(),null,null,null,ex.ToString()); }
            }).ToArray();
            var committing=dimension!=null && accessor.IsTransactionBeingCommitted();
            var nativeAttempts=dimension!=null?accessor.GetAttemptedResolutionTypes(f).Select(r=>r.ToString()).ToArray():Array.Empty<string>();
            var observationId=Guid.NewGuid().ToString("N");
            var ids=f.GetFailingElementIds().Select(i=>i.Value).ToArray();
            var additional=f.GetAdditionalElementIds().Select(i=>i.Value).ToArray();
            var severity=f.GetSeverity().ToString();
            var hasResolutions=f.HasResolutions();
            var captured=log.WriteConfirmed("messageInspectionFailure","OpenAndActivateDocument",new {observationId, scope=scoped, modelIndex=1,sourcePath=manifest.SourcePath,cycle,documentScope="newMainDocument",
                failureDefinitionId=failureGuid,severity,text=f.GetDescriptionText(),
                failingElementIds=ids,additionalElementIds=additional,
                transactionBeingCommitted=committing,attemptedResolutionTypes=nativeAttempts,hasResolutions,defaultResolutionType=definition.HasResolutions()?definition.GetDefaultResolutionType().ToString():null,
                defaultResolutionCaption=hasResolutions?f.GetDefaultResolutionCaption():null,resolutions,action=dimension==null?"manual":"observedBeforeAction" });
            string? applied=null;
            if (captured && dimension?.TryApply(scoped,manifest.SourcePath,failureGuid,severity,ids,resolutions,committing,nativeAttempts,observationId,log,resolution=>
            {
                f.SetCurrentResolutionType(Enum.Parse<FailureResolutionType>(resolution));
                accessor.ResolveFailure(f);
                args.SetProcessingResult(FailureProcessingResult.ProceedWithCommit);
                applied=resolution;
            })==true) resolved.Add((applied!,ids));
            if (captured && coordination?.TryApply(scoped,manifest.SourcePath,failureGuid,severity,ids,hasResolutions,resolutions,committing,nativeAttempts,cycle,observationId,log,()=>
            {
                var beforeResult=args.GetProcessingResult();
                if (beforeResult is not (FailureProcessingResult.Continue or FailureProcessingResult.ProceedWithCommit))
                    return new CoordinationDeleteCheck(false,beforeResult.ToString(),beforeResult.ToString());
                accessor.DeleteWarning(f);
                var key=DimensionRuleDispatcher.Key(failureGuid,ids);
                var remains=accessor.GetFailureMessages().Any(x=>DimensionRuleDispatcher.Key(x.GetFailureDefinitionId().Guid,x.GetFailingElementIds().Select(i=>i.Value).ToArray())==key);
                return new CoordinationDeleteCheck(!remains,beforeResult.ToString(),args.GetProcessingResult().ToString());
            })==true)
            {coordinationActions++;foreach(var elementId in ids)coordinationElements.Add(elementId);}
            observed++;
        }
    }
}
