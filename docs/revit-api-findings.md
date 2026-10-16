# Revit API pilot findings

Status: compilation evidence only; owner-run Revit evidence pending.

The add-in references the owner's 25.1.0.44 RevitAPI.dll/RevitAPIUI.dll with CopyLocal=false. Windows desktop framework references resolve the Microsoft.VisualBasic, System.Drawing and WindowsBase identities used by those DLLs. None of the Autodesk binaries are in Git or the packaged product.

The candidate calls compile: IExternalApplication startup, ApplicationInitialized, ExternalEvent.Create/Raise/Execute, temporary Idling wake-up, CreateNewLocal, OpenAndActivateDocument, OpenOptions/Audit/workset configuration, Save, SaveAsCentral, OpenWorksetsDefault, central-path inspection, user-workset state/ownership, DialogBoxShowing and FailuresProcessing observation, failure-definition resolution captions, and RecordingJournalFilename.

Compilation does not confirm that startup scheduling executes on the Home screen, that detached saves preserve unloaded elements, that AllEditable reopens without user worksets, or that failures are exposed at open time. The pilot records these facts where available, leaves all dialogs manual and never synchronizes to the source central. No automatic relinquishing is implemented before ownership evidence is reviewed.

The owner should first return an environment Diagnose report, then one local and one detach probe report. API starts and returns are flushed independently. Interrupted operations remain unconfirmed. Subsequent API work depends on reviewing those returned reports.
