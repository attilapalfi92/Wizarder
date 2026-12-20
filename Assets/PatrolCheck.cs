using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static HuntingArt.Form;
using Kind=CreatureArt.Species;

public sealed partial class Courtyard
{
    // Run with -patrolCheck. Population and path tests use the real build's
    // colliders. The isolated strike tests do not write to a journey slot.
    IEnumerator PatrolCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool test,string details)
        {
            ok&=test;Debug.Log($"Patrol {test} {details}");
        }
        var hunt=props.hunt;
        int wounded=0,slain=0;
        hunt.Wounded=(_,amount)=>wounded+=amount;
        hunt.Slain=_=>slain++;
        hunt.SetCampaign(true,1);
        PaceCheck(hunt,Check);
        var keeper=hunt.Elites[9];
        bool ordered=hunt.Count>=200 && hunt.Elites.Length==10;
        float hearth=100,spacing=100;
        int blocked=0,active=0;
        int species=0;
        const int scenery=Physics.DefaultRaycastLayers & ~(1<<12);
        for(int i=0;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            ordered &= m.Id==i && m.Alive && m.Elite==(i<10 || m.Legacy>=0) && m.MaxHP==m.hp;
            if(m.Legacy>=0)ordered&=hunt.Legacies[m.Legacy]==m && m.regalia;
            if(m.Legacy==Hunt.Rook)ordered&=!m.Shield && m.quill && m.quill.enabled;
            if(i<10)ordered&=hunt.Elites[i]==m &&
                (i==0 || m.Level>hunt.At(i-1).Level && m.MaxHP>hunt.At(i-1).MaxHP);
            foreach(var camp in Marches.Hearths)
                hearth=Min(hearth,(camp-new Vector2(m.home.x,m.home.z)).magnitude);
            for(int j=0;j<i;j++)spacing=Min(spacing,(m.home-hunt.At(j).home).magnitude);
            species|=1<<(int)m.species;
            float radius=Clamp(m.data.Radius*m.data.Size,.31f,.74f);
            var feet=m.root.position;
            var low=feet+Vector3.up*(radius+.2f);
            var high=feet+Vector3.up*Max(radius+.2f,m.data.Height*m.data.Size-radius);
            var overlaps=Physics.OverlapCapsule(low,high,radius,scenery,QueryTriggerInteraction.Ignore);
            if(overlaps.Length>0)
            {
                Debug.Log($"Blocked {i} {m.Title} at {feet} by {overlaps[0].name}");
                blocked++;
            }
        }
        Check(ordered && species==(1<<CreatureArt.Catalog.Length)-1,$"{hunt.Count} persistent IDs, every species, level-ordered guardians");
        Check(blocked==0 && hearth>15 && spacing>=4,$"{blocked} overlaps, nearest camp {hearth:F1} m, nearest pair {spacing:F1} m");
        // At level parity measure the longest quiet stretch from the home
        // positions. The actual patrols move a few metres in either direction.
        hunt.PlayerLevel=38;
        float longest=0;
        int peak=0;
        foreach(var road in Marches.Trails)
        {
            float quiet=0;
            for(int j=1;j<road.Length;j++)
            {
                float length=(road[j]-road[j-1]).magnitude;
                int steps=CeilToInt(length);
                for(int k=1;k<=steps;k++)
                {
                    var p=Vector2.Lerp(road[j-1],road[j],k/(float)steps);
                    quiet+=length/steps;
                    int nearby=0;
                    for(int id=0;id<hunt.Count;id++)
                    {
                        var m=hunt.At(id);
                        float radius=Hunt.AlertDistance(m);
                        var range=(p-new Vector2(m.home.x,m.home.z)).sqrMagnitude;
                        if(range<=radius*radius)quiet=0;
                        // Add twelve metres to the draw range as a margin
                        // for walking and the turning radius of flyers.
                        if(range<=115*115)nearby++;
                    }
                    peak=Max(peak,nearby);
                    longest=Max(longest,quiet);
                }
            }
        }
        hunt.PlayerLevel=1;
        Check(longest<90,$"longest stretch outside enemy notice along any road {longest:F1} m");
        Check(peak<=73,$"peak {peak} patrol homes within draw distance plus 12 m of any road sample");
        var first=hunt.At(10);
        hunt.Tick(first.root.position);
        for(int i=0;i<hunt.Count;i++)if(hunt.At(i).root.gameObject.activeSelf)active++;
        Check(active>0 && active<64 && first.root.gameObject.activeSelf && !keeper.root.gameObject.activeSelf,
            $"{active} nearby creatures active");
        bool killed=hunt.Hit(first.hitbox,32,Vector3.back) && first.Alive &&
            hunt.Hit(first.hitbox,32,Vector3.back) && !first.Alive && !hunt.Hit(first.hitbox,32,Vector3.back);
        Check(killed && wounded==first.MaxHP && slain==1 && hunt.Kills==1,"damage capped, XP callback exactly once");
        float defense=keeper.ControlFactor;
        float harm=keeper.Harm;
        keeper.windup=.67f;
        for(int i=0;i<20;i++)hunt.Hit(keeper.hitbox,50,Vector3.back,.64f);
        Check(keeper.MaxHP-keeper.hp<=30 && keeper.stun==0 && keeper.windup>0 && keeper.pursuit>0 &&
            keeper.ice<.1f && defense<.1f && harm>4,"distant level gap resists repeated stun and frost");
        hunt.PlayerLevel=38;
        Check(keeper.Harm<harm*.47f && keeper.ControlFactor>defense*4,"parity restores normal damage and control");
        int Held(Hunt.Mob m)
        {
            int ticks=0;
            for(int i=0;i<120;i++)
            {
                m.Recover(1f/60);
                m.Restrain(.14f);
                if(m.stun>0)ticks++;
            }
            return ticks;
        }
        int matched=Held(hunt.At(11)),boss=Held(keeper);
        Check(matched==120 && boss>24 && boss<60,$"2 s suspension held common foe {matched} ticks and guardian {boss}");
        Check(hunt.RemoveSlain(9) && !hunt.RemoveSlain(9) && !hunt.RemoveSlain(-1) && slain==1,
            "restored guardian silent, no double reward");
        hunt.SetCampaign(false,1);
        Check(hunt.Count==73 && hunt.Elites.Length==0 && hunt.Witness.Host.Level==1 && !hunt.GraveKeeper.Elite,"legacy pack restored");
        hunt.SetCampaign(true,38);
        Check(keeper==hunt.At(9) && keeper.Alive && hunt.Elites[0]==hunt.GraveKeeper && hunt.Elites[4]==hunt.Witness.Host,
            "campaign reuses original persistent guardian rigs");
        hunt.Wounded=null;hunt.Slain=null;

        // Compare integrated dodge displacements including a slow frame
        // straddling the final partial step and ordinary movement resuming.
        foreach(int rate in new[]{24,60,144,0})
        {
            combat.Reset();
            float seconds=0;
            Vector3 moved=default;
            bool valid=true;
            for(int i=0;seconds<.6f;i++)
            {
                float dt=rate>0?1f/rate:(i%3==0?.134f:.027f);
                combat.Step(dt);
                if(i==0)valid&=combat.Evade(Vector3.right);
                moved+=combat.Move(Vector3.forward*3.9f)*dt;
                seconds+=dt;
                valid&=!combat.Evade(Vector3.left);
                valid&=combat.DashDirection==Vector3.right && (combat.Dodging?
                    Abs(combat.DodgePhase-seconds/.32f)<.001f:combat.DodgePhase<0);
            }
            combat.Step(1);
            valid&=combat.Evade(Vector3.left);
            Check(valid && Abs(moved.x-.32f*(5.1f+19.6f/PI))<.0002f &&
                Abs(moved.z-3.9f*(seconds-.32f))<.0002f,$"dodge rate {rate} integrated {moved.x:F4} m");
        }

        // Keep a new player’s first shot lined up while reading prompts.
        hunt.Reset();
        for(int id=0;id<hunt.Count;id++)if(id!=first.Id)hunt.RemoveSlain(id);
        var gateSight=first.Center;
        var inside=new Vector3(0,0,-6);
        for(int i=0;i<170;i++)hunt.Tick(inside,null,1f/30);
        Check(first.watchGate && Vector3.Distance(first.Center,gateSight)<.01f,
            "opening pilgrim holds the sightline while the player is in the court");
        hunt.Hit(first.hitbox,1,Vector3.back);
        for(int i=0;i<30;i++)hunt.Tick(inside,null,1f/30);
        Check(!first.watchGate && Vector3.Distance(first.Center,gateSight)>.25f,
            "a hit from inside the court releases the guard");
        // Let the actual first pilgrim approach, turn, commit and swing
        // against both a stationary player and a step taken during its tell.
        for(int trial=0;trial<2;trial++)
        {
            hunt.Reset();
            for(int id=0;id<hunt.Count;id++)if(id!=first.Id)hunt.RemoveSlain(id);
            combat.Reset();combat.Step(2);
            var stand=first.root.position+Vector3.forward*7.4f;
            bool warned=false,dodged=false;
            const float step=1f/60;
            for(int i=0;i<360;i++)
            {
                combat.Step(step);
                if(trial==1 && first.windup>0 && first.tell>.71f && !dodged)
                    dodged=combat.Evade(Vector3.right);
                stand+=combat.Move(Vector3.zero)*step;
                stand.y=Marches.Height(stand.x,stand.z);
                hunt.Tick(stand,combat,step);
                warned|=combat.Threat==first;
                if(first.connected)break;
            }
            Check(!first.watchGate && warned && first.connected && (trial==0?combat.Health==90:dodged && combat.Health==100),
                trial==0?"opening pilgrim closes and hits":"lateral dodge clears the committed cleaver");
        }
        // Off the road the same pilgrim keeps a walking pose on a smaller
        // update budget. An alert immediately restores its combat clock.
        hunt.Reset();
        for(int id=0;id<hunt.Count;id++)if(id!=first.Id)hunt.RemoveSlain(id);
        var doorstep=first.root.position;
        var distant=doorstep+Vector3.right*83;
        int strides=0;
        for(int i=0;i<120;i++)
        {
            float angle=first.angle;
            hunt.Tick(distant,null,1f/120);
            if(first.angle!=angle)strides++;
        }
        Check(first.root.gameObject.activeSelf && first.distant && strides is >=9 and <=13,
            $"distant pilgrim walked on {strides} of 120 frames");
        combat.Reset();combat.Step(2);
        first.pursuit=2;first.cooldown=1;
        bool alert=true;
        for(int i=1;i<=24;i++)
        {
            combat.Step(1f/120);
            hunt.Tick(distant,combat,1f/120);
            alert&=Abs(first.cooldown-(1-i/120f))<.0001f;
        }
        Check(alert,"distant pursuit advances combat on every frame");
        first.root.position+=Vector3.left*58;
        first.stun=.11f;first.ice=.18f;
        for(int i=0;i<15;i++)hunt.Tick(distant+Vector3.right*32,null,1f/60);
        Check(!first.root.gameObject.activeSelf && first.ice==0 && first.stun==0 &&
            !first.retreat && first.pursuit==0 && (first.root.position-doorstep).sqrMagnitude<.01f,
            "retreat out of view returns home, frost and stun expire");
        // Verify the actual bank as well as the isolated time-step trial.
        // This patrol can hear the gallery but starts outside its walls.
        hunt.Reset();
        Hunt.Mob hart=null;
        for(int id=10;id<hunt.Count;id++)
        {
            var animal=hunt.At(id);
            if(animal.species==Kind.Hart && animal.layered &&
                Rookery.Reserve(animal.home.x,animal.home.z,18)){hart=animal;break;}
        }
        Check(hart!=null,"hart on the Rookery approach");
        if(hart!=null)
        {
            var origin=hart.root.position;
            float radius=hart.data.Radius*hart.data.Size;
            var low=origin+Vector3.up*(radius+.2f);
            var high=origin+Vector3.up*Max(radius+.2f,hart.data.Height*hart.data.Size-radius);
            bool exterior=!Rookery.Contains(origin) && !Physics.CheckCapsule(low,high,radius,
                1<<11,QueryTriggerInteraction.Ignore) && Abs(origin.y-Marches.Height(origin.x,origin.z))<.04f;
            Check(exterior,$"hart {hart.Id} at {origin:F2} stands on the outer bank, clear of the gallery");
            // A short charge is only legitimate if a real obstacle was
            // in the animal's path. Retain the eastward run, and exercise
            // the opposite shoulder as well until one lane is clear.
            bool Charge(Vector3 dir)
            {
                hunt.Reset();
                for(int id=0;id<hunt.Count;id++)if(id!=hart.Id)hunt.RemoveSlain(id);
                combat.Reset();combat.Step(2);
                var quarry=origin+dir*6.11f;
                quarry.y=Marches.Height(quarry.x,quarry.z);
                bool obscured=Physics.Linecast(hart.Center,quarry+Vector3.up,out var screen,scenery,
                    QueryTriggerInteraction.Ignore);
                bool warned=false;
                float error=0,expected=7.245f;
                string obstruction=obscured?screen.collider.name:"clear";
                for(int k=0;k<150;k++)
                {
                    const float tick=1f/60;
                    var start=hart.root.position;
                    var eye=hart.Center;
                    float probe=hart.hitbox.radius*hart.data.Size+.08f;
                    eye.y=Max(eye.y,start.y+probe+.48f);
                    if((hart.attack>0 || hart.windup>0 && hart.windup<=tick) &&
                        Physics.SphereCast(eye,probe,dir,out var hit,.75f,scenery,QueryTriggerInteraction.Ignore))
                    {
                        float stop=Vector3.Dot(start-origin,dir)+Max(0,hit.distance-.04f);
                        if(stop<expected){expected=stop;obstruction=hit.collider.name;}
                    }
                    combat.Step(tick);
                    hunt.Tick(quarry,combat,tick);
                    warned|=combat.Threat==hart;
                    var feet=hart.root.position;
                    error=Max(error,Abs(feet.y-Marches.Height(feet.x,feet.z)));
                    if(warned && hart.windup<=0 && hart.attack<=0)break;
                }
                float travel=Vector3.Dot(hart.root.position-origin,dir);
                bool clear=!obscured && expected>=7.245f;
                bool contact=hart.connected && combat.Health<100;
                bool valid=obscured?!contact:warned && Abs(travel-expected)<.02f &&
                    (clear?contact:contact==(travel>4.6f));
                Check(valid && error<.11f,
                    $"outer bank {dir:F2} charge {travel:F2}/{expected:F2} m, {obstruction}, warned {warned}, ground offset {error:F3} m, HP {combat.Health}");
                return clear && contact;
            }
            Check(Charge(Vector3.right) || Charge(Vector3.left),
                "a full unobstructed 7.245 m charge on the outer bank");
        }
        hunt.Reset();
        var stage=new Vector3(0,200,0);
        var mark=stage+Vector3.forward*7;
        bool RushCase(Kind kind,float range,float distance)
        {
            Hunt.Mob m=null;
            for(int i=10;i<hunt.Count;i++)if(hunt.At(i).species==kind){m=hunt.At(i);break;}
            if(m==null)return false;
            bool valid=true;
            m.root.gameObject.SetActive(true);
            for(int run=0;run<4;run++)
            {
                combat.Reset();combat.Step(2);
                var aim=stage+Vector3.forward*range;
                bool sidestep=run==3;
                var target=sidestep?aim+Vector3.right*3.2f:aim;
                m.root.SetPositionAndRotation(stage,Quaternion.identity);
                // A hart on the Rookery route can stand on multiple levels.
                // Move its support plane along with this isolated test stage.
                m.footing=stage.y;
                m.cooldown=m.windup=m.stun=m.attack=0;
                m.ice=run==2?2:0;
                combat.Prepare(m,aim,true,.02f);
                valid&=m.windup>0;
                float moved=0;
                for(int i=0;i<160 && (m.windup>0 || m.attack>0);i++)
                {
                    // The long release step crosses the end of the warning.
                    // Following frames may also skip the contact point.
                    float dt=run==0?1f/60:i==0?.17f+m.windup:i%2==1?.327f:.083f;
                    combat.Step(dt);
                    combat.Prepare(m,i==0?aim:target,true,dt);
                    moved+=Combat.Rush(m)*dt;
                    float leap=m.attack>0 && kind is Kind.Jackal or Kind.Weaver?
                        (kind==Kind.Jackal?.53f:.68f)*Sin(PI*m.strikePhase):0;
                    m.root.position=stage+m.course*moved+Vector3.up*leap;
                    combat.Resolve(m,target);
                }
                bool hit=Abs(moved-distance)<.001f && (combat.Health==100)==sidestep;
                if(!hit)Debug.Log($"Rush {kind} {m.Id} trial {run}, moved {moved:F4}/{distance:F4}, HP {combat.Health}, footing {m.footing:F2}");
                valid&=hit;
            }
            m.root.gameObject.SetActive(false);
            return valid;
        }
        Check(RushCase(Kind.Pilgrim,2.42f,1.4994f) && RushCase(Kind.Husk,2.21f,1.7928f),
            "undead melee at regular rate, across a hitch, in frost and after a sidestep");
        Check(RushCase(Kind.Scourge,3.65f,1.485f) && RushCase(Kind.Colossus,4.41f,.767f),
            "sting and slam can reach a target at the end of the warning");
        Check(RushCase(Kind.Hart,6.71f,7.245f) && RushCase(Kind.Tusk,6.4f,6.888f) &&
            RushCase(Kind.Jackal,7.6f,7.598f) && RushCase(Kind.Weaver,4.3f,4.4f),
            "charging beasts sweep each crossed interval and stop at the same distance");
        hunt.Reset();
        var mate=hunt.At(11);
        first.root.position=stage+Vector3.right*.18f;
        mate.root.position=stage-Vector3.right*.18f;
        first.root.gameObject.SetActive(true);mate.root.gameObject.SetActive(true);
        Physics.SyncTransforms();
        Check(hunt.Separate(first,Vector3.forward).x>.33f && hunt.Separate(mate,Vector3.forward).x<-.33f,
            "two pursuers separate in opposite directions");
        first.root.gameObject.SetActive(false);mate.root.gameObject.SetActive(false);
        Hunt.Mob guard=null,bearer=null;
        for(int i=10;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            if(m.Shield)guard??=m;
            if(m.Lantern)bearer??=m;
        }
        Check(guard!=null && bearer!=null && !first.Shield && !mate.Lantern,"undead variants follow the opening solos");
        if(guard!=null && bearer!=null)
        {
            guard.root.SetPositionAndRotation(stage,Quaternion.identity);
            bearer.root.SetPositionAndRotation(mark,Quaternion.identity);
            guard.root.gameObject.SetActive(true);bearer.root.gameObject.SetActive(true);
            hunt.Animate(guard,false);hunt.Animate(bearer,false);
            Physics.SyncTransforms();
            hunt.Hit(guard.hitbox,5,Vector3.forward);
            bool blocks=guard.Shield && guard.hp==guard.MaxHP-5;
            hunt.Hit(guard.hitbox,32,Vector3.back);
            blocks&=!guard.Shield && guard.hp==guard.MaxHP-12 && hunt.ActiveRemains==1;
            hunt.Hit(guard.hitbox,32,Vector3.back);
            Check(blocks && guard.hp==guard.MaxHP-44,"the first frontal hit knocks the shield free, a rear hit bypasses it");
            guard.pursuit=0;
            first.root.position=mark+Vector3.forward*7;
            mate.root.position=mark+Vector3.left*21;
            var partition=new GameObject("Call partition");
            partition.transform.position=mark+Vector3.forward*3.5f;
            partition.AddComponent<BoxCollider>().size=new(4,6,.4f);
            Physics.SyncTransforms();
            float lowered=bearer.regalia.transform.position.y;
            hunt.Hit(bearer.hitbox,11,Vector3.forward);
            bool calls=guard.pursuit>0 && guard.answer>0 && bearer.call>0 && first.pursuit==0 && mate.pursuit==0;
            partition.SetActive(false);Destroy(partition);
            bearer.call=.74f;
            hunt.Animate(bearer,false);
            Check(bearer.regalia.transform.position.y>lowered+.32f,"lantern rises over the bearer during the call");
            guard.pursuit=0;
            hunt.Hit(bearer.hitbox,11,Vector3.forward);
            Check(calls && guard.pursuit==0,"lantern calls exposed undead in range only once");
            hunt.Reset();
            Check(guard.Shield && !bearer.called && hunt.ActiveRemains==0,"reset restores equipment and clears fallen shields");
        }
        // Move at sprint speed across five different warnings. A straight
        // run through a stronger enemy's mark should be dangerous. A turn
        // after commitment must leave the original mark behind.
        bool Crossing(int id,int gap,bool turn,float dt,out float lead)
        {
            var m=hunt.At(id);
            hunt.PlayerLevel=m.Level-gap;
            combat.Reset();combat.Step(2);
            m.art=default;m.hp=m.MaxHP;
            m.attack=m.windup=m.cooldown=m.stun=m.ice=0;
            m.root.SetPositionAndRotation(stage,Quaternion.identity);
            m.root.gameObject.SetActive(true);
            var runner=stage+new Vector3(3,0,id==7?8:id==9?19:11);
            var velocity=Vector3.back*9;
            for(int i=16;i>0;i--)combat.Track(runner-velocity*(dt*i),dt);
            lead=0;
            bool locked=false,valid=true;
            Vector3 landing=default,direction=default;
            for(int i=0;i*dt<3;i++)
            {
                combat.Step(dt);combat.Track(runner,dt);
                combat.Prepare(m,runner,true,dt);
                combat.Resolve(m,runner);
                if(m.attack<=0 && m.windup<=0)break;
                if(!locked && m.tell>=HuntingArt.Commit)
                {
                    locked=true;
                    landing=m.art.aim;direction=m.art.heading;
                    lead=(landing-runner).magnitude;
                    if(turn)velocity=Vector3.right*9;
                }
                if(locked)valid&=landing==m.art.aim && direction==m.art.heading && direction==m.course;
                runner+=velocity*dt;
            }
            m.root.gameObject.SetActive(false);
            return locked && valid && (gap!=6 || (combat.Health==100)==turn);
        }
        bool crossing=true,ramp=true;
        foreach(float dt in new[]{1f/24,1f/60})
        {
            foreach(int id in new[]{2,3,6,7,9})
                crossing&=Crossing(id,6,false,dt,out _) && Crossing(id,6,true,dt,out _);
            ramp&=Crossing(2,6,false,dt,out float full) && full>9;
            for(int gap=0;gap<=5;gap++)
                ramp&=Crossing(2,gap,false,dt,out float lead) && Abs(lead-full*Clamp01((gap-2)*.25f))<.03f;
        }
        Check(crossing,"ranged warnings catch a straight sprint and remain fixed through a late sidestep");
        Check(ramp,"lead ramps between three and six levels above the player at 24 and 60 Hz");
        hunt.PlayerLevel=1;hunt.Reset();

        bool Strike(int id,HuntingArt.Form form,bool harder)
        {
            combat.Reset();combat.Step(2);
            var m=hunt.At(id);
            m.root.SetPositionAndRotation(stage,Quaternion.identity);
            m.hp=harder?m.MaxHP/2:m.MaxHP;
            m.attack=m.windup=m.cooldown=m.stun=m.ice=0;
            m.root.gameObject.SetActive(true);
            Physics.SyncTransforms();
            combat.Prepare(m,mark,true,.04f);
            bool hit=combat.Threat==m && m.art.form==form && m.art.harder==harder;
            float dt=.041f;
            for(int i=0;i<70 && !m.connected;i++)
            {
                combat.Step(dt);
                combat.Prepare(m,mark,true,dt);
                combat.Resolve(m,mark);
                if(m.windup>0)hit&=combat.Health==100;
            }
            int hp=combat.Health;
            hit&=hp<100 && m.connected;
            combat.Step(.8f);combat.Resolve(m,mark);
            hit&=combat.Health==hp && m.art.Contains(0,1,mark) && !m.art.Contains(0,1,stage+Vector3.right*40);
            // A timely dodge consumes the same contact without damage.
            combat.Reset();combat.Step(2);combat.Evade(Vector3.right);
            m.connected=false;m.previousStrike=0;m.strikePhase=.97f;
            combat.Resolve(m,mark);
            hit&=combat.Health==100 && m.connected;
            m.root.gameObject.SetActive(false);
            return hit;
        }
        foreach(bool harder in new[]{false,true})
        {
            string phase=harder?" at half health":" at full health";
            Check(Strike(0,Knell,harder),"grave wave"+phase);
            Check(Strike(6,Fangs,harder),"glass fan"+phase);
            Check(Strike(2,Mortar,harder) && !hunt.At(2).art.Contains(0,1,mark+Vector3.forward*3),"mortar and safe step"+phase);
            Check(Strike(3,Furrow,harder),"root lane"+phase);
            Check(Strike(8,Breath,harder),"frost cone"+phase);
            Check(Strike(8,Avalanche,harder),"full-circle ice wave"+phase);
            Check(Strike(9,Stars,harder),"star fall"+phase);
            Check(Strike(9,Meridian,harder),"sweeping meridian"+phase);
            Check(Strike(9,Nova,harder),"eclipse tide"+phase);
        }
        // A skipped terminal interval must hit once on clear ground and
        // never on the other side of intact masonry.
        combat.Reset();combat.Step(2);
        var wall=new GameObject("Temporary screen");
        wall.transform.position=stage+Vector3.forward*9;
        wall.AddComponent<BoxCollider>().size=new Vector3(8,11,.51f);
        Vector3 far=stage+Vector3.forward*20;
        keeper.root.gameObject.SetActive(true);
        Physics.SyncTransforms();
        void TerminalSweep()
        {
            keeper.attack=.27f;keeper.strikePhase=.77f;keeper.connected=false;
            combat.Prepare(keeper,far,true,.31f);
            combat.Resolve(keeper,far);
        }
        TerminalSweep();
        Check(combat.Health==100 && !keeper.connected,"cover stops the final wave");
        wall.SetActive(false);Destroy(wall);
        Physics.SyncTransforms();
        TerminalSweep();
        Check(combat.Health<100 && keeper.connected,"a skipped final interval still hits");
        GuardianChallenges(hunt,stage,Check);
        PatrolPressure(hunt,Check);
        // Stage representative moments on the actual territory, once per
        // frame so a camera cut cannot reuse stale skinned buffers.
        hunt.Reset();
        IEnumerator View(int id,HuntingArt.Form form,float t,bool injured,bool distant=false)
        {
            var m=hunt.At(id);
            var point=m.home;
            float distance=distant?(id==1?11:17):id==9?11:7;
            Travel(point.x,point.z+distance,180);
            for(int i=0;i<hunt.Count;i++)if(i!=id)hunt.At(i).root.gameObject.SetActive(false);
            hunt.signals.Flush();
            m.root.SetPositionAndRotation(new(point.x,Marches.Height(point.x,point.z)+(id==9?.39f:0),point.z),Quaternion.identity);
            m.root.gameObject.SetActive(true);
            m.hp=injured?m.MaxHP/2:m.MaxHP;
            m.attack=m.windup=m.cooldown=m.stun=m.ice=0;
            m.course=Vector3.forward;
            if(form==None)
            {
                Check(m.regalia && m.regalia.enabled,m.Title+" has its own regalia");
                if(m.Lantern)m.call=.74f;
                hunt.Animate(m,false,true);
                if(m.Lantern)
                {
                    hunt.signals.Lantern(m);hunt.signals.Flush();
                }
                float span=m.data.Size*m.data.Height;
                var eye=m.species switch {
                    Kind.Mire=>new Vector3(.54f,.29f,1.79f),
                    Kind.Jackal=>new Vector3(.88f,.31f,2.03f),
                    Kind.Ram=>new Vector3(.53f,.29f,1.84f),
                    _=>new Vector3(.39f,.27f,1.51f)
                };
                transform.position=m.Center+eye*span;
                transform.LookAt(m.Center+Vector3.up*(span*(m.species==Kind.Jackal?.043f:.14f)));
                yield return null;
                Capture(m.Shield?"PatrolGuard":m.Lantern?"PatrolLantern":"Guardian"+id,tick:false);
                yield break;
            }
            m.art.Begin(m,distant?distance+4:form switch{Furrow=>14.6f,Breath or Avalanche=>9.7f,Knell=>18.8f,Fangs=>18.4f,_=>22},form);
            m.art.Trace(m,Player);
            m.windup=t==0?.4f:.2f;
            m.tell=t==0?HuntingArt.Commit+.02f:.88f;
            hunt.Animate(m,false,true);
            m.art.Loose(m);
            if(t>0)
            {
                m.windup=m.tell=0;
                m.attack=1-t;m.strikePhase=t;
                hunt.Animate(m,false,true);
            }
            PositionCamera();
            transform.position=Player+(form==Knell?new Vector3(1.69f,4.31f,2.86f):new Vector3(3.74f,3.67f,3.32f));
            if(distant)transform.position=Player+(form switch
            {
                Crownfall=>new Vector3(15.2f,9.3f,-3.7f),
                Surge=>new Vector3(3.2f,3.51f,3.51f),
                _=>new Vector3(5.4f,5.18f,5.6f)
            });
            float focus=form==Crownfall?.27f:distant?.39f:.47f;
            transform.LookAt(Vector3.Lerp(Player,m.Center,focus)+Vector3.up*.43f);
            hunt.signals.Draw(m);hunt.signals.Flush();
            yield return null;
            Capture("Patrol"+form+(t==0?"Tell":""),tick:false);
            m.windup=m.tell=m.attack=m.strikePhase=0;
        }
        if(guard!=null)yield return View(guard.Id,None,0,false);
        if(bearer!=null)yield return View(bearer.Id,None,0,false);
        foreach(int id in new[]{0,2,3,6,7,8})yield return View(id,None,0,false);
        yield return View(0,Knell,.51f,false);
        yield return View(6,Fangs,.37f,true);
        yield return View(2,Mortar,.44f,true);
        yield return View(3,Furrow,.55f,true);
        yield return View(7,Breath,.48f,false);
        yield return View(8,Avalanche,.52f,true);
        yield return View(9,Stars,0,true);
        yield return View(9,Stars,.5f,true);
        yield return View(9,Meridian,.43f,true);
        yield return View(9,Nova,.42f,true);
        foreach(var (id,form,phase) in new[]{
            (1,Surge,.58f),(4,Iris,.21f),(5,Undertide,.48f),(7,Crownfall,.69f),(8,Snowslide,.56f)})
        {
            yield return View(id,form,0,false,true);
            yield return View(id,form,phase,true,true);
        }
        // Use the Archive's actual catalogue, keyed equipment and attack
        // clocks. Its copies must leave the field renderers alone.
        hunt.Reset();
        ToggleArchive();
        int forms=0;
        bool studies=true;
        for(int i=0;i<CreatureArt.Catalog.Length;i++)
        {
            archive.Show(i+1);
            var study=archive.Subject;
            void Demonstrate()
            {
                archive.PlayStrike(0);
                float wind=study.windup;
                archive.PlayStrike(.5f*wind);
                studies&=wind>0 && Abs(study.tell-.5f)<.001f && study.attack==0;
                archive.PlayStrike(wind+.15f);
                studies&=study.windup==0 && study.strikePhase>0 && study.attack>0;
                archive.PlayStrike(4);
                studies&=study.windup+study.attack+study.tell+study.strikePhase==0;
            }
            Demonstrate();
            if(study.species==CreatureArt.Species.Warden)
            {
                studies&=study.art.form==Stars;
                Demonstrate();studies&=study.art.form==Meridian;
                Demonstrate();studies&=study.art.form==Nova;
            }
            foreach(var item in hunt.Variants)
            {
                if(item.kind!=study.species)continue;
                archive.CycleVariant();
                studies&=study.regalia && study.regalia.enabled && study.regalia!=item.kit &&
                    study.regalia.transform.IsChildOf(study.root) && study.Title==item.title &&
                    item.kit.enabled && study.regalia.GetComponent<MeshFilter>().sharedMesh==
                        item.kit.GetComponent<MeshFilter>().sharedMesh;
                Demonstrate();
                if(study.species==Kind.Colossus)
                    studies&=study.art.form==Knell && study.Elite && study.Level==5 && study.Title==hunt.Elites[0].Title;
                if(study.species==Kind.Jackal && study.Elite)studies&=study.art.form==Fangs;
                if(study.Legacy==Hunt.Rook)
                {
                    studies&=study.art.form==Blackfeather && study.quill && !study.Shield &&
                        study.quill.enabled && study.quill.transform.IsChildOf(study.root) &&
                        study.quill!=hunt.Legacies[Hunt.Rook].quill;
                    Demonstrate();
                    studies&=study.art.form==None;
                    if(study.quill)PostmasterPose(study,Check);
                }
                if(study.species==Kind.Ram && study.Level==32)
                {
                    studies&=study.art.form==Breath;
                    Demonstrate();studies&=study.art.form==Avalanche;
                }
                forms++;
            }
            archive.CycleVariant();
            studies&=!study.regalia && !study.Elite && study.Title==study.data.Title;
            studies&=!study.quill || !study.quill.enabled;
        }
        ToggleArchive();
        Check(studies && forms==8+Hunt.LegacyCount+Hunt.PatrolNames.Length && Time.timeScale==1,
            $"{forms} Archive variants, attacks and independent equipment");
        Debug.Log($"Patrol check passed={ok}");
        Application.Quit(ok?0:1);
    }

    // Run both actions through the real Archive preview. The off-hand
    // writes the volley while the opposite hand winds up the cleaver.
    void PostmasterPose(Hunt.Mob m,System.Action<bool,string> check)
    {
        var lens=GetComponent<Camera>();
        var hand=m.cleaver;
        if(!hand){check(false,"missing right wrist");return;}
        float margin=1;
        int poses=0;
        void Fit(Vector3 p)
        {
            Vector3 screen=lens.WorldToViewportPoint(p);
            margin=Min(margin,Min(Min(screen.y,1-screen.y),Min(screen.x,1-screen.x)));
        }
        for(int move=0;move<2;move++)
        {
            float highestBlade=0,highestQuill=0;
            float faceClearance=1;
            archive.PlayStrike(0);
            bool inking=m.art.form==Blackfeather;
            for(int frame=0;frame<165 && (m.windup>0 || m.attack>0);frame++)
            {
                if(frame>0)archive.PlayStrike(frame/60f);
                m.attention=1;
                props.hunt.Animate(m,false,false,1f/60);
                var tip=m.quill.transform.TransformPoint(-.207f,-.037f,.884f);
                var blade=hand.TransformPoint(CreatureArt.CleaverEdge(1));
                Fit(tip);Fit(blade);
                Fit(m.regalia.transform.TransformPoint(-1.06f,2.03f,-.51f));
                Fit(m.regalia.transform.TransformPoint(1.06f,2.03f,-.51f));
                poses++;
                if(m.windup>0)
                {
                    highestBlade=Max(highestBlade,blade.y-m.root.position.y);
                    highestQuill=Max(highestQuill,tip.y-m.root.position.y);
                    if(!inking && m.tell>=.71f)
                    {
                        Vector2 skull=lens.WorldToViewportPoint(m.head.position);
                        Vector2 handGrip=lens.WorldToViewportPoint(m.quill.transform.position);
                        Vector2 line=(Vector2)lens.WorldToViewportPoint(tip)-handGrip;
                        float t=Clamp01(Vector2.Dot(skull-handGrip,line)/Max(.00001f,line.sqrMagnitude));
                        faceClearance=Min(faceClearance,(skull-handGrip-t*line).magnitude);
                    }
                }
                if(inking && frame==65)Capture("PostmasterQuill",tick:false);
                if(!inking && frame==44)Capture("PostmasterCleaver",tick:false);
            }
            check(inking==(move==0) && (inking?highestBlade<1.67f && highestQuill>2.03f:highestBlade>1.95f),
                $"Postmaster {(inking?"volley":"melee")} blade height {highestBlade:F2}, quill {highestQuill:F2} m");
            if(!inking)check(faceClearance>.036f && faceClearance<1,
                $"Postmaster cleaver wind-up, skull to quill {100*faceClearance:F1}% of frame");
        }
        check(poses>=225 && margin>.008f,$"Postmaster Archive, {poses} poses, closest screen edge {100*margin:F1}%");
    }
}
