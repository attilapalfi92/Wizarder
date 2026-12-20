using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;

internal static partial class Glassmere
{
    static readonly Vector3 U=Vector3.up,F=Vector3.forward,R=Vector3.right;
    static readonly Color Schist=new(.195f,.232f,.257f),Slate=new(.137f,.178f,.201f),
        Granite=new(.428f,.451f,.463f),Snow=new(.622f,.715f,.783f),
        Bronze=new(.074f,.063f,.048f),Lumen=new(7.16f,3.37f,.79f);
    const float Facing=-69;
    const float Hoist=1.78f;
    static Quaternion Turn(float angle)=>Quaternion.Euler(0,angle,0);
    static Vector3 RingPoint(float angle)=>new(Cos(angle),0,Sin(angle));
    static Vector3 World(Vector2 p,float height)=>new(p.x,height,p.y);
    static Section Place(Masonry mesh,string title,Material surface,Transform parent,
        Breakables props,Vector3 p,Quaternion turn,int life,Section baseSection=null,
        Fabric material=Fabric.Stone,LanternGlass lamps=null)
    {
        var go=mesh.Build(title,surface);
        go.transform.SetParent(parent,false);
        go.transform.SetPositionAndRotation(p,turn);
        if(lamps!=null)lamps.Attach(new Material(Resources.Load<Shader>("LanternGlass")),go.transform);
        return props.buildings.Register(go,life,baseSection,material);
    }

    // A tall, hollow bell. The lip turns back toward the clapper so the
    // player can look up inside it from the centre of the chapel.
    static void CastBell(Masonry m)
    {
        var lip=new Vector2[]{
            new(.37f,5.93f),new(.94f,5.58f),new(1.14f,5.31f),new(1.21f,4.83f),
            new(1.31f,4.03f),new(1.48f,3.36f),new(1.74f,2.98f),new(2.04f,2.66f),
            new(2.05f,2.49f),new(1.83f,2.49f),new(1.54f,2.84f),new(1.27f,3.34f),
            new(.96f,4.75f),new(.88f,5.16f),new(.6f,5.44f),new(.17f,5.54f)
        };
        for(int j=0;j<28;j++)
        {
            var a=RingPoint(j*PI/14);var b=RingPoint((j+1)*PI/14);
            for(int k=0;k<lip.Length-1;k++)
            {
                Vector3 p=U*lip[k].y+a*lip[k].x,q=U*lip[k+1].y+a*lip[k+1].x;
                Vector3 s=U*lip[k].y+b*lip[k].x,t=U*lip[k+1].y+b*lip[k+1].x;
                var normal=(k<8?1:-1)*a+U*(k<7?.46f:k==8?-4:-.44f);
                m.Polygon(new[]{p,q,t,s},(p+q+s+t)*.25f-normal,Bronze,-5);
            }
            foreach(var k in new[]{2,3,5,6,7})
            {
                var p=U*lip[k].y+a*lip[k].x;
                var q=U*lip[k].y+b*lip[k].x;
                m.Rib(p,q,.053f,.053f,k==6?Lumen:Bronze,7);
            }
            var from=a*1.221f+U*4.77f;
            var end=a*1.457f+U*3.51f;
            m.Rib(from,end,.087f,.027f,Bronze);
            if(j%2==0)m.Block(a*1.386f+U*3.965f,new(.079f,.312f,.079f),Lumen,.61f,7);
        }
        m.Block(U*6.03f,new(.699f,1.01f,.699f),Bronze,.787f,8);
        m.Rib(U*1.627f,U*5.77f,.132f,.087f,Bronze,9);
        m.Block(U*1.74f,new(.657f,.684f,.657f),Bronze,.59f,12);
        m.Block(U*1.55f,new(.664f,.084f,.664f),Lumen,.99f,12);
    }

