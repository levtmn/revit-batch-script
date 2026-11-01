using System.Text.Json;
using RevitBatch.Core;

internal static partial class UiDefaultTests
{
    private static IEnumerable<(string Name, Func<Task> Run)> AliasCases()
    {
        foreach (var kind in new[] { "valid", "noAnchor", "compareOnly", "wrongPid", "zeroList", "wrongParent", "differentNative", "hidden", "wrongRoot", "sameRootId", "changedId", "emptyId", "longId", "notSame", "excluded", "anchorError", "missingAfter", "changedPhaseId", "changedWindow", "nativeMethod", "noChecks", "protectedRuntime", "foreignAnchor", "disabledRoot" })
            yield return Case("HWND-anchored alias proof: " + kind, dir =>
            {
                const string expected = @"C:\revittest\Run\File.rvt";
                var (selection, context) = AliasFixture(); var checks = selection.ContainerChecks!.ToArray(); var c = checks[0]; var a = c.Anchor!;
                if(kind=="noAnchor")c=c with { Anchor=null };
                if(kind=="compareOnly")c=c with { Anchor=null, SameElement=true };
                if(kind=="wrongPid")c=c with { Container=c.Container! with { Pid=999 } };
                if(kind=="zeroList")c=c with { List=c.List! with { Handle=0 } };
                if(kind=="wrongParent")a=a with { Before=a.Before! with { Parent=a.Before.Parent with { ParentHandle=999 } } };
                if(kind=="differentNative")a=a with { After=a.After! with { List=a.After.List with { Handle=999 } } };
                if(kind=="hidden")a=a with { Before=a.Before! with { List=a.Before.List with { Visible=false } } };
                if(kind=="wrongRoot")a=a with { Root=a.Root! with { Handle=999 } };
                if(kind=="sameRootId")a=a with { Root=a.Root! with { RuntimeId=c.List!.RuntimeId } };
                if(kind=="changedId")c=c with { Container=c.Container! with { RuntimeId=[8,99] } };
                if(kind=="emptyId")c=c with { List=c.List! with { RuntimeId=[] } };
                if(kind=="longId")c=c with { List=c.List! with { RuntimeId=Enumerable.Repeat(1,33).ToArray() } };
                if(kind=="notSame")a=a with { SameAsContainer=false };
                if(kind=="excluded")a=a with { Element=a.Element! with { ContentExcluded=true,Handle=0,ControlType="",ClassName="",AutomationId="",Offscreen=null,RuntimeId=null } };
                if(kind=="protectedRuntime")c=c with { Container=c.Container! with { ContentExcluded=true } };
                if(kind=="foreignAnchor")a=a with { Element=a.Element! with { Pid=999 } };
                if(kind=="disabledRoot")a=a with { Before=a.Before! with { Window=a.Before.Window with { Enabled=false } } };
                if(kind=="anchorError")a=a with { Status="error",Error="provider failed" };
                if(kind is not ("noAnchor" or "compareOnly"))c=c with { Anchor=a };
                checks[0]=c;
                if(kind=="missingAfter")checks=checks.Take(1).ToArray();
                if(kind=="changedPhaseId")
                {
                    var d=checks[1];var id=new[]{8,55};checks[1]=d with { List=d.List! with { RuntimeId=id },Container=d.Container! with { RuntimeId=id },Anchor=d.Anchor! with { Element=d.Anchor.Element! with { RuntimeId=id } } };
                }
                if(kind=="changedWindow")selection=selection with { DialogHandle=999 };
                if(kind=="nativeMethod")selection=selection with { IdentityMethod="native" };
                selection=selection with { ContainerChecks=kind=="noChecks" ? null : checks };
                var allowed=false;
                try{allowed=UiFileSelectionProof.Resolve(selection,context,expected,2001)==expected;}catch(InvalidDataException){}
                Check(allowed==(kind=="valid"),kind);
                var copy=JsonSerializer.Deserialize<UiFileSelection>(ReportExporter.Redact(JsonSerializer.Serialize(selection,Contract.Json)),Contract.Json)!;
                Check(copy.IdentityMethod==selection.IdentityMethod && (copy.ContainerChecks?.Length ?? 0)==(kind=="noChecks" ? 0 : checks.Length));
            });
        foreach(var kind in new[]{"valid","wrongWindow","missingNative","changedNative","foreignNode"})
            yield return Case("Alias sample requires current native and UIA list binding: "+kind,dir=>
            {
                const string expected=@"C:\revittest\Run\File.rvt";var (selection,context)=AliasFixture();var frame=selection.ContainerChecks![0].Anchor!.Before!;
                UiAccessibleNode[] nodes=[new(0,-1,2001,100,"ControlType.Window","","#32770","",null,null,false,false),new(1,0,2001,110,"ControlType.Pane","","SHELLDLL_DefView","",null,null,false,false),new(2,1,2001,120,"ControlType.DataGrid","1","SysListView32","",null,null,false,false)];
                UiNativeControl[] controls=[frame.Parent,frame.List];var a=new UiAccessibleSnapshot(100,2001,"complete",nodes,null,"dialogControls",selection);
                var sample=new UiDefaultSample(100,2001,"#32770",expected,[context.Folder],true,controls,a,"revitFilename13006.edit1001+selectedFile",context.FileName);
                if(kind=="wrongWindow")sample=sample with { WindowHandle=999,Accessibility=a with { WindowHandle=999 } };
                if(kind=="missingNative")sample=sample with { Controls=[] };
                if(kind=="changedNative")sample=sample with { Controls=[frame.Parent,frame.List with { ParentHandle=999 }] };
                if(kind=="foreignNode")nodes[2]=nodes[2] with { Pid=999 };
                Check((UiFileSelectionProof.FromSample(sample,expected,2001)==expected)==(kind=="valid"));
            });
        foreach(var kind in new[]{"valid","nonButtonStyle","negativeState","badExpansion","protectedExpansion","foreignRuntime"})
            yield return Case("Additional control metadata remains bounded and read-only: "+kind,dir=>
            {
                var native=new UiNativeControl(101,100,2001,1,"Button",true,true,"Открыть",0x5000000D,0);
                var node=new UiAccessibleNode(0,-1,2001,101,"ControlType.Button","1","Button","Открыть",null,null,false,false,"Collapsed");
                if(kind=="nonButtonStyle")native=native with { ClassName="Edit",Text="" };
                if(kind=="negativeState")native=native with { ButtonState=-1 };
                if(kind=="badExpansion")node=node with { ExpandCollapseState="wrong" };
                if(kind=="protectedExpansion")node=node with { ContentExcluded=true,Name="" };
                var a=new UiAccessibleSnapshot(100,2001,"complete",[node],null,"dialogControls");
                var sample=new UiDefaultSample(100,2001,"#32770","",[],false,[native],a);
                if(kind=="foreignRuntime")
                {
                    var (selected,_)=AliasFixture();var c=selected.ContainerChecks![0];var n=new UiContainerIdentity(999,0,"","","",true,null,[1]);
                    sample=sample with { Accessibility=a with { FileSelection=selected with { ContainerChecks=[c with { Container=n }] } } };
                }
                if(kind=="valid")UiDefault.CheckInventory(sample);else Throws(()=>UiDefault.CheckInventory(sample));
            });
    }
    private static (UiFileSelection Selection, UiChoiceContext Context) AliasFixture()
    {
        var context=new UiChoiceContext("File",new(90,13001,"ComboBox",4,["Desktop","PC","ssd (C:)","revittest","Run"],"Run",true));
        var list=new UiContainerIdentity(2001,120,"ControlType.DataGrid","1","SysListView32",false,false,[8,120]);
        var container=list with { Handle=0,ClassName="",AutomationId="" };
        var root=new UiContainerIdentity(2001,100,"ControlType.Window","","#32770",false,false,[8,100]);
        var frame=new UiNativeListAnchor(new(100,10,2001,0,"#32770",true,true,""),new(110,100,2001,0,"SHELLDLL_DefView",true,true,""),new(120,110,2001,1,"SysListView32",true,true,""));
        var anchor=new UiAliasAnchor("complete",frame,frame,list,root,true,true,null);
        var c=new UiContainerObservation("beforeRowName","complete",list,container,[],true,null,anchor);
        return (new(120,2001,"complete","File","ControlType.DataItem",true,false,context,context,["File.rvt"],true,null,[c,c with { Phase="afterRowRead" }],"anchoredAlias",100),context);
    }
}
