using System.Collections.Generic;
using UnityEngine;
using Part=Breakables.Part;
using static UnityEngine.Mathf;

// Measure real terrain edits and physics, excluding camera repositioning,
// readback and logging. Each standing winter tree shares one immutable mesh.
public sealed partial class Courtyard
{
    bool CheckUproots(List<Mesh> generated,List<Part> restored)
    {
        var candidates=new List<Part>();
        foreach(var p in props.Originals)
            if(p.tree && p.ashSize==0 && p.obj.layer==8)candidates.Add(p);
        bool ok=true;
        void Verify(bool pass,string what)
        {
            Debug.Log($"Timber {pass} {what}");
            ok&=pass;
        }
        static long GeometryBytes(Mesh mesh)
        {
            long bytes=0;
            for(int i=0;i<mesh.vertexBufferCount;i++)bytes+=(long)mesh.vertexCount*mesh.GetVertexBufferStride(i);
            int stride=mesh.indexFormat==UnityEngine.Rendering.IndexFormat.UInt32?4:2;
            for(int i=0;i<mesh.subMeshCount;i++)bytes+=stride*mesh.GetIndexCount(i);
            return bytes;
        }
        static Vector3 Ground(Part p)
        {
            var at=p.obj.transform.position;
            at.y=Marches.Height(at.x,at.z);
            return at;
        }
        bool Dig(Vector3 centre)
        {
            bool hit=props.GroundImpact(centre,2,new(Grimoire.Crush,SpellDamage.Crush,2));
            Marches.ApplyCraters();
            return hit;
        }
        Part FindReplacement(Mesh mesh,Vector3 origin)
        {
            foreach(var p in props.Targets())
                if(p.mesh==mesh && p.body && !p.original && p.obj.activeInHierarchy &&
                    (p.obj.transform.position-origin).sqrMagnitude<.01f)return p;
            return null;
        }
        bool Cut(Part p,float height)
        {
            var trunk=p.obj.transform;
            return props.Focus(p.shape,trunk.TransformPoint(Vector3.up*height),trunk.forward,
                new(Grimoire.Lance,SpellDamage.Lance,2));
        }
        var timer=new System.Diagnostics.Stopwatch();
        var times=new List<double>();
        long saved=0;
        double worstWork=0,worstPhysics=0,mean=0;
        int remaining=8;
        Part highTarget=null;
        foreach(var original in candidates)
        {
            if(!original.obj.activeInHierarchy || !original.mesh || props.Scar(Ground(original))>.01f)continue;
            var at=Ground(original);
            var position=original.obj.transform.position;
            timer.Restart();
            bool struck=Dig(at);
            double dig=timer.Elapsed.TotalMilliseconds;
            timer.Stop();
            var moving=FindReplacement(original.mesh,position);
            if(!struck || original.obj.activeSelf || moving==null || moving.ownsMesh || original.ownsMesh)
            {
                Verify(false,"unreleased or duplicated tree at "+at);
                continue;
            }
            restored.Add(original);
            saved+=GeometryBytes(moving.mesh);
            highTarget??=moving;
            timer.Restart();
            Physics.Simulate(.02f);
            props.buildings.Tick();
            timer.Stop();
            double step=timer.Elapsed.TotalMilliseconds;
            worstWork=System.Math.Max(worstWork,dig);
            worstPhysics=System.Math.Max(worstPhysics,step);
            mean+=dig+step;
            times.Add(dig+step);
            if(--remaining!=0)continue;

            // Recut across the now rotating trunk. Its crown stays attached
            // while both cut stems acquire private, disposable geometry.
            timer.Restart();
            bool hit=Cut(moving,2.1f);
            timer.Stop();
            var split=props.Targets().FindAll(p=>!p.original && p.tree && p.body && p.cuts==2 &&
                (p.obj.transform.position-position).sqrMagnitude<.25f);
            foreach(var piece in split)generated.Add(piece.mesh);
            Verify(hit && !moving.obj.activeSelf && split.Count==2 &&
                split.TrueForAll(p=>p.ownsMesh && p.mesh!=original.mesh) &&
                split.Exists(p=>p.hasCanopy && p.crown),
                $"recut keeps both stems and the crown in {timer.Elapsed.TotalMilliseconds:F2} ms");
            break;
        }
        times.Sort();
        int n=times.Count;
        double median=n>0?(times[(n-1)/2]+times[n/2])*.5:0,peak=n>0?times[n-1]:0;
        Verify(remaining==0 && saved>0,
            $"{n} consecutive uproots reused {saved/1048576.0:F2} MiB of vertex and index data, "+
            $"mean={mean/Max(n,1):F2} median={median:F2} peak={peak:F2} ms, "+
            $"max excavation={worstWork:F2} physics={worstPhysics:F2} ms");

        // Hit the moving crown through its real collision proxy, separately
        // from the timed sequence and the low crosscut above.
        Physics.SyncTransforms();
        if(highTarget?.crown)
        {
            var crown=highTarget.crown;
            var t=highTarget.obj.transform;
            var pos=t.position;
            float length=crown.bounds.extents.magnitude+.4f;
            var ray=new Ray(crown.bounds.center-t.forward*length,t.forward);
            if(crown.Raycast(ray,out var branch,2*length))
            {
                float h=t.InverseTransformPoint(branch.point).y;
                timer.Restart();
                bool hit=props.Focus(crown,branch.point,ray.direction,
                    new(Grimoire.Lance,SpellDamage.Lance,2));
                timer.Stop();
                var split=props.Targets().FindAll(p=>!p.original && p.tree && p.body &&
                    p.cuts==2 && (p.obj.transform.position-pos).sqrMagnitude<.25f);
                foreach(var piece in split)generated.Add(piece.mesh);
                var loose=split.Find(p=>p.hasCanopy && p.crown);
                Verify(h>5.7f && hit && !highTarget.obj.activeSelf && split.Count==2 &&
                    split.TrueForAll(p=>p.ownsMesh && p.mesh!=highTarget.mesh) && loose!=null,
                    $"upper crown recut at local {h:F1} m in {timer.Elapsed.TotalMilliseconds:F2} ms");
                var chips=GameObject.Find("Chips and splinters")?.GetComponent<ParticleSystem>();
                var particles=new ParticleSystem.Particle[chips?chips.main.maxParticles:0];
                int size=chips?chips.GetParticles(particles):0,near=0;
                for(int i=0;i<size;i++)
                    if(particles[i].startSize3D.x>.16f && (particles[i].position-branch.point).sqrMagnitude<.04f)near++;
                Verify(near>1,$"{near} splinters at the actual branch contact");
                if(chips)
                {
                    chips.Simulate(.081f,true,false,false);
                    transform.position=branch.point-ray.direction*3+Vector3.up*.8f;
                    transform.LookAt(branch.point);
                    Capture("SupportBough",tick:false);
                    chips.Play();
                }
                if(loose!=null)
                {
                    Physics.SyncTransforms();
                    timer.Restart();
                    hit=props.Focus(loose.crown,branch.point,ray.direction,
                        new(Grimoire.Lance,SpellDamage.Lance,2));
                    timer.Stop();
                    var forks=props.Targets().FindAll(p=>!p.original && p.tree && p.body &&
                        p.cuts==3 && (p.obj.transform.position-pos).sqrMagnitude<.25f);
                    foreach(var piece in forks)generated.Add(piece.mesh);
                    Verify(hit && !loose.obj.activeSelf && forks.Count==2 &&
                        forks.TrueForAll(p=>p.ownsMesh && !p.hasCanopy && p.mesh.bounds.min.y>5.7f) &&
                        forks.Exists(p=>Abs(p.mesh.bounds.min.y-h)<.02f) &&
                        forks.Exists(p=>Abs(p.mesh.bounds.max.y-h)<.02f),
                        $"a second blow split the detached boughs at contact in {timer.Elapsed.TotalMilliseconds:F2} ms");
                }
            }
            else Verify(false,"could not hit the uprooted crown");
        }
        else Verify(false,"missing uprooted crown");

        // A rooted stump already owns a mesh. Uprooting transfers that
        // ownership exactly once before the old object's deferred deletion.
        foreach(var original in candidates)
        {
            if(!original.obj.activeInHierarchy || props.Scar(Ground(original))>.01f)continue;
            var origin=original.obj.transform.position;
            if(!Cut(original,2.43f))continue;
            var stump=props.Targets().Find(p=>p.tree && !p.original && !p.body && p.ownsMesh &&
                (p.obj.transform.position-origin).sqrMagnitude<.001f);
            if(stump==null || !Dig(Ground(original)))continue;
            var moved=FindReplacement(stump.mesh,origin);
            generated.Add(stump.mesh);
            restored.Add(original);
            Verify(moved!=null && moved.ownsMesh && !stump.ownsMesh && !stump.obj.activeSelf,
                "the newly detached stump takes ownership of the cut geometry");
            break;
        }
        Verify(restored.Count==n+1,"a previously severed stump was exercised");
        ResetCourt();
        return ok;
    }
}