    static void Vault(Masonry m)
    {
        for(int side=0;side<4;side++)
        {
            var turn=Turn(side*90);
            foreach(int sign in new[]{-1,1})
            {
                Vector3 Edge(float t,float inset,float depth)
                {
                    float x=3.12f*sign*(1-t*t);
                    return turn*new Vector3(x+sign*inset,7.36f+t*3.61f,3.31f+depth);
                }
                for(int j=0;j<10;j++)
                {
                    float a=j*.1f,b=a+.1f;
                    var o=Edge(a,.09f,0);
                    var q=Edge(b,.09f,0);
                    var ta=Edge(a,0,0);ta.y=11.17f;
                    var tb=Edge(b,0,0);tb.y=11.17f;
                    var axis=turn*F*.57f;
                    var points=new[]{o,q,tb,ta};
                    var inside=(o+q+ta+tb)*.25f;
                    foreach(int d in new[]{-1,1})
                        m.Polygon(new[]{o+d*axis,q+d*axis,tb+d*axis,ta+d*axis},inside,
                            j%3==0?Slate:Schist,-2);
                    for(int k=0;k<4;k++)
                    {
                        var start=points[k];var end=points[(k+1)%4];
                        m.Polygon(new[]{start+axis,start-axis,end-axis,end+axis},inside,Granite,-2);
                    }
                    m.Rib(Edge(a,-.04f,.57f),Edge(b,-.04f,.57f),.209f,.209f,Granite,7);
                    m.Rib(Edge(a,.39f,.57f),Edge(b,.39f,.57f),.083f,.083f,Bronze);
                }
            }
            var spur=turn*new Vector3(3.27f,11.31f,3.27f);
            m.Block(spur,new(1.16f,1.05f,1.16f),Schist,.81f,8);
            m.Block(spur+U*1.97f,new(1.09f,3.09f,1.09f),Slate,.024f,8);
            m.Block(spur+U*3.633f,new(.194f,.571f,.194f),Bronze,.02f,8);
        }
        m.Block(U*11.21f,new(8.07f,.319f,8.07f),Granite,1.07f);
        m.Block(U*11.45f,new(8.67f,.193f,8.67f),Snow,.97f);
        m.Block(U*(6.63f+Hoist),new(6.64f,.548f,.666f),Bronze,.98f);
        foreach(int sign in new[]{-1,1})
        foreach(int side in new[]{-1,1})
            m.Rib(U*(6.63f+Hoist)+R*2.79f*sign,U*7.95f+R*3.17f*sign+F*(3.12f*side),.276f,.24f,Bronze,7);
    }

