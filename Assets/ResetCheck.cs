using System.Collections;
using UnityEngine;

// Unlike the fixed-step physics test, cross real player frames with automatic
// simulation, destruction callbacks and live spell effects still in flight.
public sealed partial class Courtyard
{
    IEnumerator ResetCheck()
    {
        var structures=props.buildings;
        var west=structures.Find("Tower",new Vector3(-67,Marches.Height(-67,-72)-.55f,-72));
        var initial=props.Targets().Count;
        bool ok=true;
        int trials=0;
        var timer=new System.Diagnostics.Stopwatch();
        var camera=GetComponent<Camera>();
        var target=RenderTexture.GetTemporary(640,400,24);
        camera.targetTexture=target;
        IEnumerator CheckReset(string scenario)
        {
            Debug.Log($"Reset check {scenario} begin, blocks={structures.ReleasedBlocks}, props={props.Targets().Count}, remains={props.hunt.ActiveRemains}, timeScale={Time.timeScale}");
            // Render the transition as well as the returned court, even in
            // batch mode. Keep full simulation and the usual Update order.
            camera.enabled=true;
            timer.Restart();
            BeginReset();
            BeginReset(); // An overlapping request must be ignored.
            double cleanup=timer.Elapsed.TotalMilliseconds;
            yield return null;
            double frame=timer.Elapsed.TotalMilliseconds;
            if(restoring || Time.timeScale<=0)
            {
                Debug.LogError("Reset did not resume on the next Update");
                Application.Quit(1);
                yield break;
            }
            yield return null;
            camera.enabled=false;
            props.hunt.Tick(walker.transform.position);
            var from=walker.transform.position;
            walker.SimpleMove(Vector3.zero);
            AdvanceWizard(from,Time.deltaTime,Time.unscaledDeltaTime);
            PositionCamera();
            yield return new WaitForFixedUpdate();
            yield return null;
            var targets=props.Targets();
            bool restored=true;
            void Check(bool valid,string description)
            {
                if(valid)return;
                restored=false;
                Debug.LogError($"Reset {scenario} failed {description}");
            }
            Check(walker.enabled && walker.transform.position.z< -6 && walker.transform.position.y>-.1f,$"player {walker.transform.position}");
            Check(Time.timeScale==1 && Mathf.Approximately(Time.fixedDeltaTime,fixedStep),$"clock {Time.timeScale} step {Time.fixedDeltaTime}/{fixedStep}");
            Check(!Charging && discs.TrueForAll(p=>!p.Flying && !p.Burning) && waves.TrueForAll(w=>w.Ready),"spell cancellation");
            Check(props.hunt.Kills==0 && props.hunt.ActiveRemains==0,"creatures");
            Check(structures.FallingCount==0 && structures.ReleasedBlocks==0 && structures.SecondaryHits==0,"falling masonry");
            Check(west.obj.activeSelf && west.damage==0 && west.collider.sharedMesh==west.original,"tower");
            Check(targets.Count==initial && targets.TrueForAll(p=>p.original && p.obj.activeSelf),$"props {targets.Count}/{initial}");
            Check(pieces.Count==1 && pieces[0]==monument && Physics.Raycast(Aim(),out var hit,10) && hit.rigidbody==monument.body,"monument and reticle");
            Check(Physics.Raycast(new Vector3(0,.2f,-6.35f),Vector3.down,out var tile,.3f) && tile.collider.name=="Paving","floor");
            Debug.Log($"Reset check {scenario} restored={restored} cleanup={cleanup:F2} next frame={frame:F2} ms");
            ok &= restored;
            trials++;
        }

        yield return null;
        for(int i=0;i<5;i++)yield return CheckReset("idle");
        for(int i=0;i<4;i++)
        {
            Select(i);
            BeginCast();
            yield return new WaitForSecondsRealtime(.085f);
            yield return CheckReset($"charging {i}");
            BeginCast();
            yield return new WaitForSecondsRealtime(.72f);
            ReleaseCast();
            yield return new WaitForSecondsRealtime(i==0?.31f:.115f);
            yield return CheckReset($"casting {i}");
        }
        for(int i=0;i<3;i++)
        {
            Travel(-60,-91,0);
            var b=west.collider.bounds;
            var at=b.center-Vector3.right*b.extents.x;
            for(int hit=0;hit<west.capacity;hit++)
                structures.Damage(west,at+Vector3.up*(hit%2),Vector3.right,Vector3.zero);
            float end=Time.realtimeSinceStartup+7;
            while(i>0 && structures.ReleasedBlocks<(i==1?20:80) && Time.realtimeSinceStartup<end)yield return null;
            ok &= i==0?structures.FallingCount>0:structures.ReleasedBlocks>=20;
            yield return CheckReset($"tower {i}");
        }
        for(int i=0;i<3;i++)
        {
            Travel(0,-17,180);
            for(int j=0;j<7;j++)
            {
                var mob=props.hunt.At(j);
                props.hunt.Hit(mob.hitbox,mob.hp,Vector3.back);
            }
            foreach(var name in new[]{"Lantern","Barrel","Coffer","Tree","Amber ash"})
            {
                var part=props.Find(name);
                if(part==null)continue;
                var point=part.shape.bounds.center;
                props.Strike(point,Vector3.forward,Vector3.right,point.y,Vector3.right*4,
                    new System.Collections.Generic.List<Breakables.Part>{part},blast:true,direct:true);
            }
            paving.Break(new Vector3(0,0,-6.35f),Vector3.forward);
            ok &= props.hunt.Kills==7 && props.hunt.ActiveRemains>0;
            yield return null;
            yield return CheckReset("mixed debris");
        }
        camera.targetTexture=null;
        RenderTexture.ReleaseTemporary(target);
        Capture("RestoredCourt");
        Debug.Log($"Reset suite trials={trials} passed={ok}");
        Application.Quit(ok?0:1);
    }
}
