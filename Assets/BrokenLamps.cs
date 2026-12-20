using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Kind=LanternGlass.Kind;

// A section can carry several lights in one additive draw. Keep the
// original untouched until a breach reaches one of the physical sockets.
// The same cutter planes that displaced the masonry decide which lights
// survive, even on a rotated arch or the miniature in the review yard.
internal sealed partial class Structures
{
    readonly Plane[] lampPlanes=new Plane[10];
    readonly Dictionary<MeshFilter,LampCluster> lamps=new();
    readonly List<int> lampIndices=new();
    readonly List<Color> lampPaint=new();
    readonly List<Vector2> lampTags=new();

    // Loose enamel keeps its hue and becomes ordinary reflective glass.
    // Change the material tags of the detached mesh only. The original
    // fixture and the other sockets in that draw remain untouched.
    void CoolGlass(Section section,Mesh mesh)
    {
        if(mesh==section.original || section.obj.transform.childCount==0 ||
           !section.obj.transform.Find("Lamplight"))return;
        var shader=section.obj.GetComponent<MeshRenderer>().sharedMaterial.shader.name;
        bool alpha=shader is "Wizarder/KilnStone" or "Wizarder/Heartwood";
        bool panes=shader is "Wizarder/Close" or "Wizarder/EastreachStone";
        if(!alpha && !panes && shader!="Wizarder/Abbey")return;
        mesh.GetColors(lampPaint);
        if(panes)mesh.GetUVs(0,lampTags);
        bool changed=false;
        for(int i=0;i<lampPaint.Count;i++)
        {
            var c=lampPaint[i];
            bool lens=panes && i<lampTags.Count && Abs(lampTags[i].x+3)<.13f;
            if(!(lens || (alpha?c.a<.35f:c.r>1.01f)))continue;
            c*=.24f/Max(.85f,c.maxColorComponent);
            c.a=alpha?.61f:1;
            lampPaint[i]=c;
            if(lens)lampTags[i]=new(-5,lampTags[i].y);
            changed=true;
        }
        if(!changed)return;
        mesh.SetColors(lampPaint);
        if(panes && lampTags.Count>0)mesh.SetUVs(0,lampTags);
    }

    void CutLamps(Section section,int faces)
    {
        var root=section.obj.transform;
        for(int i=0;i<root.childCount;i++)
        {
            var child=root.GetChild(i);
            if(child.name!="Lamplight" || !child.TryGetComponent<MeshFilter>(out var f))continue;
            if(!lamps.TryGetValue(f,out var cluster))lamps.Add(f,cluster=new(f,root));
            cluster.Cut(lampPlanes,faces,lampIndices);
        }
    }
    void RestoreLamps()
    {
        foreach(var c in lamps.Values)c.Reset();
        lamps.Clear();
    }

    sealed class LampCluster
    {
        readonly MeshFilter display;
        readonly Mesh original;
        readonly int[] indices;
        readonly Vector3[] roots;
        readonly Kind[] kinds;
        readonly bool[] gone;
        readonly SignalEcho signal;
        readonly KilnLight kiln;
        Mesh altered;
        bool cutSignal;

        internal LampCluster(MeshFilter display,Transform section)
        {
            this.display=display;
            signal=section.GetComponent<SignalEcho>();
            kiln=section.GetComponent<KilnLight>();
            original=display.sharedMesh;
            indices=original.triangles;
            var p=original.vertices;
            var colour=original.colors;
            var uv=new List<Vector4>();
            original.GetUVs(0,uv);
            roots=new Vector3[p.Length/4];
            gone=new bool[roots.Length];
            kinds=new Kind[roots.Length];
            float rise=1/Max(.001f,section.lossyScale.y);
            var local=section.worldToLocalMatrix*display.transform.localToWorldMatrix;
            for(int i=0;i<roots.Length;i++)
            {
                int j=i*4;
                kinds[i]=(Kind)RoundToInt(colour[j].a);
                roots[i]=local.MultiplyPoint3x4(p[j]);
                if(kinds[i]==Kind.Brazier)roots[i].y-=uv[j].w*rise*.87f;
            }
            // Cinders rise from a tongue of flame. A tall shaft of light
            // starts at the lens below it. Keep these pairs together.
            for(int i=0;i<roots.Length;i++)
            {
                bool spark=kinds[i]==Kind.Cinder;
                if(!spark && (!(kinds[i] is Kind.Lens or Kind.Signal) || uv[i*4].w<uv[i*4].z*10))continue;
                float best=spark?.56f:.081f;
                int nearest=-1;
                for(int k=0;k<roots.Length;k++)
                {
                    if(k==i || kinds[k]!=(spark?Kind.Brazier:kinds[i]))continue;
                    var d=roots[i]-roots[k];
                    if(d.y<0 || spark && d.y>3)continue;
                    float gap=d.x*d.x+d.z*d.z;
                    if(gap>=best)continue;
                    best=gap;nearest=k;
                }
                if(nearest>=0)roots[i]=roots[nearest];
            }
        }

        internal void Cut(Plane[] planes,int count,List<int> live)
        {
            bool changed=false;
            for(int i=0;i<roots.Length;i++)
            {
                if(gone[i] || kinds[i]==Kind.Moth)continue;
                bool inside=true;
                for(int k=0;k<count;k++)
                    if(planes[k].GetDistanceToPoint(roots[i])>.114f){inside=false;break;}
                if(!inside)continue;
                changed=gone[i]=true;
                if(signal && signal.enabled && kinds[i]==Kind.Signal && signal.AtBell(roots[i]))
                {
                    // The school remains saved. Only this damaged roof's
                    // echo and its projected light stop until reconstruction.
                    signal.enabled=false;
                    cutSignal=true;
                }
            }
            if(!changed)return;
            if(!altered)
            {
                altered=Object.Instantiate(original);
                altered.name=original.name;
                display.sharedMesh=altered;
            }
            live.Clear();
            for(int i=0;i<gone.Length;i++)
                if(!gone[i])for(int j=i*6;j<i*6+6;j++)live.Add(indices[j]);
            altered.SetTriangles(live,0,false);
            if(kiln)kiln.Damaged(roots,gone);
        }
        internal void Reset()
        {
            if(!altered)return;
            if(display)display.sharedMesh=original;
            Object.Destroy(altered);
            if(cutSignal && signal)signal.enabled=true;
            if(kiln)kiln.Rebuild();
        }
    }
}
