using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using Clock=System.Diagnostics.Stopwatch;

public sealed partial class Courtyard
{
    // Repeat the expensive real roadside hit from roadCheck. Keep recovery,
    // render readback and the following physics steps outside the hit timer.
    IEnumerator StoneCheck()
    {
        yield return null;
        StartJourney(TestSlot("crag"),false);
        Travel(-14.7f,-51.5f,-90);
        var buildings=props.buildings;
        for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        bool ok=true;
        void Check(bool pass,string label)
        {
            ok&=pass;
            Debug.Log($"Stone {pass} {label}");
        }
        // The visible contact is the first intersection. Keep the
        // deeper point only as a reference for the attack direction.
        var reported=new Vector3(-21.775f,1.372f,-50.053f);
        var direction=new Vector3(.39f,-.31f,.08f).normalized;
        var origin=reported-direction*.9f;
        var line=new Ray(origin,direction);
        Structures.Section crag=null;
        RaycastHit strike=default;
        float error=float.MaxValue;
        foreach(var section in buildings.Originals)
        {
            if(section.obj.name!="Crag" || !section.collider.Raycast(line,out var hit,4))continue;
            var diff=(hit.point-reported).sqrMagnitude;
            if(diff<error){strike=hit;error=diff;crag=section;}
        }
        if(crag==null)
        {
            Check(false,"missing rock on the western approach");
            Application.Quit(1);yield break;
        }
        var collider=crag.collider;
        var intact=crag.original;
        Check(error<.0004f && intact.vertexCount==5691,$"contact {strike.point:F3}, {intact.vertexCount} vertices");
        const int count=16;
        var times=new double[count];
        void Picture(string title)
        {
            var eye=reported+new Vector3(-2.2f,1.64f,-2.07f);
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(strike.point-eye));
            Capture("Stone"+title,tick:false);
        }
        var push=new SpellLoad(Grimoire.Spring,156);
        int repeats=0;
        // The area strike itself is timed, with no speculative dry run.
        FieldAllocations.Begin();
        int gc=0,faces=0;
        for(int i=0;i<count;i++)
        {
            int initial=System.GC.CollectionCount(0);
            long start=Clock.GetTimestamp();
            bool received=props.Focus(collider,strike.point,line.direction,push,area:true);
            times[i]=(Clock.GetTimestamp()-start)*1000.0/Clock.Frequency;
            gc+=System.GC.CollectionCount(0)-initial;
            Physics.SyncTransforms();
            var fresh=crag.filter.sharedMesh;
            bool opened=!collider.Raycast(line,out var hit,4) || hit.distance>strike.distance+.05f;
            int triangles=(int)(fresh.GetIndexCount(0)/3);
            if(i==0)
            {
                faces=triangles;
                Check(received && opened && !crag.Broken && fresh!=intact &&
                    crag.damage==1 && fresh==collider.sharedMesh && buildings.LastLoose,
                    $"pierced at {strike.distance:F2} m, damage {crag.damage}, area clear={opened}, {triangles} triangles");
                Debug.Log("Stone shells "+MeshCut.ShellSizes());
                Picture("Impact");
                yield return new WaitForSeconds(.57f);
                Picture("Chipped");
            }
            if(received && opened && fresh!=intact && fresh==collider.sharedMesh && faces==triangles)repeats++;
            buildings.ClearDebris();
            buildings.Restore();
            Physics.SyncTransforms();
            if(i==0){Physics.SyncTransforms();Picture("Whole");}
            yield return null;
        }
        FieldAllocations.Report();
        Check(repeats==count && collider.sharedMesh==intact && crag.damage==0 && collider.Raycast(line,out _,4),
            $"{repeats}/{count} identical cuts and restored contact");
        double cold=times[0];
        System.Array.Sort(times);
        Debug.Log($"Stone {count} contacts, first {cold:F3} ms, median {times[count/2]:F3} ms, peak {times[^1]:F3} ms, collections {gc}");
        Debug.Log("Stone check passed="+ok);
        Application.Quit(ok?0:1);
    }
}
