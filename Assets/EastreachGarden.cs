using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

internal static partial class Eastreach
{
    sealed class Seed
    {
        readonly System.Random source;
        internal Seed(int n)=>source=new(n);
        internal float Value=>(float)source.NextDouble();
        internal float Range(float a,float b)=>Lerp(a,b,Value);
        internal int Index(int limit)=>source.Next(limit);
        internal float Angle=>Value*PI*2;
    }
    static MeshRenderer Show(Transform parent,string name,Mesh mesh,Material surface,int layer=14,bool shadow=true)
    {
        var obj=new GameObject(name){layer=layer};
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var render=obj.AddComponent<MeshRenderer>();
        render.sharedMaterial=surface;
        if(!shadow)render.shadowCastingMode=ShadowCastingMode.Off;
        return render;
    }
    static bool Clear(float x,float z,float radius)
    {
        if(x<352 || x>996 || z> -32 || z< -1341)return false;
        return Marches.RoadDistance(x,z)>radius+3.18f && !Reserved(x,z,radius);
    }
    // Flexible fronds grow directly from each stem. UV.y is the wind
    // weight consumed by Brush, from zero at the root to one at the tip.
    sealed class Leaves
    {
        readonly List<Vector3> v=new();
        readonly List<Vector2> wind=new();
        readonly List<Color> paint=new();
        readonly List<int> indices=new();
        internal void Strip(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float lo,float hi)
        {
            int start=v.Count;
            v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            wind.Add(new(0,lo));wind.Add(new(1,lo));wind.Add(new(1,hi));wind.Add(new(0,hi));
            paint.Add(tint*.76f);paint.Add(tint*.91f);paint.Add(tint*1.16f);paint.Add(tint);
            indices.Add(start);indices.Add(start+1);indices.Add(start+2);
            indices.Add(start);indices.Add(start+2);indices.Add(start+3);
        }
        internal Mesh Bake(string name,Breakables ground=null)
        {
            var mesh=new Mesh{name=name};
            if(v.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(v);mesh.SetUVs(0,wind);mesh.SetColors(paint);mesh.SetTriangles(indices,0);
            ground?.Underbrush(mesh,v,Vector3.zero);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
    sealed class Palm
    {
        readonly Mesh trunk,near,far;
        internal Palm(Seed rng,float lean)
        {
            var bark=new Masonry();
            var dark=new Color(.241f,.099f,.041f);
            var fibre=new Color(.513f,.263f,.103f);
            Vector3 Joint(float h)=>new(lean*h*h/42,h,.082f*Sin(.91f*h));
            for(int j=0;j<20;j++)
            {
                float y=(j-1)*.35f;
                float r=.285f-.003f*j+.16f*Blend(1.04f,-.26f,y);
                var foot=Joint(y);var neck=Joint(y+.367f);
                bark.Rib(foot,neck,r,r-.011f,Color.Lerp(dark,fibre,.35f+.32f*rng.Value),9);
                for(int i=0;i<5;i++)
                {
                    var outwards=Radial(i*1.25664f+j*.539f);
                    var start=foot+outwards*(r-.031f);
                    bark.Rib(start,neck+outwards*(r+.019f),.139f,.076f,fibre*(.57f+.39f*rng.Value),4);
                }
            }
            var top=Joint(6.48f);
            bark.Block(top,new(.81f,.62f,.81f),dark,.57f,8);
            for(int i=0;i<13;i++)
            {
                var radial=Radial(i*2.4f);
                var tip=top+radial*rng.Range(.46f,.98f)-Vector3.up*rng.Range(.33f,1.17f);
                bark.Rib(top+radial*.14f,tip,.17f,.024f,fibre*(.68f+.3f*rng.Value));
            }
            trunk=bark.Geometry("Scale bark");
            var full=new Leaves();var reduced=new Leaves();
            for(int i=0;i<19;i++)
            {
                float layer=i/18f;
                var arm=Radial(i*2.39996f+.07f*rng.Value);
                var axis=Vector3.Cross(arm,Vector3.up);
                float length=(3.32f-1.61f*layer*layer)*rng.Range(.85f,1.16f);
                float lift=rng.Range(1.78f,2.21f)+1.69f*layer;
                float bend=rng.Range(3.41f,4.07f)-2.18f*layer;
                float sway=rng.Range(-.38f,.38f);
                Vector3 Stem(float t)=>top+arm*(length*t)+Vector3.up*(t*(lift-t*bend))+axis*(sway*t*t);
                var color=Color.Lerp(new(.205f,.242f,.057f),new(.397f,.627f,.146f),layer);
                if(i<3)color=new(.347f,.212f,.056f);
                for(int j=0;j<13;j++)
                {
                    float a=j/13f,b=(j+1)/13f;
                    var from=Stem(a);var to=Stem(b);
                    float w=.055f*(1-a)+.019f;
                    full.Strip(from-axis*w,from+axis*w,to+axis*w*.91f,to-axis*w*.91f,color*1.31f,a,b);
                    float spread=.477f*Pow(Sin((a+.014f)*PI),.63f)+.032f;
                    if(j%2==0)
                    {
                        float n=Min(1,a+2f/13f);
                        var tip=Stem(n);
                        float leaf=.417f*Sin(n*PI)+.008f;
                        reduced.Strip(from-axis*spread,from+axis*spread,tip+axis*leaf,tip-axis*leaf,color,a,n);
                    }
                    foreach(int side in new[]{-1,1})
                    {
                        var rib=(axis*side+arm*(.41f+a*.44f)-Vector3.up*(.33f+.4f*a))*spread;
                        var end=from+rib+arm*.08f;
                        var outer=Vector3.Lerp(end,to+rib,Max(.05f,.29f-a*.18f));
                        full.Strip(from,Vector3.Lerp(from,to,.96f),outer,end,color*rng.Range(.77f,1.18f),a,b);
                    }
                }
            }
            near=full.Bake("Date fronds");far=reduced.Bake("Distant fronds");
        }
        internal void Place(Breakables props,Transform parent,Vector3 pos,float yaw,float size,Material log,Material leaf)
        {
            var body=Show(parent,"Date palm",trunk,log);
            var t=body.transform;
            t.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));t.localScale=Vector3.one*size;
            var crown=Show(t,"Date fronds",near,leaf);
            var distant=Show(t,"Distant fronds",far,leaf,14,false);
            var lod=t.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{
                new LOD(.151f,new Renderer[]{body,crown}),
                new LOD(.014f,new Renderer[]{body,distant})
            });
            lod.RecalculateBounds();
            props.Add(body.gameObject,ashSize:1,material:SpellLoad.Material.Wood).leaves=crown.gameObject;
        }
    }

