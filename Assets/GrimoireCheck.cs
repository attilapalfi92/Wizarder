using System.Collections;
using UnityEngine;

public sealed partial class Courtyard
{
    // Drive the normal input state machine. Single low-resolution frames at
    // named events keep the interactive GPU available to other applications.
    IEnumerator GrimoireCheck()
    {
        yield return null;
        bool ok=true;
        void Verify(bool success,string message)
        {
            Debug.Log($"Grimoire {success} {message}");ok&=success;
        }
        var hunt=props.hunt;
        var dummy=hunt.At(3);
        void Stage(float range)
        {
            ResetCourt();
            Travel(0,-18,180);
            for(int j=0;j<hunt.Count;j++)hunt.At(j).root.gameObject.SetActive(false);
            var p=new Vector3(0,0,-18-range);
            p.y=Marches.Height(p.x,p.z);
            dummy.root.SetPositionAndRotation(p,Quaternion.identity);
            dummy.root.gameObject.SetActive(true);
            hunt.Animate(dummy,false);
            Physics.SyncTransforms();
            LookAtTarget(dummy.Center);
            bodyYaw=yaw;bodyPitch=pitch;
            PositionCamera();
        }
        IEnumerator Wait(float time)
        {
            float end=Time.unscaledTime+time;
            do{PositionCamera();yield return null;}while(Time.unscaledTime<end);
        }
        void Shot(string id)
        {
            // Capture already simulated geometry. Never give a live cast a
            // second deltaTime for a screenshot.
            Capture("Art"+id,tick:false);
        }
        var times=new float[]{0,0,.34f,0,.71f,.17f,.17f,.77f,.62f,.31f,0,.63f,.11f,.53f,1.04f,.32f,1.1f};
        int first=2,last=Grimoire.Bell;
        foreach(var arg in System.Environment.GetCommandLineArgs())
            if(arg.StartsWith("-artOnly=") && int.TryParse(arg.Substring(9),out int index))first=last=index;
        for(int kind=first;kind<=last;kind++)
        {
            if(kind<2 || kind>Grimoire.Bell || kind==3 || kind==Grimoire.Blade)continue;
            Stage(kind==Grimoire.Crown?7:11);
            Select(kind);
            int initial=dummy.hp;
            var spec=Grimoire.Book[kind];
            if(spec.seconds>0)
            {
                BeginCast();ReleaseCast();
                Verify(Ready && dummy.hp==initial,"quick cancellation "+spec.name);
                BeginCast();
                yield return Wait(spec.seconds*.77f);
                Shot(kind+"Held");
                yield return Wait(spec.seconds*.26f+.05f);
                Verify(Charging && Charge>=1,"ready "+spec.name);
                if(kind!=Grimoire.Funnel)ReleaseCast();
            }
            else BeginCast();
            yield return Wait(times[kind]);
            Shot(kind.ToString());
            if(kind==Grimoire.Jet)
            {
                // A broadside view makes foreshortening and broken
                // connections to the source easy to catch.
                var old=transform.position;
                var rot=transform.rotation;
                transform.position=walker.transform.position+new Vector3(6,2.23f,-3.4f);
                transform.LookAt(walker.transform.position+new Vector3(0,1.48f,-4.6f));
                Shot("WaterProfile");
                transform.SetPositionAndRotation(old,rot);
            }
            if(kind==Grimoire.Funnel)
            {
                Verify(steering,"continuous while held");
                var funnel=tempest.FunnelRoot;
                yaw+=32;yield return Wait(.45f);
                Verify((tempest.FunnelRoot-funnel).sqrMagnitude>4,"funnel follows new aim");
                Shot("Turn");ReleaseCast();
                int final=dummy.hp;
                yield return Wait(.53f);
                Verify(!steering && Ready && dummy.hp==final,"no further damage after release");
            }
            else if(kind==Grimoire.Magma || kind==Grimoire.Crown || kind==Grimoire.Wake)
                yield return Wait(.39f);
            else if(kind==Grimoire.Hole)
            {
                yield return Wait(2.12f);
                Verify(initial-dummy.hp==196,"singularity capture and collapse");
            }
            else if(kind==Grimoire.Bell)
            {
                yield return Wait(1.03f);
                Verify(initial-dummy.hp==99,"submersion and release");
            }
            else if(kind==Grimoire.Moths)
            {
                // The last of nine moths takes off 216 ms after the
                // first. Capture the impact itself, allowing a bounded
                // turn in flight and verifying real damage within range.
                float until=SpellClock.Now+1.09f;
                while(dummy.hp==initial && SpellClock.Now<until)
                {PositionCamera();yield return null;}
                Verify(dummy.hp<initial,"brood reaches the target");
                yield return Wait(.142f);
            }
            else yield return Wait(.46f);
            Shot(kind+"After");
            Verify(dummy.hp<initial && Ready,spec.name+" damage "+(initial-dummy.hp));
            ClearEffects();
            Verify(Shader.GetGlobalVector("_StellarCast").w==0 &&
                Shader.GetGlobalVector("_TempestCast").w==0 && Shader.GetGlobalVector("_AbyssCast").w==0,"lights clear");
        }
        if(first<=Grimoire.Blade && last>=Grimoire.Blade)
        {
            Stage(2.84f);Select(Grimoire.Blade);
            for(int i=0;i<4;i++)BeginCast();
            float until=Time.unscaledTime+3;
            int frame=0;
            while(blade.Busy && Time.unscaledTime<until)
            {
                PositionCamera();
                yield return null;
                if(blade.Step==frame && blade.Progress>=.51f)Shot("Cut"+frame++);
            }
            Verify(!blade.Busy && blade.Swings==4 && blade.Step==3 && !dummy.Alive,"four distinct cuts and lethal torso split, hp="+dummy.hp);
            BeginCast();
            Verify(blade.Step==0 && blade.Swings==5,"fifth click wraps");
            ResetCourt();
            walker.enabled=false;walker.transform.position=new Vector3(0,.025f,-2.8f);walker.enabled=true;
            LookAtTarget(Vector3.up*1.39f);
            Select(Grimoire.Blade);BeginCast();
            yield return Wait(.43f);
            Verify(pieces.Count>1,"blade divides the monument");
            ResetCourt();
            var tower=props.buildings.Find("Tower");
            var box=tower.collider.bounds;
            var point=box.center-Vector3.forward*box.extents.z;
            if(tower.collider.Raycast(new Ray(point-Vector3.forward*7,Vector3.forward),out var face,18))point=face.point;
            walker.enabled=false;
            walker.transform.position=point-Vector3.up*1.31f-Vector3.forward*2.27f;
            yaw=bodyYaw=pitch=bodyPitch=0;
            Physics.SyncTransforms();PositionCamera();
            Select(Grimoire.Blade);BeginCast();
            yield return Wait(.45f);
            Verify(tower.damage>0 && tower.collider.sharedMesh!=tower.original,"sword leaves a cut in a structural wall");
            ResetCourt();
            Verify(tower.damage==0 && tower.collider.sharedMesh==tower.original,"reset restores wall collision");
            // Give the edge an open background at the same camera distance
            // as play, separate from the crowded collision fixture above.
            Stage(9);Select(Grimoire.Blade);BeginCast();
            yield return Wait(.115f);
            Shot("Draw");
            CancelHold();
            Verify(!blade.Busy,"evade abandons a cut");
        }
        ResetCourt();
        Verify(!Charging && !blade.Busy && pieces.Count==1,"reset");
        Debug.Log($"Grimoire check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
