using System.Collections.Generic;
using UnityEngine;

// Soft quads share one additive draw call, including sparks and the sweeping edge.
internal sealed class Veil
{
    readonly Mesh mesh = new Mesh();
    readonly List<Vector3> points = new();
    readonly List<Color> colors = new();
    readonly List<Vector2> uv = new();
    readonly List<int> triangles = new();
    readonly Vector3[] sparks = new Vector3[110];
    readonly Vector3[] motes = new Vector3[210];
    readonly AudioClip swish, crack;
    readonly AudioSource speaker;
    readonly Transform view;
    Vector3 center, right, forward;
    float start=-10;
    bool hit;
    static readonly Color ice=new(.42f,2.1f,4.5f);

    internal Veil(Transform camera)
    {
        view=camera;
        var fx=new GameObject("Mist and veil");
        fx.AddComponent<MeshFilter>().sharedMesh=mesh;
        fx.AddComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Radiance"));
        mesh.MarkDynamic();
        for(int i=0;i<motes.Length;i++)
            motes[i]=new Vector3(Random.Range(-9f,9f),Random.Range(0f,7f),Random.Range(-9f,9f));
        speaker=camera.gameObject.AddComponent<AudioSource>();
        swish=Sound(false);
        crack=Sound(true);
    }

    static AudioClip Sound(bool impact)
    {
        var samples=new float[48000];
        float low=0;
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/48000f;
            float noise=Random.Range(-1f,1f);
            low=Mathf.Lerp(low,noise,.29f);
            float wave=impact
                ? (.46f*Mathf.Sin(6.283f*t*(51+63*Mathf.Exp(-24*t)))+low)*Mathf.Exp(-9*t)
                : (.4f*noise+low)*Mathf.Exp(-140*(t-.086f)*(t-.086f))+
                  .19f*Mathf.Sin(6.283f*t*(1100+550*Mathf.Exp(-24*t)))*Mathf.Exp(-5*t);
            samples[i]=wave*Mathf.Clamp01(t*500)*.6f;
        }
        var clip=AudioClip.Create(impact?"Fracture":"Sweep",samples.Length,1,48000,false);
        clip.SetData(samples,0);
        return clip;
    }

    internal void Clear()
    {
        start=-10;
        speaker.Stop();
    }

    internal void Sweep(Vector3 point, bool connected)
    {
        start=Time.time;
        center=point;
        right=view.right;
        forward=Vector3.Cross(right,Vector3.up);
        hit=connected;
        speaker.PlayOneShot(swish);
        if(hit) speaker.PlayOneShot(crack);
        for(int i=0;i<sparks.Length;i++)
            sparks[i]=Random.insideUnitSphere*4+right*Random.Range(-6f,6f);
    }

    void Quad(Vector3 p, Vector3 x, Vector3 y, Color c)
    {
        int k=points.Count;
        points.Add(p-x-y); points.Add(p+x-y); points.Add(p+x+y); points.Add(p-x+y);
        for(int i=0;i<4;i++) colors.Add(c);
        uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
        triangles.Add(k); triangles.Add(k+1); triangles.Add(k+2);
        triangles.Add(k); triangles.Add(k+2); triangles.Add(k+3);
    }

    internal void Draw()
    {
        points.Clear(); colors.Clear(); uv.Clear(); triangles.Clear();
        Vector3 x=view.right, y=view.up;
        float time=Time.time;
        foreach(var source in Masonry.Lamps)
        {
            Vector3 p=source;
            var front=p+(view.position-p).normalized*.265f;
            Quad(front,x*1.62f,y*1.62f,new Color(.35f,.162f,.054f)*source.w);
            Quad(front,x*.86f,y*.04f,new Color(.51f,.28f,.122f)*source.w);
        }
        foreach(var m in motes)
        {
            var p=m+new Vector3(.47f*Mathf.Sin(time*.45f+m.z),.32f*Mathf.Cos(time*.6f+m.x),0);
            Quad(p,x*.024f,y*.038f,new Color(.7f,.84f,1)*(.6f+.45f*Mathf.Sin(m.y*14+time)));
        }
        float t=time-start;
        float power=Mathf.Exp(-7*t);
        Shader.SetGlobalVector("_Slice",new Vector4(center.x,center.y,center.z,t<1?power:0));
        if(t<.85f)
        {
            Vector3 edge=center-forward*.17f;
            Quad(edge,right*7,y*.093f,ice*power*5);
            Quad(edge,right*6,y*.68f,ice*power*.74f);
            Quad(edge+right*Mathf.Clamp(t*42-2,-3,4),right*1.4f,y*.29f,Color.white*power*11);
            for(int i=-30;i<=30;i++)
            {
                float u=i*.153f;
                Vector3 p=edge+right*u+forward*(t*11-1.65f-u*u*.115f);
                Quad(p,(right-forward*u*.23f)*.45f,y*.098f,ice*power*1.8f);
            }
            if(hit)
            {
                foreach(var v in sparks)
                {
                    Vector3 p=edge+v*t+Vector3.down*5*t*t;
                    Quad(p,(v-Vector3.up*10*t)*.027f+x*.012f,y*.027f,ice*(1-t/.85f)*1.7f);
                }
            }
        }
        mesh.Clear();
        mesh.SetVertices(points); mesh.SetUVs(0,uv); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
    }
}
