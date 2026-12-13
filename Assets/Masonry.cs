using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Batch the decorative architecture into one static mesh.
internal sealed partial class Masonry
{
    readonly List<Vector3> vertices = new();
    readonly List<Color> colors = new();
    readonly List<Vector2> data = new();
    readonly List<int> indices = new();

    internal void Polygon(Vector3[] points, Vector3 inside, Color color, float tag)
    {
        int start = vertices.Count;
        foreach (Vector3 p in points)
        {
            vertices.Add(p);
            colors.Add(color);
            data.Add(new Vector2(tag,0));
        }
        bool flip = Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),points[0]-inside)<0;
        for (int i=2; i<points.Length; i++)
        {
            indices.Add(start);
            indices.Add(start+i-(flip?0:1));
            indices.Add(start+i-(flip?1:0));
        }
    }

    internal GameObject Build(string name, Material material)
    {
        var go = new GameObject(name);
        var mesh = new Mesh { name=name, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0,data);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static readonly Color rock = new(.21f,.20f,.19f), iron = new(.055f,.055f,.06f);
    static readonly Color fire = new(6,1.65f,.32f);
    // Position and relative gas pressure, shared with the geometry and lighting passes.
    internal static readonly Vector4[] Lamps = {
        new(-3.88f,3,.66f,.94f), new(5.24f,3,1.83f,.36f),
        new(-4.92f,3,6.6f,.15f), new(2.56f,3,5.94f,.72f)
    };
    void Block(Vector3 center, Vector3 size, Color c, float taper=1, int sides=4, float yaw=0)
    {
        var low = new Vector3[sides];
        var high = new Vector3[sides];
        float radius = .5f / Cos(PI/sides);
        for (int i=0;i<sides;i++)
        {
            float a = (i*2+1)*PI/sides;
            Vector3 offset = Quaternion.Euler(0,yaw,0)*new Vector3(size.x*Cos(a)*radius,0,size.z*Sin(a)*radius);
            low[i] = center + offset - Vector3.up*size.y*.5f;
            high[i] = center + offset*taper + Vector3.up*size.y*.5f;
        }
        float tag = c.r>1 ? -3 : c.r<.1f ? -5 : -2;
        Polygon(high,center,c,tag);
        Polygon(low,center,c,tag);
        for (int i=0;i<sides;i++)
        {
            int j=(i+1)%sides;
            Polygon(new[]{low[i],low[j],high[j],high[i]},center,c,tag);
        }
    }

    void Tower(Vector3 foot, float w, float h)
    {
        void Tier(float y,float width,float height, Color c,float taper=1,int n=4)
            => Block(foot+Vector3.up*(y+height*.5f),new Vector3(width,height,width),c,taper,n);
        Tier(-1,w,h+1,rock*.6f);
        Tier(h,w*1.13f,.35f,rock);
        Tier(h-.36f,w*1.06f,.13f,rock);
        Tier(h+.36f,w*1.08f,.26f,iron);
        Tier(h+.35f,w*.94f,w*1.65f,iron,.01f,8);
        for(int k=0;k<8;k++)
        {
            float a=(k+.5f)*PI/4;
            var rim=new Vector3(Cos(a),0,Sin(a))*w*.51f;
            Rib(foot+rim+Vector3.up*(h+.33f),foot+Vector3.up*(h+w*1.65f+.35f),.086f,.012f,rock);
        }
        Tier(h+w*1.65f,.11f,1.4f,iron,.1f);
        for(int i=0;i<4;i++)
        {
            var r=Quaternion.Euler(0,90*i,0);
            var corner=foot+r*new Vector3(.48f*w,0,.48f*w);
            Block(corner+Vector3.up*h*.5f,new Vector3(.48f,h+.6f,.48f),rock);
            Block(corner+Vector3.up*(h+1.45f),new Vector3(.56f,2.5f,.56f),iron,.02f);
            for(float y=2;y<h-1;y+=4)
            {
                Block(foot+Vector3.up*(y-1.4f),new Vector3(w+.18f,.18f,w+.18f),rock);
                for(int j=-1;j<=1;j++)
                {
                    Vector3 p=foot+r*new Vector3(j*w*.22f,y,w*.502f+.03f);
                    Color window=Random.value<.34f ? fire*Random.Range(.18f,.7f) : iron*.18f;
                    Block(p,new Vector3(.38f,1.8f,.08f),window,1,4,i*90);
                    Block(p+Vector3.up*1.18f,new Vector3(.38f,.56f,.08f),window,.01f,4,i*90);
                    Block(p,new Vector3(.045f,1.9f,.12f),iron);
                    Block(p+Vector3.up*.3f,new Vector3(.42f,.045f,.12f),iron,1,4,i*90);
                    foreach(int s in new[]{-1,1})
                    {
                        Vector3 post=p+r*new Vector3(.23f*s,0,.01f);
                        Rib(post-Vector3.up*.96f,post+Vector3.up*.89f,.065f,.063f,rock);
                        Rib(post+Vector3.up*.89f,p+Vector3.up*1.55f,.063f,.048f,rock);
                    }
                }
            }
        }
    }

    internal GameObject Construct(Material mat)
    {
        Random.InitState(482);
        Polygon(new Vector3[]{new(-10,0,-10),new(-10,0,10),new(10,0,10),new(10,0,-10)},
            Vector3.down,new Color(.23f,.23f,.24f),-4);
        for(int side=0;side<4;side++)
        {
            var rot=Quaternion.Euler(0,side*90,0);
            Cloister(rot);
            void Place(float x,float y,float w,float h,float depth,Color c,float taper=1,int count=4)
                => Block(rot*new Vector3(x,y,8),new(w,h,depth),c,taper,count,90*side);
            Place(0,.38f,16,.76f,.7f,rock);
            Place(0,.78f,16,.13f,.86f,rock*1.4f);
            Place(0,1.56f,16,.06f,.075f,iron);
            for(int k=-40;k<=40;k++)
            {
                float length=(k+side*7)%17==3 ? 1.01f : 1.12f+.026f*Sin(4.15f*k);
                Place(k*.2f,.79f+length*.5f,.029f,length,.029f,iron);
                Place(k*.2f,.79f+length,.064f,.06f,.064f,iron);
                Place(k*.2f,.9f+length,.075f,.19f,.075f,iron,.02f);
            }
            for(int k=-2;k<=2;k++)
            {
                Place(4*k,1,.65f,2,.65f,rock);
                Place(4*k,2,.83f,.16f,.83f,rock);
                Place(4*k,2.55f,.56f,.96f,.56f,rock,.04f);
                var foot=rot*new Vector3(k*6,0,Random.Range(14f,23f));
                float width=Random.Range(3f,5f);
                float height=side==0 && k==0 ? 4.1f : Random.Range(7f,16f);
                if(side==0 && k==1)
                {
                    foot.x=7.6f;
                    height=5.1f;
                    width=3.2f;
                }
                Tower(foot,width,height);
            }
            for(int k=-4;k<=4;k++)
            {
                var p=rot*new Vector3(k*6,0,Random.Range(28f,40f));
                float h=Random.Range(7f,24f);
                if(side==0 && k>=0 && k<=2) h=3+k;
                Block(p+Vector3.up*h*.5f,new(5,h,5),iron);
                float peak=4+3*Cos(k*3.6f+side);
                Block(p+Vector3.up*(h+peak*.5f),new(5,peak,5),iron,.06f,8);
                Block(p+Vector3.up*(h+peak),new(.18f,2,.18f),iron,.1f);
                Block(p+Vector3.up*h,new(5.46f,.45f,5.46f),rock);
            }
        }
        Shader.SetGlobalVectorArray("_Gas",Lamps);
        foreach (var source in Lamps)
        {
            Vector3 p=new(source.x,0,source.z);
            int first=vertices.Count;
            void Post(float y,float w,float h,Color c,float taper=1)
                => Block(p+Vector3.up*y,new(w,h,w),c,taper,8);
            Post(.25f,.6f,.5f,rock,.7f);
            Post(1.55f,.2f,2.4f,iron,.58f);
            foreach (float y in new[]{.52f,.7f,2.28f,2.48f}) Post(y,.27f,.08f,iron);
            Post(2.63f,.18f,.3f,iron,3);
            Post(3,.41f,.53f,fire,1.25f);
            Post(3.44f,.64f,.38f,iron,.13f);
            Post(3.74f,.12f,.32f,iron,.01f);
            for(int i=0;i<8;i++)
            {
                float a=(i+.5f)*PI/4;
                var dir=new Vector3(Cos(a),0,Sin(a));
                Rib(p+Vector3.up*2.74f+dir*.23f,p+Vector3.up*3.29f+dir*.295f,.019f,.024f,iron);
            }
            for(int j=first;j<vertices.Count;j++)
            {
                var d=vertices[j]-p;
                vertices[j]=p+new Vector3(.68f*d.x,d.y,.68f*d.z);
            }
            var lamp=new GameObject("Gaslight").AddComponent<BoxCollider>();
            lamp.transform.position=p+Vector3.up*1.5f;
            lamp.size=new(.38f,3,.38f);
        }
        Details();
        var world=Build("Cathedral close",mat);
        void Barrier(Vector3 pos,Vector3 size)
        {
            var collider=world.AddComponent<BoxCollider>();
            collider.center=pos;
            collider.size=size;
        }
        Barrier(new(0,-.2f,0),new(20,.4f,20));
        foreach(int sign in new[]{-1,1})
        {
            Barrier(new(8*sign,2,0),new(.86f,4,16));
            Barrier(new(0,2,8*sign),new(16,4,.86f));
        }
        return world;
    }
}
