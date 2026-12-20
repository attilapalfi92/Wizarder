using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static CreatureArt.Species;

// Only opaque surfaces close to the supporting floor receive contact
// shade. Dynamic depth keeps it on rubble, treads and the edges of holes
// without attaching a decal renderer to every creature or every foot.
internal sealed class Underfoot
{
    readonly List<Hunt.Mob> near=new(48);
    readonly List<Vector3> positions=new(640);
    readonly List<Vector4> anchors=new(640),axes=new(640);
    readonly List<Vector2> weights=new(640);
    readonly List<int> triangles=new(2880);
    readonly Mesh mesh=new(){name="Contact shadows"};
    internal readonly MeshRenderer renderer;
    internal int Bodies{get;private set;}
    internal int Pads=>positions.Count/8-Bodies;
    internal Underfoot()
    {
        var root=new GameObject("Underfoot"){layer=12};
        mesh.MarkDynamic();
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        renderer=root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=new Material(Resources.Load<Shader>("Underfoot"));
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        renderer.enabled=false;
    }
    internal void Consider(Hunt.Mob m,float d)
    {
        if(d<66*66)near.Add(m);
    }
    internal void Clear()
    {
        near.Clear();
        positions.Clear();anchors.Clear();axes.Clear();weights.Clear();triangles.Clear();
        Bodies=0;
        renderer.enabled=false;
    }
    internal void Flush(Vector3 player)
    {
        positions.Clear();anchors.Clear();axes.Clear();weights.Clear();triangles.Clear();
        Bodies=0;
        foreach(var m in near)
        {
            if(!m.Alive || !m.root.gameObject.activeSelf)continue;
            var at=m.root.position;
            float distance=(at-player).magnitude;
            float fade=SmoothStep(0,1,InverseLerp(66,40,distance));
            float floor=m.flight==null?m.footing:Marches.Height(at.x,at.z);
            float air=Max(0,at.y-floor);
            if(fade<=0 || air>=3.35f)continue;
            var f=m.root.forward;
            f.y=0;f.Normalize();
            var size=m.data.Size;
            float width=(m.data.Radius*1.72f+.159f)*size+.32f*air;
            float length=width*(m.species switch
            {
                Jackal or Ram or Hart or Tusk or Maw=>1.46f,
                Weaver or Scourge=>.94f,
                _=>1.04f
            });
            float amount=.42f*fade*InverseLerp(3.35f,.05f,air)/(1+air*.66f);
            at.y=floor;
            Patch(at,f,width,length,Min(.54f,.36f*width+.115f),amount);
            Bodies++;
            if(!m.distant && m.motion!=null && air<.065f && !m.Airborne)
                m.motion.ShadeFeet(this,f,size,InverseLerp(22,14,distance));
        }
        near.Clear();
        renderer.enabled=Bodies!=0;
        if(Bodies==0)return;
        mesh.Clear();
        mesh.SetVertices(positions);mesh.SetUVs(0,anchors);mesh.SetUVs(1,axes);
        mesh.SetUVs(2,weights);
        mesh.SetTriangles(triangles,0);
    }
    // Values in UV0 and UV1 are constant over a box. Transmit the
    // rotation and scale once per vertex, never per renderer.
    internal void Patch(Vector3 p,Vector3 front,float rx,float rz,float height,float weight)
    {
        int start=positions.Count;
        var origin=new Vector4(p.x,p.y,p.z,1/height);
        var right=new Vector3(front.z,0,-front.x);
        var inverse=new Vector4(right.x/rx,right.z/rx,front.x/rz,front.z/rz);
        for(int j=0;j<8;j++)
        {
            positions.Add(p+right*((j&1)==0?-rx:rx)+front*((j&4)==0?-rz:rz)+Vector3.up*((j&2)==0?-height:height));
            anchors.Add(origin);axes.Add(inverse);weights.Add(new Vector2(weight,0));
        }
        void Side(int a,int b,int c,int d)
        {
            triangles.Add(start+a);triangles.Add(start+b);triangles.Add(start+c);
            triangles.Add(start+c);triangles.Add(start+b);triangles.Add(start+d);
        }
        Side(0,2,1,3);Side(4,5,6,7);Side(0,1,4,5);
        Side(2,6,3,7);Side(0,4,2,6);Side(1,3,5,7);
    }
}
