using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // A plan pin lives on a storey. A wizard in the room below needs
    // the landing of an intact stair, not a bearing through the ceiling.
    enum StepCue { Direct,Up,Down,Missing,Blocked }
    readonly struct StairGuide
    {
        internal readonly StepCue cue;
        internal readonly Vector3 lead;
        internal readonly int metres;
        internal readonly string room;
        internal bool Moving=>cue is StepCue.Up or StepCue.Down;
        internal bool Lost=>cue is StepCue.Missing or StepCue.Blocked;
        internal StairGuide(StepCue cue,Vector3 lead=default,int metres=0,string room=null)
            =>(this.cue,this.lead,this.metres,this.room)=(cue,lead,metres,room);
    }
    readonly Readout<(bool up,string room,int metres)> stairLabel=new(v=>
        (v.up?"Climb to ":"Descend to ")+v.room+"    ·    "+v.metres+" m");
    struct Flight
    {
        internal Vector3 a,b;
        internal int from,to;
        internal bool open;
        internal float remaining;
    }
    readonly List<Flight> flights=new(24);
    DungeonSurvey floorProbe;
    DungeonSurvey.Building stairSite;
    Structures stairWorld;
    int stairRevision,stairEarth;
    bool validLanding,checkedPin;
    Vector3 testedPin;
    int testedFloor;

    void OpenFieldPlan()
    {
        SetPanel(Overlay.Chart);
        var site=PinBuilding();
        if(site!=null && !PinStanding(site))
        {
            if(province!=site.province)Page(site.province);
            OpenPlan(game.pinFloor-1,site);
        }
        else OpenPlan();
    }

    // Both the chart and the field compass use the actual tested walks,
    // including the ends of the inclines. Recheck only after destruction,
    // a new survey site, or a reset of the land.
    void SurveyStairs(DungeonSurvey.Building site)
    {
        var world=props.buildings;
        if(stairSite==site && stairWorld==world && stairRevision==world.Revision &&
            stairEarth==Marches.EarthRevision)return;
        stairWorld=world;stairSite=site;
        stairRevision=world.Revision;stairEarth=Marches.EarthRevision;
        checkedPin=false;
        flights.Clear();
        foreach(var route in site.paths)
        for(int i=1;i<route.Length;i++)
        {
            var a=route[i-1];var b=route[i];
            if(Abs(a.y-b.y)<3)continue;
            int from=site.Floor(a.y),to=site.Floor(b.y);
            if(from==to)continue;
            bool known=false;
            foreach(var step in flights)
                if(step.from==from && step.to==to && (step.a-a).sqrMagnitude<10 &&
                    (step.b-b).sqrMagnitude<10){known=true;break;}
            if(known)continue;
            bool open=PassageIntact(a,b);
            flights.Add(new(){from=from,to=to,a=a,b=b,open=open});
            flights.Add(new(){from=to,to=from,a=b,b=a,open=open});
        }
    }
    bool PinStanding(DungeonSurvey.Building site)
    {
        SurveyStairs(site);
        int deck=game.pinFloor-1;
        Vector3 pin=new(game.pinX,site.Height(deck),game.pinZ);
        if(checkedPin && deck==testedFloor && pin==testedPin)return validLanding;
        checkedPin=true;testedPin=pin;testedFloor=deck;
        floorProbe??=new(probe:true);
        validLanding=floorProbe.Standing(site,deck,pin,stairWorld);
        if(!validLanding)return false;
        // Work outward from the pin. Avoid steering onto a staircase
        // whose only onward connection has been knocked down.
        for(int span=1;span<site.floors.Length;span++)
        for(int i=0;i<flights.Count;i++)
        {
            var step=flights[i];
            if(Abs(step.from-deck)!=span)continue;
            float cost=float.PositiveInfinity;
            if(step.open && Abs(step.to-deck)<span)
            {
                if(step.to==deck)cost=Vector3.Distance(step.b,pin);
                else foreach(var next in flights)
                    if(next.from==step.to && Abs(next.to-deck)<Abs(step.to-deck))
                        cost=Min(cost,Vector3.Distance(step.b,next.a)+next.remaining);
            }
            step.remaining=cost+Vector3.Distance(step.a,step.b);
            flights[i]=step;
        }
        return true;
    }
    StairGuide FloorBearing(Vector3 feet)
    {
        var site=PinBuilding();
        if(site==null)return default;
        if(!PinStanding(site))return new(StepCue.Missing);
        if(!site.Inside(feet))return default;
        int deck=game.pinFloor-1;
        int here=site.Floor(feet.y);
        float best=float.PositiveInfinity;
        Flight chosen=default;
        bool onStair=false;
        foreach(var step in flights)
        {
            if(!step.open || Abs(step.from-deck)<=Abs(step.to-deck) || float.IsInfinity(step.remaining))continue;
            var delta=step.b-step.a;
            float progress=Vector3.Dot(feet-step.a,delta)/delta.sqrMagnitude;
            // The closest storey switches halfway up a flight. Keep
            // showing its far landing until the wizard is nearly there.
            if(progress>.006f && progress<.995f && (feet-step.b).sqrMagnitude>1)
            {
                var offset=feet-(step.a+delta*progress);
                if(offset.sqrMagnitude<2.45f*2.45f && Abs(offset.y)<.84f)
                {
                    chosen=step;onStair=true;break;
                }
            }
            if(step.from!=here)continue;
            float cost=Vector3.Distance(feet,step.a)+step.remaining;
            if(cost<best){chosen=step;best=cost;}
        }
        if(!onStair && here==deck)return default;
        if(!onStair && float.IsInfinity(best))return new(StepCue.Blocked);
        float approach=onStair?0:Vector3.Distance(feet,chosen.a);
        var lead=approach>2?chosen.a:chosen.b;
        float distance=onStair?Vector3.Distance(feet,lead):approach+Vector3.Distance(chosen.a,chosen.b);
        return new(chosen.to>chosen.from?StepCue.Up:StepCue.Down,lead,
            Max(1,RoundToInt(distance)),site.floors[chosen.to].room);
    }
}
