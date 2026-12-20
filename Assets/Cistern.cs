using UnityEngine;
using static UnityEngine.Mathf;

// Two caravan roads reach opposite sides of the abandoned works. The
// measuring walk can be sacrificed to open the low channel. Neither the
// paved north arcade nor the climb to the south gate depends on its span.
internal static partial class Cistern
{
    internal const float Gallery=10,Crown=21;
    internal const float Waterline=31.71f,Channel=-.92f;
    internal const string Link="The vermilion link",Grille="The sounding grille",
        Span="The measuring walk",Counterweight="The master weight";
    internal static Vector3 P(float east,float rise,float south)=>new(712+east,32+rise,-432-south);
    internal static Vector3 Gate=>P(0,0,0);
    internal static Vector3 Rear=>P(21,Crown,74);
    internal static Vector3 Boss=>P(48,0,34);
    internal static readonly Vector3[] Secrets={P(4,0,51)};
    internal static readonly Vector3[] SecretApproaches={P(4,0,42)};
    internal static readonly string[] SecretDoors={"Seal of the surveyors"};
    // Let the visitor see the first raised tail through the north arch.
    // On the west return the guard was hidden by the near pier, directly
    // behind the shoulder when the traveller turned towards the dry aisle.
    internal static readonly Vector3[] Watch={
        P(1.58f,0,15),P(11,0,16),P(31,0,7),P(10,Channel,34),
        P(-18,Gallery,48),P(16,Gallery,34),P(29,Crown,66)
    };
    // The first points are Eastreach.Trails[5][6] and [9][3].
    internal static readonly Vector3[][] Approaches={
        new[]{P(0,-5,-28),P(0,-5,-22),Gate},
        new[]{P(21,Crown,110),P(21,Crown,103),Rear}
    };
    internal static readonly Vector3[][] Routes={
        new[]{Gate,P(0,0,10),P(11,0,10),P(11,0,16),P(24,0,16),
            P(24,0,7),P(42,0,7),P(48,0,13),Boss},
        new[]{Rear,P(21,Crown,66),P(32,Crown,66),P(64,Gallery,66),
            P(68,Gallery,66),P(68,Gallery,62),P(68,0,36),P(68,0,34),Boss},
        new[]{Gate,P(0,0,10),P(-18,0,10),P(-18,0,18),P(-18,Gallery,44),
            P(-18,Gallery,66),P(14,Crown,66),P(21,Crown,66),Rear},
        new[]{Gate,P(0,0,10),P(-18,0,10),P(-18,0,18),P(-18,Gallery,44),
            P(16,Gallery,44),P(16,Gallery,21),P(20.01f,Gallery,21),P(41,0,21),P(48,0,21),Boss},
        new[]{Gate,P(0,0,10),P(0,0,34),P(8,Channel,34),
            P(22,Channel,34),P(28,Channel,34),P(34,0,34),Boss}
    };

    internal static bool Protect(float x,float z,float radius=0)
    {
        float east=x-712,south=-432-z;
        return east>=-28-radius && east<=78+radius && south>=-radius && south<=74+radius ||
            Abs(east)<=8+radius && south>=-28-radius && south<=radius ||
            Abs(east-21)<=8+radius && south>=74-radius && south<=110+radius;
    }
}
