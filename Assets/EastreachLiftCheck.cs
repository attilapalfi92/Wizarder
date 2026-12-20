using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Eastreach;
using Part=Structures.Section;

// Part of -jadeCheck. Use the road, intact works and flooded ford first,
// then the real support failure and fallen prize in a throwaway journey.
public sealed partial class Courtyard
{
    IEnumerator WindcatcherCheck(System.Action<bool,string> check)
    {
        ResetCourt();
        StartJourney(TestSlot("windcatcher"),false);
        var hunt=props.hunt;
        var world=props.buildings;
        var seal=world.Find(LiftSeal);
        var gallery=world.Find(LiftGallery);
        var stair=world.Find(LiftSteps);
        var landing=world.Find(LiftTurn);
        var roof=world.Find(LiftCase);
        var drive=world.Find(NoriaDrive.Wheel)?.obj.GetComponent<NoriaDrive>();
        var item=treasures.sites[17];
        var road=OnPath(Eastreach.Trails[1][13]);
        var up=Vector3.up;
        Hunt.Mob watch=null;
        for(int i=hunt.FirstPost;i<hunt.Count;i++)
            if((hunt.At(i).home-LiftWatch).sqrMagnitude<.01f)watch=hunt.At(i);
        if(watch==null || !drive || seal==null || gallery==null || stair==null || landing==null || roof==null)
        {
            check(false,"missing Windcatcher works or guard");
            yield break;
        }
        var channel=drive.channel;
        var start=routeMetres;
        var x=LiftX;
        var z=LiftZ;
        var h=LiftFloor;
        Vector3 P(float a,float b,float c)=>LiftPoint(a,b,c);
        Vector3 Soil(Vector3 p)=>new(p.x,Marches.Height(p.x,p.z),p.z);
        Vector3 At(float a,float c)=>Soil(P(a,0,c));
        var flight=new[]{road,At(x,-10.29f),At(x,-8.81f),P(x,28*LiftRise,2.74f),
            P(x,48*LiftRise,z),P(-1.81f,h,z),P(0,h,z),P(4.33f,h,z),LiftApproach};
        var bank=new[]{road,At(-3,-11.23f),At(8.65f,-9.16f),At(8.65f,8.08f),
            At(7.29f,13.32f),At(5.67f,15.92f)};
        void Away(bool keepWatch)
        {
            for(int i=0;i<hunt.Count;i++)
                if(!keepWatch || hunt.At(i)!=watch)hunt.RemoveSlain(i);
            Marches.GroundView(road);
            Physics.SyncTransforms();
            drive.ShowFlow();
        }
        void Look(string name,Vector3 from,Vector3 at)
        {
            SettleRidge(from);
            bodyYaw=travelYaw=yaw=Quaternion.LookRotation(at-from-up*1.54f).eulerAngles.y;
            LookAtTarget(at);
            treasures.Tick(Player,game);
            Capture("JadeKeeper"+name,tick:false);
        }
        void Both(string label,Vector3[] path)
        {
            bool there=WalkRoute("Windcatcher "+label,path);
            bool back=WalkRoute("Windcatcher "+label,path,true);
            check(there && back,$"keeper {label} out={there} return={back}");
        }
        var meteor=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,3);
        bool Shoot(Part part,Vector3 from,Vector3 to,SpellLoad spell)
        {
            var dir=(to-from).normalized;
            if(Physics.Raycast(from,dir,out var hit,(to-from).magnitude+1,1<<11,
                QueryTriggerInteraction.Ignore) && hit.collider==part.collider)
                return props.Focus(hit.collider,hit.point,dir,spell);
            Debug.Log($"Keeper line from {from:F2} to {to:F2} met {hit.collider}");
            return false;
        }
        Away(false);
        check(drive.Delivering && channel.above.Contains(gallery) && gallery.above.Contains(item.vessel) &&
            item.point.y>33 && Abs(item.point.y-LiftPrize.y)<.025f && item.landmark==3,
            $"keeper's sun weight at {item.point:F2} carried by the gallery");
        int steps=0;
        float largest=0;
        float previous=P(0,0,0).y;
        for(int i=0;i<61;i++)
        {
            float high=(i+1)*LiftRise;
            var top=i<28?P(x,high,-8.6f+(i+.5f)*StepRun):
                i<48?P(x,high,4.108f+(i-27.5f)*StepRun):
                P(x+1.42f+(i-47.5f)*StepRun,high,z);
            if(!Physics.Raycast(top+up*.282f,Vector3.down,out var ground,.472f,1<<11) ||
                ground.collider!=(i<28?stair:landing).collider || Abs(ground.point.y-top.y)>.02f)continue;
            largest=Max(largest,ground.point.y-previous);
            previous=ground.point.y;steps++;
        }
        check(steps==61 && largest<walker.stepOffset,$"keeper climbs {steps}/61 steps, highest rise {largest:F3} m");
        Both("stair",flight);
        Both("lower bank",bank);
        var crossing=flight[6];
        check(WorldAudio.Ground(crossing)==WorldAudio.Cue.Splash &&
            !WaterContact.Probe(LiftApproach,.07f,.18f,out _) &&
            !WaterContact.Probe(Soil(crossing),.07f,.18f,out _),"keeper crosses working trough above a dry bank");
        Look("Road",road,P(x,4.3f,1));
        Look("Climb",flight[3],P(x,9.55f,12.12f));
        Look("Seal",LiftApproach,LiftPrize+up*1.36f);
        int clear=0,views=0;
        float nearest=9;
        foreach(var p in flight)
        {
            SettleRidge(p);
            for(int j=0;j<12;j++)
            {
                pitch=8;yaw=j*30;
                PositionCamera();
                var eye=transform.position;
                float span=Vector3.Distance(eye,Player+up*1.6f);
                nearest=Min(nearest,span);
                if(!Physics.Linecast(Player+up*1.6f,eye,RidgeMask,QueryTriggerInteraction.Ignore) &&
                    !Physics.CheckSphere(eye,.049f,RidgeMask,QueryTriggerInteraction.Ignore))clear++;
                views++;
            }
        }
        check(clear==views,$"keeper shoulder camera {clear}/{views} free, shortest boom {nearest:F2} m");

