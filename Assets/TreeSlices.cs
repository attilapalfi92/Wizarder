using System.Collections.Generic;
using UnityEngine;

// Partition triangles once, without introducing any seam or changing the UVs.
// Horizontal spells then clip just the intersected bands in managed code.
// Uncut portions are copied as whole meshes by Unity.
internal static partial class MeshCut
{
    internal sealed class TreeSlices
    {
        readonly List<Mesh> bands=new();
        readonly List<CombineInstance> bottom=new(),top=new();
        internal readonly Mesh distant,crown;

        internal TreeSlices(Mesh trunk,Mesh whole,float crownHeight)
        {
            var src=new Scratch();src.Load(trunk);
            var buckets=new List<int>[24];
            for(int i=0;i<src.tris.Count;i+=3)
            {
                float y=src.p[src.tris[i]].y;
                int j=Mathf.Clamp(Mathf.FloorToInt(y*4),0,buckets.Length-1);
                (buckets[j]??=new()).Add(i);
            }
            foreach(var bucket in buckets)
            {
                if(bucket==null)continue;
                var half=src.lower;
                half.Reset(src.p.Count);
                foreach(int i in bucket)
                    half.Triangle(half.Copy(src,src.tris[i]),half.Copy(src,src.tris[i+1]),half.Copy(src,src.tris[i+2]));
                bands.Add(half.Finish());
            }
            // Weld twigs once for the distant silhouette. Its upper branches
            // also provide a shared collision mesh with gaps between limbs.
            src.Load(whole);
            var points=new Dictionary<Vector3Int,int>();
            var lod=src.lower;
            var joints=new List<Vector3>();
            var limbs=new List<int>();
            int Index(int i)
            {
                var key=Vector3Int.RoundToInt(src.p[i]*4);
                if(!points.TryGetValue(key,out int index))
                {
                    points[key]=index=lod.Add(src.Read(i));
                    joints.Add(src.p[i]);
                }
                return index;
            }
            for(int i=0;i<src.tris.Count;i+=3)
            {
                int a=Index(src.tris[i]),b=Index(src.tris[i+1]),c=Index(src.tris[i+2]);
                if(a==b || a==c || b==c)continue;
                lod.Triangle(a,b,c);
                if(joints[a].y<=crownHeight || joints[b].y<=crownHeight || joints[c].y<=crownHeight)continue;
                limbs.Add(a);limbs.Add(b);limbs.Add(c);
            }
            distant=lod.Finish();
            // This compact fork network also supplies textured, physical
            // branches if a second impact shatters a detached canopy.
            crown=Object.Instantiate(distant);
            crown.name="Winter branches";
            crown.SetTriangles(limbs,0);
        }

        static Mesh Join(List<CombineInstance> list)
        {
            if(list.Count==0)return null;
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(list.ToArray(),true,false);
            return mesh;
        }

        internal (Mesh,Mesh) Cut(Plane plane)
        {
            bottom.Clear();top.Clear();
            var cross=new List<CombineInstance>(2);
            foreach(var band in bands)
            {
                var b=band.bounds;
                var list=plane.GetDistanceToPoint(b.max)<=0?bottom:
                         plane.GetDistanceToPoint(b.min)>0?top:cross;
                list.Add(new CombineInstance{mesh=band});
            }
            if(cross.Count==0)return (Join(bottom),Join(top));
            var slice=cross.Count==1?cross[0].mesh:Join(cross);
            var (low,high)=Divide(slice,plane);
            if(cross.Count>1)Object.Destroy(slice);
            if(low)bottom.Add(new CombineInstance{mesh=low});
            if(high)top.Add(new CombineInstance{mesh=high});
            var result=(Join(bottom),Join(top));
            if(low)Object.Destroy(low);
            if(high)Object.Destroy(high);
            return result;
        }
    }
}