    static partial void Bell(Breakables props,Transform parent)
    {
        var stone=new Material(Resources.Load<Shader>("EastreachStone"));
        stone.SetFloat("_North",1);
        var origin=World(Island,Marches.Height(Island.x,Island.y));
        var facing=Turn(Facing);
        var foot=new Masonry();
        for(int k=0;k<4;k++)
        {
            float w=11.45f-.671f*k;
            foot.Block(U*(k*.09f-.403f),new(w,.98f,w),k==3?Granite:Schist);
        }
        var foundation=Place(foot,"Bell isle steps",stone,parent,props,origin,facing,8);
        var legs=new Section[4];
        for(int i=0;i<4;i++)
        {
            var pillar=new Masonry();
            pillar.Block(U*1.018f,new(2.1f,1.49f,2.1f),Slate,.84f);
            pillar.Block(U*4.476f,new(1.44f,5.91f,1.44f),Schist,.79f,8);
            for(int j=0;j<8;j++)
            {
                var side=RingPoint(j*PI*.25f);
                pillar.Rib(U*1.46f+side*.783f,U*7.25f+side*.619f,.139f,.116f,Granite,7);
            }
            foreach(float h in new[]{1.33f,1.58f,6.98f,7.24f,7.48f})
                pillar.Block(U*h,new(1.794f,.234f,1.794f),Granite,1.052f,8);
            var buttress=(F+R)*.7071f;
            pillar.Rib(U*.481f+buttress*1.71f,U*4.1f+buttress*.69f,.564f,.346f,Slate,7);
            var turn=facing*Turn(90*i);
            legs[i]=Place(pillar,"Bell isle piers",stone,parent,props,
                origin+turn*new Vector3(3.31f,0,3.31f),turn,6,foundation);
        }
        var arch=new Masonry();Vault(arch);
        var crown=Place(arch,"Bell isle tracery",stone,parent,props,origin,facing,6,legs[0]);
        for(int k=1;k<4;k++)legs[k].above.Add(crown);
        var bell=new Masonry();CastBell(bell);
        var lamps=new LanternGlass();
        lamps.Add(U*1.62f,2.33f,new(1.07f,.49f,.147f),LanternGlass.Kind.Halo);
        Place(bell,"The bronze knell",stone,parent,props,origin+U*Hoist,facing,7,crown,Fabric.Iron,lamps);
        var roof=new Masonry();
        roof.Block(U*12.31f,new(7.96f,1.7f,7.96f),Schist,.61f,8);
        roof.Block(U*13.33f,new(5.07f,.399f,5.07f),Bronze,.932f,8);
        roof.Block(U*18.24f,new(4.9f,9.62f,4.9f),Slate,.11f,8);
        for(int j=0;j<8;j++)
        {
            var direction=RingPoint((2*j+1)*PI/8);
            roof.Rib(U*13.44f+direction*2.689f,U*23+direction*.311f,.093f,.043f,Bronze,6);
            roof.Rib(U*11.3f+direction*4.51f,U*13.37f+direction*2.52f,.123f,.113f,Snow);
        }
        roof.Block(U*23.5f,new(.64f,1.186f,.64f),Bronze,.69f,8);
        roof.Block(U*24.146f,new(.9f,1.13f,.9f),Lumen,.6f,8);
        roof.Block(U*26.03f,new(.751f,3.12f,.751f),Bronze,.02f,8);
        var star=new LanternGlass();
        star.Add(U*24.14f,4.02f,new(1.37f,.84f,.54f),LanternGlass.Kind.Halo);
        Place(roof,"Bell isle spire",stone,parent,props,origin,facing,7,crown,Fabric.Stone,star);
        Landing(props,parent,stone,origin);
        Fan(props,parent,stone);
        Jetty(props,parent,stone);
    }

    static void Landing(Breakables props,Transform parent,Material stone,Vector3 centre)
    {
        // A pair of crumbling retaining walls marks the shallows even in
        // mist. Preserve a broad aisle where the submerged path comes ashore.
        var turn=Turn(-61.29f);
        var glimmer=new Material(Resources.Load<Shader>("LanternGlass"));
        foreach(int side in new[]{-1,1})
        for(int j=0;j<10;j++)
        {
            if((j==3 && side==1) || (j==6 && side==-1))continue;
            float distance=7.12f+j*2.194f;
            bool lamp=j==1 || j==9;
            float w=3.54f+.189f*Sin(j*2.15f)+.09f*side;
            var pos=centre+turn*new Vector3(side*w,0,distance);
            pos.y=Marches.Height(pos.x,pos.z);
            var block=new Masonry();
            float h=lamp?.778f:.54f+.189f*Sin(j*2.697f+side);
            block.Block(U*(h*.5f-.754f),new(1.31f,h+1.52f,2.201f),Schist,.829f);
            block.Block(U*h,new(1.223f,.173f,2.158f),Granite,.977f);
            if(lamp)
            {
                float shaft=j==1?2.51f:3.124f;
                block.Block(U*(h+shaft*.5f),new(1.061f,shaft,1.061f),Schist,.61f,8);
                for(int k=0;k<6;k++)
                {
                    var a=RingPoint(k*PI/3);
                    block.Rib(a*.515f+U*h,a*.356f+U*(h+shaft),.074f,.052f,Granite);
                }
                float y=h+shaft;
                block.Block(U*y,new(.841f,.31f,.841f),Granite,1.23f,8);
                block.Block(U*(y+.17f),new(.992f,.083f,.992f),Bronze,.96f,8);
                for(int k=0;k<4;k++)
                {
                    var radial=RingPoint((k+.5f)*PI*.5f);
                    block.Rib(radial*.393f+U*(y+.19f),radial*.369f+U*(y+.931f),.039f,.029f,Bronze);
                }
                block.Block(U*(y+.553f),new(.363f,.693f,.363f),Lumen,.76f,8);
                block.Block(U*(y+1.216f),new(.926f,.734f,.926f),Slate,.073f,8);
                var holder=Place(block,"Isle lamp",stone,parent,props,pos,turn,4);
                var halo=new LanternGlass();
                halo.Add(U*(y+.579f),1.454f,new(1.67f,.68f,.206f),LanternGlass.Kind.Halo);
                halo.Attach(glimmer,holder.obj.transform);
            }
            else
            {
                for(int k=-1;k<=1;k++)
                {
                    if((k+j*side)%3==0)continue;
                    var off=F*k*.678f+R*(.123f*Cos(j+k*1.54f));
                    block.Block(off+U*(h+.174f),new(.89f,.204f,.598f),Slate,.932f,4,k*6);
                }
                Place(block,"Isle landing",stone,parent,props,pos,turn,3);
            }
        }
    }

