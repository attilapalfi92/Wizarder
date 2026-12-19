using UnityEngine;
using static UnityEngine.Mathf;
using static HuntingArt.Form;
using Kind=CreatureArt.Species;

public sealed partial class Courtyard
{
    // Use the intact aqueduct's 2 m pier and the adjacent open arch.
    // A stationary target centred behind the pier used to trap pursuers
    // in a two-step oscillation. Track both feet and body around the edge.
    void AqueductPursuit(Hunt hunt,System.Action<bool,string> check)
    {
        const int cover=Physics.DefaultRaycastLayers & ~(1<<12);
        var runner=hunt.At(10);
        var home=runner.home;
        foreach(int rate in new[]{24,60})
        foreach(bool blocked in new[]{false,true})
        {
            float x=blocked?57:53;
            runner.home=new(x,0,-112);
            hunt.Reset();combat.Reset();combat.Step(2);
            for(int i=0;i<hunt.Count;i++)if(i!=runner.Id)hunt.RemoveSlain(i);
            runner.root.gameObject.SetActive(true);
            runner.pursuit=13;
            var player=new Vector3(x,Marches.Height(x,-124),-124);
            Physics.SyncTransforms();
            bool hidden=Physics.Linecast(runner.Center,player+Vector3.up,out var pier,cover,QueryTriggerInteraction.Ignore);
            bool valid=hidden==blocked && (!hidden || pier.collider.name=="Aqueduct pier");
            float widest=0,seconds=0,depth=0;
            float dt=1f/rate;
            while(seconds<12 && combat.Health==100)
            {
                combat.Step(dt);hunt.Tick(player,combat,dt);
                seconds+=dt;
                var pos=runner.root.position;
                if(pos.z> -120)widest=Max(widest,Abs(pos.x-x));
                if(hidden && Physics.ComputePenetration(runner.hitbox,pos,runner.root.rotation,
                    pier.collider,pier.transform.position,pier.transform.rotation,out _,out float overlap))
                    depth=Max(depth,overlap);
                if(runner.windup>0 || runner.attack>0)
                    valid&=!Physics.Linecast(runner.Center,player+Vector3.up,cover,QueryTriggerInteraction.Ignore);
            }
            check(valid && depth<.01f && combat.Health==90 && (blocked?widest>1.22f:widest<.12f),
                $"aqueduct at {rate} Hz, blocked {blocked}, hit after {seconds:F1} s, lateral {widest:F2} m, penetration {depth:F3} m");
        }
        runner.home=home;
        hunt.Reset();combat.Reset();
    }

