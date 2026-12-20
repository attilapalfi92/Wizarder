using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

// South is negative Z. The terrain and every rooted prop use the same height field.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed partial class Marches
{
    readonly Material ground, grass, crown, stone, woodFinish;
    readonly Breakables props;
    readonly UnityEngine.Random.State generation;
    readonly System.Func<string,Vector3,float,float,GameObject> place;
    static float Blend(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float Path(float x,float z)
    {
        float road=Abs(x-Sin(z*.056f)*13*Blend(-16,-70,z));
        return Min(road,Min(Abs(z+79+Sin(x*.07f)*7),Abs(z+171+Sin(x*.05f)*12)));
    }
    static Vector3 At(float x,float z,float lift=0)=>new(x,Height(x,z)+lift,z);
    GameObject Prop(string id,float x,float z,float scale,float yaw=0,float lift=-.03f,bool cut=true)
    {
        var go=place(id,At(x,z,lift),scale,yaw);
        go.layer=id=="Marigold"?10:id=="Tree"||id=="Log"||id=="Stump"?8:9;
        if(id=="Buttress") props.buildings.Register(go,3);
        else if(cut) props.Add(go);
        else if(go.layer!=10) props.buildings.Register(go,id=="Shale"?2:3);
        else props.Cover(go);
        DistantProp(go);
        return go;
    }

    internal Marches(Material stone,Breakables props,System.Func<string,Vector3,float,float,GameObject> place)
    {
        BeginLandscape();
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
        ground.SetTexture("_Lichen",Resources.Load<Texture2D>("Library/lichen_rock"));
        woodFinish=new Material(Resources.Load<Shader>("TreeBark")){enableInstancing=true};
        woodFinish.SetFloat("_Bark",1);
        woodFinish.SetTexture("_Relic",Resources.Load<Texture2D>("Stonework/ash_bark_2k"));
        grass=Spray(false); crown=Spray(true);
        generation=state;
        state=saved;
    }

    internal IEnumerable<string> Populate()=>WorldStages.Run(BuildRegions(),generation);

    IEnumerator<string> BuildRegions()
    {
        yield return "The Marches";
        LayLand();
        foreach(var part in LayFrontier())yield return part;
        yield return "The mountain range";
        var bedrock=OutcropFinish();
        Ranges(bedrock);
        FenPools();
        var edge=new GameObject("Mountain pass limits");
        void Fence(float x,float z,float w,float d)
        {
            var b=edge.AddComponent<BoxCollider>();
            b.center=new(x,220,z); b.size=new(w,760,d);
        }
        Fence(West-1,(North+South)/2,2,Span+4);
        Fence(East+1,(North+South)/2,2,Span+4);
        Fence(0,South-1,Span+4,2);
        foreach(int sign in new[]{-1,1})
        {
            Fence(sign*(East+18.2f)/2,North+1,East-18.2f,2);
            Fence(sign*19.2f,26,2,70);
            Prop("Buttress",sign*3,-9.5f,1,90,0,false);
            Prop("Sentinel",sign*2.1f,-10,1.36f,180,0);
            Prop("Lantern",sign*1.9f,-11,1.65f,0,0);
        }
        Fence(0,61,38.4f,2);
        yield return "The low roads";
        Camps();
        // Split-rail wayside shrines and stacked supplies flank both cross trails.
        for(int lane=0;lane<2;lane++)
        for(int i=-5;i<=5;i++)
        {
            float x=18*i+5;
            float z=lane==0?-79-Sin(x*.07f)*7:-171-Sin(x*.05f)*12;
            if(Reserved(x,z,4) || lane==1 && Abs(x+47)<14)continue;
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
            var lamp=place("Lantern",plinth.transform.position+Vector3.up*2.33f,1.3f,29);
            props.Add(lamp,stand);
            DistantProp(lamp);
        }
        Landmarks();
        for(int i=0;i<135;i++)
        {
            float x=Range(-115f,115f),z=Range(-244f,-22f);
            if(Path(x,z)<4) continue;
            OffRoad(ref x,ref z);
            Prop(i%3==0?"Shale":"Crag",x,z,i%3==0?Range(4f,12f):Range(.38f,1.6f),Range(0,360),-.19f,false);
        }
        for(int i=0;i<32;i++)
        {
            float x=Range(-108f,-24f),z=Range(-218f,-34f);
            if(Path(x,z)>4)
            {
                OffRoad(ref x,ref z);
                Prop("Tree",x,z,Range(.31f,.69f),Range(0,360),-.2f);
            }
        }
        for(int i=0;i<90;i++)
        {
            float x=Range(-17f,109f),z=Range(-232f,-25f);
            if(Path(x,z)>4)
            {
                OffRoad(ref x,ref z);
                Ash(x,z,Range(.6f,1.38f));
            }
        }
        for(int i=0;i<105;i++)
        {
            float z=Range(-203f,-26f);
            float x=Sin(z*.056f)*13*Blend(-16,-70,z)+Range(2.15f,5.6f)*(value>.5f?1:-1);
            for(int k=0;k<4;k++) Prop("Marigold",x+value,z+value,Range(1.45f,3.2f),Range(0,360),-.016f,false);
        }
        yield return "The sun court";
        var glass=new Material(Resources.Load<Shader>("LanternGlass"));
        Basin(glass);
        yield return "Firwood";
        Woodlands();
        Outcrops(bedrock);
        yield return "The signal towers";
        var shrines=new Waymarks(stone,props.buildings,glass);
        shrines.DrownedBell();
        shrines.ForesterGate();
        shrines.SunCradle();
        shrines.Abbey();
        shrines.HighSignals(props.observer);
        shrines.Summit();
        yield return "Saint's Meadow";
        Understory(glass);
        var kilns=new GameObject("The Lantern Kilns").transform;
        foreach(var part in LanternKilns.Populate(props,kilns))yield return part;
        var house=new GameObject(Rookery.Title).transform;
        foreach(var part in Rookery.Populate(props,house))yield return part;
        var west=new GameObject("Westreach").transform;
        foreach(var part in Westreach.Populate(props,west))yield return part;
        var abbey=new GameObject("The Hanging Abbey").transform;
        foreach(var part in HangingAbbey.Populate(props,abbey))yield return part;
        var east=new GameObject("Eastreach").transform;
        foreach(var part in Eastreach.Populate(props,east))yield return part;
        var crownCourt=new GameObject("The Sunken Crown").transform;
        foreach(var part in SunkenCrown.Populate(props,crownCourt))yield return part;
        var mountains=new GameObject("The high south").transform;
        foreach(var part in FarSouth.Growth(props,mountains))yield return part;
        foreach(var part in FarSouth.Spires(props,mountains))yield return part;
        foreach(var part in Glassmere.Populate(props,mountains))yield return part;
        foreach(var part in Dawnwatch.Populate(props,mountains))yield return part;
        Guideposts();
        yield return "Valley light";
        daylight=new ValleyLight(props);
        foreach(var root in new[]{kilns,west,east,crownCourt,mountains,abbey})IndexScenery(root);
        ShowScenery(Vector2.zero);
        Weather();
    }

    void Camps()
    {
        foreach(var site in new Vector2[]{new(4,-16),new(-15,-37),new(24,-75),new(-47,-91),new(11,-165),new(63,-174),new(-44,-215)})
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
        int width=leaves?256:512;
        var pixels=new Color32[width*width];
        void Stroke(Vector2 a,Vector2 b,float radius,float light)
        {
            for(int step=0;step<=300;step++)
            {
                float t=step/300f;
                var at=Vector2.Lerp(a,b,t);
                if(!leaves) at.x+=(a.x-b.x)*t*(1-t)*.9f;
                else at.y+=.113f*Abs(a.x-b.x)*Sin(PI*t);
                float r=leaves?Max(.75f,radius*Pow(Max(0,Sin(PI*t)),.72f)):radius*(1-t*t);
                for(int y=Max(0,FloorToInt(at.y-r));y<=Min(width-1,CeilToInt(at.y+r));y++)
                for(int x=Max(0,FloorToInt(at.x-r));x<=Min(width-1,CeilToInt(at.x+r));x++)
                {
                    if((x-at.x)*(x-at.x)+(y-at.y)*(y-at.y)>r*r) continue;
                    float v=light*(x<at.x?.74f:1);
                    if(leaves)
                    {
                        float edge=Clamp01(Abs(y-at.y)/Max(r,1));
                        float rib=1-Blend(.6f,1.74f,Abs(y-at.y));
                        v*=.84f+.3f*t-.14f*edge+.24f*rib;
                        pixels[y*width+x]=new Color(v,v*(.89f+.106f*t),v*.81f,1);
                    }
                    else pixels[y*width+x]=new Color(v,v,v,1);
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
        {
            // Four sparse tufts. Keep each bowed tip separate under mip
            // filtering, so the edge of a card cannot read as a squared hedge.
            int u=256*(i/12%2),v=256*(i/24);
            float root=Range(21,235),tip=Clamp(root+Range(-78,79),7,249);
            float h=Range(76,249)*Lerp(.63f,1,1-Abs(128-tip)/128);
            float radius=Range(2.05f,4.37f),light=Range(.54f,1f);
            Stroke(new(u+root,v+2),new(u+tip,v+h),radius,light);
            if(i%11!=0)continue;
            for(int j=0;j<7;j++)
            {
                float t=.72f+j*.036f;
                Vector2 at=new(u+Lerp(root,tip,t)+(root-tip)*t*(1-t)*.9f,v+h*t);
                Stroke(at,at+new Vector2((j%2==0?1:-1)*4,h*.04f),2.8f,1);
            }
        }
        Texture2D image;
        if(leaves)image=SprayAtlas(pixels);
        else
        {
            image=new Texture2D(width,width,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp};
            image.SetPixels32(pixels); image.Apply(true,true);
        }
        var m=new Material(Resources.Load<Shader>(leaves?"Brush":"Meadow"));
        m.SetTexture("_Brush",image);
        return m;
    }

    sealed class Batch
    {
        public readonly List<Vector3> v=new();
        public readonly List<Color> c=new();
        public readonly List<int> tris=new();
        public readonly List<Vector2> uv=new();
        public void Blade(Vector3 root,Vector3 side,Vector3 tip,Color tint)
        {
            int n=v.Count;
            v.Add(root-side); v.Add(root+side); v.Add(tip+side); v.Add(tip-side);
            c.Add(tint*.29f); c.Add(tint*.29f); c.Add(tint); c.Add(tint);
            uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
            tris.Add(n); tris.Add(n+1); tris.Add(n+2);
            tris.Add(n); tris.Add(n+2); tris.Add(n+3);
        }
        public Mesh Geometry(string name)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(v);
            if(uv.Count>0) mesh.SetUVs(0,uv);
            mesh.SetColors(c);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            return mesh;
        }
        public GameObject Build(string name,Material mat,int layer)
        {
            var go=new GameObject(name){layer=layer};
            go.AddComponent<MeshFilter>().sharedMesh=Geometry(name);
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
    // Preserve the old random sequence while opening the new footpaths.
    static void OffRoad(ref float x,ref float z)
    {
        if(RoadDistance(x,z)>3.4f && !Reserved(x,z,1.5f))return;
        for(int i=0;i<16;i++)
        {
            float r=4+i*.71f,a=x+r*Cos(2.4f*i),b=z+r*Sin(2.4f*i);
            if(RoadDistance(a,b)<3.4f || Reserved(a,b,1.5f))continue;
            x=a;z=b;return;
        }
        // A long hall can occupy every point on the original spiral.
        // Carry the object onto its outer bank without changing the random
        // stream for the trees, herbs or crags further into the downs.
        if(Rookery.Reserve(x,z,1.5f))
        {
            float front=-48-8*Abs(Sin(x+z));
            for(int i=0;i<16;i++)
            {
                float a=x+(i%2==0?1:-1)*i*1.74f;
                if(Reserved(a,front,2.5f) || RoadDistance(a,front)<4.2f)continue;
                x=a;z=front;return;
            }
        }
    }

    void Ash(float x,float z,float size)
    {
        var bark=new Masonry();
        var leaves=new Batch();
        var distant=new Batch();
        Vector3 basePoint=At(x,z,-.25f);
        var fork=new Vector3(.43f*Sin(x),3.35f+.57f*Cos(z),.37f*Cos(x))*size;
        var wood=new Color(.145f,.103f,.08f);
        var up=Vector3.up;
        Vector3 Arm(float angle)=>new(Cos(angle),0,Sin(angle));
        Vector3 Point(float t)=>fork*t+Arm(z+4.1f*t)*(.126f*size*Sin(PI*t));
        float Radius(float t)=>size*(.36f-.15f*t+.054f*Exp(-6*t));
        Stem(bark,wood,Point,Radius,x+z,.43f,.162f*size);
        for(int k=0;k<8;k++)
        {
            var dir=Arm(k*PI*.25f+x+.14f*Cos(z+k));
            var reach=dir*(1.31f+.37f*Sin(z+4.12f*k))*size;
            var toe=At(x+reach.x,z+reach.z,-.14f)-basePoint;
            toe.y=Min(toe.y,-.184f*size);
            var joint=Vector3.Lerp(Vector3.zero,toe,.51f)+up*size*(.533f+.16f*Cos(k*2.41f+z));
            Crook(bark,Point(.29f+.077f*Sin(k)),joint,toe,
                .243f*size,.157f*size,.037f*size,wood,7);
        }
        // Offset the major forks along the trunk. Three smaller branches
        // share each fork. Keep the original seed sequence for every tree.
        var crotch=new Vector3[6];
        var lightSide=Arm(z*.517f+x*.145f);
        var lee=Vector3.Cross(up,lightSide);
        for(int k=0;k<crotch.Length;k++)
        {
            var axis=Arm(k*(PI/3)+.182f*Sin(z+3.35f*k));
            float side=Vector3.Dot(lightSide,axis);
            var origin=Point(k==0?.975f:.77f+.196f*Sin(k*2.4f+x));
            var joint=Vector3.Lerp(origin,fork,.491f)+(axis*.319f+lee*(.071f*side))*size;
            crotch[k]=fork+(axis*(.856f+.112f*side)+up*(.197f+.467f*Sin(k*2.8f+z)+.224f*side))*size;
            Crook(bark,origin,joint,crotch[k],(k==0?.249f:.193f)*size,.147f*size,.099f*size,wood,7);
        }
        var sprays=new Vector3[6];
        for(int k=0;k<18;k++)
        {
            float angle=Repeat(-k*137f+6.87f*Sin(k+x),360);
            var dir=Arm(angle*Deg2Rad);
            var root=crotch[RoundToInt(angle/60)%crotch.Length];
            // A long, sun-facing tier and a narrower windward side.
            // Break up the outside edge with gaps between adjacent fans.
            float exposure=Vector3.Dot(dir,lightSide);
            float notch=Pow(Max(0,Cos(3*angle*Deg2Rad+z)),4);
            float spread=.986f+.163f*exposure-.157f*notch;
            var elbow=fork+(dir*(1.551f*spread)+up*Range(.539f,2.39f)+lee*(.399f*Sin(z+2.11f*k)))*size;
            var end=elbow+(dir*(Range(.32f,2.21f)*spread)+up*(Range(1.397f,3.71f)-.483f*exposure)
                +lightSide*.331f)*size;
            Crook(bark,root,elbow,end,.132f*size,.079f*size,.017f*size,wood);
            for(int t=0;t<6;t++)
            {
                var seed=insideUnitSphere;
                sprays[t]=end+new Vector3(seed.x*1.324f,seed.y*.859f,seed.z*1.324f)*size;
                var origin=t<4?Vector3.Lerp(elbow,end,.6f+.087f*t):end;
                bark.Rib(origin,sprays[t],.035f*size,.006f*size,wood,4);
            }
            for(int i=0;i<155;i++)
            {
                var v=insideUnitSphere;
                var p=sprays[i%6]+new Vector3(v.x*1.047f,v.y*.718f,v.z*1.047f)*size;
                float warmth=.291f+.328f*v.y+value*.446f+.132f*Sin(x+2.47f*k)+.126f*exposure;
                var tint=Color.Lerp(new(.457f,.054f,.013f),new(1.66f,.988f,.131f),warmth);
                var twist=onUnitSphere;
                var along=(onUnitSphere+.491f*dir+v*.387f).normalized;
                var across=Vector3.ProjectOnPlane(twist,along).normalized;
                float width=size*(.991f+.114f*twist.x-.166f*notch);
                int page=1+(k*7+i*5)%3;
                if(i%5!=4)SprayPage(leaves,p,across*(width*.446f),p+along*(width*.982f),tint,page,i%2==0);
                if(i%8==0)SprayPage(distant,p,across*(width*.914f),p+along*(width*1.637f),tint,page,i%3==0);
            }
        }
        var trunk=bark.Build("Amber ash",woodFinish);
        bark.LivingStem(trunk.GetComponent<MeshFilter>().sharedMesh);
        trunk.layer=14;
        trunk.transform.position=basePoint;
        var foliage=leaves.Build("Amber canopy",crown,14);
        foliage.transform.SetParent(trunk.transform,false);
        var far=distant.Build("Distant ash",crown,14);
        far.transform.SetParent(trunk.transform,false);
        var group=trunk.AddComponent<LODGroup>();
        group.SetLODs(new[]{
            new LOD(.23f,new Renderer[]{foliage.GetComponent<Renderer>()}),
            new LOD(.016f,new Renderer[]{far.GetComponent<Renderer>()})
        });
        group.RecalculateBounds();
        props.Add(trunk,ashSize:size).leaves=foliage;
    }
}
