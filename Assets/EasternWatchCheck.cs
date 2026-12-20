using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Part of -cisternCheck. Follow the same two routes as the traveller's
// chart. Sight probes use the actual terrain, posts, walls and vegetation.
public sealed partial class Courtyard
{
    bool EasternWatchCheck()
    {
        var hunt=props.hunt;
        var original=hunt.PlayerLevel;
        bool ok=true;
        var cam=GetComponent<Camera>();
        static bool Clear(Vector3 a,Vector3 b)=>!Physics.Linecast(a,b,TourScenery,QueryTriggerInteraction.Ignore);
        void View(string title,Vector3 foot,Vector3 look)
        {
            var direction=Quaternion.LookRotation(look-foot).eulerAngles;
            Travel(foot.x,foot.z,direction.y);
            pitch=DeltaAngle(0,direction.x);
            PositionCamera();
            Capture(title,tick:false);
        }
        void Route(int row,string label)
        {
            hunt.Reset();
            var path=RoadTo(row).path;
            hunt.PlayerLevel=row==2?23:31;
            var camp=path[0];
            Travel(camp.x,camp.z,180);
            int patrols=0;
            Hunt.Mob first=null;
            float minimum=float.MaxValue,firstAt=0;
            var track=new List<Vector3>{camp};
            // Sample at 50cm intervals. The terrain may crest above a
            // straight line between two knots on the road.
            for(int i=1;i<path.Length && first==null;i++)
            {
                var a=path[i-1];var b=path[i];
                float length=Vector3.Distance(a,b);
                int count=CeilToInt(length*2);
                for(int j=1;j<=count && first==null;j++)
                {
                    var foot=Vector3.Lerp(a,b,j/(float)count);
                    foot.y=Marches.Height(foot.x,foot.z);
                    firstAt+=Vector3.Distance(track[^1],foot);
                    track.Add(foot);
                    for(int n=hunt.FirstOuter;n<hunt.FirstPost;n++)
                    {
                        var m=hunt.At(n);
                        float d=(m.home-foot).sqrMagnitude;
                        if(d>20*20)continue;
                        float alert=Hunt.AlertDistance(m);
                        if(d<=alert*alert){first=m;break;}
                    }
                }
            }
            if(first==null){ok=false;Debug.Log("No road watch from "+label);return;}
            // A first-level visitor should still be safe when the closest
            // patrol has wandered the entire 2.9m toward the hearth.
            hunt.PlayerLevel=1;
            float margin=float.MaxValue;
            for(int i=hunt.FirstOuter;i<hunt.FirstPost;i++)
            {
                var m=hunt.At(i);
                if((m.home-first.home).sqrMagnitude<16*16)patrols++;
                float separation=new Vector2(camp.x-m.home.x,camp.z-m.home.z).magnitude;
                minimum=Min(minimum,separation);
                margin=Min(margin,separation-Hunt.AlertDistance(m)-2.9f);
            }
            hunt.PlayerLevel=row==2?23:31;
            // Work backwards to the last bend that hides the watch. Use
            // a real knot on the road for the approaching shoulder view.
            float warning=0;
            var before=track[^1];
            for(int i=track.Count-2;i>=0;i--)
            {
                if(!Clear(track[i]+Vector3.up*1.47f,first.Center))break;
                warning+=Vector3.Distance(track[i+1],track[i]);
                if(warning<=10)before=track[i];
            }
            View(label+"Watch",before,first.Center-Vector3.up*1.3f);
            var eye=transform.position;
            var hand=Player+Vector3.up*1.4f;
            var screen=cam.WorldToViewportPoint(first.Center);
            bool open=Clear(eye,first.Center) && Clear(hand,first.Center) && screen.z>0 &&
                Abs(screen.x-.5f)<.29f && Abs(screen.y-.5f)<.29f;
            bool safe=margin>1 && warning>6 && open;
            if(row==4)
            {
                var bend=path[1];
                View("CrownFork",bend,path[2]);
                bool visible=Clear(transform.position,first.Center) && Clear(Player+Vector3.up*1.5f,first.Center);
                Debug.Log($"Eastern watch Last Canal fork sight {visible} from {Player:F2} to {first.Center:F2}");
                safe&=first.species==CreatureArt.Species.Colossus && margin>5 && visible;
            }
            Debug.Log($"Eastern watch {label} {safe} / nearest road watch {minimum:F1} m from hearth, lv.1 safety margin {margin:F1} m / first alert {firstAt:F1} m at {track[^1]:F1}, visible for {warning:F1} m / {patrols} nearby incl {first.Title} lv.{first.Level} at {first.home:F1} / camera and hand clear {open}, viewport {screen:F2}");
            ok&=safe;
        }
        Route(2,"Cistern");
        Route(4,"Crown");
        ok&=EasternCrest();
        hunt.PlayerLevel=23;
        hunt.Reset();
        Hunt.Mob guard=null;
        for(int i=hunt.FirstPost;i<hunt.Count;i++)
            if((hunt.At(i).home-Cistern.Watch[0]).sqrMagnitude<.01f)guard=hunt.At(i);
        var threshold=Cistern.Gate;
        View("CisternFirstWatch",threshold+Vector3.forward*3,threshold+Vector3.back*17);
        bool visible=guard!=null && Clear(Player+Vector3.up*1.47f,guard.Center);
        hunt.Reset();
        Travel(712,-443,139);
        pitch=-8;
        int clear=0;
        float nearest=float.MaxValue;
        // Reproduce the turn into the first gallery as both watches
        // close in, using their real circle and separation behaviours.
        for(int i=0;guard!=null && i<60;i++)
        {
            hunt.Tick(Player,null,1f/60);
            Physics.SyncTransforms();
            PositionCamera();
            var point=cam.WorldToViewportPoint(guard.Center);
            nearest=Min(nearest,(guard.Center-transform.position).magnitude);
            if(point.z>0 && Abs(point.x-.5f)<.48f && Abs(point.y-.5f)<.48f &&
                Clear(transform.position,guard.Center))clear++;
            if(i==59)Capture("CisternTurn",tick:false);
        }
        Debug.Log($"Eastern watch Cistern gate clear {visible}, first aisle {clear}/60 frames on screen, nearest camera distance {nearest:F2}m");
        hunt.PlayerLevel=original;
        hunt.Reset();
        return ok && visible && clear>=45 && nearest>2;
    }

