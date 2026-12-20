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
        internal Vector2 Axis=>(bend-origin).normalized;
        internal GuideArm(string name,Vector2[] path,System.Index start,System.Index end)
        {
            label=name;origin=path[start];bend=path[end];
        }
        internal GuideArm(string name,Vector3[] path,System.Index start,System.Index end)
        {
            var a=path[start];var b=path[end];
            label=name;origin=new(a.x,a.z);bend=new(b.x,b.z);
        }
        internal Color Enamel=>label switch {
            "Hanging Abbey" or "Sunken Crown" or "Dawnwatch"=>new(.194f,.021f,.023f),
            "Western Graves" or "Lanternglass" or "Westreach" or "Hartwood" or "High Timber" or
            "Riven Gorge" or "White Stair" or "Stag's Rise" or "Gorge Bridge" or "West Signal"=>new(.014f,.094f,.081f),
            "Amber Vale" or "Eastreach" or "Firwood" or "Ember Wash" or "Salt Gardens" or
                "Jade Wells" or "Last Canal" or "Glasswind Rift"=>new(.158f,.056f,.01f),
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
            new GuideArm[]{new("Gorge Bridge",w[13],0,1),new("Hanging Abbey",w[6],11,12),new("White Stair",w[6],11,10)},
            new GuideArm[]{new("Cinder Stair",s[1],5,6),new("Glassmere",s[1],5,4),new("Last Lens",s[29],^1,^2)},
            new GuideArm[]{new("Ivory Steps",s[7],0,1),new("Windharp Vale",s[3],2,3),new("Cinder Stair",s[5],^1,^2)}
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
        for(int ring=0;ring<9;ring++)
        for(int i=0;i<32;i++)
        {
            float a=i*PI/16+ring*.236f;
            Vector2 at=junction+new Vector2(Cos(a),Sin(a))*(5.9f+.94f*ring);
            if(!SignClear(at))continue;
            float y=Height(at.x,at.y);
            Vector3 root=new(at.x,y,at.y);
            float lift=y-baseY;
            float score=ring*.32f+Abs(lift-.19f);
            if(arms[0].label=="Western Graves")score+=at.y<junction.y?0:2;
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
            }
            if(!good || score>=best)continue;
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
        Physics.SyncTransforms();
        foreach(var arms in plans)
        {
            if(!SiteFor(arms,out var at))
            {
                Debug.LogWarning($"No safe shoulder for the {arms[0].label} sign near {arms[0].origin}");
                continue;
            }
            var stand=carver.Stand(at);
            for(int k=0;k<arms.Length;k++)
                carver.Point(stand,arms[k].label,arms[k].Enamel,arms[k].Axis,k);
        }
        PassStones(root);
        IndexScenery(root);
    }
}

internal sealed partial class ReviewObjects
{
    static void GuideAnnex(Annex a)
    {
        // Angle the lowest finger towards the viewer so the upper
        // names stay visible from the elevated archive camera.
        a.Group("Surveyor's fingerpost",-32,168,new(12,-84),-151,1,17,
            GuideCarver.Upright,GuideCarver.Finger);
        a.Sample(Marches.Meridian,30,132,Marches.Meridian,1,180);
    }
}
