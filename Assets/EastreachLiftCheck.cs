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
        var piers=new Part[3];
        float shallowest=float.PositiveInfinity,deepest=0;
        for(int i=0;i<piers.Length;i++)
        {
            var pier=piers[i]=world.Find(NoriaDrive.Pier,LiftPoint(0,0,LiftPierZ(i)));
            if(pier==null || !pier.above.Contains(channel))
            {
                check(false,$"missing pier {i+1} or support");yield break;
            }
            var t=pier.obj.transform;
            for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)
            {
                var corner=t.TransformPoint(a*1.32f,pier.original.bounds.min.y,b*1.03f);
                float depth=Marches.Height(corner.x,corner.z)-corner.y;
                shallowest=Min(shallowest,depth);
                deepest=Max(deepest,depth);
            }
        }
        check(shallowest>.15f && deepest<2.97f,
            $"keeper 27 pier sockets embedded {shallowest:F3}–{deepest:F3} m below local grade");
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
                ground.collider!=(i<28?stair:landing).collider || Abs(ground.point.y-top.y)>.02f)
            {
                Debug.Log($"Keeper tread {i+1}, expected {top:F3}, found {ground.collider} at {ground.point:F3}");
                continue;
            }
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
        var vista=P(-24.7f,17.82f,26.11f);
        transform.SetPositionAndRotation(vista,Quaternion.LookRotation(P(-2.6f,8.11f,10.52f)-vista));
        Capture("JadeKeeperWalk",tick:false);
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
        // Include the whole patrol envelope at rest, before the guard
        // can take a step away from a projecting lip of the flume.
        bool RoomForWatch()
        {
            float radius=watch.data.Radius*watch.data.Size;
            var feet=watch.root.position;
            var low=feet+up*(radius+.2f);
            var high=feet+up*Max(radius+.2f,watch.data.Height*watch.data.Size-radius);
            var nearby=Physics.OverlapCapsule(low,high,radius,Physics.DefaultRaycastLayers & ~(1<<12),
                QueryTriggerInteraction.Ignore);
            if(nearby.Length>0)Debug.Log($"Keeper {feet:F3}, width {radius*2:F3} m meets {nearby[0].name}");
            return nearby.Length==0 && (feet-watch.home).sqrMagnitude<.001f;
        }
        check(RoomForWatch(),"keeper starts clear of the channel rails");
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
        bool HitPier(int i,Vector3 from)
        {
            var target=P(0,0,LiftPierZ(i));
            target.y=from.y+1.69f;
            return Shoot(piers[i],from+up*1.69f,target,meteor);
        }
        var previousTrace=world.traceContact;
        world.traceContact=gallery;
        bool firstPier=HitPier(0,station);
        bool clean=firstPier && piers[0].Broken && !channel.Broken && !gallery.Broken && !item.vessel.Broken;
        yield return new WaitForSeconds(.87f);
        world.traceContact=previousTrace;
        Physics.SyncTransforms();
        drive.ShowFlow();
        bool bed=Physics.Raycast(LiftWatch+up*.24f,Vector3.down,out var path,.51f,1<<11) &&
            path.collider==channel.collider;
        check(clean && !piers[1].Broken && !piers[2].Broken && !channel.Broken && !gallery.Broken &&
            !item.vessel.Broken && !seal.Broken && !roof.Broken && drive.Delivering && bed,
            $"keeper first pier falls, two piers hold the flowing channel and prize. Clean loss={clean}, "+
            $"bed={bed}, flow={drive.Delivering}, pier damage={piers[0].damage}/{piers[1].damage}/{piers[2].damage}, "+
            $"channel={channel.damage}, gallery={gallery.damage}, roof={roof.damage}, seal={seal.damage}, case={item.vessel.damage}");
        Look("Held",At(9.46f,5.94f),P(0,5.32f,12.12f));
        station=bank[4];
        bool cut=HitPier(1,station);
        Physics.SyncTransforms();
        hunt.Tick(station,null,.016f);
        check(cut && piers[1].Broken && !piers[2].Broken && channel.Broken && !drive.Delivering && drive.Drawing && !stair.Broken &&
            !landing.Broken && gallery.Broken && roof.Broken && seal.Broken && item.vessel.Broken &&
            watch.Airborne && Abs(watch.root.position.y-highFoot)<.1f,
            $"keeper bearing loss, tray={channel.Broken}, balcony={gallery.Broken}, case={item.vessel.Broken}, fall={watch.Airborne}");
        for(int i=0;i<125;i++)hunt.Tick(station,null,1f/60);
        check(!watch.Airborne && watch.Alive && Abs(watch.footing-beneath.y)<.179f,
            $"keeper landed from {highFoot:F2} on {watch.footing:F2}, bank={beneath.y:F2}");
        yield return new WaitForSeconds(1.73f);
        Physics.SyncTransforms();
        // The gallery can land across either bank. Start the photograph
        // from a reachable, unobstructed spot beside the real wreckage.
        bool outlook=false;
        foreach(var spot in new[]{At(13.1f,13.65f),At(15.26f,9.76f),At(12.58f,5.3f),At(15.33f,17.22f)})
        {
            if(Physics.CheckCapsule(spot+up*.54f,spot+up*1.83f,.411f,RidgeMask))continue;
            Look("Ruin",spot,P(0,2.1f,15.04f));
            if(Physics.CheckSphere(transform.position,.127f,RidgeMask))continue;
            outlook=true;
            break;
        }
        check(outlook,"keeper ruin visible from an open bank");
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
        check(RoomForWatch(),"keeper returns to a clear crossing after a fall");
        check(!piers[0].Broken && !piers[1].Broken && !piers[2].Broken &&
            !channel.Broken && drive.Delivering && !gallery.Broken && !seal.Broken && !item.vessel.Broken &&
            !item.fragment.gameObject.activeSelf && Abs(watch.footing-highFoot)<.055f,
            $"keeper reset restores high patrol and supports, prize stays claimed. Walked {routeMetres-start:F1} m");

        // Undercut the bank beside the plinth after reset. This path goes
        // through the terrain's loss-of-footing rules, not the pier collider.
        var edge=At(1.57f,LiftPierZ(0));
        bool dug=props.GroundImpact(edge,3.58f,meteor);
        Marches.ApplyCraters();Physics.SyncTransforms();
        float sinking=edge.y-Marches.Height(edge.x,edge.z);
        check(dug && sinking>.45f && piers[0].Broken && !piers[1].Broken && !piers[2].Broken &&
            !channel.Broken && drive.Delivering && !gallery.Broken,
            $"keeper plinth undermined by {sinking:F2} m, two surviving legs hold after reset");
        ResetCourt();Away(true);
        check(!piers[0].Broken && Abs(Marches.Height(edge.x,edge.z)-edge.y)<.019f &&
            drive.Delivering,"keeper returns to firm soil");
    }
}
