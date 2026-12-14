using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

// South is negative Z. The terrain and every rooted prop use the same height field.
internal sealed partial class Marches
{
    readonly Material ground, grass, crown, stone, woodFinish;
    readonly Breakables props;
    readonly System.Func<string,Vector3,float,float,GameObject> place;
    static float Blend(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float Path(float x,float z)
    {
        float road=Abs(x-Sin(z*.056f)*13*Blend(-16,-70,z));
        return Min(road,Min(Abs(z+79+Sin(x*.07f)*7),Abs(z+171+Sin(x*.05f)*12)));
    }
    public static float Height(float x,float z)
    {
        float rim=Max(Abs(x)-110,Max(-z-382,z+18));
        float hills=Sin(x*.077f+z*.042f)*2+Cos(z*.096f)*1.6f+9*PerlinNoise(x*.022f+42,z*.022f+6)-4;
        float h=hills*(.38f+.62f*Blend(2,18,Path(x,z)))+.28f*PerlinNoise(x*.31f,z*.32f);
        float desert=Blend(-232,-278,z);
        float canyon=Sin(x*.16f+z*.031f)*2+6*PerlinNoise(x*.091f,z*.064f)-4;
        h=Lerp(h,canyon*Blend(6,38,Abs(x))*Blend(2,14,Abs(x-57)),desert);
        return h*Blend(-15,-48,z)+Blend(0,34,rim)*(11+23*PerlinNoise(x*.05f+12,z*.04f))
            *(z<-19?1:Blend(17,40,Abs(x)));
    }
    static Vector3 At(float x,float z,float lift=0)=>new(x,Height(x,z)+lift,z);
    GameObject Prop(string id,float x,float z,float scale,float yaw=0,float lift=-.03f,bool cut=true)
    {
        var go=place(id,At(x,z,lift),scale,yaw);
        go.layer=id=="Marigold"?10:id=="Tree"||id=="Log"||id=="Stump"?8:9;
        if(id=="Buttress") props.buildings.Register(go,3);
        else if(cut) props.Add(go);
        else if(go.layer!=10) go.AddComponent<MeshCollider>();
        return go;
    }

    internal Marches(Material stone,Breakables props,System.Func<string,Vector3,float,float,GameObject> place)
    {
        this.stone=stone; this.props=props; this.place=place;
        var saved=state;
        InitState(7821);
        ground=new Material(Resources.Load<Shader>("Downs"));
        foreach(var map in new[]{"diff","nor_gl"})
        {
            ground.SetTexture("_Sod_"+map,Resources.Load<Texture2D>("Stonework/leafy_grass_"+map+"_2k"));
            ground.SetTexture("_Dirt_"+map,Resources.Load<Texture2D>("Stonework/stony_dirt_path_"+map+"_2k"));
        }
        ground.SetTexture("_Dust",Resources.Load<Texture2D>("Library/mossy_sandstone"));
        ground.SetTexture("_Cracks",Resources.Load<Texture2D>("Library/mud_cracked_dry_03"));
        ground.SetTexture("_Tile",Resources.Load<Texture2D>("Library/red_sandstone_tiles"));
        woodFinish=new Material(stone);
        woodFinish.SetFloat("_Bark",1);
        woodFinish.SetTexture("_Relic",Resources.Load<Texture2D>("Stonework/ash_bark_2k"));
        grass=Spray(false); crown=Spray(true);
        for(int x=-168;x<168;x+=24)
        for(int z=-440;z<-8;z+=24) Tile(x,z);
        var edge=new GameObject("Mountain pass limits");
        void Fence(float x,float z,float w,float d)
        {
            var b=edge.AddComponent<BoxCollider>();
            b.center=new(x,10,z); b.size=new(w,80,d);
        }
        Fence(-121,-200,2,390); Fence(121,-200,2,390); Fence(0,-393,244,2);
        foreach(int sign in new[]{-1,1})
        {
            Fence(sign*64,-7,112,2);
            Prop("Buttress",sign*3,-9.5f,1,90,0,false);
            Prop("Sentinel",sign*2.1f,-10,1.36f,180,0);
            Prop("Lantern",sign*1.9f,-11,1.65f,0,0);
        }
        Camps();
        // Split-rail wayside shrines and stacked supplies flank both cross trails.
        for(int lane=0;lane<2;lane++)
        for(int i=-5;i<=5;i++)
        {
            float x=18*i+5;
            float z=lane==0?-79-Sin(x*.07f)*7:-171-Sin(x*.05f)*12;
            Prop("Cask",x,z+3.7f,1.22f,17);
            Prop("Pail",x+1,z+3.4f,1.31f,65);
            Prop("Coffer",x-1.2f,z+3.4f,1.55f,8);
            var post=new Masonry();
            for(int j=0;j<5;j++)
                post.Block(new(0,.1f+.2f*j,0),new(.95f-.076f*j,.2f,.95f-.076f*j),new Color(.22f,.21f,.2f),.91f,8);
            post.Block(new(0,1.58f,0),new(.43f,1.2f,.43f),new Color(.19f,.17f,.15f),.82f,8);
            post.Block(new(0,2.23f,0),new(.63f,.19f,.63f),new Color(.31f,.27f,.21f),1.12f,8);
            var plinth=post.Build("Way shrine",stone);
            plinth.transform.position=At(x,z-3.5f);
            var stand=props.Add(plinth);
            props.Add(place("Lantern",plinth.transform.position+Vector3.up*2.33f,1.3f,29),stand);
        }
        Landmarks();
        for(int i=0;i<135;i++)
        {
            float x=Range(-115f,115f),z=Range(-244f,-22f);
            if(Path(x,z)<4) continue;
            Prop(i%3==0?"Shale":"Crag",x,z,i%3==0?Range(4f,12f):Range(.38f,1.6f),Range(0,360),-.19f,false);
        }
        for(int i=0;i<32;i++)
        {
            float x=Range(-108f,-24f),z=Range(-218f,-34f);
            if(Path(x,z)>4) Prop("Tree",x,z,Range(.31f,.69f),Range(0,360),-.2f);
        }
        for(int i=0;i<90;i++)
        {
            float x=Range(-17f,109f),z=Range(-232f,-25f);
            if(Path(x,z)>4) Ash(x,z,Range(.6f,1.38f));
        }
        for(int i=0;i<105;i++)
        {
            float z=Range(-203f,-26f);
            float x=Sin(z*.056f)*13*Blend(-16,-70,z)+Range(2.15f,5.6f)*(value>.5f?1:-1);
            for(int k=0;k<4;k++) Prop("Marigold",x+value,z+value,Range(1.45f,3.2f),Range(0,360),-.016f,false);
        }
        Basin();
        state=saved;
    }

    void Camps()
    {
        foreach(var site in new Vector2[]{new(4,-16),new(-8,-37),new(24,-75),new(-47,-81),new(11,-165),new(63,-174),new(-44,-215)})
        {
            float x=site.x,z=site.y;
            Prop("Coffer",x,z,1.75f,12);
            Prop("Coffer",x+1.4f,z+.35f,1.28f,-8);
            Prop("Cask",x-1.28f,z,1.3f,10);
            Prop("Pail",x-.94f,z-1,1.12f);
            Prop("Stump",x+4,z-1,1.55f,81,-.13f);
            Prop("Log",x+5,z-3,1.36f,32,-.12f);
            Prop("Crag",x+3,z+2,1.15f,70,-.22f);
            Prop("Ladder",x+3,z+.72f,1.55f,10).transform.Rotate(17,0,0);
        }
    }

    void Landmarks()
    {
        // The eastern aqueduct crosses a hollow. Individual footings follow the slope.

        for(int j=0;j<=10;j++)
        {
            var arch=new Masonry();
            float x=17+8*j,z=-118;
            float top=11.6f, foot=Height(x,z)-1;
            arch.Block(new(x,(foot+top)/2,z),new(2,top-foot,3),new(.33f,.28f,.21f),.82f);
            for(int k=0;k<3;k++) arch.Block(new(x,top-k*.29f,z),new(2.5f-.19f*k,.27f,3.5f),new(.38f,.34f,.25f));
            var support=props.buildings.Register(arch.Build("Aqueduct pier",stone),5);
            if(j==10) break;
            arch=new Masonry();
            arch.Block(new(x+4,16.3f,z),new(8,1.44f,3.4f),new(.28f,.24f,.19f));
            arch.Block(new(x+4,17,z),new(8,.22f,3.8f),new(.41f,.37f,.29f));
            for(int k=0;k<22;k++)
            {
                float a=(k+.5f)*PI/22;
                var pos=new Vector3(x+4-3.96f*Cos(a),top+3.96f*Sin(a),z);
                var w=new Vector3(.29f*Sin(a),.29f*Cos(a),0);
                arch.Rib(pos-w,pos+w,.81f,.81f,new(.36f,.31f,.24f),8);
            }
            props.buildings.Register(arch.Build("Aqueduct arch",stone),4,support);
        }
        foreach(var site in new Vector2[]{new(-60,-72),new(-47,-159),new(66,-189),new(9,-219),new(-85,-120)})
        {
            float x=site.x,z=site.y;
            for(int sign=-1;sign<=1;sign+=2)
            {
                float s=Range(.95f,1.48f);
                Structures.Section support=null;
                for(int k=0;k<3;k++) Tower("Tower",4*k);
                Tower("Belfry",12); Tower("Spire",16);
                void Tower(string id,float y)
                {
                    var go=place(id,At(x+sign*7,z,y*s-.55f),s,180);
                    support=props.buildings.Register(go,y<12?5:3,support);
                }
            }
            for(int i=0;i<6;i++) Prop("Buttress",x+(i%2==0?-4:4),z+5+i/2*4,1.2f,90,-.28f,false);
            for(int i=0;i<8;i++) Prop("Sentinel",x+(i%2==0?-2:2),z+4+i/2*4,Range(.8f,1.36f),180);
        }
        for(int j=0;j<44;j++)
        {
            var grave=new Masonry();
            float h=Range(.74f,1.63f);
            var grey=new Color(.235f,.217f,.194f)*Range(.66f,1.19f);
            grave.Block(new(0,.1f,0),new(.94f,.29f,.46f),grey,.81f);
            grave.Block(new(0,.26f,0),new(.8f,.08f,.39f),grey,.96f);
            grave.Block(new(0,h*.49f,0),new(.69f,h,.23f),grey,.94f);
            grave.Block(new(0,h,0),new(.79f,.14f,.32f),grey,.85f);
            if(j%3==0)
            {
                grave.Block(new(0,h+.33f,0),new(.12f,.64f,.145f),grey);
                grave.Block(new(0,h+.47f,0),new(.46f,.11f,.145f),grey);
            }
            else
            {
                grave.Block(new(0,h+.12f,0),new(.68f,j%2==0?.15f:.38f,.25f),grey,.16f);
                for(int side=-1;side<=1;side+=2)
                    grave.Block(new(side*.29f,h*.52f,.116f),new(.07f,h*.86f,.084f),grey,.89f,8);
            }
            for(int line=0;line<3;line++)
                grave.Block(new(0,h*(.32f-line*.048f),.12f),new(.34f-.06f*line,.014f,.02f),grey*.6f);
            grave.Block(new(0,h*.64f,.122f),new(.063f,.44f,.04f),grey);
            grave.Block(new(0,h*.7f,.122f),new(.32f,.07f,.04f),grey);
            var go=grave.Build("Gravestone",stone);
            float lean=j%11==2?63:j%6==0?-18:0;
            float depth=j%7==0?-.41f:-.08f;
            float row=j/8;
            go.transform.SetPositionAndRotation(At(-27-j%8*2-.84f*row,-54-row*3+.37f*Sin(j*5),depth),
                Quaternion.Euler(lean,Range(-14,14),Range(-7,7)));
            props.Add(go);
        }
    }

    // Draw curved blades and paired leaflets into reusable mipmapped cutout cards.
    static Material Spray(bool leaves)
    {
        const int width=256;
        var image=new Texture2D(width,width,TextureFormat.RGBA32,true,true);
        var pixels=new Color32[width*width];
        void Stroke(Vector2 a,Vector2 b,float radius,float light)
        {
            for(int step=0;step<=300;step++)
            {
                float t=step/300f;
                var at=Vector2.Lerp(a,b,t);
                if(!leaves) at.x+=(a.x-b.x)*t*(1-t)*.9f;
                float r=leaves?Max(.75f,radius*Pow(Max(0,Sin(PI*t)),.72f)):radius*(1-t*t);
                for(int y=Max(0,FloorToInt(at.y-r));y<=Min(255,CeilToInt(at.y+r));y++)
                for(int x=Max(0,FloorToInt(at.x-r));x<=Min(255,CeilToInt(at.x+r));x++)
                {
                    if((x-at.x)*(x-at.x)+(y-at.y)*(y-at.y)>r*r) continue;
                    float v=light*(x<at.x?.74f:1);
                    pixels[y*width+x]=new Color(v,v,v,1);
                }
            }
        }
        if(leaves)
        {
            Stroke(new(128,0),new(128,235),3,.51f);
            for(int j=0;j<6;j++) foreach(int side in new[]{-1,1})
            {
                float y=10+32*j;
                Stroke(new(128,y),new(128+side*(111-9*j),y+Range(39,76)),Range(10,19),Range(.64f,1f));
            }
        }
        else for(int i=0;i<48;i++)
            Stroke(new(Range(43,212),0),new(Range(3,252),Range(92,253)),Range(1.6f,4.4f),Range(.51f,1f));
        image.SetPixels32(pixels); image.Apply(true,true);
        var m=new Material(Resources.Load<Shader>("Brush"));
        m.SetTexture("_Brush",image);
        return m;
    }

    sealed class Batch
    {
        public readonly List<Vector3> v=new();
        public readonly List<Color> c=new();
        public readonly List<int> tris=new();
        readonly List<Vector2> uv=new();
        public void Blade(Vector3 root,Vector3 side,Vector3 tip,Color tint)
        {
            int n=v.Count;
            v.Add(root-side); v.Add(root+side); v.Add(tip+side); v.Add(tip-side);
            c.Add(tint*.29f); c.Add(tint*.29f); c.Add(tint); c.Add(tint);
            uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
            tris.Add(n); tris.Add(n+1); tris.Add(n+2);
            tris.Add(n); tris.Add(n+2); tris.Add(n+3);
        }
        public GameObject Build(string name,Material mat,int layer)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(v);
            if(uv.Count>0) mesh.SetUVs(0,uv);
            mesh.SetColors(c);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            var go=new GameObject(name){layer=layer};
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
    void Tile(int x,int z)
    {
        var terrain=new Batch();
        for(int i=0;i<=24;i++)
        for(int j=0;j<=24;j++)
        {
            int n=terrain.v.Count;
            var p=At(x+i,z+j);
            terrain.v.Add(p);
            terrain.c.Add(new Color(Path(p.x,p.z)/8,PerlinNoise(p.x*.13f,p.z*.13f),0));
            if(i*j>0) terrain.tris.AddRange(new[]{n-26,n-25,n,n-26,n,n-1});
        }
        var tile=terrain.Build("Downland",ground,0);
        if(Abs(x+12)>120 || z<-392) return;
        tile.AddComponent<MeshCollider>();
        if(z<-248) return;
        var saved=state;
        var field=new Batch();
        for(int i=0;i<3680;i++)
        {
            float a=x+value*24,b=z+value*24;
            if(Path(a,b)<1.5f+value || b>-13) continue;
            var p=At(a,b,-.048f);
            float h=.115f+value*.19f+.34f*PerlinNoise(a*.41f,b*.41f);
            var tint=Color.Lerp(new(.09f,.23f,.032f),new(.72f,.41f,.068f),PerlinNoise(a*.09f,b*.09f));
            tint*=Range(.85f,1.65f);
            for(int k=0;k<2;k++)
            {
                var dir=Quaternion.Euler(0,92*k+i*131,0)*Vector3.right;
                var bend=Vector3.Cross(dir,Vector3.up)*Range(-.27f,.27f)+Vector3.right*.12f;
                field.Blade(p,dir*Range(.19f,.43f),p+(Vector3.up+bend)*h,tint);
            }
        }
        field.Build("Bentgrass",grass,8);
        state=saved;
    }

    void Ash(float x,float z,float size)
    {
        var bark=new Masonry();
        var leaves=new Batch();
        Vector3 basePoint=At(x,z,-.25f);
        Vector3 root=Vector3.zero;
        var fork=root+new Vector3(.43f*Sin(x),3.35f+.57f*Cos(z),.37f*Cos(x))*size;
        var wood=new Color(.145f,.103f,.08f);
        bark.Rib(root,fork,.46f*size,.22f*size,wood,10);
        for(int k=0;k<8;k++)
        {
            var end=root+Quaternion.Euler(0,k*45+x,0)*Vector3.forward*(1.15f+.53f*Sin(z+k))*size;
            bark.Rib(root+Vector3.up*1.14f*size,At(basePoint.x+end.x,basePoint.z+end.z,-.14f)-basePoint,.26f*size,.057f,wood,7);
        }
        for(int k=0;k<18;k++)
        {
            var dir=Quaternion.Euler(0,k*137f,0)*Vector3.right;
            var elbow=fork+(dir*1.4f+Vector3.up*Range(.45f,2.6f))*size;
            var end=elbow+(dir*Range(.3f,2.4f)+Vector3.up*Range(1.2f,3.8f))*size;
            bark.Rib(fork,elbow,.18f*size,.11f*size,wood);
            bark.Rib(elbow,end,.11f*size,.018f*size,wood);
            for(int t=0;t<6;t++) bark.Rib(end,end+insideUnitSphere*1.74f*size,.044f*size,.009f*size,wood,4);
            for(int i=0;i<155;i++)
            {
                var v=insideUnitSphere;
                var p=end+new Vector3(v.x*2,v.y*1.26f,v.z*2)*size;
                var tint=Color.Lerp(new(.36f,.067f,.008f),new(1.5f,.88f,.12f),Clamp01(.46f+.38f*v.y+value*.43f));
                leaves.Blade(p,onUnitSphere*.38f*size,p+onUnitSphere*.84f*size,tint);
            }
        }
        var trunk=bark.Build("Amber ash",woodFinish);
        trunk.transform.position=basePoint;
        var foliage=leaves.Build("Amber canopy",crown,0);
        foliage.transform.SetParent(trunk.transform,false);
        props.Add(trunk,ashSize:size).leaves=foliage;
    }
}
