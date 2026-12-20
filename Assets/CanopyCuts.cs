using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;

// A tree keeps sharing its original meshes until a spell reaches its
// crown. Work only on the struck tree, with no travelling scene scan.
internal sealed partial class Breakables
{
    readonly CanopyCuts boughs=new();
    internal int PrunedViews=>boughs.Edits;

    // A palm frond can have dozens of independent strips. Give every
    // strip in one frond the same position in both levels of detail.
    internal void Fronds(Mesh near,Mesh far,List<(int near,int far,Vector3 anchor)> fronds)=>
        boughs.Fronds(near,far,fronds);

    sealed partial class CanopyCuts
    {
        readonly Dictionary<Mesh,Vector3[]> palms=new();
        readonly Dictionary<Mesh,(MeshFilter owner,Mesh original)> changes=new();
        internal int Edits=>changes.Count;
        readonly List<Vector3> points=new();
        readonly List<int> before=new();
        readonly List<int> after=new();

        internal void Fronds(Mesh near,Mesh far,List<(int near,int far,Vector3 anchor)> fronds)
        {
            if(palms.ContainsKey(near))return;
            var high=new Vector3[near.vertexCount/4];
            var low=new Vector3[far.vertexCount/4];
            int a=0,b=0;
            foreach(var (na,nb,p) in fronds)
            {
                while(a<na)high[a++]=p;
                while(b<nb)low[b++]=p;
            }
            palms.Add(near,high);
            palms.Add(far,low);
        }

        // Look up the intact layout even after the first hit. A falling
        // branch inherits the cut mesh from its stationary predecessor.
        Mesh Source(Mesh mesh)=>changes.TryGetValue(mesh,out var item)?item.original:mesh;

        static Vector3 Centre(List<Vector3> p,int i)=>
            (p[i]+p[i+1])*.18f+(p[i+2]+p[i+3])*.32f;

        bool Clip(MeshFilter display,ref Vector3 at,float reach,bool distant,out float fraction,int touched=-1)
        {
            fraction=1;
            var mesh=display.sharedMesh;
            if(!mesh || mesh.GetIndexCount(0)==0)return false;
            var source=Source(mesh);
            mesh.GetTriangles(before,0);
            if(before.Count%6!=0)return false;
            source.GetVertices(points);
            palms.TryGetValue(source,out var fronds);
            // The two tall crossing cards of distant trunks start below
            // the soil. Keep those load-bearing silhouettes intact.
            Vector3 At(int i)=>fronds!=null?fronds[i/4]:Centre(points,i);
            if(touched>=0)at=At(touched);
            else if(!distant)
            {
                // The broad contact sphere can lie a little above a fir's
                // taper or inside an ash. Start at the closest real spray.
                float best=float.MaxValue;
                var nearest=at;
                for(int k=0;k<before.Count;k+=6)
                {
                    var p=At(before[k]);
                    float d=(p-at).sqrMagnitude;
                    if(d>=best)continue;
                    best=d;nearest=p;
                }
                at=nearest;
            }
            after.Clear();
            for(int k=0;k<before.Count;k+=6)
            {
                int i=before[k];
                bool trunk=distant && points[i].y+points[i+1].y<0;
                if(!trunk && (At(i)-at).sqrMagnitude<=reach*reach)continue;
                for(int j=k;j<k+6;j++)after.Add(before[j]);
            }
            if(after.Count==before.Count)return false;
            if(mesh==source)
            {
                mesh=Object.Instantiate(source);
                mesh.name="Parted "+source.name;
                changes.Add(mesh,(display,source));
                display.sharedMesh=mesh;
            }
            // Keep the pre-impact bounds for stable culling and LOD
            // thresholds. The same indices feed depth and shadow casting.
            mesh.SetTriangles(after,0,false);
            fraction=(float)after.Count/source.GetIndexCount(0);
            return true;
        }

        internal Vector3 Clip(Part part,Vector3 hit,SpellLoad load,int touched=-1)
        {
            float force=load.Against(SpellLoad.Material.Leaves);
            if(force<9 || part.ashSize<=0 || !part.leaves ||
                !part.leaves.TryGetComponent<MeshFilter>(out var near))return hit;
            var at=near.transform.InverseTransformPoint(hit);
            float edge=load.Burning?1.16f:load.spell is Shear or Blade or Razor or Funnel?.97f:.73f;
            float reach=part.ashSize*(edge+1.19f*Clamp01(force/98));
            // A skim at a branch tip shears a narrower tuft than a
            // direct strike against the load-bearing crown.
            if(touched>=0)reach*=.69f;
            if(!Clip(near,ref at,reach,false,out float fraction,touched))return hit;
            if(part.original)
            {
                Marches.daylight?.Thin(part,fraction);
                if(part.obj.TryGetComponent<LODGroup>(out var lod))
                {
                    var levels=lod.GetLODs();
                    for(int i=1;i<levels.Length;i++)
                        foreach(var r in levels[i].renderers)
                            if(r && r.gameObject!=part.obj && r.gameObject!=part.leaves &&
                                r.TryGetComponent<MeshFilter>(out var far))Clip(far,ref at,reach,true,out _);
                }
            }
            return near.transform.TransformPoint(at);
        }

        internal void Restore()
        {
            foreach(var pair in changes)
            {
                var (display,original)=pair.Value;
                if(display)display.sharedMesh=original;
                Object.Destroy(pair.Key);
            }
            changes.Clear();
        }
    }
}
