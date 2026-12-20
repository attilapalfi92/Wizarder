using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The post house is cut into the north bank of Amber Vale. The west and
// east grades are terrain. Both are still usable after losing every deck.
internal static partial class Rookery
{
    internal const string Title="The Rookery",Seal="Dead letter seal";
    internal const string Catwalk="Carrier walk",Latch="Gilt wicket",Cote="Roost of the couriers",
        RoofDoor="Cote shutter",Pavement="Ledger stones";
    internal const float Base=-4.5f,Rise=5.2f,Deck=.7f,RampRun=11.75f;
    internal static Vector3 P(float x,float z,float y=Base)=>new(x,y,z);
    internal static readonly Vector3 Gate=P(41,-31,Deck),Boss=P(101,-30),Centre=P(78,-30),
        Crossing=P(65,-38,Deck),Prize=P(76.2f,-21),Approach=P(70,-21);
    internal static readonly Vector3 CatCentre=P(77.5f,-33.71f,Deck),Quill=P(69,-20.81f,Deck),
        RoofApproach=P(69,-27.9f,Deck);
    internal static readonly Vector3[] RoofRoute={
        P(77.5f,-38,Deck),CatCentre,P(77.5f,-28.7f,Deck),P(69,-28.7f,Deck),RoofApproach
    };
    internal static readonly Vector3[] Watch={
        P(45,-24,Deck),P(47,-38,Deck),P(63,-21),P(81,-20),
        P(61,-38,Deck),P(119,-30,Base+Rise*5/14)
    };
    internal static bool Contains(Vector3 p)=>p.x>38 && p.x<131 && p.z>-45 && p.z< -14;
    // Each route begins and ends at the same two points. The first
    // depends only on earth, even if the gate and gallery both fall.
    internal static readonly Vector3[][] Routes={
        new[]{Gate,P(48,-31,Deck),P(62,-31),P(63,-31),P(63,-21),Approach,P(70,-27),P(81,-27),
            P(81,-20),P(88,-20),P(88,-30),Boss},
        new[]{Gate,P(48,-31,Deck),P(62,-31),P(63,-31),P(63,-38),P(82,-38),P(82,-30),P(88,-30),Boss},
        new[]{Gate,P(46,-31,Deck),P(46,-38,Deck),Crossing,P(71.5f,-38,Deck),P(80,-38,Deck),
            P(80+RampRun,-38),P(94,-38),P(98,-36),Boss}
    };
    internal static readonly Vector3[] EastGate={Boss,P(114,-30),P(128,-30,Deck)};
    internal static readonly Vector2[] GateRoad={
        new(57,-86),new(56,-79-Sin(56*.07f)*7),new(49,-67),
        new(43,-59),new(34,-50),new(32,-40),new(36,-32),new(41,-31)
    };
    internal static readonly Vector2[] Retreat={
        new(128,-30),new(136,-32),new(142,-41),new(140,-54),new(151,-64),
        new(149,-88),new(163,-91),new(171,-83)
    };
    internal static readonly Vector2[] Spur={
        new(-.65f,-28),new(7,-30),new(13,-34),new(24,-34),new(31,-31),new(36,-32),new(41,-31)
    };

    internal static bool Reserve(float x,float z,float r=0)=>x>37-r && x<131+r && z>-45-r && z<-13+r;

    // The old earth shows through any gap in the paving. Leave the
    // approach banks wild and clear the turf under the passages.
    internal static float WornGround(float x,float z,float road)
    {
        static float Box(float u,float v,float a,float b)=>Max(Abs(u)-a,Abs(v)-b);
        float hall=Box(x-75,z+25,15.2f,7.69f);
        float yard=Box(x-70,z+38,22,3.53f);
        float gate=Box(x-44.5f,z+31,4.8f,8.34f);
        float approach=Box(x-55,z+31,8,2.48f);
        float east=Box(x-121,z+30,8,2.52f);
        float court=Sqrt((x-101)*(x-101)+(z+30)*(z+30))-12.36f;
        float walk=Min(Min(hall,yard),Min(Min(gate,court),Min(approach,east)));
        float edge=Clamp01(walk*.49f);
        return Min(road,Lerp(.39f,road,SmoothStep(0,1,edge)));
    }

    // Keep the metre grid under the whole nave coplanar, including
    // both diagonal triangles under each stair tread. Outside the retaining
    // walls, feather the old bank back in, keeping the mountain ridgeline.
    internal static float Bed(float x,float z,float hill)
    {
        float west=Clamp01((x-48)/14);
        float east=Clamp01((128-x)/14);
        float datum=Deck-Min(west,east)*Rise;
        float half=13-SmoothStep(0,1,InverseLerp(112,123,x))*9;
        float distance=Max(Max(40-x,x-129),Abs(z+30)-half);
        float weight=1-SmoothStep(0,1,Clamp01(distance/(z>-24?8:13)));
        if(x>128)weight*=1-SmoothStep(0,1,InverseLerp(130,141,x));
        return Lerp(hill,datum,weight);
    }

    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        var w=new Works(props,parent);
        int count=props.buildings.Count;
        w.Portals();
        w.Approaches();
        yield return "The Rookery";
        w.Vaults();
        yield return "Dead letters";
        w.Gallery();
        w.CourierRoof();
        w.LedgerStones();
        w.Lift();
        yield return "The aviary";
        w.Court();
        Debug.Log($"The Rookery {props.buildings.Count-count} sections");
        yield return "The Postmaster";
    }
}
