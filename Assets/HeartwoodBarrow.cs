using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;

// The burial court stands on the shoulder between Stag's Rise and High
// Timber. The north gate and the road beyond the southern cairns are both
// open. A pair of stairs serves the high stone ring around the ancient ash.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static partial class HeartwoodBarrow
{
    internal const float Gallery=8;
    internal const string Stump="Hearth of the old ash",Stem="Heartwood bole",
        Bough="Heartwood bough",Bridge="The western bearer";
    internal static Vector3 P(float east,float rise,float south)=>new(-720+east,40+rise,-402-south);
    internal static Vector3 Gate=>P(0,0,0);
    internal static Vector3 Rear=>P(28,0,108);
    internal static Vector3 Boss=>P(14,0,73);
    internal static Vector3 Ash=>P(-13,0,54);
    internal static Vector3 Ring(int index,float h=Gallery)
    {
        float angle=index*PI/8;
        return Ash+new Vector3(Sin(angle)*16,h,Cos(angle)*16);
    }
    internal static readonly Vector3[] Secrets={P(-9,0,102)};
    internal static readonly Vector3[] SecretApproaches={P(-9,0,94)};
    internal static readonly string[] SecretDoors={"Seal of the heartwood"};
    internal static readonly Vector3[] Watch={
        P(-6,0,11),P(0,0,23),P(-12,0,42),P(28,0,26),P(36,0,59),P(21,0,93),
        Ring(4),Ring(12)
    };
    static Vector3[] HighWalk(int direction)
    {
        var route=new List<Vector3>{Gate,P(0,0,11),P(-13,0,11),P(-13,0,15),P(-13,Gallery,35)};
        for(int j=0;j<=8;j++)
        {
            int i=(16+j*direction)%16;
            if(i!=12)route.Add(Ring(i));
            else route.Add(Ring(12)+Vector3.right*1.22f);
        }
        route.AddRange(new[]{P(-13,Gallery,73),P(-13,0,93),P(-13,0,94),P(8,0,94),P(14,0,88),Boss});
        return route.ToArray();
    }
    internal static readonly Vector3[][] Routes={
        new[]{Gate,P(0,0,11),P(0,0,23),P(-5,0,34),P(-12,0,42),P(-23,0,50),
            P(-24,0,57),P(-20,0,63),P(-13,0,66),P(-4,0,63),P(0,0,65),Boss},
        HighWalk(1),HighWalk(-1),
        // The outer way is deliberately beyond the falling boughs.
        new[]{Gate,P(0,0,11),P(19,0,14),P(28,0,26),P(39,0,31),P(42,0,45),
            P(36,0,59),P(32,0,72),Boss},
        new[]{Rear,P(28,0,100),P(21,0,93),P(14,0,88),Boss},
        new[]{Gate,P(0,0,11),P(0,0,23),P(7,0,30),P(13,0,42),P(25,0,42),
            P(41,0,42),P(42,0,45),P(36,0,59),P(32,0,72),Boss}
    };

    // Keep a physical centre line distinct from the translucent canopy.
    // Yard copies share the original meshes, including these measurements.
    static readonly Dictionary<Mesh,(Vector3 start,Vector3 end,float radius)> timber=new();
    internal static bool CrownTimber(Part branch,out Vector3 start,out Vector3 end,out float radius)
    {
        bool found=timber.TryGetValue(branch.original,out var wood);
        start=wood.start;
        end=wood.end;
        radius=wood.radius;
        return found;
    }

    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        // Only the route and landmark coordinates survive world generation.
        // Never retain timber profiles keyed by the previous world's meshes.
        timber.Clear();
        int before=props.buildings.Count;
        var b=new Builder(props,parent);
        yield return "The Heartwood Barrow";
        b.Thresholds();
        var span=b.GalleryWalk();
        b.Tree(span);
        yield return "The long hall";
        b.Underway();
        b.Mortuary();
        yield return "The Ninth Ring";
        b.Chamber();
        b.RingCourt();
        Debug.Log($"The Heartwood Barrow built {props.buildings.Count-before} sections and {timber.Count} hinged timbers");
    }
}