    static Mesh CenturyPlant(Seed rng)
    {
        var m=new Masonry();
        var up=Vector3.up;
        for(int j=0;j<28;j++)
        {
            var side=Radial(j*2.3999f);
            float t=j/28f;
            var rim=Vector3.Cross(up,side)*(.116f-.059f*t);
            var stem=up*(.04f+.16f*t);
            var crease=stem+side*(.44f-.31f*t)+up*(.19f+.23f*t);
            var tip=stem+side*(.93f-.78f*t)+up*(.27f+.79f*t);
            var tint=Color.Lerp(new(.172f,.273f,.18f),new(.423f,.676f,.418f),t)*rng.Range(.78f,1.16f);
            m.Polygon(new[]{stem,crease+rim,tip},stem-up,tint,-2);
            m.Polygon(new[]{stem,crease-rim,tip},stem-up,tint*.83f,-2);
            m.Rib(stem,tip,.025f,.005f,new(.515f,.614f,.259f),4);
        }
        m.Rib(up*.54f,up*2.38f,.053f,.018f,new(.295f,.373f,.117f));
        for(int i=0;i<9;i++)
        {
            var joint=up*(1.38f+.105f*i);
            var flower=joint+Radial(i*2.39f)*(.43f-.034f*i)+up*.08f;
            m.Rib(joint,flower,.022f,.012f,new(.37f,.495f,.183f),4);
            m.Block(flower+up*.075f,new(.16f,.21f,.16f),new(.946f,.275f,.071f),.49f,6);
        }
        return m.Geometry("Century flower");
    }
    static partial void Plant(Breakables props,Transform parent)
    {
        var rng=new Seed(59341);
        var log=new Material(Resources.Load<Shader>("Close"));
        var foliage=new Material(Resources.Load<Shader>("Brush")){enableInstancing=true};
        var palms=new[]{new Palm(rng,.22f),new Palm(rng,-.47f),new Palm(rng,.08f)};
        var flower=CenturyPlant(rng);
        var roots=new List<Vector3>();
        foreach(var pool in pools)
        {
            int clumps=RoundToInt(pool.rx*.34f);
            for(int j=0;j<clumps;j++)
            {
                float angle=(j+.7f*rng.Value)*PI*2/clumps;
                int trees=2+rng.Index(4);
                for(int k=0;k<trees;k++)
                {
                    float a=angle+rng.Range(-.14f,.14f),d=rng.Range(1.07f,1.49f);
                    float x=pool.x+Cos(a)*d*pool.rx,z=pool.z+Sin(a)*d*pool.rz;
                    if(!Clear(x,z,.93f))continue;
                    var pos=At(x,z,-.21f);
                    if(pos.y>pool.level+5.7f || pos.y<pool.level-.26f)continue;
                    bool crowded=false;
                    foreach(var point in roots)if((point-pos).sqrMagnitude<8.35f){crowded=true;break;}
                    if(crowded)continue;
                    roots.Add(pos);
                    palms[rng.Index(palms.Length)].Place(props,parent,pos,rng.Range(0,360),rng.Range(.76f,1.68f),log,foliage);
                }
            }
        }
        for(int i=0;i<730;i++)
        {
            float x=rng.Range(355,994),z=rng.Range(-1330,-43);
            if(!Clear(x,z,1.5f) || Marches.RoadDistance(x,z)>18.1f)continue;
            float size=rng.Range(.36f,.94f);
            var item=Show(parent,"Century flower",flower,log,14,false);
            item.transform.SetPositionAndRotation(At(x,z,-.08f),Quaternion.Euler(0,rng.Range(0,360),0));
            item.transform.localScale=Vector3.one*size;
            props.Add(item.gameObject,material:SpellLoad.Material.Leaves);
        }
        // Tussocks use the same destruction mask as the meadow. Keep them
        // near the routes in small batches so distant valleys can be culled.
        var straw=new Material(foliage);
        straw.SetFloat("_Needles",2);
        for(int x=352;x<992;x+=64)
        for(int z=-1340;z< -28;z+=64)
        {
            var tile=new Leaves();
            int count=0;
            for(int j=0;j<138;j++)
            {
                float u=x+64*rng.Value,v=z+64*rng.Value;
                if(u>997 || v> -29 || Reserved(u,v,.36f))continue;
                float d=Marches.RoadDistance(u,v);
                if(d<2.31f || d>13.6f)continue;
                var p=At(u,v,-.052f);
                float size=rng.Range(.19f,.62f);
                var tint=Color.Lerp(new(.248f,.203f,.087f),new(.671f,.388f,.104f),rng.Value);
                for(int k=0;k<8;k++)
                {
                    var axis=Radial(k*2.399f);
                    var side=Vector3.Cross(axis,Vector3.up)*.066f*size;
                    var root=p+axis*size*.167f;
                    var tip=root+size*(axis*rng.Range(.1f,.74f)+Vector3.up*rng.Range(.37f,1.32f));
                    tile.Strip(root-side,root+side,tip+side*.079f,tip-side*.079f,tint,0,.241f);
                }
                count++;
            }
            if(count>0)Show(parent,"Dry rye",tile.Bake("Dry rye",props),straw,10,false);
        }
    }

