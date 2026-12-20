using UnityEngine;
using static Studies;

// The two conspicuous towers are optional destinations. Store the hue
// of a released spell, independent of what the player equips afterwards.
// A transient spell light or a cancelled wind-up cannot claim the reward.
public sealed partial class Courtyard
{
    const int SignalXP=240;
    readonly SignalEcho[] signals=new SignalEcho[Marches.Signals.Length];

    static string SignalName(int i)=>i==0?"East signal":"West signal";
    static int SignalAt(Vector2 p,float radius)
    {
        for(int i=0;i<Marches.Signals.Length;i++)
            if((p-Marches.Signals[i]).sqrMagnitude<=radius*radius)return i;
        return -1;
    }
    string PinName()
    {
        var building=PinBuilding();
        if(building!=null)return building.floors[game.pinFloor-1].room;
        int tower=SignalAt(new(game.pinX,game.pinZ),6);
        if(tower>=0)return SignalName(tower);
        if(TrackedAt(KiteStair.Map))return ChartCrossing(3).Missing==0?KiteStair.Title:"Kite Stair  ·  Vault";
        if(TrackedAt(KiteStair.Low[3]))return "Kite Stair  ·  West fork";
        if(TrackedAt(KiteStair.Low[^3]))return "Kite Stair  ·  East fork";
        foreach(var provinceSites in excursions)
            foreach(var site in provinceSites)
                if((site.point-new Vector2(game.pinX,game.pinZ)).sqrMagnitude<16)return site.name;
        for(int i=0;i<plans.Length;i++)
            if(TrackedAt(plans[i].Entrance))return plans[i].title+" entrance";
        return "Pin    ·    "+Marches.Region(game.pinX,game.pinZ);
    }
    string SignalHint(int i,bool chart)
    {
        int school=game.Signal(i);
        string name=SignalName(i);
        if(!signals[i] || !signals[i].isActiveAndEnabled)
            return name+" is dark    ·    Hold R or travel to rebuild it";
        if(chart)return name+(school<0?"    ·    Cast beneath the lantern":"    ·    "+Names[school])+"    ·    Click to pin";
        if(school<0)return "Cast beneath the lantern    ·    "+name+(game.Mastered?"":"    ·    "+SignalXP+" XP");
        return name+"    /    "+Names[school]+"    ·    Cast another school to change the aurora";
    }
    void RestoreSignals()
    {
        for(int i=0;i<signals.Length;i++)
        {
            if(!signals[i])
            {
                var p=Marches.Signals[i];
                var roof=props.buildings.Find("Sounding chamber",new Vector3(p.x,Marches.Height(p.x,p.y),p.y));
                if(roof==null)continue;
                signals[i]=roof.obj.GetComponent<SignalEcho>();
            }
            signals[i].Clear();
            signals[i].Attune(game.Signal(i));
        }
    }
    void LightSignal(int id)
    {
        if(!playing || game.practice || combat.Dead)return;
        int i=SignalAt(new Vector2(Player.x,Player.z),4.72f);
        if(i<0 || !signals[i] || !signals[i].isActiveAndEnabled)return;
        float offset=Player.y-signals[i].transform.position.y;
        if(offset<-.55f || offset>3.4f)return;
        int school=Attunement(id),previous=game.Signal(i);
        if(previous==school)return;
        if(i==0)game.eastSignal=school+1;else game.westSignal=school+1;
        signals[i].Attune(school);
        if(previous<0)Earn(SignalXP);
        Tell(SignalName(i)+"    ·    "+Names[school]+" colours the summit sky");
        SaveSoon();
    }
}
