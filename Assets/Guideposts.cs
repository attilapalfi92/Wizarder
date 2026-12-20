using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    // The real first leg determines the bearing. A compass line to the
    // eventual destination would point off the road at a switchback.
    internal readonly struct GuideArm
    {
        internal readonly string label;
        internal readonly Vector2 origin,bend;
        internal readonly bool bypass;
        internal Vector2 Axis=>(bend-origin).normalized;
        internal GuideArm(string name,Vector2[] path,System.Index start,System.Index end,bool bypass=false)
        {
            label=name;origin=path[start];bend=path[end];this.bypass=bypass;
        }
        internal GuideArm(string name,Vector3[] path,System.Index start,System.Index end)
        {
            var a=path[start];var b=path[end];
            label=name;origin=new(a.x,a.z);bend=new(b.x,b.z);bypass=false;
        }
        internal Color Enamel=>bypass?new(.007f,.195f,.073f):label switch {
            "Hanging Abbey" or "Sunken Crown" or "Dawnwatch" or "Lantern Kilns" or "The Barrow" or
                "The Cistern" or Rookery.Title=>new(.194f,.021f,.023f),
            "Western Graves" or "Lanternglass" or "Westreach" or "Hartwood" or "High Timber" or
            "Riven Gorge" or "White Stair" or "Stag's Rise" or "Gorge Bridge" or "West Signal"=>new(.014f,.094f,.081f),
            "Amber Vale" or "Eastreach" or "Firwood" or "Ember Wash" or "Salt Gardens" or
                "Jade Wells" or "Last Canal" or "Glasswind Rift" or "Windcatcher" or "Sun Canal" or "Overlook"=>new(.158f,.056f,.01f),
            _=>new(.024f,.049f,.112f)
        };
    }
    internal static GuideArm[][] Survey()
    {
        var o=Trails;var p=Passes;
        var w=Westreach.Trails;var e=Eastreach.Trails;var s=FarSouth.Roads;
        return new GuideArm[][] {
            // The two lines of the first crossing are sampled 4 m apart.
            new GuideArm[]{new("Western Graves",o[1],31,30),new("Amber Vale",o[1],31,32),new("Dark Pass",o[0],19,20)},
            new GuideArm[]{new("Westreach",p[0],0,1),new("Lanternglass",o[3],7,6),new("Saffron Sea",o[3],7,8)},
            new GuideArm[]{new("Eastreach",p[3],0,1),new("Firwood",o[4],6,5),new("Saint's Meadow",o[4],6,7)},
            new GuideArm[]{new("High South",p[7],0,1),new("Last Lens",o[11],0,1),new("Crown Pass",o[6],^1,^2)},
            // Westreach. The two approaches join below the abbey gate.
            new GuideArm[]{new("Stag's Rise",w[0],5,6),new("High Timber",w[1],0,1),new("Orra",w[0],5,4)},
            new GuideArm[]{new("High Timber",w[3],0,1),new("Hartwood",w[1],5,4),new("Orra",w[1],5,6)},
            new GuideArm[]{new("White Stair",w[6],0,1),new("Riven Gorge",w[7],0,1),new("Orra",w[3],^1,^2)},
            new GuideArm[]{new("Hanging Abbey",w[9],0,1),new("High South",w[10],0,1),new("High Timber",w[7],^1,^2)},
            new GuideArm[]{new("Hanging Abbey",w[9],^2,^1),new("Riven Gorge",w[9],^2,^3)},
            // Eastreach. Give the lower road the same signs as the rim
            // route so a broken aqueduct never strands a traveller.
            new GuideArm[]{new("Jade Wells",e[2],0,1),new("Salt Gardens",e[4],0,1),new("Orra",e[0],^1,^2)},
            new GuideArm[]{new("Salt Gardens",e[7],0,1),new("Jade Wells",e[5],4,5),new("Orra",e[5],4,3)},
            new GuideArm[]{new("Last Canal",e[11],0,1),new("Glasswind Rift",e[9],0,1),new("Orra",e[6],^1,^2)},
            new GuideArm[]{new("Sunken Crown",e[16],0,1),new("High South",e[20],0,1),new("Glassmere",e[15],^1,^2)},
            new GuideArm[]{new("Sunken Crown",e[17],0,1),new("High South",e[21],0,1),new("Jade Wells",e[14],4,3)},
            // High South. Three approaches descend to the same lake.
            new GuideArm[]{new("Glassmere",s[5],0,1),new("Cinder Stair",s[1],4,5),new("Orra",s[1],4,3)},
            new GuideArm[]{new("Glassmere",s[4],0,1),new("Westreach",s[0],4,5),new("Orra",s[0],4,3)},
            new GuideArm[]{new("Windharp Vale",s[8],0,1),new("Glassmere",s[3],5,4),new("Cinder Stair",s[3],5,6)},
            new GuideArm[]{new("Dawnwatch",s[22],0,1),new("Black Orchard",s[8],3,4),new("Ivory Steps",s[9],0,1)},
            new GuideArm[]{new("Dawnwatch",s[22],4,5),new("Storm Glacier",s[23],^1,^2),new("Windharp Vale",s[22],4,3)},
            new GuideArm[]{new("Dawnwatch",s[22],10,11),new("Storm Glacier",s[26],^1,^2),new("Windharp Vale",s[22],10,9)},
            // Courtland trailheads and the two forks below the summit.
            new GuideArm[]{new("High Timber",p[1],0,1),new("Saffron Sea",o[5],8,7),new("West Signal",o[5],8,9)},
            new GuideArm[]{new("West Signal",o[13],0,1),new("Starfall",o[5],9,10),new("Saffron Sea",o[5],9,8)},
            new GuideArm[]{new("Cinder Stair",p[6],1,2),new("Last Lens",p[6],1,0)},
            // From the anchorage the bridge and abbey fingers line up.
            // Set the return route between them to leave both visible.
            new GuideArm[]{new("Gorge Bridge",w[13],0,1),new("White Stair",w[6],11,10),new("Hanging Abbey",w[6],11,12)},
            new GuideArm[]{new("Cinder Stair",s[1],5,6),new("Glassmere",s[1],5,4),new("Last Lens",s[29],^1,^2)},
            new GuideArm[]{new("Ivory Steps",s[7],0,1),new("Windharp Vale",s[3],2,3),new("Cinder Stair",s[5],^1,^2)},
            new GuideArm[]{new("Lantern Kilns",o[14],0,1),new("Lanternglass",o[3],1,2),new("Western Graves",o[3],1,0)},
            // Sign both ends. The forest stair and the desert rim can be
            // reached from opposite directions and at different elevations.
            new GuideArm[]{new("The Barrow",w[16],0,1),new("Stag's Rise",w[2],4,5),new("Hartwood",w[2],4,3)},
            new GuideArm[]{new("The Barrow",w[17],0,1),new("High Timber",w[3],6,7),new("Orra",w[3],6,5)},
            new GuideArm[]{new("The Cistern",Cistern.Approaches[0],0,1),new("Jade Wells",e[5],6,7),new("Orra",e[5],6,5)},
            new GuideArm[]{new("The Cistern",Cistern.Approaches[1],0,1),new("Salt Gardens",e[9],3,2),new("Last Canal",e[9],3,4)},
            // Four actual departures at the jade hearth. The two northern
            // roads eventually meet, but only one visits the Windcatcher.
            // Hang the lowest arm over falling ground. A low Windcatcher
            // arm would force the post much farther back up the rise.
            new GuideArm[]{new("The Cistern",e[5],^1,^2),new("Glasswind Rift",e[8],0,1),
                new("Windcatcher",e[1],^1,^2),new("Ember Wash",e[2],^1,^2)},
            // The green arch carries the traveller down from either bridge
            // head, under the dry canal, then back up to the opposite rim.
            new GuideArm[]{new("Low Road",e[10],0,1,true),new("Sun Canal",e[9],^3,^2),new("Jade Wells",e[9],^3,^4)},
            new GuideArm[]{new("Low Road",e[11],^2,^3,true),new("Sun Canal",e[11],^2,^1),new("Sunken Crown",e[13],0,1)},
            new GuideArm[]{new("Low Road",e[12],^1,^2,true),new("Glasswind Rift",e[10],^1,^2,true),new("Sunken Crown",e[14],0,1)},
            new GuideArm[]{new("Low Road",e[12],0,1,true),new("Last Canal",e[11],4,5,true),new("Salt Gardens",e[11],4,3)},
            new GuideArm[]{new("Dawnwatch",s[22],1,2),new("Ivory Steps",s[24],0,1),new("Windharp Vale",s[22],1,0)},
            new GuideArm[]{new("Hanging Abbey",w[11],3,4),new("White Stair",w[11],3,2),new("Riven Gorge",w[15],^1,^2)},
            new GuideArm[]{new("Sunken Crown",e[16],2,3),new("Overlook",e[19],0,1),new("High South",e[16],2,1)},

            // The lower saddle offers a shorter way to the Choir. The
            // caravan lies beyond the second bend of the longer rim road.
            new GuideArm[]{new("Lost Caravan",s[14],1,2),new("Pale Choir",s[20],0,1),new("Ivory Steps",s[14],1,0)},
            new GuideArm[]{new("Cinder Stair",s[6],3,2),new("Windharp Vale",s[8],^1,^2),new("Black Orchard",s[6],3,4)},
            // The two ice shelves share the same first and last leg.
            new GuideArm[]{new("Blue Fault",BlueFault.Low,^1,^2),new("Dawnwatch",s[22],5,6),new("Windharp Vale",s[22],5,4)},
            new GuideArm[]{new("Blue Fault",BlueFault.Low,0,1),new("Storm Glacier",s[16],9,8),new("Black Orchard",s[16],9,10)},
            // Keep a full level between the two stair names from either
            // approach. Foreshortening otherwise hides their arrowheads.
            new GuideArm[]{new("Kite Stair",KiteStair.Low,0,1),new("Black Orchard",s[6],2,3),new("Cinder Stair",s[6],2,1)},
            new GuideArm[]{new("Kite Stair",KiteStair.Low,^1,^2),new("Windharp Vale",s[3],6,5),new("Cinder Stair",s[3],6,7)},
            // The post road leaves Amber Vale and returns by Firwood.
            // The little turf spur starts in sight of the home gate.
            new GuideArm[]{new(Rookery.Title,o[17],1,2),new("Firwood",o[1],42,43),new("Western Graves",o[1],42,41)},
            new GuideArm[]{new(Rookery.Title,o[18],5,4),new("Amber Vale",o[4],2,1),new("Firwood",o[18],5,6)},
            new GuideArm[]{new(Rookery.Title,o[19],0,1),new("High Court",o[0],5,4),new("Dark Pass",o[0],5,6)}
        };
    }
    internal static bool SignClear(Vector2 at)
    {
        if(Abs(Abs(at.x)-CoreEast)<6 || Abs(at.y-CoreSouth)<6)return false;
        if(RoadDistance(at.x,at.y)<4.15f || WaterDepth(at.x,at.y)>.17f)return false;
        foreach(var fire in Hearths)if((fire-at).sqrMagnitude<8*8)return false;
        foreach(var place in Glades)if((place-at).sqrMagnitude<19*19)return false;
        foreach(var place in Signals)if((place-at).sqrMagnitude<23*23)return false;
        return true;
    }

    // Search the road shoulders after the landscape and architecture
    // have been placed, without consuming the world's random sequence.
    static bool SiteFor(GuideArm[] arms,out Vector3 site)
    {
        const int layers=Physics.DefaultRaycastLayers & ~(1<<12);
        Vector2 junction=arms[0].origin;
        site=default;
        float best=float.MaxValue;
        float baseY=Height(junction.x,junction.y);
        bool glacier=System.Array.Exists(arms,arm=>arm.label=="Blue Fault");
        bool firstSpur=arms[0].label==Rookery.Title && junction.x<20;
        Vector2? camp=null;
        foreach(var fire in Hearths)if((fire-junction).sqrMagnitude<10*10){camp=fire;break;}
        // Four intersecting lanes leave a narrow angle from which all
        // four names can be read. Sample the shoulders more finely here.
        int directions=arms.Length>=4?96:32;
        for(int ring=0;ring<9;ring++)
        for(int i=0;i<directions;i++)
        {
            float a=i*(2*PI/directions)+ring*.236f;
            Vector2 at=junction+new Vector2(Cos(a),Sin(a))*(5.9f+.94f*ring);
            // The pilgrim's sightline and the walk past the western
            // stones must stay clear from the very first spell.
            if(firstSpur && at.x<6.45f)continue;
            if(!SignClear(at))continue;
            float y=Height(at.x,at.y);
            Vector3 root=new(at.x,y,at.y);
            float lift=y-baseY;
            float score=ring*.32f+Abs(lift-.19f);
            if(arms[0].label=="Western Graves")score+=at.y<junction.y?0:2;
            // At a hearth, give even the most foreshortened inscription a
            // readable face. The arrow itself must still follow its road.
            if(camp.HasValue)
            {
                var sight=(camp.Value-at).normalized;
                float ratio=1;
                foreach(var arm in arms)
                    ratio=Min(ratio,Abs(Vector2.Dot(Vector2.Perpendicular(arm.Axis),sight)));
                score+=5.4f*Max(0,.63f-ratio);
                if(arms.Length>=4)
                    score+=.43f*Max(0,Vector2.Distance(at,camp.Value)-12)+8*Max(0,.68f-ratio);
            }
            if(score>=best || Physics.CheckCapsule(root+Vector3.up*.55f,root+Vector3.up*3.74f,
                .39f,layers,QueryTriggerInteraction.Ignore))continue;
            bool good=true;
            for(int j=0;j<arms.Length;j++)
            {
                var arm=arms[j];var axis=arm.Axis;
                var end=at+axis*3.18f;
                var foot=root+Vector3.up*(2.66f-.491f*j);
                var tip=foot+new Vector3(axis.x,0,axis.y)*3.18f;
                float edge=RoadDistance(end.x,end.y);
                if(edge<1.97f || tip.y-Height(end.x,end.y)<1.12f ||
                    Physics.CheckCapsule(foot,tip,.306f,layers,QueryTriggerInteraction.Ignore))
                {good=false;break;}
                score+=.06f*Max(0,4-edge);
                // A track through the snow can be buried on the centre
                // line. Leave room to walk either shoulder at the mouth.
                if(glacier)score+=4.1f*Max(0,4.26f-edge);
            }
            if(!good || score>=best)continue;
            // Leave sight of the lettering on both sides of the first
            // crossing. A clear shaft can still sit behind a forked ash.
            if(arms[0].label=="Western Graves")
            {
                var axis=arms[0].Axis;
                var normal=new Vector3(axis.y,0,-axis.x);
                var eye=root+Vector3.up*1.95f;
                for(int side=-1;side<=1;side+=2)
                    if(Physics.CheckCapsule(eye,eye+normal*(side*5.85f),1.08f,layers,QueryTriggerInteraction.Ignore))
                        score+=3.5f;
            }
            // Favour a view from the road, including from a low approach
            // as the track rises out of a gully.
            foreach(var arm in arms)
            {
                var q=Vector2.MoveTowards(arm.origin,arm.bend,8);
                var eye=new Vector3(q.x,Height(q.x,q.y)+1.68f,q.y);
                if(Physics.CheckCapsule(eye,root+Vector3.up*2.1f,.28f,layers,QueryTriggerInteraction.Ignore))score+=1.56f;
            }
            if(score>=best)continue;
            site=root;
            best=score;
        }
        return best<float.MaxValue;
    }

    void Guideposts()
    {
        var root=new GameObject("Road survey").transform;
        var plans=Survey();
        var words=new List<string>();
        foreach(var site in plans)foreach(var arm in site)words.Add(arm.label);
        var carver=new GuideCarver(words,root,props.buildings);
        var towards=Westreach.AbbeyRoute(out var forks);
        var indicated=new HashSet<Vector2>();
        Physics.SyncTransforms();
        foreach(var arms in plans)
        {
            if(!SiteFor(arms,out var at))
            {
                Debug.LogWarning($"No safe shoulder for the {arms[0].label} sign near {arms[0].origin}");
                continue;
            }
            var stand=carver.Stand(at,System.Array.Exists(arms,arm=>arm.bypass));
            for(int k=0;k<arms.Length;k++)
            {
                var arm=arms[k];
                bool abbey=towards.TryGetValue(arm.origin,out var bend) && arm.bend==bend;
                if(abbey)indicated.Add(arm.origin);
                carver.Point(stand,arm,k,abbey);
            }
        }
        Westreach.AbbeyArrows(carver,towards,forks,indicated);
        PassStones(root);
        PassHarp.Place(root,props.buildings);
        IndexScenery(root);
    }
}

internal sealed partial class ReviewObjects
{
    static void PostHouseSign(Annex a)
    {
        a.Group("Post house fingerpost",-6.5f,337,Rookery.GateRoad[1],195,1,15,
            GuideCarver.Upright,GuideCarver.Finger);
    }

    static void GuideAnnex(Annex a)
    {
        // The canal junction includes a green arch and plain enamel.
        // Tilt the lowest finger toward the elevated archive camera.
        a.Group("Surveyor's fingerpost",-32,168,Eastreach.Trails[10][0],291,1,17,
            GuideCarver.Upright,GuideCarver.Finger);
        a.Sample(Marches.Meridian,30,132,Marches.Meridian,1,180);
    }
}
