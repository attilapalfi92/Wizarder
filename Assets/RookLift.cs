using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
internal static partial class Rookery
{
    internal static RookLift Drawbridge { get; private set; }
    internal static RookLift StudyLift { get; private set; }
    internal static Vector3 SealPoint=>Drawbridge?Drawbridge.Target:P(69.93f,-38,-2.96f);
    internal static readonly Vector3 LowPoint=P(70.4f,-38),HighPoint=P(71.5f,-38,Deck);

    internal static void LiftExhibit(ReviewObjects.Annex a)
    {
        var models=a.Group("Rookery · the drawbridge",26,337,new Vector2(71.5f,-38),270,.715f,9.6f,
            RookLift.Names);
        if(Drawbridge && models!=null)StudyLift=Drawbridge.Replica(models);
    }
}

internal sealed partial class Structures
{
    // A landing can join two map layers seconds after the hit that freed it.
    internal void CrossingChanged()=>Revision++;
}

// The postern bolt operates two separate catches. Smash one gate leaf
// and the other recoils, but the high road remains raised until the wax
// is broken or the last suspension line is severed. The campaign and
// the assay court have their own geometry, suspension and release clocks.
internal sealed class RookLift : MonoBehaviour
{
    internal const string Board="Courier drawbridge",Edge="Gilded bridge cheek",
        Jamb="Postern jamb",Guide="Postern overhead track",Leaf="Sliding postern",
        Pawl="Postmaster's bolt",Wax="Vermilion seal",Tower="Counterweight tower",
        Drum="Twin winding drum",Cable="Drawbridge stay",Tail="Counterweight line",
        Weight="Bell counterweight",Vane="Tower courier";
    internal static readonly string[] Names={
        Board,Edge,Jamb,Guide,Leaf,Pawl,Wax,Tower,Drum,Cable,Tail,Weight,Vane
    };
    internal const float Tilt=-83.5f;
    internal static readonly Vector3 Pivot=new(74.97f,.7f,-38);
    internal static readonly Vector3 BoltPivot=new(70.072f,-2.96f,-40.723f);
    internal static readonly Vector3 Stamp=new(70.072f,-2.96f,-38);
    internal static Vector3 LeafAt(int sign)=>new(70.4f,-4.5f,-38+sign*1.198f);
    internal static Vector3 Axle(int sign)=>new(74.8f,8.36f,-38+sign*2.459f);
    internal static Vector3 Bell(int sign)=>new(75.225f,5.493f,-38+sign*4.054f);

    internal sealed class Side
    {
        internal Part door,rail,drum,cable,tail,weight;
        internal bool Suspended=>!cable.Broken && !tail.Broken && !weight.Broken;
        internal Side Copy(Dictionary<Part,Part> map)=>new()
        {
            door=map[door],rail=map[rail],drum=map[drum],
            cable=map[cable],tail=map[tail],weight=map[weight]
        };
    }

    const float GateTime=1.56f,SpanTime=2.91f;
    internal const float Radius=.85f;
    Breakables world;
    internal Part Span {get; private set;}
    internal Part Seal {get; private set;}
    internal Part Bolt {get; private set;}
    internal Side[] Sides {get; private set;}
    internal bool Released=>Seal.Broken || !Sides[0].Suspended && !Sides[1].Suspended;
    internal bool UpperBroken=>Span.Broken;
    internal bool UpperOpen=>elapsed>=SpanTime && !UpperBroken;
    internal bool LowerOpen=>slide>=GateTime;
    bool Unlatched=>Seal.Broken || Bolt.Broken || Sides[0].door.Broken || Sides[1].door.Broken;
    internal bool InMotion=>Released && !UpperBroken && !UpperOpen || Unlatched && !LowerOpen;
    internal Vector3 Target=>Seal.obj.transform.TransformPoint(-Vector3.right*.142f);
    float elapsed,slide,scale,shortest;
    Vector3 hinge;
    Quaternion basis;
    Vector3 Locate(Vector3 point)=>hinge+basis*((point-Pivot)*scale);

    internal static RookLift Install(Breakables props,Part bridge,Part arm,Part stamp,Side[] sides)
    {
        var driver=bridge.obj.transform.parent.gameObject.AddComponent<RookLift>();
        driver.world=props;
        driver.Span=bridge;
        driver.Seal=stamp;
        driver.Bolt=arm;
        driver.Sides=sides;
        driver.hinge=bridge.obj.transform.position;
        driver.basis=arm.obj.transform.rotation;
        driver.scale=bridge.obj.transform.lossyScale.y;
        driver.shortest=Tangent(Eye(-1,Quaternion.AngleAxis(Tilt,Vector3.forward))-Axle(-1),out _);
        driver.Rewind();
        props.BeforeReset+=driver.Rewind;
        return driver;
    }

