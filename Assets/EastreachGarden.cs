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
        List<Vector3> roots;
        Vector3 root;
        internal void Stem(Vector3 p){roots??=new();root=p;}
        internal void Strip(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float lo,float hi)
        {
            roots?.Add(root);
            int start=v.Count;
            v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            wind.Add(new(0,lo));wind.Add(new(1,lo));wind.Add(new(1,hi));wind.Add(new(0,hi));
            if(roots==null)
            {
                paint.Add(tint*.76f);paint.Add(tint*.91f);paint.Add(tint*1.16f);paint.Add(tint);
            }
            else
            {
                var foot=tint*(.557f+2.36f*lo);var head=tint*(.557f+2.36f*hi);
                paint.Add(foot*.92f);paint.Add(foot);paint.Add(head);paint.Add(head*.92f);
            }
            indices.Add(start);indices.Add(start+1);indices.Add(start+2);
            indices.Add(start);indices.Add(start+2);indices.Add(start+3);
        }
        internal Mesh Bake(string name,Breakables ground=null)
        {
            var mesh=new Mesh{name=name};
            if(v.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(v);mesh.SetUVs(0,wind);mesh.SetColors(paint);mesh.SetTriangles(indices,0);
            ground?.Underbrush(mesh,v,Vector3.zero,roots:roots);
            mesh.RecalculateNormals();
            return mesh;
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
        var palmMaterial=new Material(Resources.Load<Shader>("EastreachPalm")){enableInstancing=true};
        palmMaterial.SetTexture("_Fiber",Resources.Load<Texture2D>("Stonework/ash_bark_2k"));
        var crown=new Material(palmMaterial);
        crown.SetFloat("_Crown",1);
        var palms=new[]{new Palm(0,false,.45f),new Palm(1,false,-.53f),new Palm(2,false,.18f),
            new Palm(3,true,-.26f),new Palm(4,true,.34f)};
        var ages=new Seed(16423);
        var flower=CenturyPlant(rng);
        var roots=new List<Vector3>();
        var heads=new List<(Vector3 point,float size)>();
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
                    bool forked=ages.Value<.28f;
                    float size=forked?ages.Range(.66f,1.07f):ages.Range(.78f,1.58f);
                    float yaw=Atan2(pool.x-x,pool.z-z)*Rad2Deg+ages.Range(-71,71);
                    float tilt=ages.Value<.22f?ages.Range(13,22):ages.Range(-3,11);
                    int kind=forked?3+ages.Index(2):ages.Index(3);
                    // Prefer the sunlit space between older trees. Let
                    // frond ends intermingle but separate the crowns.
                    Vector3 CrownAt(float angle)=>pos+Quaternion.Euler(0,angle,0)*
                        (Quaternion.Euler(tilt,0,0)*Vector3.up)*(size*(forked?5.91f:6.42f));
                    float Gap(float angle)
                    {
                        float margin=6;
                        var bud=CrownAt(angle);
                        foreach(var older in heads)
                            margin=Min(margin,Vector3.Distance(bud,older.point)-1.93f*(older.size+size));
                        return margin;
                    }
                    float best=Gap(yaw),preferred=yaw;
                    for(int i=1;i<=6 && best<0;i++)
                    {
                        float alternative=preferred+((i&1)==1?1:-1)*((i+1)/2)*47;
                        float gap=Gap(alternative);
                        if(gap>best){best=gap;yaw=alternative;}
                    }
                    heads.Add((CrownAt(yaw),size));
                    palms[kind].Place(props,parent,pos,yaw,tilt,size,palmMaterial,crown);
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
        var sedge=new Material(palmMaterial);
        sedge.SetFloat("_Needles",2);
        ShoreGarden(props,parent,sedge);
    }

    // Undercut mushroom caps and dislocated bands of compact sandstone.
    // Each whole outcrop shares a mesh but receives its own fracture state.
    static Mesh Stack(Seed rng,bool cap,out Vector3[] foot)
    {
        const int faces=11,n=faces*2;
        float phase=rng.Angle;
        var wind=Radial(phase)*rng.Range(.12f,.52f);
        float height=cap?rng.Range(2.87f,5.09f):rng.Range(.71f,1.58f);
        var stone=Color.Lerp(new(.358f,.128f,.059f),new(.73f,.427f,.202f),rng.Value);
        // Preserve the old eleven sectors and bed count when drawing random
        // values. The same seed must continue to place rocks at the same sites.
        float[] mass=cap?new[]{1.186f,1.038f,.84f,.882f,.606f,.693f,.561f,.949f,.941f,.632f}:
            new[]{1.172f,1.115f,.948f,.819f,.539f};
        float[] level=cap?new[]{-1,0,.28f,.348f,.428f,.601f,.696f,.74f,.898f,1}:
            new[]{-1,0,.477f,.79f,1};
        var arms=new Vector3[faces];
        var depth=new float[faces];
        var shade=new float[faces];
        for(int i=0;i<faces;i++)
        {
            var arm=Radial(2*PI*i/faces+.082f*Sin(8*i))*rng.Range(.853f,1.195f);
            arm.z*=.713f+.159f*Cos(phase);
            arms[i]=arm;
        }
        var v=new List<Vector3>();var c=new List<Color>();var uv=new List<Vector2>();
        var tri=new List<int>();
        void Add(Vector3 p,float light)
        {
            v.Add(p);c.Add(stone*light);uv.Add(new(-6,0));
        }
        void Face(int a,int b,int d)
        {
            tri.Add(a);tri.Add(b);tri.Add(d);
        }
        // Each bed has its own lip and a lower recess. Keep the crown
        // asymmetric and the longitudinal splits continuous across beds.
        for(int j=0;j<mass.Length;j++)
        {
            for(int i=0;i<faces;i++)depth[i]=rng.Range(.92f,1.137f);
            for(int i=0;i<faces;i++)shade[i]=j==0?.75f:rng.Range(.82f,1.11f);
            int courses=j<2?1:2;
            for(int band=0;band<courses;band++)
            {
                int start=v.Count;
                float t=band==0 && j>1?Lerp(level[j-1],level[j],.741f):level[j];
                float weight=band==0 && j>1?Lerp(mass[j-1],mass[j],.712f):mass[j];
                float spread=1+.116f*Sin(t*7+phase*3);
                var center=wind*Max(0,t)+Vector3.up*(t<0?-1.34f:height*t);
                float sun=j==0?.46f:band==1 && j==mass.Length-1?1.146f:.911f+.103f*Sin(j*2.16f);
                for(int k=0;k<n;k++)
                {
                    int i=k/2;
                    var arm=arms[i];
                    float a=k*2*PI/n;
                    float seam=Max(0,Cos(3*a+phase+t*.63f));
                    float gouge=seam*seam*seam;
                    if(k%2!=0)arm=Vector3.Lerp(arm,arms[(i+1)%faces],.49f)*
                        (1+.087f*Sin(7*a+phase)-.14f*gouge);
                    float groove=.069f*Sin(6*a+phase-8*t)-.084f*gouge;
                    float width=Min(1.365f,weight*spread*depth[i]+groove);
                    float slant=.175f*Cos(phase)*arm.x+.127f*arm.z+.033f*Sin(4*a+t*4+phase);
                    var p=center+arm*width+Vector3.up*slant;
                    Add(p,shade[i]*sun*(1-.223f*gouge));
                    if(start==0)continue;
                    int current=start+k,next=start+(k+1)%n;
                    Face(current-n,current,next);Face(current-n,next,next-n);
                }
            }
        }
        int top=v.Count;
        Add(wind+Vector3.up*(height+.047f),1.181f);
        Add(Vector3.down*1.34f,.37f);
        for(int i=0;i<n;i++)
        {
            int next=(i+1)%n;
            Face(top-n+i,top,top-n+next);Face(i,next,top+1);
        }
        foot=v.GetRange(0,n).ToArray();
        var mesh=new Mesh{name=cap?"Wind pillar":"Ribbon sandstone"};
        mesh.SetVertices(v);mesh.SetColors(c);mesh.SetUVs(0,uv);
        mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
        return mesh;
    }
    static partial void Stone(Breakables props,Transform parent)
    {
        var rng=new Seed(88195);
        var finish=new Material(Resources.Load<Shader>("EastreachStone"));
        var stacks=new Mesh[15];
        var feet=new Vector3[stacks.Length][];
        for(int i=0;i<stacks.Length;i++)stacks[i]=Stack(rng,i>=8,out feet[i]);
        void Place(float x,float z,float scale,bool pillar)
        {
            if(!Clear(x,z,scale*1.82f))return;
            int variant=pillar?8+rng.Index(7):rng.Index(8);
            var rock=stacks[variant];var foot=feet[variant];
            var rotation=Quaternion.Euler(0,rng.Range(0,360),0);
            var origin=At(x,z);
            float sink=.12f*scale;
            void Seat(Vector3 p)=>sink=Max(sink,p.y-Marches.Height(p.x,p.z)+.093f);
            // Check every vertex of the rotated footprint, including
            // a midpoint on longer edges that cross the height lattice.
            var previous=origin+rotation*foot[^1]*scale;
            foreach(var local in foot)
            {
                var edge=origin+rotation*local*scale;
                Seat(edge);
                if((edge-previous).sqrMagnitude>.81f)Seat((edge+previous)*.5f);
                previous=edge;
            }
            if(sink>scale*(pillar?1.19f:.54f))return;
            var item=Show(parent,rock.name,rock,finish);
            item.transform.SetPositionAndRotation(origin-Vector3.up*sink,rotation);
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
        // Fallen slabs cluster on the dry shoulders above the three
        // springs. Leave room at the trunks for a direct strike.
        var palms=new List<Vector3>();
        foreach(var part in props.Originals)
            if(part.obj.name is "Doum palm" or "Date palm")palms.Add(part.obj.transform.position);
        foreach(var spring in pools)
        for(int i=0;i<12;i++)
        {
            float a=(i+rng.Value)*PI/6,offset=rng.Range(1.22f,1.54f);
            var center=new Vector2(spring.x+offset*Cos(a)*spring.rx,spring.z+offset*Sin(a)*spring.rz);
            var side=new Vector2(-Sin(a),Cos(a));
            for(int j=-1;j<=2;j++)
            {
                var p=center+side*(1.36f*j+rng.Range(-.39f,.42f));
                float radius=j==0?rng.Range(.82f,1.78f):rng.Range(.37f,.87f);
                bool clear=true;
                foreach(var trunk in palms)
                    if((new Vector2(trunk.x,trunk.z)-p).sqrMagnitude<Pow(1.28f*radius+.7f,2)){clear=false;break;}
                if(clear)Place(p.x,p.y,radius,false);
            }
        }
        new Talus().Place(props,parent);
    }
}
