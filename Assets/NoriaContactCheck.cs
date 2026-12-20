using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

// Use the actual walking controller and the moving collider on both
// scales of the noria. No substitute walls guard the sweeping buckets.
public sealed partial class Courtyard
{
    IEnumerator WheelApproach(bool yard,System.Action<bool,string> check)
    {
        NoriaDrive drive=null;
        foreach(var s in props.buildings.Originals)
            if(s.obj.name==NoriaDrive.Wheel && Hunt.InYard(s.obj.transform.position)==yard)
                drive=s.obj.GetComponent<NoriaDrive>();
        if(!drive || !drive.Turning){check(false,"missing rotating pump");yield break;}
        var hub=drive.transform.position;
        var face=drive.Face;
        var right=drive.Right;
        var up=Vector3.up;
        float scale=drive.transform.lossyScale.x;
        float half=walker.height*.5f-walker.radius;
        float close=walker.radius+walker.skinWidth+.032f;
        var scan=new Collider[32];
        bool Touch(float r)
        {
            var center=Player+walker.center;
            int count=Physics.OverlapCapsuleNonAlloc(center-up*half,center+up*half,
                r,scan,1<<11,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(scan[i]==drive.rotor.collider)return true;
            return false;
        }
        // The bucket rim is a concave mesh. Measure the closest approach
        // by expanding the real capsule, including the controller skin.
        float gap=1;
        void Record(ref int deep,ref int near)
        {
            if(Touch(.164f))deep++;
            if(Touch(close))near++;
            if(!Touch(gap-.002f))return;
            float low=.164f;
            for(int k=0;k<8;k++)
            {
                float mid=(low+gap)*.5f;
                if(Touch(mid))gap=mid;else low=mid;
            }
        }
        void StartAt(Vector3 from,Vector3 direction)
        {
            Travel(from.x,from.z,Atan2(direction.x,direction.z)*Rad2Deg);
            walker.Move(Vector3.down*.48f);
            TravelDirection(Vector3.zero);
        }
        void Walk(Vector3 direction,float speed)
        {
            var before=Player;
            heldMove=speed>.01f?Vector3.forward:Vector3.zero;
            MoveWizard(direction*speed);
            AdvanceWizard(before,Time.deltaTime,Time.unscaledDeltaTime);
            PositionCamera();
        }
        // Approach front-on. At full scale the player can wade between
        // the two bearing feet. The small study's crossmember is lower.
        StartAt(hub+face*(yard?2.55f:4.9f),-face);
        int deep=0,near=0;
        float front=float.MaxValue;
        float stop=Time.time+(yard?.87f:1.51f);
        do
        {
            yield return null;
            Walk(-face,3.9f);
            front=Min(front,Vector3.Dot(Player-hub,face));
            Record(ref deep,ref near);
        }while(Time.time<stop);
        TravelDirection(Vector3.zero);
        check(front>.794f*scale && front<(yard?1.32f:1.68f) && deep==0 && (yard || near>0),
            $"noria face: stopped {front:F3} m from centre, {near} frames near rim, {deep} deep overlaps, gap {gap-walker.radius:F3} m");
        stop=Time.time+.55f;
        do{yield return null;Walk(face,3.9f);}while(Time.time<stop);
        check(Vector3.Dot(Player-hub,face)-front>1.39f,"can back out of the pump supports");
        TravelDirection(Vector3.zero);
        // Walk into both the rising and descending paddles, then halt
        // input for a full stroke. On the F12 model a walking shoulder
        // nearly reaches the centreline instead of grazing the low rim.
        foreach(int sign in new[]{1,-1})
        {
            var outwards=right*sign;
            float rim=scale*NoriaDrive.Radius;
            StartAt(hub+outwards*(yard?rim+1.63f:8.62f),-outwards);
            float closest=20,highest=0,advance=0,carried=0;
            deep=near=0;
            gap=1;
            stop=Time.time+(yard?2.69f:4.83f);
            do
            {
                yield return null;
                float last=Vector3.Dot(Player-hub,outwards);
                float speed=yard?(last>rim+.49f?3.9f:.517f):last>5.1f?3.9f:last>4.39f?1.26f:.481f;
                if(stop-Time.time<1.24f)speed=0;
                Walk(-outwards,speed);
                float side=Vector3.Dot(Player-hub,outwards);
                advance=Max(advance,Abs(side-last+speed*Time.deltaTime));
                carried+=Max(0,side-last);
                closest=Min(closest,side);
                highest=Max(highest,Player.y-Marches.Height(Player.x,Player.z));
                Record(ref deep,ref near);
            }while(Time.time<stop);
            if(!yard)Capture(sign>0?"JadeBucket":"JadePaddle",tick:false);
            float exit=Vector3.Dot(Player-hub,outwards);
            stop=Time.time+(yard?.421f:.82f);
            do{yield return null;Walk(outwards,3.9f);}while(Time.time<stop);
            float escape=Vector3.Dot(Player-hub,outwards)-exit;
            TravelDirection(Vector3.zero);
            check(closest>(yard?.64f*rim:2.73f) && near>0 && deep==0 && escape>(yard?.96f:1.78f) &&
                highest<.49f && advance<.32f,
                $"noria flank {sign}: reached {closest:F2} m, {near} near, {deep} deep, gap {gap-walker.radius:F3} m, scale {scale:F3}, rose {highest:F2} m, outward motion {carried:F3} m, largest correction {advance:F3} m, backed {escape:F2} m");
        }
    }

    IEnumerator LiftWaterCheck(NoriaDrive pump,System.Action<bool,string> check,Hunt.Mob victim)
    {
        var hub=pump.transform.position;
        var up=Vector3.up;
        Vector3 Bed(float d)=>hub-d*pump.Face+up*(NoriaDrive.Head-
            NoriaDrive.Pitch*(d-NoriaDrive.Inlet)-NoriaDrive.TrayDepth);
        // Preserve the 2.31 metre gap between the impact and the guard
        // when the guard's starting point moves along the watercourse.
        var bed=Bed(NoriaDrive.Axle-Eastreach.LiftZ-2.31f);
        var rail=Bed(16.41f)+1.14f*pump.Right+up*.463f;
        bool InWater()=>WaterContact.Probe(bed,.13f,.15f,out _);
        check(InWater() && !WaterContact.Probe(rail,.025f,.15f,out _) &&
            !WaterContact.Probe(bed-up*.85f,.025f,.15f,out _) &&
            WorldAudio.Ground(bed)==WorldAudio.Cue.Splash,"noria channel holds water, rail and underside stay dry");
        var hunt=props.hunt;
        var effects=props.reactions;
        var callback=effects.OnReaction;
        bool enabled=effects.Enabled;
        int hp=victim.hp;
        IEnumerator Strike(bool wet)
        {
            combat.audio.Reset();ClearEffects();
            int pair=-1;
            effects.Enabled=true;
            effects.OnReaction=(id,_)=>pair=id;
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            // A guard in the flume is near enough for steam but clear
            // of the shot. A dry direct hit cannot reach that guard.
            victim.hp=20000;
            victim.root.SetPositionAndRotation(victim.home,Quaternion.LookRotation(pump.Face));
            victim.root.gameObject.SetActive(true);
            hunt.Animate(victim,false);
            Physics.SyncTransforms();
            bool soaked=WaterContact.Soaked(victim.Center,victim,0);
            yield return WaterCastAt(Grimoire.Lance,bed,check);
            var waves=Shader.GetGlobalVectorArray("_ReedStep");
            var profile=Shader.GetGlobalVectorArray("_WaterRing");
            int count=0;
            for(int i=0;i<waves.Length;i++)
                if(waves[i].w>0 && Abs(profile[i].x-bed.y-NoriaDrive.TrayDepth)<.035f)count++;
            check(soaked==wet && (battle.Contact-bed).sqrMagnitude<.083f &&
                (wet?pair==Reactions.Steam && effects.Events==1 && count==1 && victim.hp<20000:
                    pair<0 && effects.Events==0 && count==0 && victim.hp==20000),
                $"noria channel wet={wet}, guard soaked={soaked}, spell at {battle.Contact:F2}, steam {pair}, waves {count}, guard damage {20000-victim.hp}");
            var view=bed-3.68f*pump.Right+up*2.54f+2.96f*pump.Face;
            transform.SetPositionAndRotation(view,Quaternion.LookRotation(bed+up*.52f-pump.Face-view));
            Capture(wet?"JadeScald":"JadeDryLift",tick:false);
        }
        yield return Strike(true);
        ResetCourt();Travel(hub.x-8,hub.z,180);Physics.SyncTransforms();
        props.buildings.Damage(pump.rotor,hub,pump.Face,Vector3.zero);
        pump.ShowFlow();
        check(!pump.Delivering && !InWater() && !pump.channel.Broken,"a seized axle drains the undamaged channel");
        yield return Strike(false);
        effects.Enabled=enabled;
        effects.OnReaction=callback;
        victim.hp=hp;
        ResetCourt();Travel(hub.x-8,hub.z,180);Physics.SyncTransforms();pump.ShowFlow();
        check(pump.Delivering && InWater(),"noria channel refills on reset");
    }
}