    internal RookLift Replica(Dictionary<Part,Part> map)
        =>Install(world,map[Span],map[Bolt],map[Seal],new[]{Sides[0].Copy(map),Sides[1].Copy(map)});

    void OnDestroy()
    {
        if(world!=null)world.BeforeReset-=Rewind;
    }

    void Rewind()
    {
        // BeforeReset runs even on entry to the yard mid-drop. The
        // model is then measured from the true raised position.
        elapsed=slide=0;
        PoseGate(true);
        PoseSpan(true);
    }

    void Update()
    {
        if(Span!=null && InMotion)Advance(Time.deltaTime);
    }

    internal void Advance(float dt)
    {
        if(dt<=0)return;
        if(Unlatched && slide<GateTime)
        {
            if(slide==0)world.reactions?.audio?.Play(WorldAudio.Cue.ChoirBell,Locate(Stamp),.79f,1.53f);
            slide=Min(GateTime,slide+dt);
            PoseGate(false);
            if(LowerOpen)
            {
                world.buildings.CrossingChanged();
                world.reactions?.audio?.Play(WorldAudio.Cue.StoneBlow,Locate(BoltPivot),.49f,.73f);
            }
        }
        if(!Released || UpperBroken || UpperOpen)return;
        elapsed=Min(SpanTime,elapsed+dt);
        PoseSpan(false);
        if(UpperOpen)
        {
            world.buildings.CrossingChanged();
            world.reactions?.audio?.Play(WorldAudio.Cue.StoneBlow,Locate(Pivot+Vector3.left*6.85f),.95f,.51f);
        }
    }

    void Place(Part part,Vector3 point,Quaternion angle,bool restoring)
    {
        if(restoring || !part.Broken)
            part.obj.transform.SetPositionAndRotation(Locate(point),basis*angle);
    }

    void PoseGate(bool restoring)
    {
        // Park the bolt just inside the south jamb. At ninety degrees
        // the capital hides the surviving seal from the road below.
        var turn=Quaternion.AngleAxis(-77*SmoothStep(0,1,slide/.52f),Vector3.right);
        Place(Bolt,BoltPivot,turn,restoring);
        Place(Seal,BoltPivot+turn*(Stamp-BoltPivot),turn,restoring);
        float shift=2.454f*SmoothStep(0,1,InverseLerp(.31f,GateTime,slide));
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            Place(Sides[i].door,LeafAt(s)+Vector3.forward*(s*shift),Quaternion.identity,restoring);
        }
    }

    static Vector3 Eye(int s,Quaternion tilt)=>Pivot+tilt*new Vector3(-6.36f,.42f,s*2.459f);
    // The departure point travels around the rim. Its arc contributes
    // to paid-out cable as well as the length of the straight section.
    // This is the lower tangent of the winding drum, viewed from +Z.
    static float Tangent(Vector3 delta,out Vector3 contact)
    {
        float d2=delta.sqrMagnitude;
        float free=Sqrt(Max(0,d2-Radius*Radius));
        Vector3 side=new(-delta.y,delta.x,0);
        contact=(Radius*delta+free*side)*(Radius/d2);
        return free-Radius*Atan2(contact.y,contact.x);
    }

    void Rope(Part line,Vector3 from,Vector3 to,bool restoring)
    {
        if(!restoring && line.Broken)return;
        var t=line.obj.transform;
        Vector3 d=to-from;
        t.SetPositionAndRotation(Locate(from),basis*Quaternion.FromToRotation(Vector3.up,d));
        t.localScale=new Vector3(1,d.magnitude,1)*scale;
    }

    void PoseSpan(bool restoring)
    {
        // Both drums share an axle. For every metre of cable paid out,
        // the half-radius spool releases half a metre on the weight side.
        float t=InverseLerp(.32f,SpanTime,elapsed);
        float drop=t*t*(1.82f-.82f*t);
        var tilt=Quaternion.AngleAxis(Tilt*(1-drop),Vector3.forward);
        Place(Span,Pivot,tilt,restoring);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            var set=Sides[i];
            Place(set.rail,Pivot,tilt,restoring);
            var nose=Eye(s,tilt);
            var top=Axle(s);
            float length=Tangent(nose-top,out var contact)-shortest;
            var weight=Bell(s)-Vector3.up*(length*.5f);
            var spin=Quaternion.AngleAxis(-length/Radius*Rad2Deg,Vector3.forward);
            Place(set.drum,top,spin,restoring);
            Place(set.weight,weight,Quaternion.identity,restoring);
            Rope(set.cable,top+contact,nose,restoring);
            Rope(set.tail,new(weight.x,top.y,weight.z),weight+Vector3.up*.714f,restoring);
        }
    }
}