    // Project the Last Canal shoulder at the same angle as the road
    // sign. A 2 m grid once left a row of narrow teeth in the ridge.
    bool EasternCrest()
    {
        var mast=props.buildings.Find(GuideCarver.Upright,new(660,107,-1039.9f));
        if(mast==null)return false;
        var target=mast.obj.transform.position+Vector3.up*2.05f;
        var eye=target+Quaternion.Euler(0,17,0)*Vector3.forward*5.84f;
        eye.y=Max(eye.y,Marches.Height(eye.x,eye.z)+1.6f);
        var aim=Quaternion.LookRotation(target-eye);
        float slope=Tan(GetComponent<Camera>().fieldOfView*Deg2Rad*.5f);
        Vector3 Ray(float x,float y)=>aim*new Vector3((x-480)*slope/300,(300-y)*slope/300,1).normalized;
        Marches.GroundView(eye);
        int teeth=0,samples=0;
        var profile=new int[43];
        for(int x=592;x<=676;x+=2)
        for(int y=6;y<155;y+=2)
        {
            if(!Physics.Raycast(eye,Ray(x,y),out var hit,340,1,QueryTriggerInteraction.Ignore))continue;
            if(hit.collider.name!="Mountain ways")continue;
            int i=(x-592)/2;
            profile[i]=y;
            samples++;
            if(i>=4)teeth+=Max(0,Min(y,profile[i-4])-profile[i-2]);
            break;
        }
        float road=float.MaxValue,foot=float.MaxValue;
        int east=0,west=0;
        foreach(var s in props.buildings.Originals)
        {
            if(s.original.name!="Crown talus" || s.rocks==null)continue;
            var points=s.original.vertices;
            foreach(var seam in s.rocks)
            {
                if(seam.bounds.center.x<640)west++;else east++;
                for(int i=0;i<seam.count;i++)
                {
                    var p=points[seam.vertex+i];
                    road=Min(road,Marches.RoadDistance(p.x,p.z));
                    if(i<11)foot=Min(foot,Marches.Height(p.x,p.z)-p.y);
                }
            }
        }
        bool ok=samples==profile.Length && teeth<28 && west>0 && east>0 && road>2.7f && foot>.147f;
        Debug.Log($"Eastern crest {ok} / {samples} rays, {teeth} px of short ridges (was 56), {west}+{east} loose stones, footings {foot:F2} m deep, {road:F2} m from road");
        return ok;
    }
}
