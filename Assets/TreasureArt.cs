using UnityEngine;
using static UnityEngine.Mathf;

// The case and its prize are siblings in the world. The case takes normal
// structural damage. A spell cutting it in half never touches the relic.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static partial class TreasureArt
{
    internal static readonly string[] CaseNames={"Gothic coffer","Sun reliquary","Glacial astrolabe"};
    internal static readonly string[] PrizeNames={"Thorn of vespers","Winged ember","Pole star"};
    static readonly Color Gold=new(.82f,.472f,.121f,.97f),Pale=new(.85f,.701f,.422f,.94f),
        Copper=new(.54f,.223f,.088f,.82f),Iron=new(.118f,.142f,.179f,.63f),
        Oak=new(.231f,.074f,.022f,.09f),Ebony=new(.072f,.048f,.037f,.16f),
        Blue=new(.033f,.114f,.276f,.43f),Jade=new(.02f,.235f,.214f,.51f),
        Enamel=new(.602f,.058f,.019f,.39f),Ice=new(.319f,.599f,.743f,.6f),
        Silver=new(.634f,.724f,.793f,.654f);
    static readonly Color[] Fire={new(1.21f,5.87f,3.64f),new(7.26f,1.73f,.074f),new(1.58f,4.72f,8.14f)};
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly int[] Both={-1,1};
    const float Tau=2*PI;
    static readonly Mesh[] meshes=new Mesh[6];
    static Material metal,jewel,light;

    static GameObject Model(int kind,bool prize,Transform parent)
    {
        int slot=kind+(prize?3:0);
        string name=prize?PrizeNames[kind]:CaseNames[kind];
        if(!meshes[slot])
        {
            var m=new Masonry();
            if(prize)Pendant(m,kind);
            else if(kind==0)Coffer(m);
            else if(kind==1)Reliquary(m);
            else Astrolabe(m);
            meshes[slot]=m.Geometry(name);
        }
        if(!metal)metal=new Material(Resources.Load<Shader>("Bronzework")){name="Gilt and enamel"};
        if(!jewel)jewel=new Material(Resources.Load<Shader>("EastreachStone")){name="Star enamel"};
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=meshes[slot];
        go.AddComponent<MeshRenderer>().sharedMaterial=prize?jewel:metal;
        return go;
    }
    internal static Structures.Section Case(int kind,Vector3 baseAt,float yaw,Breakables props,Transform parent)
    {
        var go=Model(kind,false,parent);
        go.transform.SetPositionAndRotation(baseAt,Quaternion.Euler(0,yaw,0));
        var material=kind==0?SpellLoad.Material.Wood:SpellLoad.Material.Iron;
        return props.buildings.Register(go,2,material:material);
    }
    internal static GameObject Prize(int kind,Transform parent)
    {
        var go=Model(kind,true,parent);
        if(!light)light=new Material(Resources.Load<Shader>("SouthBeacon")){name="Relic glints"};
        var halo=new LanternGlass();
        halo.Add(Vector3.zero,.68f,Fire[kind]*.63f,LanternGlass.Kind.Halo);
        halo.Add(Vector3.zero,.22f,Fire[kind],LanternGlass.Kind.Halo);
        for(int i=0;i<6;i++)
            halo.Add(Radial(i*Tau/6)*.071f,.063f,Fire[kind]*.62f,LanternGlass.Kind.Moth);
        halo.Attach(light,go.transform);
        return go;
    }

    static Vector3 Radial(float a)=>new(Cos(a),Sin(a),0);
    static Vector3 Dial(float a)=>new(Cos(a),0,Sin(a));
    static void Ring(Masonry m,Vector3 at,float radius,float wire,Color colour,Quaternion turn,
        int n=24,float start=0,float span=Tau)
    {
        Vector3 At(int i)=>at+turn*Radial(start+i*span/n)*radius;
        for(int i=0;i<n;i++)m.Rib(At(i),At(i+1),wire,wire,colour,6);
    }
    static void Stone(Masonry m,Vector3 at,float r,float h,Color c,int n=8)
    {
        m.Block(at-Y*h*.46f,new(.21f*r,h*1.04f,.21f*r),c,9.5f,n);
        m.Block(at+Y*h*.49f,new(2*r,h,2*r),c,.088f,n);
    }
    // A folded strip of beaten metal tapering to a point. Each half
    // catches a different highlight as the wizard walks around the case.
    static void Leaf(Masonry m,Vector3 a,Vector3 b,Vector3 normal,float width,Color c)
    {
        var mid=Vector3.Lerp(a,b,.38f);
        var lateral=Vector3.Cross(normal,b-a).normalized*width;
        var crest=Vector3.Cross(b-a,lateral).normalized*width*.46f;
        int tag=c.r>1?-3:-2;
        foreach(int side in Both)
        foreach(int face in Both)
        {
            var edge=mid+lateral*side;
            var ridge=mid+crest*face;
            m.Polygon(new[]{a,edge,ridge},mid,c,tag);
            m.Polygon(new[]{b,edge,ridge},mid,c,tag);
        }
    }
    static void Stud(Masonry m,Vector3 at,Vector3 normal,float radius,Color c)
    {
        var tangent=Vector3.Cross(Y,normal).normalized;
        for(int i=0;i<6;i++)
        {
            Vector3 Point(int j)=>at+radius*(Cos(j*PI/3)*tangent+Sin(j*PI/3)*Y);
            m.Polygon(new[]{Point(i),Point(i+1),at+normal*(radius*.69f)},at,c,c.r>1?-3:-2);
        }
    }

    static void Coffer(Masonry m)
    {
        // A coped lid with two hinge straps. The arched arcade is repeated
        // on both long faces so the back can stand free in an open room.
        m.Block(Y*.325f,new(1.28f,.48f,.627f),Oak);
        m.Block(Y*.683f,new(1.31f,.24f,.65f),Oak,.55f);
        foreach(float y in new[]{.116f,.491f,.562f})
            m.Block(Y*y,new(1.36f,.052f,.679f),Iron);
        foreach(float y in new[]{.148f,.479f,.591f})
            m.Block(Y*y,new(1.357f,.015f,.688f),Copper);
        m.Block(Y*.808f,new(.78f,.036f,.397f),Copper);
        m.Block(Y*.831f,new(.71f,.019f,.333f),Ebony);
        foreach(int s in Both)
        {
            var normal=Z*s;
            var front=normal*.324f;
            for(int i=-2;i<=2;i++)
            {
                var foot=front+Y*.158f+X*(i*.235f);
                m.Block(foot+Y*.125f,new(.195f,.236f,.032f),Ebony);
                foreach(int side in Both)
                {
                    var p=foot+X*(side*.094f);
                    var spring=p+Y*.181f;
                    var arch=spring+Y*.072f-X*(side*.018f);
                    m.Rib(p,spring,.014f,.012f,Copper);
                    m.Rib(spring,arch,.014f,.013f,Gold);
                    m.Rib(arch,foot+Y*.316f,.013f,.01f,Gold);
                    m.Rib(p+Y*.167f,p+Y*.193f,.022f,.021f,Gold,6);
                }
                Leaf(m,foot+Y*.051f+normal*.023f,foot+Y*.266f+normal*.023f,normal,.061f,Jade);
                Stud(m,foot+Y*.135f+normal*.049f,normal,.027f,Gold);
            }
            foreach(int side in Both)
            {
                var toe=new Vector3(.609f*side,0,s*.311f);
                m.Block(toe+Y*.049f,new(.134f,.098f,.124f),Copper,.72f);
                m.Block(toe+Y*.306f,new(.086f,.464f,.081f),Iron);
                m.Block(toe+Y*.317f+normal*.04f,new(.026f,.347f,.019f),Gold);
                foreach(float y in new[]{.111f,.49f,.565f})
                    Stud(m,toe+Y*y+normal*.044f,normal,.024f,Pale);
                float x=.348f*side;
                var hinge=new Vector3(x,.539f,.345f*s);
                m.Block(hinge-Y*.197f,new(.057f,.415f,.037f),Iron);
                m.Rib(hinge,hinge+Y*.068f,.029f,.032f,Copper,8);
                m.Rib(hinge+Y*.054f,new(x,.819f,.185f*s),.028f,.027f,Copper,8);
                m.Rib(new(x,.82f,.185f*s),new(x,.82f,0),.024f,.024f,Copper,8);
                Stud(m,hinge+normal*.029f,normal,.021f,Pale);
                Leaf(m,normal*.308f+X*(side*.052f)+Y*.605f,
                    normal*.266f+X*(side*.337f)+Y*.67f,normal,.026f,Gold);
            }
            var clasp=normal*.347f+Y*.488f;
            m.Block(clasp,new(.149f,.217f,.04f),Iron);
            Ring(m,clasp+normal*.026f,.069f,.011f,Gold,Quaternion.identity,12);
            Stud(m,clasp+normal*.028f,normal,.029f,Gold);
            m.Block(clasp+normal*.032f-Y*.024f,new(.033f,.055f,.009f),Ebony,.37f);
            var end=X*(s*.682f)+Y*.353f;
            Ring(m,end,.109f,.016f,Copper,Quaternion.Euler(0,90,0),16);
            m.Block(end+Y*.097f,new(.071f,.069f,.074f),Iron);
            Stud(m,end+Y*.097f+X*(s*.036f),X*s,.026f,Gold);
        }
    }
    static void Reliquary(Masonry m)
    {
        // The eight faces of the blue enamel body each have a different
        // width. Build the gold lattice in the plane of its own panel.
        m.Block(Y*.028f,new(1.46f,.056f,.756f),Iron,.947f,8);
        m.Block(Y*.061f,new(1.401f,.027f,.749f),Gold,.974f,8);
        m.Block(Y*.128f,new(1.31f,.23f,.7f),Copper,.91f,8);
        m.Block(Y*.217f,new(1.29f,.061f,.676f),Pale,1,8);
        m.Block(Y*.4f,new(1.17f,.38f,.571f),Blue,1,8);
        m.Block(Y*.632f,new(1.36f,.104f,.71f),Gold,.97f,8);
        m.Block(Y*.629f,new(1.38f,.042f,.734f),Jade,.98f,8);
        m.Block(Y*.743f,new(1.25f,.137f,.62f),Jade,.53f,8);
        m.Block(Y*.816f,new(.71f,.029f,.364f),Gold,.92f,8);
        m.Block(Y*.834f,new(.58f,.021f,.284f),Blue,.85f,8);
        Vector3 Rim(int i)
        {
            float angle=(i+.5f)*PI/4;
            return new Vector3(.585f*Cos(angle),0,.2855f*Sin(angle))/Cos(PI/8);
        }
        for(int i=0;i<8;i++)
        {
            var corner=Rim(i);
            var next=Rim(i+1);
            var edge=next-corner;
            var normal=Vector3.Cross(Y,edge.normalized);
            var centre=Y*.41f+(corner+next)*.5f+normal*.012f;
            m.Rib(corner+Y*.225f,corner+Y*.596f,.039f,.031f,Gold,8);
            foreach(float h in new[]{.252f,.294f,.533f,.573f})
                m.Block(corner+Y*h,new(.084f,.024f,.084f),h>.26f && h<.55f?Jade:Pale,1,8);
            var lid=Vector3.Scale(corner,new Vector3(1.064f,1,1.1f));
            m.Rib(lid+Y*.68f,lid*.53f+Y*.813f,.023f,.017f,Gold,6);
            if(i==1 || i==5)
            {
                Ring(m,centre,.146f,.013f,Gold,Quaternion.identity);
                Ring(m,centre,.096f,.009f,Copper,Quaternion.identity,16);
                for(int j=0;j<12;j++)
                {
                    var arm=Radial(j*Tau/12);
                    Leaf(m,centre+arm*.049f,centre+arm*.143f,normal,.022f,j%2==1?Pale:Gold);
                }
                Stud(m,centre+normal*.008f,normal,.069f,Enamel);
                Stud(m,centre+normal*.054f,normal,.018f,Pale);
            }
            else
            {
                int n=i==3 || i==7?1:2;
                for(int j=0;j<n;j++)
                {
                    var at=centre+edge*((j+.5f)/n-.5f);
                    var w=edge*(.376f/n);
                    foreach(int side in Both)
                    {
                        var root=at+Y*(.161f*side);
                        m.Rib(root,at+w,.011f,.011f,Gold);
                        m.Rib(root,at-w,.011f,.011f,Gold);
                        Leaf(m,at,root,normal,.042f,side==1?Jade:Enamel);
                    }
                    Stud(m,at+normal*.017f,normal,.034f,Pale);
                }
            }
        }
        foreach(int s in Both)
        for(int i=-4;i<=4;i++)
        {
            var a=new Vector3(i*.059f,.681f,.316f*s);
            var b=new Vector3(i*.035f,.805f,.174f*s);
            Leaf(m,a,b,Z,.039f,i%2==0?Gold:Enamel);
        }
    }
    static void Astrolabe(Masonry m)
    {
        // A shallow case carries the suspended brass sphere. Feet on
        // either side support a horizontal axle through the north ring.
        m.Block(Y*.078f,new(1.29f,.156f,.686f),Iron,.95f,8);
        m.Block(Y*.062f,new(1.33f,.036f,.724f),Gold,.97f,8);
        m.Block(Y*.192f,new(1.19f,.076f,.663f),Silver,.79f,8);
        m.Block(Y*.219f,new(.987f,.037f,.542f),Blue,1,8);
        var origin=Y*.523f;
        foreach(int s in Both)
        {
            var foot=new Vector3(s*.473f,.184f,0);
            var pin=new Vector3(s*.411f,.523f,0);
            m.Block(foot,new(.213f,.112f,.274f),Copper,.847f,8);
            m.Rib(foot,pin,.071f,.041f,Silver,8);
            foreach(int side in Both)
                m.Rib(foot+Z*(.106f*side),pin,.026f,.013f,Gold);
            m.Rib(pin-X*(s*.126f),pin+X*(s*.064f),.025f,.031f,Gold,8);
            Stone(m,pin,.061f,.097f,Silver);
            Stud(m,pin+X*(s*.059f),X*s,.039f,Ice);
            var arm=Z*(s*.346f);
            for(int i=-5;i<=5;i++)
            {
                var p=arm+Y*.097f+X*(i*.047f);
                m.Rib(p,p+Y*(i%2==0?.037f:.06f),.006f,.005f,Gold);
            }
        }
        Ring(m,origin,.306f,.024f,Gold,Quaternion.identity,36);
        Ring(m,origin,.284f,.018f,Copper,Quaternion.Euler(61,27,0),36);
        Ring(m,origin,.25f,.014f,Silver,Quaternion.Euler(-38,43,23),32);
        Ring(m,origin,.21f,.009f,Gold,Quaternion.Euler(21,-34,0),28);
        for(int i=0;i<32;i++)
        {
            var d=Radial(Tau*i/32);
            float r=i%8==0?.237f:i%4==0?.256f:.279f;
            m.Rib(origin+d*r,origin+d*.314f,.006f,.009f,i%4==0?Blue:Silver);
            if(i%4!=0)continue;
            var p=origin+d*.305f;
            foreach(int side in Both)
                Stud(m,p+Z*(side*.016f),Z*side,.023f,Ice);
        }
        var axis=new Vector3(.53f,.849f,0);
        m.Rib(origin-axis*.31f,origin+axis*.31f,.009f,.009f,Gold);
        for(int i=0;i<8;i++)
        {
            var d=Radial(Tau*i/8);
            Leaf(m,origin+d*.037f,origin+d*(i%2==0?.196f:.137f),Z,.026f,i%2==0?Silver:Gold);
        }
        Stone(m,origin,.072f,.147f,Ice);
    }
    static void Pendant(Masonry m,int kind)
    {
        // The silhouettes remain distinct against the interior of the
        // vault, including when viewed edge-on during a turn.
        var core=Vector3.zero;
        var flame=Fire[kind];
        if(kind==0)
        {
            // An elongated emerald tear suspended in a pointed quatrefoil.
            Stone(m,core,.067f,.194f,flame,6);
            for(int i=0;i<4;i++)
            {
                var arm=Dial(i*PI*.5f);
                var side=Vector3.Cross(arm,Y);
                var elbow=arm*.114f+Y*.072f;
                m.Rib(Y*.254f,elbow,.021f,.011f,Gold);
                m.Rib(elbow,arm*.086f-Y*.062f,.011f,.013f,Gold);
                m.Rib(arm*.086f-Y*.062f,-Y*.251f,.013f,.023f,Gold);
                Leaf(m,arm*.074f-Y*.103f,arm*.202f+Y*.043f,side,.044f,Gold);
                Leaf(m,arm*.135f-Y*.037f,arm*.182f+Y*.019f,side,.019f,flame);
                Stone(m,elbow,.024f,.034f,Pale,6);
            }
            Ring(m,core-Y*.037f,.104f,.009f,Copper,Quaternion.Euler(90,0,0),16);
            return;
        }
        if(kind==1)
        {
            // A winged sun with a deep, red enamel scarab on each face.
            Stone(m,core,.081f,.125f,flame,10);
            Ring(m,core,.135f,.016f,Gold,Quaternion.identity,28);
            Ring(m,core,.094f,.007f,Pale,Quaternion.identity,20);
            foreach(int s in Both)
            {
                var root=X*(s*.101f);
                for(int j=0;j<8;j++)
                {
                    float t=j/7f;
                    var tip=new Vector3(s*(.171f+.132f*Sin(1.99f*t)),.146f-.281f*t,-.055f*t);
                    Leaf(m,root,tip,Z,.027f,j%3==0?Blue:Gold);
                    Leaf(m,root+Z*.014f,Vector3.Lerp(root,tip,.58f)+Z*.018f,Z,.021f,j%3==2?Jade:Gold);
                }
                Ring(m,core+Z*(s*.073f),.058f,.009f,Gold,Quaternion.identity,14);
                Leaf(m,Y*(s*.133f),Y*(s*.193f),Z,.034f,Gold);
                for(int i=0;i<3;i++)
                {
                    var p=Y*(s*(.066f+.019f*i));
                    m.Rib(p-X*.041f,p+X*.041f,.008f,.008f,Copper);
                }
            }
            return;
        }
        // Eight-point compass rose and two crossing ecliptics.
        Ring(m,core,.175f,.011f,Silver,Quaternion.identity,32);
        Ring(m,core,.181f,.008f,Copper,Quaternion.Euler(43,69,21),32);
        for(int i=0;i<8;i++)
        {
            float angle=Tau*i/8;
            var ray=Radial(angle);
            float r=i%2==0?.259f:.172f;
            Leaf(m,core,ray*r,Z,.044f,i%2==0?Gold:Silver);
            foreach(int s in Both)
            {
                Leaf(m,Z*(s*.027f),ray*(r*.89f)+Z*(s*.009f),Z,.026f,flame);
                var point=ray*.183f+Z*(s*.003f);
                if(i%2==0)Stud(m,point,Z*s,.016f,Gold);
            }
        }
        Stone(m,core,.076f,.127f,flame);
    }
}
