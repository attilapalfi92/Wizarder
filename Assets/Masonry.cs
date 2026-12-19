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

    internal Mesh Geometry(string name)
    {
        var mesh = new Mesh { name=name, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0,data);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        return mesh;
    }
    internal GameObject Build(string name, Material material)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = Geometry(name);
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
    internal void Block(Vector3 center, Vector3 size, Color c, float taper=1, int sides=4, float yaw=0)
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

    internal IEnumerable<string> Construct(Material mat,Breakables props)
    {
        Random.InitState(482);
        for(int side=0;side<4;side++)
        {
            var rot=Quaternion.Euler(0,side*90,0);
            if(side!=2)
            {
                var arcade=new Masonry();
                arcade.Cloister(rot);
                props.buildings.Register(arcade.Build("Cloister",mat),9);
            }
            foreach(int sign in new[]{-1,1})
            for(int bay=0;bay<(side==2?3:4);bay++)
            {
                var rail=new Masonry();
                rail.Railing(rot,side==2,sign,bay);
                props.buildings.Register(rail.Build("Court railing",mat),2);
            }
            for(int k=-4;k<=4 && side!=2;k++)
            {
                if((side==1 || side==3) && (side==1?k:-k)>1) continue;
                var p=rot*new Vector3(k*6,0,Random.Range(28f,40f));
                float h=Random.Range(7f,24f);
                if(side==0 && Abs(k)<=2) h=4+k;
                var stack=new Masonry();
                stack.Block(p+Vector3.up*h*.5f,new(5,h,5),iron);
                float peak=4+3*Cos(k*3.6f+side);
                stack.Block(p+Vector3.up*(h+peak*.5f),new(5,peak,5),iron,.06f,8);
                stack.Block(p+Vector3.up*(h+peak),new(.18f,2,.18f),iron,.1f);
                stack.Block(p+Vector3.up*h,new(5.46f,.45f,5.46f),rock);
                props.buildings.Register(stack.Build("Watchtower",mat),7);
            }
        }
        for(int i=0;i<Lamps.Length;i++) new Masonry().Gaslight(mat,props,i);
        foreach(var region in Relics(mat,props).Populate())yield return region;
        var world=new GameObject("Cathedral close");
        void Barrier(Vector3 pos,Vector3 size)
        {
            var collider=world.AddComponent<BoxCollider>();
            collider.center=pos;
            collider.size=size;
        }
        // Continue the foundation under the surrounding abbeys and
        // watchtowers, up to the edge of the landscape at z = -8.
        Barrier(new(0,-.38f,26),new(104,.4f,68));
    }
}
