using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

// The fingers are keyed into a brass sleeve. Each can be shot off by
// itself, while breaking the mortised upright drops the whole assembly.
internal sealed class GuideCarver
{
    internal const string Upright="Surveyor's post",Finger="Enamel finger",Abbey="Abbey guidepost";
    static readonly Color Brass=new(.531f,.286f,.078f),Bronze=new(.184f,.096f,.044f),
        Pitch=new(.047f,.031f,.024f),Oak=new(.166f,.064f,.023f),
        Stone=new(.265f,.221f,.167f),Glow=new(3.1f,1.55f,.2f),Mint=new(.27f,2.17f,.92f);
    readonly Material wood,light;
    readonly GuideLettering names;
    readonly Dictionary<(string name,bool bypass,bool abbey),Mesh> hands=new();
    readonly Mesh shaft,waymark;
    readonly Transform root;
    readonly Structures walls;
    internal GuideCarver(IEnumerable<string> words,Transform root,Structures walls)
    {
        this.walls=walls;
        this.root=root;
        names=new(words);
        wood=new Material(Resources.Load<Shader>("RoadGuide"));
        light=new Material(Resources.Load<Shader>("LanternGlass"));
        wood.SetTexture("_Letters",names.Sheet);
        wood.SetTexture("_Wood",Resources.Load<Texture2D>("Stonework/ash_bark_2k"));
        shaft=CarvePost(Glow);
        waymark=CarvePost(Mint);
    }
    Section Part(Mesh mesh,string name,Vector3 at,Quaternion turn,Section support=null)
    {
        var go=new GameObject(name);
        go.transform.SetParent(root,false);
        go.transform.SetPositionAndRotation(at,turn);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=wood;
        var section=walls.Register(go,support==null?2:1,support,SpellLoad.Material.Wood);
        section.kgPerMetre=support==null?15:5;
        return section;
    }
    internal Section Stand(Vector3 at,bool bypass)
    {
        var post=Part(bypass?waymark:shaft,Upright,at,Quaternion.identity);
        // A small pool of lamplight distinguishes the junction from an
        // ordinary tree on the dark road. Cull it with the brass bearing.
        var lamp=new LanternGlass();
        lamp.Add(Vector3.up*3.435f,.86f,bypass?new(.099f,.89f,.473f):new(1.17f,.544f,.137f),LanternGlass.Kind.Halo);
        lamp.Attach(light,post.obj.transform,post.obj.layer);
        return post;
    }
    internal void Mark(Mesh arrow,Vector3 at,Quaternion bearing)=>Part(arrow,Abbey,at,bearing);
    internal void Point(Section stand,Marches.GuideArm arm,int tier,bool abbey)
    {
        var key=(arm.label,arm.bypass,abbey);
        if(!hands.TryGetValue(key,out var shape))hands[key]=shape=CarveHand(arm.label,arm.Enamel,arm.bypass,abbey);
        var heading=arm.Axis;
        var at=stand.obj.transform.position+Vector3.up*(2.66f-.491f*tier);
        var turn=Quaternion.Euler(0,Atan2(-heading.y,heading.x)*Rad2Deg,0);
        Part(shape,Finger,at,turn,stand);
    }

