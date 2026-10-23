using System;
using System.Linq;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitBatch.Core;

namespace RevitBatch.Addin;

// Read-only inspection of failure metadata. No resolution, transaction, save, close or sync is performed.
internal sealed class MessageInspectionProbe
{
    private readonly SessionManifest manifest;
    private readonly EventWriter log;
    private readonly Document[] before;
    private int cycle;
    private int observed;
    public MessageInspectionProbe(UIApplication ui, SessionManifest manifest, EventWriter log)
    {
        this.manifest=manifest; this.log=log;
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
        log.Write("messageInspectionCatalog","inspection",new { definitions, note="Это определения API, не доказательство появления сообщений в модели." });
        using var options=new OpenOptions { Audit=false, DetachFromCentralOption=DetachFromCentralOption.DetachAndPreserveWorksets };
        using var worksets=new WorksetConfiguration(WorksetConfigurationOption.OpenAllWorksets);
        options.SetOpenWorksetsConfiguration(worksets);
        var path=ModelPathUtils.ConvertUserVisiblePathToModelPath(manifest.SourcePath);
        if (!path.ServerPath) throw new InvalidOperationException("Источник исследования не является Revit Server моделью.");
        log.Write("messageInspectionOptions","inspection",new { sourcePath=manifest.SourcePath, detachFromCentral=options.DetachFromCentralOption.ToString(),
            audit=false, openAllWorksets=true, saveAllowed=false, automaticDialogActions=false });
        UIDocument? opened=null;
        call("OpenAndActivateDocument",()=>opened=ui.OpenAndActivateDocument(path,options,false));
        var doc=opened!.Document;
        var sets=new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Select(w=>new { w.Name,w.IsOpen,w.IsEditable,w.Owner }).ToArray();
        var mainDocuments=ui.Application.Documents.Cast<Document>().Count(d=>!d.IsLinked);
        log.Write("messageInspectionOpened","inspection",new { sourcePath=manifest.SourcePath, doc.IsDetached,doc.IsWorkshared,doc.IsModified,doc.IsReadOnly,
            mainDocuments,worksets=sets,note="Документ остаётся открытым без Save/SaveAs; ручные исправления не сохраняются программой." });
        if (!doc.IsDetached || !doc.IsWorkshared || mainDocuments!=1 || sets.Any(w=>!w.IsOpen))
            throw new InvalidOperationException("Не подтверждены отсоединение и загрузка всех пользовательских наборов.");
        log.Write("messageInspectionCompleted","finished",new { sourcePath=manifest.SourcePath,failureMessages=observed,saved=false,
            note=observed==0?"События FailuresProcessing не получены; правила исправления не проверены.":"Получены сведения сообщений; автоматические исправления не выполнялись." });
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
    public void Observe(FailuresAccessor accessor,FailureObservationContext context)
    {
        var doc=accessor.GetDocument();
        var own=doc!=null && doc.IsValidObject && !doc.IsLinked && !before.Any(d=>d.Equals(doc));
        if (!(context with { NewMainDocument=own }).MayObserve)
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
            log.Write("messageInspectionFailure","OpenAndActivateDocument",new { modelIndex=1,sourcePath=manifest.SourcePath,cycle,documentScope="newMainDocument",
                failureDefinitionId=id.Guid,severity=f.GetSeverity().ToString(),text=f.GetDescriptionText(),
                failingElementIds=f.GetFailingElementIds().Select(i=>i.Value).ToArray(),additionalElementIds=f.GetAdditionalElementIds().Select(i=>i.Value).ToArray(),
                hasResolutions=f.HasResolutions(),defaultResolutionType=definition.HasResolutions()?definition.GetDefaultResolutionType().ToString():null,
                defaultResolutionCaption=f.HasResolutions()?f.GetDefaultResolutionCaption():null,resolutions,action="manual" });
            observed++;
        }
    }
}
