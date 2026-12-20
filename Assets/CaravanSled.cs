using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;
using Flame=LanternGlass.Kind;

// A wind-driven convoy stranded at the turn above the Pale Choir.
// The largest hull slid stern-first into the snow. Its hold is still
// reachable on foot, between the two iron runners.
internal sealed partial class HighPass
{
    internal const string Fleet="The Lost Caravan",Shoe="Sledge runner",Keel="Ribbed gunwale",
        Lantern="Voyage lantern",Spar="Spruce yardarm",Sail="Swallowtail",
        Foremast="Tiller mast",Rig="Storm stay",Wing="Folded bowsprit",
        Mast="Caravan mast",Door="Glazed hold",Cabin="Buried hold",Shutter="Pilot house",
        Spur="Wind rudder",Bag="Waxed bale",Rack="Packing cradle",Crate="Caravan coffer";
    internal static readonly string[] ShipParts={Shoe,Keel,Lantern,Foremast,Spar,Sail,Rig,Wing,Mast,Door,Cabin,Shutter,Spur,Bag,Rack,Crate};
    internal static readonly Vector2 KeelPoint=new(839,-1826),FleetMap=new(839,-1817),
        Cutter=new(820,-1808),Wreck=new(864,-1809);
    internal static Vector3 FleetPrize=>Ground(KeelPoint+Vector2.down*1.74f);
    internal static Vector3 FleetApproach=>Ground(KeelPoint+Vector2.up*6.96f);
    internal static bool ConvoyReserve(float x,float z,float pad=0)
    {
        if(x<805-pad || x>881+pad || z< -1846-pad || z> -1793+pad)return false;
        var p=new Vector2(x,z);
        return (p-KeelPoint).sqrMagnitude<(13+pad)*(13+pad) ||
            (p-Cutter).sqrMagnitude<(11+pad)*(11+pad) || (p-Wreck).sqrMagnitude<(12+pad)*(12+pad);
    }
    internal void Convoy()
    {
        Dock(KeelPoint,0,0);
        Dock(Cutter,105,1);
        Dock(Wreck,-111,2);
    }
    void Dock(Vector2 spot,float direction,int type)
    {
        centre=Ground(spot);
        facing=Turn(direction);
        bool large=type==0;
        float width=large?2.235f:1.37f;
        float length=large?5.51f:3.441f;
        var port=Rail(-1,width,length,type);
        var starboard=Rail(1,width,length,type);
        if(large)IceHouse(port,starboard);
        else Freight(port,starboard,type);
    }

    partial void IceHouse(Section port,Section starboard);
    partial void Freight(Section port,Section starboard,int type);

    // A runner follows the grade under both ends. Only the carved
    // tips turn up clear of the ice. The hull stops short of those tips.
    Section Rail(int side,float width,float length,int type)
    {
        bool flagship=type==0;
        float dx=side*width;
        var centreLine=X*dx;
        var m=new Masonry();
        const int n=24;
        Vector3 ShoePoint(int j)
        {
            float t=j*2f/n-1,z=t*length;
            float edge=Max(0,(Abs(t)-.631f)/.369f);
            float rise=edge*edge*(t>0?1.48f:.673f);
            float bottom=Below(centreLine+Z*z);
            return new Vector3(side*rise*.139f,bottom+rise+.069f,z);
        }
        Vector3 p=ShoePoint(0);
        for(int j=1;j<=n;j++)
        {
            var end=ShoePoint(j);
            var advance=(end-p).normalized*.012f;
            m.Board(p-advance,end+advance,X,.434f,.312f,Pine(4,.61f));
            m.Board(p-Y*.16f-advance,end-Y*.16f+advance,X,.392f,.116f,Iron);
            m.Board(p+Y*.158f,end+Y*.158f,X,.337f,.066f,Gold);
            p=end;
        }
        var tip=ShoePoint(n);
        m.Rib(tip-Y*.091f,tip+Y*.729f-Z*.25f,.254f,.031f,Gold,7);
        float deck=flagship?1.84f:type==1?1.191f:1.341f;
        foreach(int j in new[]{4,8,12,16,20})
        {
            var root=ShoePoint(j);
            float rise=Max(.291f,deck-root.y);
            m.Block(root+Y*(rise*.5f),new(.333f,rise,.512f),Pine(j),.817f);
            m.Block(root+Y*.26f,new(.391f,.14f,.547f),Iron);
            m.Board(root+Y*.19f,root+Y*rise+Z*Min(rise*.41f,.713f),X,.248f,.231f,Pine(j+1));
        }
        var shoe=Place(m,Shoe,centreLine,5,Fabric.Wood);
        var hull=new Masonry();
        int planks=flagship?8:4;
        float half=.728f*length;
        for(int k=0;k<planks;k++)
        {
            float y=deck+.157f-.286f*k;
            var plank=Y*y+X*(side*(.13f-k*.047f));
            hull.Block(plank,new(.268f,.282f,half*2),Pine(k,.61f),.992f);
            foreach(int s in Both)
            {
                var a=plank+Z*(s*half-.057f*s);
                var b=plank+Z*(s*(half+.215f*(planks-k)))+Y*.347f;
                hull.Board(a,b,X,.26f,.253f,Pine(k,.61f),.78f);
            }
        }
        hull.Block(X*(side*.116f)+Y*(deck+.361f),new(.538f,.19f,half*2+.257f),Red);
        for(int j=-2;j<=2;j++)
        {
            float z=half*.937f*j*.5f;
            float y=Below(centreLine+Z*z);
            float height=Max(.453f,deck-y+.44f);
            hull.Block(new(side*.307f,deck+.407f-height*.5f,z),new(.17f,height,.227f),Iron);
            for(int k=0;k<4;k++)
            {
                var hub=new Vector3(side*.41f,deck+.299f-.291f*k,z);
                hull.Rib(hub,hub+X*(side*.071f),.065f,.028f,Gold,6);
            }
        }
        var edge=Place(hull,Keel,centreLine,4,Fabric.Wood,shoe);
        if(type!=2 || side>0)VoyageLight(centreLine+Y*(deck+.39f)+Z*(half-.26f),edge);
        return edge;
    }

    void VoyageLight(Vector3 at,Section bearing)
    {
        var m=new Masonry();
        m.Block(Y*.113f,new(.527f,.334f,.53f),Iron,.724f,8);
        m.Block(Y*.692f,new(.339f,.793f,.339f),Window,1.206f,8);
        for(int k=0;k<8;k++)
        {
            var v=Turn(k*45)*X;
            m.Rib(v*.211f+Y*.216f,v*.271f+Y*1.168f,.030f,.052f,Gold,5);
        }
        m.Block(Y*1.198f,new(.716f,.23f,.716f),Red,.763f,8);
        m.Block(Y*1.472f,new(.51f,.387f,.51f),Gold,.17f,8);
        m.Rib(Y*1.66f,Y*2.16f,.097f,.008f,Iron,6);
        var lamps=new LanternGlass();
        lamps.Add(Y*.702f+Z*.239f,1.31f,new(1.569f,.393f,.046f),Flame.Halo);
        lamps.Add(Y*.702f+Z*.249f,.44f,new(1.526f,.58f,.161f),Flame.Lens);
        Place(m,Lantern,at,1,Fabric.Glass,bearing,lamps);
    }
}
