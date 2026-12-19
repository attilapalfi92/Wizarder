using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Grimoire;
using static Studies;

public sealed partial class Courtyard
{
    IEnumerator SignalCheck()
    {
        yield return null;
        string folder=TestSlot("towers");
        StartJourney(folder,false);
        using var pilot=new Pilot(this);
        bool ok=true;
        void Verify(bool condition,string text)
        {
            ok&=condition;
            Debug.Log($"Signal {condition}  {text}, east={game.Signal(0)} west={game.Signal(1)}");
        }
        int XP()
        {
            int total=game.xp;
            for(int k=1;k<game.level;k++)total+=Threshold(k);
            return total;
        }
        IEnumerator Tap(int spell)
        {
            Choose(spell);
            yield return pilot.Play(click:true);
            float end=Time.unscaledTime+.69f;
            do{yield return pilot.Play();}while(Time.unscaledTime<end);
        }
        Earn(CostBetween(1,5));game.Meditate();
        Verify(game.Learn(Lance) && game.Learn(Orbit) && game.Learn(Razor) && game.Learn(Fracture),
            "four schools and a charged spell");
        int earned=XP();
        for(int i=0;i<Marches.Signals.Length;i++)
        {
            var site=Marches.Signals[i];
            yield return pilot.Press(Key.M);
            yield return pilot.Point(Plot(site));
            Verify(game.pin==Journey.Waypoint && goalIndex==game.pin && GoalName(goalIndex)==SignalName(i) &&
                (Plain(GoalPoint(goalIndex))-site).sqrMagnitude<.1f,"map icon pins "+SignalName(i));
            yield return pilot.Press(Key.M);
            Travel(site.x,site.y+9,180);
            combat.Bless();
            yield return Tap(Spring);
            Verify(game.Signal(i)<0 && XP()==earned && signals[i].isActiveAndEnabled,
                "a nearby flash cannot activate the roof");
            Travel(site.x,site.y,180);
            yield return Tap(Fracture);
            Verify(!Charging && game.Signal(i)<0 && game.pin==0 && XP()==earned,
                "arrive at the map pin, then cancel a hold");
            yield return Tap(Spring);
            earned+=SignalXP;
            Verify(game.Signal(i)==Water && XP()==earned,"a released bolt lights the lamp once");
            yield return Tap(Spring);
            yield return Tap(i==0?Lance:Orbit);
            Verify(game.Signal(i)==(i==0?Fire:Gravity) && XP()==earned,"recolour without repeated XP");
            SaveNow();
        }
        Verify(new JourneyFiles(folder).Resume() is Journey slot && slot.Signal(0)==Fire &&
            slot.Signal(1)==Gravity && slot.Valid(),"both lights persist");
        Verify(!new Journey{eastSignal=5}.Valid() && !new Journey{westSignal=-1}.Valid(),
            "invalid schools are rejected");
        BeginReset();yield return null;yield return null;
        var east=Shader.GetGlobalVector("_EastLamp");
        var west=Shader.GetGlobalVector("_WestLamp");
        Verify(east.w==1 && west.w==1 && east.x>east.z && west.z>west.x,"two independent lantern colours after rest");
        Travel(-12,-591,180);pitch=-28;
        PositionCamera();yield return null;
        Capture("SignalAurora",native:true,tick:false);
        var station=signals[0].transform.position;
        Travel(station.x,station.z+24,180);
        LookAtTarget(station+Vector3.up*17);PositionCamera();yield return null;
        Capture("EastLamp",tick:false);
        var support=props.buildings.Find("Signal foundation",station+signals[0].transform.rotation*new Vector3(-4.8f,0,4.8f));
        props.buildings.Damage(support,support.obj.transform.position+Vector3.up,Vector3.forward,Vector3.zero,support.capacity);
        Verify(!signals[0].isActiveAndEnabled && Shader.GetGlobalVector("_EastLamp").w==0 &&
            Shader.GetGlobalVector("_WestLamp")==west,"only a fallen tower goes dark");
        LoadSlot(1);yield return null;yield return null;
        Verify(game.Signal(0)<0 && game.Signal(1)<0 && Shader.GetGlobalVector("_EastLamp").w==0 &&
            Shader.GetGlobalVector("_WestLamp").w==0,"a different wizard sees the original sky");
        LoadSlot(0);yield return null;yield return null;
        Verify(XP()==earned && signals[0].isActiveAndEnabled && Shader.GetGlobalVector("_EastLamp")==east &&
            Shader.GetGlobalVector("_WestLamp")==west,"restore the saved lights after changing profiles");
        Debug.Log($"Signal check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