    // Undercut mushroom caps and dislocated bands of compact sandstone.
    // Each whole outcrop shares a mesh but receives its own fracture state.
    static Mesh Stack(Seed rng,bool cap)
    {
        const int n=11;
        var m=new Masonry();
        var wind=Radial(rng.Angle)*rng.Range(.1f,.47f);
        float height=cap?rng.Range(2.94f,5.24f):rng.Range(.71f,1.86f);
        var stone=Color.Lerp(new(.481f,.171f,.062f),new(.785f,.391f,.162f),rng.Value);
        float[] profile=cap?new[]{1.33f,.87f,.613f,.76f,.437f,.564f,.426f,.93f,1.11f,.833f}:
            new[]{1.29f,1,.91f,.79f,.57f};
        var heel=new Vector3[n];
        var arms=new Vector3[n];
        for(int j=0;j<n;j++)
        {
            var side=Radial(2*PI*j/n+.062f*Sin(8*j))*rng.Range(.87f,1.176f);
            side.z*=.79f;
            arms[j]=side;
        }
        for(int level=0;level<profile.Length;level++)
        {
            float t=(level-1f)/(profile.Length-2);
            var rim=new Vector3[n];
            var center=wind*t+Vector3.up*(level==0?-1.21f:height*t);
            for(int i=0;i<n;i++)
                rim[i]=center+arms[i]*(profile[level]*rng.Range(.934f,1.061f))+
                    Vector3.up*(arms[i].x*.156f+.043f*Cos(i*17.3f+t*2.8f));
            var stripe=stone*(level%4==2?.712f:level%3==0?1.119f:.942f);
            if(level==0)m.Polygon(rim,Vector3.zero,stone,-5);
            else for(int i=0;i<n;i++)
            {
                int next=(i+1)%n;
                m.Polygon(new[]{heel[i],heel[next],rim[next],rim[i]},center,stripe*rng.Range(.90f,1.045f),-5);
            }
            if(level==profile.Length-1)m.Polygon(rim,center-Vector3.up,stripe,-5);
            heel=rim;
        }
        return m.Geometry(cap?"Wind pillar":"Ribbon sandstone");
    }
    static partial void Stone(Breakables props,Transform parent)
    {
        var rng=new Seed(88195);
        var finish=new Material(Resources.Load<Shader>("EastreachStone"));
        var stacks=new Mesh[15];
        for(int i=0;i<stacks.Length;i++)stacks[i]=Stack(rng,i>=8);
        void Place(float x,float z,float scale,bool pillar)
        {
            if(!Clear(x,z,scale*1.82f))return;
            var rock=stacks[pillar?8+rng.Index(7):rng.Index(8)];
            var item=Show(parent,rock.name,rock,finish);
            item.transform.SetPositionAndRotation(At(x,z,-.12f*scale),Quaternion.Euler(0,rng.Range(0,360),0));
            item.transform.localScale=Vector3.one*scale;
            props.buildings.Register(item.gameObject,Clamp(RoundToInt((pillar?3:2)*scale),2,11),material:SpellLoad.Material.Rock);
        }
        for(int x=347;x<990;x+=29)
        for(int z=-1335;z< -31;z+=29)
        {
            if(rng.Value>.37f)continue;
            float u=x+rng.Range(0,27),v=z+rng.Range(0,27);
            bool pillar=rng.Value<.24f;
            float size=pillar?rng.Range(1.46f,5.69f):rng.Range(.83f,3.43f);
            Place(u,v,size,pillar);
            int chips=rng.Index(3);
            for(int i=0;i<chips;i++)
            {
                float a=rng.Angle;
                Place(u+Cos(a)*size*1.5f,v+Sin(a)*size*1.5f,rng.Range(.48f,1.32f),false);
            }
        }
    }
}