    static void Jetty(Breakables props,Transform parent,Material stone)
    {
        var wood=new Color(.268f,.18f,.125f);
        var pale=new Color(.41f,.292f,.209f);
        var start=World(Pier,Level+.132f);
        var end=World(PierEnd,Level+.132f);
        var turn=Quaternion.LookRotation(end-start);
        float span=Vector3.Distance(start,end)/8;
        for(int j=0;j<8;j++)
        {
            var p=Vector3.Lerp(start,end,(j+.5f)/8);
            var deck=new Masonry();
            if(j==5)
            {
                // The broken middle bay sank onto its joists. Its remaining
                // planks make a low step in either direction across the gap.
                deck.Block(-U*.73f,new(1.48f,.914f,span),wood,.94f);
                for(int k=0;k<13;k++)
                {
                    var at=F*((k-6)*span/13)-U*.202f;
                    deck.Block(at,new(1.53f+.179f*Sin(k),.154f,span/13-.023f),
                        k%4==0?pale:wood,1,4,Sin(k)*2);
                }
                Place(deck,"Forsaken jetty",stone,parent,props,p,turn,2,null,Fabric.Wood);
                continue;
            }
            foreach(int sign in new[]{-1,1})
            {
                deck.Block(R*(sign*1.52f)-U*.247f,new(.23f,.238f,span+.04f),wood);
                for(int k=-1;k<=1;k+=2)
                {
                    var heel=R*(sign*1.63f)+F*(k*(span*.5f-.469f));
                    float h=(j+sign*k)%3==0?.193f:1.2f+.193f*Sin(39*j+sign*k);
                    deck.Rib(heel-U*1.76f,heel+U*h,.201f,.158f,wood,8);
                    deck.Block(heel+U*h,new(.323f,.105f,.323f),pale,.913f,8);
                    deck.Block(heel+U*(h-.109f),new(.334f,.08f,.334f),Bronze,1,8);
                }
            }
            for(int i=0;i<14;i++)
            {
                if((i+5*j)%13==0 && i>1 && i<12)continue;
                var c=F*((i-6.5f)*span/14)-U*(.064f+.012f*Cos(39*i+4*j));
                deck.Block(c,new(3.17f+.167f*Sin(23*i+j),.129f,span/14-.019f),
                    (i+j)%3==0?pale:wood,1,4,Sin(9*i+j)*.81f);
            }
            Place(deck,"Forsaken jetty",stone,parent,props,p,turn,3,null,Fabric.Wood);
        }
        var stump=new Masonry();
        for(int j=0;j<5;j++)
        {
            var tip=U*(.78f+.36f*Cos(j))+R*(.339f*Sin(j))+F*(.2f*j);
            stump.Rib(-U*1.5f+F*(.2f*j),tip,.146f,.069f,wood,7);
            stump.Rib(tip-U*.103f,tip+U*(.39f+.32f*Sin(j)),.066f,.004f,pale);
        }
        stump.Block(U*.289f+F*.34f,new(.61f,.21f,1.21f),Bronze,.91f);
        Place(stump,"Shattered mooring",stone,parent,props,Vector3.Lerp(start,end,.683f)+turn*R*1.5f,
            turn,2,null,Fabric.Wood);
    }
}