    void PatrolPressure(Hunt hunt,System.Action<bool,string> check)
    {
        // Test living pairs from the placed bands. Use a high platform to
        // control which sightline is blocked. Nothing is written to a save.
        const float dt=1f/30;
        var wall=new GameObject("Sentry cover test");
        var obstacle=wall.AddComponent<BoxCollider>();
        wall.SetActive(false);
        bool quiet=true;
        for(int j=0;j<hunt.Count;j++)
        {
            var m=hunt.At(j);
            if(m.BaseLevel<8 || m.Elite)quiet&=m.sentry==null;
        }
        check(quiet,"no support calls from the opening patrols or guardians");
        foreach(var (kind,form) in new[]{(Kind.Mire,Mortar),(Kind.Forester,Furrow),(Kind.Jackal,Fangs),(Kind.Ram,Crownfall)})
        {
            Hunt.Mob victim=null;
            for(int j=0;j<hunt.Count;j++)
                if(hunt.At(j).sentry?.species==kind){victim=hunt.At(j);break;}
            if(victim==null){check(false,"missing sentry for "+kind);continue;}
            var sentry=victim.sentry;
            bool Trial(int mode)
            {
                hunt.Reset();hunt.PlayerLevel=sentry.Level;
                combat.Reset();combat.Step(2);
                var post=sentry.home+Vector3.up*200;
                var target=post+Vector3.forward*25;
                sentry.root.gameObject.SetActive(true);
                victim.root.gameObject.SetActive(true);
                sentry.root.SetPositionAndRotation(post,Quaternion.identity);
                victim.root.position=post+Vector3.right*7;
                // 1 blocks sight of the ally. 2 blocks the shot. 3 puts
                // up cover after lock. 4 dodges into clear ground.
                obstacle.size=mode==1?new(.5f,9,5):new(9,9,.5f);
                wall.transform.position=post+(mode==1?Vector3.right*3:Vector3.forward*12);
                wall.SetActive(mode is 1 or 2);
                Physics.SyncTransforms();
                if(mode==5)hunt.Hit(sentry.hitbox,1,Vector3.back);
                hunt.Hit(victim.hitbox,32,Vector3.back);
                bool warned=false,fired=false,dodged=false;
                int starts=0;
                for(int i=0;i<130;i++)
                {
                    combat.Step(dt);
                    if(mode==4 && sentry.attack>0 && !dodged)dodged=combat.Evade(Vector3.right);
                    target+=combat.Move(Vector3.zero)*dt;
                    combat.Track(target,dt);
                    sentry.Recover(dt);
                    bool alert=Hunt.Engage(sentry,target,post,(target-post).sqrMagnitude,dt);
                    if(mode is 1 or 2 or 5)return !sentry.assisted && sentry.assist==0;
                    bool starting=sentry.windup<=0;
                    combat.Prepare(sentry,target,alert,dt);
                    if(starting && sentry.windup>0)starts++;
                    if(sentry.windup>0)
                        warned|=combat.Threat==sentry && sentry.art.form==form && sentry.art.assisting &&
                            sentry.art.Lanes==1 && sentry.art.Targets==1;
                    if(mode==3 && sentry.Committed && !wall.activeSelf)
                    {
                        wall.SetActive(true);
                        Physics.SyncTransforms();
                    }
                    if(i==82)hunt.Hit(victim.hitbox,32,Vector3.back);
                    fired|=sentry.attack>0;
                    combat.Resolve(sentry,target);
                }
                return starts==1 && warned && fired && sentry.pursuit==0 &&
                       (mode==0?combat.Health<100:combat.Health==100) && (mode!=4 || dodged);
            }
            bool response=Trial(0),ally=Trial(1),cover=Trial(2),late=Trial(3),evade=Trial(4),injury=Trial(5);
            check(response && ally && cover && late && evade && injury,
                $"{sentry.Title} one reply at 25 m {response}, blocked ally {ally}, cover {cover}/{late}, dodge {evade}, wounded {injury}");
        }
        wall.SetActive(false);Destroy(wall);
        hunt.Reset();hunt.PlayerLevel=1;
        // Sample the march from a distant blast to the first legal cast.
        // Only the pursuit radius expands. A hit never grants a longer shot.
        foreach(var m in hunt.Elites)
        {
            combat.Reset();combat.Step(2);
            var start=m.home+Vector3.up*200;
            var player=start+Vector3.right*99;
            m.root.SetPositionAndRotation(start,Quaternion.identity);
            m.root.gameObject.SetActive(true);
            Physics.SyncTransforms();
            bool valid=!Hunt.Engage(m,player,start,99*99,dt);
            hunt.Blast(m.Center+Vector3.right*2,Vector3.left);
            valid&=m.hp<m.MaxHP;
            for(int step=0;step<=81;step++)
            {
                var point=start+Vector3.right*step;
                m.root.position=point;
                int distance=99-step;
                valid&=Hunt.Engage(m,player,point,distance*distance,dt);
                combat.Step(dt);m.Recover(dt);
                combat.Prepare(m,player,true,dt);
                if(m.windup>0)
                {
                    valid&=distance<=(m.species==Kind.Warden?21:39);
                    break;
                }
            }
            check(valid && m.windup>0,m.Title+" responds to the 99 m blast within normal cast range");
            m.root.gameObject.SetActive(false);
        }
        var first=hunt.At(10);
        hunt.Hit(first.hitbox,1,Vector3.back);
        var court=new Vector3(0,0,-6);
        check(!Hunt.Engage(first,court,first.root.position,(court-first.root.position).sqrMagnitude,dt),
            "hits cannot lead pursuit into the High Court");
        hunt.Reset();combat.Reset();
        // A real controller and the live pack, following the chart's road.
        // Compare a straight sprint before and after kindling, then repeat
        // the high routes with a roll onto the left shoulder of the road.
        void Sprint(int camp,params Vector2[] road)
        {
            for(int trial=0;trial<(camp==5?2:3);trial++)
            {
                bool blessed=trial==1,evade=trial==2;
                hunt.Reset();combat.Reset();combat.Step(2);
                if(blessed)combat.Bless();
                var p=Marches.Hearths[camp];
                walker.enabled=false;
                walker.transform.position=new(p.x,Marches.Height(p.x,p.y)+.15f,p.y);
                walker.enabled=true;
                walker.Move(Vector3.down*.35f);
                int leg=0,warnings=0,contacts=0,rolls=0;
                var winding=new bool[hunt.Count];
                float elapsed=0;
                while(leg<road.Length && !combat.Dead && elapsed<11)
                {
                    var change=new Vector3(road[leg].x-Player.x,0,road[leg].y-Player.z);
                    // The centre waypoint is also the guardian's home.
                    // Keep the lateral gain of the dodge through the pass.
                    if(evade && rolls>0 && leg==2)change.x-=3.6f;
                    if(change.sqrMagnitude<.45f*.45f){leg++;continue;}
                    combat.Step(dt);
                    var run=Vector3.ClampMagnitude(change/dt,9);
                    if(evade && combat.DodgeReady>=1)
                    {
                        foreach(var m in hunt.Elites)
                        {
                            if(m.attack<=0 || m.connected || !m.art.Live ||
                               !m.art.Contains(m.strikePhase,m.strikePhase+.125f,Player+run*.09f))continue;
                            if(combat.Evade(Vector3.Cross(Vector3.up,run)))rolls++;
                            break;
                        }
                    }
                    walker.Move(combat.Move(run)*dt+Vector3.down*.2f);
                    int hp=combat.Health;
                    hunt.Tick(Player,combat,dt);
                    for(int i=0;i<winding.Length;i++)
                    {
                        bool now=hunt.At(i).windup>0;
                        if(now && !winding[i])warnings++;
                        winding[i]=now;
                    }
                    if(combat.Health<hp)contacts++;
                    elapsed+=dt;
                    Physics.SyncTransforms();
                }
                bool result=evade?rolls>0 && leg==road.Length && !combat.Dead:
                    (combat.Dead || leg==road.Length) && (blessed || contacts>0);
                check(result && warnings>0 && hunt.PlayerLevel==1,
                    $"level one {Hearthfires.Name(camp)} sprint, blessing {blessed}, warnings {warnings}, hits {contacts}, rolls {rolls}, hp {combat.Health}, {elapsed:F1} s, at {Player:F1}");
            }
        }
        Sprint(5,new(0,-295),new(11,-295),new(21,-299));
        Sprint(8,new(132,-469),new(111,-492),new(114,-515),new(99,-525));
        Sprint(9,new(4,-562),new(-1,-586),new(-12,-610),new(-12,-628));
        AqueductPursuit(hunt,check);
        hunt.Reset();combat.Reset();
    }
}
