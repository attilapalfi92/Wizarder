using System.Collections;
using System.IO;
using UnityEngine;
using static Grimoire;

internal sealed partial class InkUI
{
    internal bool VerifyCaptions()
    {
        bool ok=true;
        for(int i=0;i<300;i++)
        {
            string label="Preview "+i;
            var content=Caption(label);
            ok&=content!=null && content.text==label && !content.image &&
                string.IsNullOrEmpty(content.tooltip) && ReferenceEquals(content,Caption(label));
        }
        ok&=captions.Count==LabelSlots && !captions.ContainsKey("Preview 0") &&
            Caption(new string('x',ShortLabel+1))==null && Caption("Preview 0").text=="Preview 0";
        Debug.Log($"Interface captions {ok} · 300 labels, {captions.Count} retained, no stale tooltips");
        return ok;
    }
    internal bool VerifyPairCards(float power)
    {
        // Use the same installed font, style and page units as DrawPairs.
        bool ok=true;
        foreach(var pair in Reactions.Pairs)
        {
            text.font=body;text.fontSize=15;text.alignment=TextAnchor.UpperLeft;
            text.wordWrap=true;
            measure.text=pair.description;
            float high=text.CalcHeight(measure,419);
            text.wordWrap=false;
            measure.text=pair.Preview(power);
            float wide=text.CalcSize(measure).x;
            bool fits=high>0 && high<=42 && wide>0 && wide<=252;
            Debug.Log($"Interface pair {fits} · {pair.title} description height {high:F1}/42, damage width {wide:F1}/252");
            ok&=fits;
        }
        return ok;
    }
}

// Exercise the same IMGUI passes as the live player. The test writes to a
// throwaway profile. Use a windowed player, as Windows skips hidden frames.
public sealed partial class Courtyard
{
    bool playtest;
    int painted;
    void CaptureInterface(string id)
    {
        var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/Interface"));
        Directory.CreateDirectory(output);
        var capture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        capture.ReadPixels(new(0,0,Screen.width,Screen.height),0,0);
        capture.Apply(false);
        File.WriteAllBytes(Path.Combine(output,id+".png"),capture.EncodeToPNG());
        Destroy(capture);
        Debug.Log($"Interface {id} {Screen.width}x{Screen.height}, GUI paints {painted}");
    }
    IEnumerator InterfaceCheck()
    {
        Application.runInBackground=true;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=30;
        bool ok=true;
        void Failure(string message,string trace,LogType severity)
        {
            if(severity is LogType.Exception or LogType.Error or LogType.Assert)ok=false;
        }
        Application.logMessageReceived+=Failure;
        yield return null;
        if(!playing)StartJourney(TestSlot("ui"),false);
        else
        {
            if(Paused)SetPanel(Overlay.Field);
            if(archive?.Open==true)ToggleArchive();
            if(journal.Open)ToggleJournal();
            game=campaign=new Journey();
            props.hunt.SetCampaign(true,game.level);
            if(combat.Sandbox)combat.Toggle();
            BeginReset();
            yield return null;
            yield return null;
        }
        Cursor.lockState=CursorLockMode.None;
        IEnumerator Picture(string id)
        {
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            if(painted==0){Debug.LogError("No interface draw. Use a visible window.");Application.Quit(1);yield break;}
            CaptureInterface(id);
        }
        yield return Picture("Beginning");
        ok&=ui.VerifyCaptions();
        SetPanel(Overlay.Studies);
        yield return Picture("First");
        SetPanel(Overlay.Chart);
        yield return Picture("Map");
        SetWaypoint(Plot(Marches.Signals[0]));
        yield return Picture("Waypoint");
        Track(0);
        SetPanel(Overlay.Menu);
        yield return Picture("Menu");
        SetPanel(Overlay.Saves);
        yield return Picture("Saves");
        SetPanel(Overlay.Help);
        yield return Picture("Help");
        SetPanel(Overlay.Field);
        game.level=18;
        foreach(int id in new[]{Lance,Razor,Orbit,Halo,Brand,Magma,Moths,Blade,Shear,Jet})
            ok&=game.Learn(id);
        game.reactions=17;
        game.kindled=7;
        game.victories=7;
        for(int i=0;i<4;i++)game.MarkSlot(i);
        props.hunt.PlayerLevel=game.level;
        FindGoal();
        SetPanel(Overlay.Studies);
        focusStudy=Crown;
        yield return Picture("Studies");
        using(var input=new FieldInput(this))
        {
            var spell=StudyPoint(Spring);
            yield return input.Frame(at:spell);
            yield return new WaitForEndOfFrame();
            bool hover=NodeAt(ui.pointer)==Spring && focusStudy==Crown;
            CaptureInterface("StudyHover");
            yield return input.Frame(at:spell,left:true);
            yield return input.Frame(at:spell);
            bool picked=focusStudy==Spring;
            Debug.Log($"Interface hovered Springbolt without changing focus {hover}, selected with click {picked}");
            ok&=hover && picked;
        }
        yield return Picture("Quick");
        focusStudy=Moths;
        yield return Picture("Recovery");
        focusStudy=Meteor;
        yield return Picture("Starfall");
        focusStudy=Studies.Power;
        yield return Picture("Ranks");
        SetPanel(Overlay.Refund);
        yield return Picture("Refund");
        SetPanel(Overlay.Pairs);
        game.chimes=1;
        Track(-6);pairFocus=5;
        yield return Picture("Pairs");
        ok&=ui.VerifyPairCards(craft.Strength);
        SetPanel(Overlay.Chart);
        yield return Picture("Bells");
        Track(-6);
        chartGuard=goalIndex;
        yield return Picture("Hunts");
        SetPanel(Overlay.Field);
        game.level=Studies.MaxLevel;
        foreach(var path in Studies.Paths)foreach(int id in path)if(!game.Knows(id))ok&=game.Learn(id);
        wheel.Update(game,true,true,false,Vector2.zero,0);
        wheel.Update(game,false,true,false,new(193,142),1);
        yield return Picture("Wheel");
        wheel.Close();
        var enemy=props.hunt.At(10);
        var home=enemy.home;
        Travel(home.x,home.z+8,180);
        LookAtTarget(enemy.Center);bodyYaw=yaw;PositionCamera();
        journal.Tick(Player);FieldTick();
        props.reactions.Touch(Spring,enemy.Center,1,enemy);
        Wounded(enemy,23);Reaction(Reactions.Steam,2);
        yield return Picture("Target");
        Select(Spring);BeginCast();
        game.selected=Orbit;
        castQueue.Enqueue(Lance);castQueue.Enqueue(Razor);castQueue.Enqueue(Orbit);
        yield return Picture("Queue");
        CancelHold();Select(Orbit);
        game.finished=true;game.victories|=1<<9;
        lastCombat=Time.time-50;combat.Step(1);
        SetPanel(Overlay.Chart);
        yield return Picture("AscendMap");
        SetPanel(Overlay.Hunts);yield return Picture("Ascend");
        SetPanel(Overlay.Field);
        for(int i=0;i<5;i++){combat.Step(6);combat.Overwhelm(Player);}
        Died();yield return Picture("Fallen");
        SetPanel(Overlay.Victory);
        yield return Picture("Lens");
        ok&=painted>15;
        Application.logMessageReceived-=Failure;
        Debug.Log($"Interface check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
