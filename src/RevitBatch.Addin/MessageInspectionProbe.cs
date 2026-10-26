using System;
using System.Linq;
using System.Collections.Generic;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB.Events;
using RevitBatch.Core;

namespace RevitBatch.Addin;

// Both routes leave a temporarily detached model unsaved; only the separate dimension probe can resolve its exact error.
internal sealed class MessageInspectionProbe
{
    private readonly SessionManifest manifest;
    private readonly EventWriter log;
    private readonly Document[] before;
    private int cycle;
    private int observed;
    private readonly DimensionRuleDispatcher? dimension;
    private readonly List<(string Resolution,long[] Ids)> resolved=[];
    public MessageInspectionProbe(UIApplication ui, SessionManifest manifest, EventWriter log)
    {
        this.manifest=manifest; this.log=log;
        if (manifest.Operation==DimensionResolution.Operation) dimension=new DimensionRuleDispatcher(manifest.DimensionRules!);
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
        log.Write("messageInspectionCatalog","inspection",new { definitions, note="Это определения API, не доказательство появления сообщений в модели." });
        using var options=new OpenOptions { Audit=false, DetachFromCentralOption=DetachFromCentralOption.DetachAndPreserveWorksets };
        using var worksets=new WorksetConfiguration(WorksetConfigurationOption.OpenAllWorksets);
        options.SetOpenWorksetsConfiguration(worksets);
        var path=ModelPathUtils.ConvertUserVisiblePathToModelPath(manifest.SourcePath);
        if (!path.ServerPath) throw new InvalidOperationException("Источник исследования не является Revit Server моделью.");
        log.Write("messageInspectionOptions","inspection",new { sourcePath=manifest.SourcePath, detachFromCentral=options.DetachFromCentralOption.ToString(),
            audit=false, openAllWorksets=true, saveAllowed=false, automaticDialogActions=false, automaticFailureActions=dimension!=null });
        UIDocument? opened=null;
        call("OpenAndActivateDocument",()=>opened=ui.OpenAndActivateDocument(path,options,false));
        var doc=opened!.Document;
        var sets=new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Select(w=>new { w.Name,w.IsOpen,w.IsEditable,w.Owner }).ToArray();
        var mainDocuments=ui.Application.Documents.Cast<Document>().Count(d=>!d.IsLinked);
        if (dimension!=null) log.Write("dimensionPostcondition","inspection",new {sourcePath=manifest.SourcePath,
            actions=resolved.Select(a=>new {resolution=a.Resolution,elements=a.Ids.Select(id=>new {id,exists=doc.GetElement(new ElementId(id))!=null}).ToArray()}).ToArray()});
        log.Write("messageInspectionOpened","inspection",new { sourcePath=manifest.SourcePath, doc.IsDetached,doc.IsWorkshared,doc.IsModified,doc.IsReadOnly,
            mainDocuments,worksets=sets,note="Документ остаётся открытым без Save/SaveAs; ручные исправления не сохраняются программой." });
        if (!doc.IsDetached || !doc.IsWorkshared || mainDocuments!=1 || sets.Any(w=>!w.IsOpen))
            throw new InvalidOperationException("Не подтверждены отсоединение и загрузка всех пользовательских наборов.");
        log.Write("messageInspectionCompleted","finished",new { sourcePath=manifest.SourcePath,failureMessages=observed,saved=false,
            note=dimension!=null?"Действия размеров записаны отдельно; Save/SaveAs и синхронизация не выполнялись.":observed==0?"События FailuresProcessing не получены; правила исправления не проверены.":"Получены сведения сообщений; автоматические исправления не выполнялись." });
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
            var captured=log.WriteConfirmed("messageInspectionFailure","OpenAndActivateDocument",new {observationId, scope=scoped, modelIndex=1,sourcePath=manifest.SourcePath,cycle,documentScope="newMainDocument",
                failureDefinitionId=id.Guid,severity=f.GetSeverity().ToString(),text=f.GetDescriptionText(),
                failingElementIds=ids,additionalElementIds=additional,
                transactionBeingCommitted=committing,attemptedResolutionTypes=nativeAttempts,hasResolutions=f.HasResolutions(),defaultResolutionType=definition.HasResolutions()?definition.GetDefaultResolutionType().ToString():null,
                defaultResolutionCaption=f.HasResolutions()?f.GetDefaultResolutionCaption():null,resolutions,action=dimension==null?"manual":"observedBeforeAction" });
            string? applied=null;
            if (captured && dimension?.TryApply(scoped,manifest.SourcePath,id.Guid,f.GetSeverity().ToString(),ids,resolutions,committing,nativeAttempts,observationId,log,resolution=>
            {
                f.SetCurrentResolutionType(Enum.Parse<FailureResolutionType>(resolution));
                accessor.ResolveFailure(f);
                args.SetProcessingResult(FailureProcessingResult.ProceedWithCommit);
                applied=resolution;
            })==true) resolved.Add((applied!,ids));
            observed++;
        }
    }
}
