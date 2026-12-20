using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Breakables
{
    // Only the wooden core stops a shot. A flame can graze an outer
    // spray, part the leaves and keep travelling towards a real target.
    // Index the visible bounds once, including leaning and scaled trees.
    sealed partial class CanopyCuts
    {
        sealed class Fringe
        {
            internal Part tree;
            internal MeshFilter display;
            internal Bounds bounds;
            internal int visit;
        }
        readonly Dictionary<Vector2Int,List<Fringe>> patches=new();
        // Share compact branch bounds between instances and the display
        // yard. Only a shot entering that species' canopy prepares them.
        const int Bundle=4*24;
        readonly Dictionary<Mesh,Bounds[]> sprays=new();
        int pass,exhibitCount;

        internal void IndexYard(List<Part> shown)
        {
            if(shown.Count==exhibitCount)return;
            Index(shown,exhibitCount);
            exhibitCount=shown.Count;
        }

        internal void Index(List<Part> parts,int first=0)
        {
            for(int i=first;i<parts.Count;i++)
            {
                var tree=parts[i];
                if(!tree.tree || !tree.leaves || tree.crown is not SphereCollider)continue;
                var display=tree.leaves.GetComponent<MeshFilter>();
                if(!display || !display.sharedMesh)continue;
                // Work even before the inactive gallery is first displayed.
                var b=display.sharedMesh.bounds;
                var matrix=display.transform.localToWorldMatrix;
                Vector3 Positive(Vector3 v)=>new(Abs(v.x),Abs(v.y),Abs(v.z));
                var extents=Positive(matrix.MultiplyVector(Vector3.right*b.extents.x))+
                            Positive(matrix.MultiplyVector(Vector3.up*b.extents.y))+
                            Positive(matrix.MultiplyVector(Vector3.forward*b.extents.z));
                var world=new Bounds(matrix.MultiplyPoint3x4(b.center),extents*2);
                var entry=new Fringe{tree=tree,display=display,bounds=world};
                var low=Patch(world.min);var high=Patch(world.max);
                for(int x=low.x;x<=high.x;x++)
                for(int z=low.y;z<=high.y;z++)
                {
                    var cell=new Vector2Int(x,z);
                    if(!patches.TryGetValue(cell,out var batch))patches.Add(cell,batch=new());
                    batch.Add(entry);
                }
            }
        }

        Bounds[] Group(Mesh source)
        {
            source.GetVertices(points);
            var result=new Bounds[(points.Count+Bundle-1)/Bundle];
            for(int i=0;i<result.Length;i++)
            {
                int k=i*Bundle;
                var box=new Bounds(points[k],Vector3.zero);
                int end=Min(k+Bundle,points.Count);
                while(++k<end)box.Encapsulate(points[k]);
                result[i]=box;
            }
            sprays.Add(source,result);
            return result;
        }

        // Surviving indices remain ordered. Test the folded leaf face
        // only if the path passes through its tight enclosing sphere.
        // Work lists are shared with Clip and retained between shots.
        int FirstLeaf(Fringe entry,Vector3 from,Vector3 travel,float radius,float thin,
            bool area,float inner,Vector3 direction,float cone,out Vector3 contact,out float range)
        {
            contact=default;range=0;
            var display=entry.display;
            var mesh=display.sharedMesh;
            if(mesh.GetIndexCount(0)==0)return -1;
            var t=display.transform;
            float scale=Max(.001f,t.lossyScale.x);
            var local=t.worldToLocalMatrix;
            var a=local.MultiplyPoint3x4(from);
            var delta=local.MultiplyVector(travel);
            float reach=radius/scale,inv=1/Max(.000001f,delta.sqrMagnitude);
            var sweep=new Bounds(a+delta*.5f,new Vector3(Abs(delta.x),Abs(delta.y),Abs(delta.z))+
                Vector3.one*(2*reach+.064f));
            if(!mesh.bounds.Intersects(sweep))return -1;
            var original=Source(mesh);
            bool prepared=!sprays.TryGetValue(original,out var groups);
            if(prepared)groups=Group(original);
            bool loaded=false;
            int touched=-1;
            float best=float.MaxValue,nearest=0;
            int j=0;
            for(int g=0;g<groups.Length;g++)
            {
                if(!groups[g].Intersects(sweep))continue;
                if(!loaded)
                {
                    if(!prepared)original.GetVertices(points);
                    if(mesh!=original)mesh.GetTriangles(before,0);
                    loaded=true;
                }
                int first=g*Bundle;
                int last=Min(first+Bundle,points.Count);
                if(mesh==original)
                {
                    for(int i=first;i<last;i+=4)Test(i);
                    continue;
                }
                while(j<before.Count && before[j]<first)j+=6;
                while(j<before.Count && before[j]<last)
                {
                    Test(before[j]);
                    j+=6;
                }
            }
            if(touched>=0)
            {
                contact=t.TransformPoint((points[touched]+points[touched+2])*.5f);
                range=nearest;
            }
            return touched;

            void Test(int i)
            {
                var p=points[i];var q=points[i+2];
                var mid=(p+q)*.5f;
                var rel=mid-a;
                float step=Clamp01(Vector3.Dot(rel,delta)*inv);
                float gap=(rel-delta*step).sqrMagnitude;
                if(area && gap>=best)return;
                float diagonal=Max((p-q).sqrMagnitude,(points[i+1]-points[i+3]).sqrMagnitude);
                if(gap>2*reach*reach+.5f*diagonal)return;
                var leaf=new AshSpray.Card(p,points[i+1],q,points[i+3]);
                if(!leaf.Touch(a,delta,inv,reach,out float distance))return;
                float score=area?gap:distance;
                if(score>=best)return;
                var world=t.TransformPoint(mid);
                var centre=from+travel*distance;
                var difference=world-centre;
                if(thin>=0 && Abs(difference.y)>thin+scale*.23f)return;
                if(area && (inner>0 && difference.sqrMagnitude<=inner*inner ||
                   cone>0 && Vector3.Dot(difference.normalized,direction)<cone))return;
                touched=i;best=score;nearest=distance;
            }
        }

        internal void Graze(Breakables owner,Vector3 from,Vector3 to,float radius,SpellLoad load,
            float thin=-1,bool area=false,float inner=-1,Vector3 direction=default,float cone=-1)
        {
            if(load.Against(SpellLoad.Material.Leaves)<9)return;
            pass++;
            var travel=to-from;
            var box=new Bounds((from+to)*.5f,new Vector3(Abs(travel.x),Abs(travel.y),Abs(travel.z))+Vector3.one*(radius*2));
            var low=Patch(box.min);var high=Patch(box.max);
            int emitted=0;
            for(int x=low.x;x<=high.x;x++)
            for(int z=low.y;z<=high.y;z++)
            {
                if(!patches.TryGetValue(new(x,z),out var batch))continue;
                foreach(var entry in batch)
                {
                    if(entry.visit==pass)continue;
                    entry.visit=pass;
                    if(!entry.bounds.Intersects(box))continue;
                    var tree=entry.tree;
                    if(!tree.obj.activeInHierarchy)continue;
                    // A direct crown contact already has a full-strength
                    // cut and one instance of wood damage in Focus.
                    if(area && owner.treeContacts.TryGetValue(tree,out int j) &&
                        owner.pulse[j].col==tree.crown)continue;
                    var touch=FirstLeaf(entry,from,travel,radius,thin,area,inner,direction,cone,
                        out var point,out float step);
                    if(touch<0)continue;
                    var start=from+travel*step;
                    var offset=point-start;
                    float depth=offset.magnitude;
                    if(depth>.048f && Physics.Raycast(start,offset/depth,out var hit,depth-.024f,Solids,Ignore) &&
                        hit.collider!=tree.shape && hit.collider!=tree.crown)continue;
                    var packet=area?load.At(depth/Max(radius,.001f)):load;
                    if(packet.Against(SpellLoad.Material.Leaves)<9)continue;
                    Clip(tree,point,packet,touch);
                    if(emitted++>=4)continue;
                    var pushed=(area?offset:travel).normalized*Min(12,packet.energy*.11f);
                    owner.Shed(point,pushed,tree.obj.transform.lossyScale.x,packet.Burning);
                    if(emitted==1)owner.reactions?.audio?.Play(WorldAudio.Cue.Rustle,point,.39f,.93f);
                }
            }
        }
    }
}