        var sealTarget=LiftPrize+up*1.42f;
        var cast=LiftApproach+up*1.42f;
        check(Shoot(seal,cast,sealTarget,new(Grimoire.Spring,SpellDamage.Spring)) && seal.wear>0 &&
            !seal.Broken && !gallery.Broken,"one bolt marks the sun seal without breaking it");
        check(Shoot(seal,cast,sealTarget,meteor) && seal.Broken && !gallery.Broken && !roof.Broken &&
            drive.Delivering,"keeper seal opens independently of the roof, watch and waterworks");

        ResetCourt();Away(true);
        hunt.Tick(road,null,.001f);
        Physics.SyncTransforms();
        var beneath=Soil(watch.home);
        var perch=flight[5];
        bool wet=WaterContact.Soaked(watch.Center,watch,0);
        bool sight=Hunt.Engage(watch,perch,watch.root.position,(watch.home-perch).sqrMagnitude,.016f);
        bool blind=!Hunt.Engage(watch,beneath,watch.root.position,(watch.home-beneath).sqrMagnitude,.016f);
        check(watch.Alive && watch.Level==18 && watch.outfit==1 && watch.layered && sight && blind && wet &&
            Abs(watch.footing-watch.home.y)<.029f,
            $"keeper {watch.Title} level {watch.Level} on {watch.footing:F3}, sees ledge={sight}, ignores bank={blind}, wet={wet}");
        Look("Watch",perch,watch.Center);
        for(int i=0;i<45;i++)hunt.Tick(perch,null,1f/60);
        float move=(watch.root.position-watch.home).magnitude;
        check(!watch.Airborne && move>.08f && Abs(watch.footing-watch.home.y)<.22f,
            $"keeper crossed {move:F2} m of its own accord");
        yield return LiftWaterCheck(drive,check,watch);

        ResetCourt();Away(true);
        var station=bank[3];
        watch.stun=3;
        hunt.Tick(station,null,.001f);
        Look("Pier",station,P(0,3.17f,8.08f));
        float highFoot=watch.footing;
        var target=P(0,0,8.08f);
        target.y=station.y+1.69f;
        bool cut=Shoot(channel,station+up*1.69f,target,meteor);
        Physics.SyncTransforms();
        hunt.Tick(station,null,.016f);
        check(cut && channel.Broken && !drive.Delivering && drive.Drawing && !stair.Broken &&
            !landing.Broken && gallery.Broken && roof.Broken && seal.Broken && item.vessel.Broken &&
            watch.Airborne && Abs(watch.root.position.y-highFoot)<.1f,
            $"keeper bearing loss, tray={channel.Broken}, balcony={gallery.Broken}, case={item.vessel.Broken}, fall={watch.Airborne}");
        for(int i=0;i<125;i++)hunt.Tick(station,null,1f/60);
        check(!watch.Airborne && watch.Alive && Abs(watch.footing-beneath.y)<.179f,
            $"keeper landed from {highFoot:F2} on {watch.footing:F2}, bank={beneath.y:F2}");
        yield return new WaitForSeconds(1.73f);
        Physics.SyncTransforms();
        Look("Ruin",At(10.84f,10.59f),Soil(item.point)+up*1.05f);
        Away(false);
        // Falling cornices can settle over the coffer. Break only loose
        // fragments along the real pickup corridor with targeted impacts.
        int cuts=0;
        for(int k=0;k<6;k++)
        {
            int before=cuts;
            for(int i=3;i<bank.Length;i++)
            {
                var origin=bank[i-1]+up*.99f;
                var end=bank[i]+up*.99f;
                foreach(var stone in Physics.OverlapCapsule(origin,end,.914f))
                {
                    if(!world.IsLoose(stone))continue;
                    var hit=stone.ClosestPoint(origin);
                    if(props.Focus(stone,hit,(end-origin).normalized,meteor))cuts++;
                }
            }
            if(cuts==before)break;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.12f);
        }
        check(WalkRoute("Keeper under fallen works",bank),$"keeper bank walk after collapse, {cuts} debris cuts");
        treasures.Tick(Player,game);
        check(treasures.Near==item && Abs(item.fragment.position.y-Soil(item.point).y-1.05f)<.08f,
            $"keeper prize at {item.fragment.position:F2}, reached on foot at {Player:F2}");
        LookAtTarget(item.fragment.position);
        Capture("JadeKeeperCache",tick:false);
        int xp=game.xp;
        using var driver=new FieldInput(this);
        yield return driver.Tap(Key.E);
        yield return driver.Tap(Key.E);
        check(item.Taken(game) && game.Valid() && game.xp==xp+item.xp && files.Read(files.Slot) is {} save &&
            item.Taken(save),$"keeper ember banked once (+{game.xp-xp} XP), saved");
        check(WalkRoute("Keeper exit",bank,true),"keeper returns to road after collapse");
        ResetCourt();Away(true);
        treasures.Tick(LiftApproach,game);
        check(!channel.Broken && drive.Delivering && !gallery.Broken && !seal.Broken && !item.vessel.Broken &&
            !item.fragment.gameObject.activeSelf && Abs(watch.footing-highFoot)<.055f,
            $"keeper reset restores high patrol and supports, prize stays claimed. Walked {routeMetres-start:F1} m");
    }
}
