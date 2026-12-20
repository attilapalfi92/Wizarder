using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;

internal sealed partial class Masonry
{
    // A capped rectangular timber, including diagonal purlins and braces.
    // A round rib can be open at either end. These faces matter when a
    // beam shears off and exposes its end grain.
    internal void Board(Vector3 a,Vector3 b,Vector3 across,float breadth,float thickness,Color colour,float taper=1)
    {
        var along=(b-a).normalized;
        var u=Vector3.ProjectOnPlane(across,along).normalized*(breadth*.5f);
        var v=Vector3.Cross(along,u).normalized*(thickness*.5f);
        var first=new[]{a-u-v,a+u-v,a+u+v,a-u+v};
        u*=taper;v*=taper;
        var last=new[]{b-u-v,b+u-v,b+u+v,b-u+v};
        var centre=(a+b)*.5f;
        float tag=colour.r>1?-3:colour.r<.1f?-5:-2;
        Polygon(first,centre,colour,tag);
        Polygon(last,centre,colour,tag);
        for(int k=0;k<4;k++)
        {
            int j=(k+1)%4;
            Polygon(new[]{first[k],first[j],last[j],last[k]},centre,colour,tag);
        }
    }
}

internal sealed partial class HighPass
{
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly int[] Both={-1,1};
    static readonly Color Slate=new(.113f,.146f,.158f,.118f),Drift=new(.781f,.815f,.866f,.118f),
        Pale=new(.56f,.491f,.349f,.236f),Red=new(.326f,.051f,.026f),Green=new(.062f,.191f,.192f,.118f),
        Iron=new(.041f,.049f,.054f),Gold=new(.663f,.329f,.074f,.34f),
        Coals=new(4.78f,.761f,.137f),Window=new(3.56f,1.44f,.356f),
        Rock=new(.207f,.221f,.217f),Gravel=new(.312f,.307f,.29f);

    readonly Structures world;
    readonly Transform parent;
    readonly Material wood,stone,lamp,ice;
    Vector3 centre;
    Quaternion facing;

    internal HighPass(Breakables props,Transform parent)
    {
        this.parent=parent;
        world=props.buildings;
        wood=new Material(Resources.Load<Shader>("WestreachLodge")){name="Mountain pine"};
        wood.SetTexture("_Ash",Resources.Load<Texture2D>("Stonework/ash_bark_2k"));
        stone=new Material(Resources.Load<Shader>("Abbey")){name="Pass stones"};
        lamp=new Material(Resources.Load<Shader>("SouthBeacon"));
        ice=new Material(Resources.Load<Shader>("Glacier")){name="Frozen road"};
    }

    static Color Pine(int i=0,float grain=1,float light=1)
    {
        float w=(.846f+.204f*Sin(.491f+i*2.375f))*light;
        return new(.218f*w,.084f*w,.031f*w,grain);
    }
    static Quaternion Turn(float degrees)=>Quaternion.Euler(0,degrees,0);
    static Vector3 Ground(Vector2 p)=>new(p.x,Marches.Height(p.x,p.y),p.y);
    Vector3 At(Vector3 p)=>centre+facing*p;
    float Below(Vector3 p)
    {
        var q=At(p);
        return Marches.Height(q.x,q.z)-centre.y;
    }
    Section Place(Masonry m,string title,Vector3 local,int strength,Fabric type,Section bearing=null,
        LanternGlass lights=null,float yaw=0,Material finish=null)
    {
        var material=finish?finish:type switch {Fabric.Ice=>ice,Fabric.Stone or Fabric.Rock=>stone,_=>wood};
        var go=m.Build(title,material);
        go.transform.SetParent(parent,false);
        go.transform.SetPositionAndRotation(At(local),facing*Turn(yaw));
        lights?.Attach(lamp,go.transform);
        return world.Register(go,strength,bearing,type);
    }
}
