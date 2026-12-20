using System.Collections;
using UnityEngine;

public sealed partial class Courtyard
{
    // The wading line and one intact apron survive a lost flight. Cast
    // through a live collider and make the return trip on the exposed bed.
    IEnumerator LandingChecks(System.Action<bool> report)
    {
        bool ok=true;
        void Check(bool pass,string title)
        {
            ok&=pass;Debug.Log($"Landing {pass} {title}");
        }
        Vector3 At(float s,float side=0)=>Glassmere.Approach(s,side);
        var bend=At(31);
        Travel(bend.x,bend.z,117);
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        void Photo(string title,Vector3 eye,Vector3 target)
        {
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            Capture("South"+title,tick:false);
        }
        void Along(float side,string label)
        {
            var path=new[]{At(31,side),At(21,side),At(13,side),At(6.71f,side)};
            Check(WalkRoute(label,path),label+" up");
            Check(WalkRoute(label,path,true),label+" down");
        }
        Photo("Frost",new(-39,36.78f,-1087),new(-34,36.4f,-1097));
        Photo("Treads",At(23)+Vector3.up*1.96f,At(9)+Vector3.up*1.18f);
        Photo("Backshore",At(9)+Vector3.up*1.89f,At(28)+Vector3.up*1.16f);
        float gap=0;
        int treads=0;
        const float pitch=(Glassmere.EndFlight-Glassmere.StartFlight)/Glassmere.Rows;
        foreach(float lane in new[]{-1.57f,0,1.57f})
        for(int i=0;i<Glassmere.Rows;i++)
        {
            float distance=Glassmere.StartFlight+(i+.5f)*pitch;
            if(!Physics.Raycast(At(distance,lane)+Vector3.up*.68f,Vector3.down,out var h,1,1<<11) ||
                h.collider.name!=Glassmere.Flight)
            {
                Debug.Log($"Landing {i} on lane {lane:F2} intercepted by {h.collider}");
                continue;
            }
            var toe=At(distance+.5f*pitch,lane);
            gap=Mathf.Max(gap,h.point.y-Marches.Height(toe.x,toe.z));
            treads++;
        }
        Check(treads==3*Glassmere.Rows && gap<walker.stepOffset,
            $"{treads} footings across {Glassmere.Rows} treads, maximum exposed riser {gap:F3} m");
        Along(-1.57f,"north edge");Along(1.57f,"south edge");
        var aim=At(16.43f,.173f);
        var ray=new Ray(aim+Vector3.up*2.28f,Vector3.down);
        if(!Physics.Raycast(ray,out var hit,2.7f,1<<11) || hit.collider.name!=Glassmere.Flight ||
            !props.buildings.Resolve(hit.collider,out var stair))Check(false,"missing stair at "+aim);
        else
        {
            var load=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
            props.Focus(hit.collider,hit.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring));
            Check(stair.wear>0 && !stair.Broken,"a bolt leaves a scar on the slate");
            props.Focus(hit.collider,hit.point,ray.direction,load);
            Check(stair.Broken && !stair.obj.activeSelf,"the heavier strike opens one course");
            yield return new WaitForSeconds(.7f);
            int chips=0;
            for(int i=0;i<4;i++)
            {
                var lo=At(21)+Vector3.up*.88f;var hi=At(13)+Vector3.up*.88f;
                foreach(var c in Physics.OverlapCapsule(lo,hi,1.05f))
                    if(props.buildings.IsLoose(c) && props.Focus(c,c.bounds.center,Vector3.right,load))chips++;
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.114f);
            }
            Photo("FallenStair",At(20.3f)+Vector3.up*2.18f,At(15));
            Along(0,$"opened stair after {chips} recuts");
            ResetCourt();Physics.SyncTransforms();
            Check(!stair.Broken && stair.collider.enabled && stair.collider.sharedMesh==stair.original &&
                Physics.Raycast(ray,out var back,2.7f,1<<11) && back.collider==stair.collider,
                "full stair restored");
        }
        report(ok);
    }
}
