using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Surface=SpellLoad.Material;

public sealed partial class Courtyard
{
    // Exercise complete failure of tall, tilted members. A repeating
    // proxy mesh would introduce foreign vertices and lose most of
    // the lower volume, even if its collision body looked plausible.
    IEnumerator CheckCourses(Vector3 site,System.Action<bool,string> check)
    {
        var world=props.buildings;
        var members=new List<Structures.Section>();
        var fragments=new List<(Rigidbody body,float y)>();
        var types=new[]{Surface.Stone,Surface.Rock,Surface.Stone,Surface.Wood,
            Surface.Iron,Surface.Ice,Surface.Glass};
        var slopes=new HashSet<int>();
        var root=new GameObject("Courses under load");
        var timer=new System.Diagnostics.Stopwatch();
        float peak=0;
        for(int i=0;i<types.Length;i++)
        {
            var material=types[i];
            bool masonry=material is Surface.Stone or Surface.Rock;
            var section=new Masonry();
            section.Block(Vector3.up*2.26f,new(2.41f,4.52f,1.36f),new(.59f,.34f,.15f),.817f,7);
            var go=section.Build($"Assay pier {i}",stone);
            var t=go.transform;
            t.SetParent(root.transform);
            t.SetPositionAndRotation(site+Vector3.right*(7*i),
                Quaternion.Euler(0,17-3*i,masonry?0:i%2==0?22:-33));
            t.localScale=new(.83f,1.24f,.91f);
            var s=world.Register(go,2,material:material);
            members.Add(s);
            Physics.SyncTransforms();
            var ray=new Ray(t.TransformPoint(0,2.18f,-2.81f),t.forward);
            bool Cast(SpellLoad load)=>Physics.Raycast(ray,out var p,4,1<<11,QueryTriggerInteraction.Ignore) &&
                p.collider==s.collider && props.Focus(p.collider,p.point,ray.direction,load);
            bool resisted=Cast(new(Grimoire.Spring,5)) && s.damage==0 && s.wear>0 && s.collider.sharedMesh==s.original;
            timer.Restart();
            bool failed=Cast(new(Grimoire.Meteor,SpellDamage.Meteor)) && s.Broken && !go.activeSelf;
            timer.Stop();
            peak=Max(peak,(float)timer.Elapsed.TotalMilliseconds);
            Physics.SyncTransforms();

            float original=SolidVolume(s.original,out _);
            float retained=0,closure=0,low=float.PositiveInfinity;
            bool valid=true;
            int count=0;
            foreach(var hit in Physics.OverlapSphere(t.TransformPoint(0,2.26f,0),4))
            {
                if(hit.name!="Fallen "+go.name || !world.IsLoose(hit))continue;
                var body=hit.attachedRigidbody;
                var mesh=hit.GetComponent<MeshFilter>().sharedMesh;
                var box=mesh.bounds;
                float volume=SolidVolume(mesh,out var residual);
                closure=Max(closure,residual);
                retained+=volume;
                valid&=body && !body.isKinematic && mesh!=s.original && volume>.0001f &&
                    hit.GetComponent<MeshRenderer>().sharedMaterial==stone;
                // A cut cap can be new. All inherited vertices must
                // still be within the envelope of the tapered original.
                foreach(var p in mesh.vertices)
                    valid&=s.original.bounds.SqrDistance(p)<.00001f;
                if(masonry && box.max.y<.81f)
                {
                    low=box.size.y;
                    slopes.Add(RoundToInt(low*10000));
                }
                if(body)fragments.Add((body,body.worldCenterOfMass.y));
                count++;
            }
            float ratio=retained/original;
            bool volumeOK=masonry?ratio>.24f && ratio<.79f && low is >.09f and <.63f:Abs(1-ratio)<.0001f;
            check(resisted && failed && valid && count==2 && volumeOK && closure<.002f,
                $"{material} course {i} keeps {ratio:P2} of {original:F2} m³ in {count} true fragments, closure {closure:F5}");
        }
        check(slopes.Count==3,$"three distinct chipped stone feet, peak {peak:F2} ms per failure");
        yield return new WaitForSeconds(.31f);
        Physics.SyncTransforms();
        int moved=0;
        foreach(var (body,y) in fragments)
            if(body && body.gameObject.activeSelf && y-body.worldCenterOfMass.y>.11f)moved++;
        check(moved==types.Length*2,$"{moved}/{fragments.Count} bodies descend from their original pose");
        ResetCourt();
        check(members.TrueForAll(s=>s.obj.activeSelf && s.damage==0 && s.wear==0 && s.collider.sharedMesh==s.original)
            && fragments.TrueForAll(f=>!f.body || !f.body.gameObject.activeSelf),
            "all source materials and colliders restored, no duplicate rubble");
        root.SetActive(false);
    }
}