    static Mesh CarvePost(Color gem)
    {
        var m=new Masonry();
        void Course(float y,float width,float depth,Color c,float top=1,int count=8)=>
            m.Block(Vector3.up*y,new(width,depth,width),c,top,count);
        Course(-.09f,.63f,.82f,Stone,.78f);
        Course(.34f,.562f,.099f,Bronze);
        Course(.47f,.481f,.205f,Stone,.72f);
        Course(.575f,.384f,.087f,Brass,.87f);
        Course(1.801f,.249f,2.47f,Oak,.85f);
        foreach(float h in new[]{.66f,.821f,1.406f,1.917f,2.407f,2.886f})
        {
            Course(h,.28f,.053f,Bronze);
            Course(h+.028f,.288f,.017f,Brass);
        }
        // A narrow bronze winding reinforces the foot of the oak shaft.
        Vector3 Spiral(float t)=>new(.126f*Cos(4*PI*t),.858f+.51f*t,.126f*Sin(4*PI*t));
        for(int k=0;k<32;k++)m.Rib(Spiral(k/32f),Spiral((k+1)/32f),.015f,.015f,Brass,4);
        // A pierced eight-point compass surrounds the amber lamp.
        Course(2.988f,.322f,.135f,Bronze,.64f);
        Course(3.06f,.341f,.075f,Brass,.91f);
        Course(3.127f,.201f,.113f,Pitch,.45f);
        var pivot=Vector3.up*3.435f;
        for(int k=0;k<2;k++)
        {
            Vector3 side=k==0?Vector3.right:Vector3.forward;
            Vector3 Tip(float a,float radius)=>pivot+(side*Cos(a)+Vector3.up*Sin(a))*radius;
            for(int j=0;j<16;j++)
            {
                float a=j*PI/8;
                m.Rib(Tip(a,.302f),Tip(a+PI/8,.302f),.023f,.023f,Bronze,4);
                if(j%2!=0 || k==1 && j%8==4)continue;
                float length=j%4==0?.439f:.265f;
                m.Rib(Tip(a,.133f),Tip(a,length),.039f,.005f,Brass,5);
            }
        }
        Course(3.343f,.067f,.184f,gem,4.36f);
        Course(3.527f,.292f,.184f,gem,.23f);
        Course(3.436f,.317f,.026f,Brass);
        Course(3.844f,.094f,.218f,Brass,.025f);
        return m.Geometry(Upright);
    }
    // The twin towers and pointed gate of the Hanging Abbey fit both
    // the small confirmation arrows and the main enamel boards.
    internal static void TwinSpires(Masonry m,Vector3 at)
    {
        Vector3 P(float x,float y)=>at+new Vector3(x,y,0);
        m.Block(P(0,-.127f),new(.288f,.024f,.021f),Glow);
        for(int sign=-1;sign<=1;sign+=2)
        {
            float x=.099f*sign;
            m.Block(P(x,-.033f),new(.049f,.171f,.019f),Glow);
            m.Block(P(x,.096f),new(.094f,.129f,.025f),Glow,.037f);
            m.Rib(P(x,-.052f),P(0,.013f),.021f,.022f,Glow,4);
        }
    }
    // The same wax imprint appears on both faces of the post road
    // fingers. The folds and seal are carved into the breakable mesh.
    static void Letter(Masonry m,int sign,Color enamel)
    {
        Vector3 P(float x,float y,float z)=>new(.459f+x,y,z*sign);
        m.Block(P(0,0,.083f),new(.36f,.348f,.023f),enamel);
        m.Block(P(0,0,.098f),new(.312f,.219f,.015f),Pitch);
        m.Block(P(0,0,.109f),new(.286f,.191f,.017f),new(1.113f,.883f,.561f));
        foreach(int side in new[]{-1,1})
        {
            m.Rib(P(.144f*side,.093f,.121f),P(0,-.018f,.121f),.011f,.008f,Pitch,5);
            m.Rib(P(.141f*side,-.092f,.121f),P(.041f*side,.009f,.121f),.007f,.004f,Bronze,5);
        }
        var seal=P(0,-.013f,.119f);
        var edge=new Vector3[10];
        var wax=new Color(1.534f,.039f,.017f);
        m.Rib(seal,P(0,-.013f,.142f),.052f,.046f,wax,10);
        for(int i=0;i<edge.Length;i++)
        {
            float a=i*PI/5;
            edge[i]=P(.046f*Cos(a),-.013f+.046f*Sin(a),.142f);
        }
        m.Polygon(edge,seal,wax,-2);
    }
    Mesh CarveHand(string name,Color enamel,bool bypass,bool abbey)
    {
        var m=new Masonry();
        var text=names[name];
        bool postHouse=name==Rookery.Title;
        float start=(bypass || abbey || postHouse) ? .653f : .267f;
        float length=Clamp(text.width*1024*.00465f,1.13f,2.848f-start);
        float end=start+length;
        m.Block(new(end*.5f,0,0),new(end,.424f,.145f),Oak);
        m.Block(new(.152f,0,0),new(.18f,.422f,.183f),Bronze);
        m.Block(new(.25f,0,0),new(.032f,.411f,.165f),Brass);
        m.GuideFace(start,end,.0735f,text,enamel);
        foreach(int sign in new[]{1,-1})
        {
            m.Block(new(end*.5f,sign*.19f,0),new(end,.018f,.161f),Brass);
            foreach(float y in new[]{-.115f,.115f})
                m.Block(new(.153f,y,sign*.103f),new(.047f,.047f,.036f),Brass,1,8);
            // End grain and a painted chevron remain legible from afar.
            Vector3 P(float x,float y)=>new(end+x,y,sign*.0725f);
            var point=new Vector3(end+.108f,0,0);
            m.Polygon(new[]{P(0,-.212f),P(0,.212f),P(.324f,0)},point,enamel,-2);
            foreach(float s in new[]{-1f,1f})
                m.Rib(P(0,s*.181f),P(.279f,0),.023f,.022f,Brass,4);
            m.Rib(P(.052f,0),P(.135f,0),.039f,.003f,bypass?Mint:Glow,5);
            if(postHouse)Letter(m,sign,enamel);
            if(abbey)
            {
                m.Block(new(.459f,0,sign*.083f),new(.36f,.348f,.023f),enamel);
                TwinSpires(m,new(.459f,0,sign*.106f));
            }
            if(bypass)
            {
                // A luminous stone arch over the green trail. The relief
                // is part of this finger, so breaking it takes the mark too.
                Vector3 G(float x,float y)=>new(.459f+x,y,sign*.098f);
                Vector3 Arch(int j)=>G(.116f*Cos(j*PI/10),-.032f+.116f*Sin(j*PI/10));
                m.Block(new(.459f,0,sign*.083f),new(.36f,.348f,.023f),enamel);
                m.Rib(G(-.163f,.119f),G(.163f,.119f),.014f,.014f,Brass,5);
                for(int j=0;j<10;j++)m.Rib(Arch(j),Arch(j+1),.015f,.015f,Mint,5);
                foreach(float x in new[]{-.116f,.116f})
                    m.Rib(G(x,-.032f),G(x,-.097f),.015f,.019f,Mint,5);
                m.Rib(G(-.151f,-.133f),G(.151f,-.133f),.009f,.009f,Mint,5);
            }
            var a=P(0,sign*.212f);
            var b=P(.324f,0);
            m.Polygon(new[]{a,b,new(b.x,b.y,-b.z),new(a.x,a.y,-a.z)},point,Oak,-2);
        }
        return m.Geometry(Finger+" / "+name);
    }
}
