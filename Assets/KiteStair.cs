using UnityEngine;
using static UnityEngine.Mathf;

// The road from the saddle to the lakeshore. The lower trail follows
// the contour under the windward side of the gallery. The upper one
// crosses the cleft on footings keyed into the mountain above it.
internal static partial class KiteStair
{
    internal const string Title="The Kite Stair",Seal="Feather shutter";
    internal static readonly Vector2 Map=new(-178,-1208);
    internal static readonly Vector3 Prize=new(-175,65,-1193.6f),Approach=new(-175,65,-1186.6f);
    internal static readonly Vector3[] Watch={new(-163,82,-1208),new(-175,65,-1179)};
    internal static readonly Vector2[] High={
        new(-239,-1242),new(-226,-1230),new(-214,-1215),new(-203,-1208),
        new(-198,-1208),new(-178,-1208),new(-163,-1208),new(-146,-1208),
        new(-146,-1210),new(-146,-1228),new(-135,-1226),new(-123,-1230),new(-104,-1236)
    };
    internal static readonly Vector2[] Low={
        High[0],High[1],High[2],High[3],
        new(-204,-1198),new(-200,-1186),new(-189,-1176),new(-175,-1179),
        // Keep the downhill turn out of the landing's cut bank. A tight
        // diagonal here crosses the slope beneath the north parapet.
        new(-157,-1185),new(-142,-1193),new(-131,-1205),new(-135,-1218),
        High[^3],High[^2],High[^1]
    };
    internal static bool Inside(float x,float z,float radius=0)=>x> -244-radius && x< -107+radius &&
        z> -1241-radius && z< -1159+radius;
    internal const float Level=82;
    const float North=-1208;
    const float Tower=-178;
    static Vector3 Point(float x,float y=0,float z=0)=>new(x,Level+y,North+z);
    static Vector3 Cell(float x,float y,float z)=>new(-175+x,65+y,-1190+z);
    internal static void Populate(Breakables props,Transform parent)=>new Perch(props,parent).Build();
}

internal sealed partial class ReviewObjects
{
    static void KiteAnnex(Annex a)
    {
        a.Group(KiteStair.Title,-31,324,KiteStair.Map,0,.365f,1,
            KiteStair.Coil,KiteStair.Avian,KiteStair.Eye,KiteStair.Pinion);
        a.Group("The wind gallery",-15.7f,324,KiteStair.Map,0,.4f,4.42f,
            KiteStair.Root,KiteStair.Deck,KiteStair.Trim);
        a.Group(KiteStair.Lintel,-7.76f,324,new(-198,-1208),-90,.564f,6.6f,
            KiteStair.Lintel,KiteStair.Pennon,KiteStair.Fork,KiteStair.Upper,KiteStair.Lower);
        a.Group(KiteStair.Flight,12,324,new(-146,-1215),108,.584f,12,
            KiteStair.Seat,KiteStair.Flight,KiteStair.Bank,KiteStair.Wind);
        a.Group(KiteStair.Door,31,324,new(-175,-1190),0,.91f,2,
            KiteStair.Door,KiteStair.Seal);
        a.Group(KiteStair.Beacon,22.7f,324,KiteStair.Low[5],0,1,7,
            KiteStair.Cairn,KiteStair.Beacon);
    }
}
