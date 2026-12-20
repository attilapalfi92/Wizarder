using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Coordinates shared by the player's chart, paths, rest sites and encounter
// clearings. North is positive Z. All distances are metres.
internal sealed partial class Marches
{
    internal const float West=-1008, East=1008, North=-8, South=-2024;
    internal const int Span=(int)(East-West), Samples=Span+1;
    const float CoreWest=-336, CoreEast=336, CoreSouth=-680;
    internal static bool InCourtlands(float x,float z)=>Abs(x)<=CoreEast && z>=CoreSouth;
    static readonly Vector2[] CourtHearths={
        new(-23,-77),new(57,-86),new(-174,-88),new(171,-83),new(-9,-167),
        new(0,-251),new(-163,-334),new(157,-317),new(136,-469),new(8,-562)
    };
    internal static readonly string[] HearthNames={
        "Western Graves","Amber Vale","Lanternglass Fen","Firwood","Dark Pass",
        "Sun Court","Saffron Sea","Saint's Meadow","Crown Pass","Starfall"
    };
    // Append the outer hearths without renumbering the original save bits.
    // Keep the Last Lens outside this list. It does not offer fast travel.
    static T[] Joined<T>(params T[][] groups)
    {
        var all=new List<T>();
        foreach(var group in groups)all.AddRange(group);
        return all.ToArray();
    }
    static class Shelters
    {
        internal static readonly Vector2[] sites=Joined(CourtHearths,Westreach.Fires,Eastreach.Fires,FarSouth.Fires);
        internal static readonly string[] names=Joined(HearthNames,Westreach.Names,Eastreach.Names,FarSouth.Names);
    }
    internal static Vector2[] Hearths=>Shelters.sites;
    internal static string HearthName(int i)=>Shelters.names[i];
    // The last arenas need extra room for long strides and wing sweeps.
    internal static readonly Vector2[] Glades={
        new(-223,-118),new(213,-112),new(-214,-368),
        new(194,-359),new(114,-515),new(-12,-610)
    };
    // Two optional sites on opposite shoulders of the range. Both look
    // across the pass toward the suspended instrument at the summit.
    internal static readonly Vector2[] Signals={new(244,-515),new(-255,-491)};
    internal static string Region(float x,float z)
    {
        if(z>North)return "High Court of Orra";
        if(Rookery.Reserve(x,z))return Rookery.Title;
        if(!InCourtlands(x,z))
        {
            if(z>=-1352 && x<CoreWest)return Westreach.Region(x,z);
            if(z>=-1352 && x>CoreEast)return Eastreach.Region(x,z);
            return FarSouth.Region(x,z);
        }
        if(z<-543+15*Sin(x*.021f))return HearthNames[9];
        if(z<-430+21*Sin(x*.015f))return HearthNames[8];
        if(z<-238-10*Cos(x*.031f))
            return HearthNames[x<-117?6:x>113?7:5];
        if(x<-114+7*Sin(z*.048f))return HearthNames[2];
        if(x>113+8*Cos(z*.035f))return HearthNames[3];
        if(z<-143+9*Sin(x*.041f))return HearthNames[4];
        if(x<-18)return HearthNames[0];
        if(x>23)return HearthNames[1];
        return "Orra Downs";
    }

    // Use the same centre lines on the chart and on the ground. Side routes
    // reconnect at the next pass, with no requirement to follow the road.
    internal static readonly Vector2[][] Trails=Roads();
    static Vector2[][] Roads()
    {
        var axis=new List<Vector2>();
        for(int z=-8;z>=-248;z-=4)
        {
            float x=Sin(z*.056f)*13*Blend(-16,-70,z);
            x=Lerp(x,9,Blend(31,17,Abs(z+219)));
            axis.Add(new(Lerp(x,0,Blend(-222,-247,z)),z));
        }
        axis.Add(new(0,-295));
        Vector2[] Traverse(int lane)
        {
            var road=new List<Vector2>();
            for(int x=-112;x<=112;x+=4)
            {
                float z=lane==0?-79-Sin(x*.07f)*7:-171-Sin(x*.05f)*12;
                // Walk around the reliquary, not through the portcullis.
                if(lane==0)z=Lerp(z,-78,Blend(13,7,Abs(x+60)));
                else z=Lerp(z,-168,Blend(21,12,Abs(x+47)));
                road.Add(new(x,z));
            }
            return road.ToArray();
        }
        var upper=Traverse(0);
        var lower=Traverse(1);
        var spur=(Vector2[])Rookery.Spur.Clone();
        spur[0]=axis[5];
        return new Vector2[][] {
            axis.ToArray(),upper,lower,
            new Vector2[]{upper[0],new(-135,-72),new(-155,-83),new(-175,-84),new(-192,-98),
                new(-202,-113),new(-223,-118),new(-238,-140),new(-214,-154),new(-194,-177),
                new(-168,-179),new(-147,-167),lower[0]},
            new Vector2[]{upper[^1],new(128,-80),new(149,-88),new(172,-87),new(192,-95),
                new(213,-112),new(222,-133),new(202,-156),new(175,-155),new(143,-171),lower[^1]},
            new Vector2[]{new(-194,-177),new(-187,-202),new(-202,-232),new(-200,-269),
                new(-172,-301),new(-159,-335),new(-188,-359),new(-214,-368),
                new(-219,-399),new(-193,-432),new(-155,-453),new(-118,-456),new(-86,-488),
                new(-49,-503),new(-14,-540),new(4,-562)},
            new Vector2[]{new(202,-156),new(190,-194),new(215,-231),new(208,-259),
                new(182,-292),new(161,-317),new(177,-333),new(194,-359),new(188,-389),
                new(159,-409),new(131,-440),new(132,-469),new(111,-492),new(114,-515),
                new(82,-536),new(46,-537),new(4,-562)},
            new Vector2[]{new(-159,-335),new(-116,-337),new(-91,-314),new(-71,-314),
                new(-47,-292),new(-20,-286),new(-11,-295),new(0,-295),new(11,-295),new(21,-299),
                new(27,-309),new(29,-319),new(26,-331),new(18,-340),new(0,-347),new(-18,-340),
                new(-26,-331),new(-29,-319),new(-27,-309),new(-21,-299),new(-11,-295)},
            new Vector2[]{new(37,-287),new(60,-266),new(104,-273),new(139,-295),new(161,-317)},
            new Vector2[]{new(21,-299),new(37,-287),new(43,-323),new(35,-345),new(0,-367),
                new(-11,-389),new(9,-424),new(39,-456),new(49,-494),new(46,-537)},
            new Vector2[]{new(0,-347),new(0,-367)},
            new Vector2[]{new(4,-562),new(-1,-586),new(-12,-610),new(-12,-648)},
            new Vector2[]{new(132,-469),new(157,-458),new(171,-466),new(196,-482),new(222,-493),Signals[0]},
            new Vector2[]{new(-193,-432),new(-216,-425),new(-232,-442),new(-238,-461),Signals[1]},
            new Vector2[]{new(-135,-72),new(-145,-57),new(-173,-54),new(-194,-59),new(-205,-62)},
            new Vector2[]{new(-174,-88),new(-174,-76),new(-187,-65),new(-194,-59),new(-205,-62)},
            // The undertaker's path skirts the first row of headstones.
            // Leave a visible route to the first hearth between the crags.
            new Vector2[]{axis[9],new(-10,-44),new(-15,-45),new(-16,-49),new(-12,-56),
                new(-11,-66),upper[25],upper[23],CourtHearths[0]},
            Rookery.GateRoad,Rookery.Retreat,spur
        };
    }
}
