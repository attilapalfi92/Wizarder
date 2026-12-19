using UnityEngine;
using static UnityEngine.Mathf;

// A fixed ring of little terrain-conforming patches. The active shoe has
// already gone through the gait and foot placement pass before each stamp.
internal sealed class Trackways
{
    const int Limit=36,Width=3,Length=5,Stride=Width*Length;
    readonly Vector3[] vertices=new Vector3[Limit*Stride];
    readonly Vector4[] samples=new Vector4[Limit*Stride];
    readonly Mesh mesh=new(){name="Bootprints"};
    readonly MeshRenderer drawing;
    int next;
    Vector3 last;

    internal Trackways(Transform parent)
    {
        var go=new GameObject("Snow and sand bootprints"){layer=10};
        go.transform.SetParent(parent,false);
        mesh.MarkDynamic();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,samples);
        var tris=new int[Limit*(Width-1)*(Length-1)*6];
        int index=0;
        for(int i=0;i<Limit;i++)
        for(int y=0;y<Length-1;y++)
        for(int x=0;x<Width-1;x++)
        {
            int n=i*Stride+y*Width+x;
            tris[index++]=n;tris[index++]=n+Width;tris[index++]=n+Width+1;
            tris[index++]=n;tris[index++]=n+Width+1;tris[index++]=n+1;
        }
        mesh.SetTriangles(tris,0);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        drawing=go.AddComponent<MeshRenderer>();
        drawing.sharedMaterial=new Material(Resources.Load<Shader>("Tracks"));
        drawing.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Clear();
    }
    internal void Clear()
    {
        drawing.enabled=false;
        next=0;
        for(int i=0;i<samples.Length;i++)samples[i].z=-30;
    }
    internal void Stamp(Vector3 at,Vector3 forward,bool snow,bool right)
    {
        if(Abs(at.y-Marches.Height(at.x,at.z))>.24f)return;
        float distance=(last-at).sqrMagnitude;
        if(drawing.enabled && distance<.13f*.13f)return;
        if(!drawing.enabled || distance>144)
        {
            Clear();
            System.Array.Fill(vertices,at);
        }
        last=at;
        forward.y=0;forward.Normalize();
        var lateral=Vector3.Cross(Vector3.up,forward);
        for(int y=0;y<Length;y++)
        for(int x=0;x<Width;x++)
        {
            int n=next*Stride+y*Width+x;
            float u=2f*x/(Width-1)-1,v=2f*y/(Length-1)-1;
            var p=at+lateral*(u*.106f)+forward*(v*.21f);
            p.y=Marches.Height(p.x,p.z)+.0058f;
            vertices[n]=p;
            samples[n]=new(right?-u:u,v,Time.time,snow?1:0);
        }
        next=(next+1)%Limit;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,samples);
        mesh.RecalculateBounds();
        drawing.enabled=true;
    }
}
