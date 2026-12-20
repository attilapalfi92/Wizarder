using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;
using static Grimoire;

// An unmodified fresh campaign, from the opening camera. Only inject input.
// Unlike staging fixtures the actors roam, pursue, heal, strike and collide.
public sealed partial class Courtyard
{
    IEnumerator RoadCheck()
    {
        // Keep real pacing. A forced capture rate advances enemy simulation
        // independently of the unscaled clock used for casting and gestures.
        QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
        yield return null;
        StartJourney(TestSlot("road"),false);
        var keys=InputSystem.AddDevice<Keyboard>("Road keys");
        var mouse=InputSystem.AddDevice<Mouse>("Road mouse");
        var hunt=props.hunt;
        int taps=0;
        bool window=!Application.isBatchMode;
        FieldFrames timing=null;
        bool ok=true;
        void Verify(bool works,string what)
        {
            ok&=works;
            Debug.Log($"Road {works} {what}, position={Player:F1}, level={game.level} xp={game.xp} slain={game.slain} health={combat.Health} clicks={taps}, released={battle.Released}, clock={SpellClock.Now:F2}, game={Time.time:F2}, contact={battle.Contact:F2}");
        }
        IEnumerator Frame(Vector3? aim=null,bool tap=false,bool run=false,Key key=Key.None,bool right=false,Vector2? button=null,bool side=false,bool walking=false)
        {
            var keyboard=new KeyboardState();
            if(key!=Key.None)keyboard.Set(key,true);
            if(run){keyboard.Set(Key.W,true);keyboard.Set(Key.LeftShift,true);}
            if(side)keyboard.Set(Key.D,true);
            var p=(PageOffset+(button??new Vector2(600,366)))*UIScale;
            Vector2 movement=default;
            if(aim.HasValue)
            {
                var dir=aim.Value-(walking?Player:transform.position);
                var angles=Quaternion.LookRotation(dir).eulerAngles;
                float targetPitch=walking?3:DeltaAngle(0,angles.x)+recoil;
                movement=new(DeltaAngle(yaw,angles.y)/.105f,(pitch-targetPitch)/.105f);
                // 8.4 degrees per frame at most, with no correction after release.
                movement=Vector2.ClampMagnitude(movement,80);
            }
            var state=new MouseState{position=new(p.x,Screen.height-p.y),delta=movement}
                .WithButton(MouseButton.Left,tap).WithButton(MouseButton.Right,right);
            InputSystem.QueueStateEvent(keys,keyboard);
            InputSystem.QueueStateEvent(mouse,state);
            yield return null;
            if(timing==null)HandleInput(keys,mouse);else timing.Drive(keys,mouse);
            timing?.Tick(Paused || journal.Open);
            if(tap && !button.HasValue)taps++;
        }
        IEnumerator PressKey(Key key)
        {
            yield return Frame(key:key);yield return Frame();
        }
        IEnumerator Sit(int n)
        {
            for(int i=0;i<n;i++)yield return Frame();
        }
        IEnumerator Run(float x,float z,float stop=1,int frames=300,bool checkBend=false)
        {
            for(int k=0;k<frames && !combat.Dead;k++)
            {
                var goal=new Vector3(x,Player.y,z);
                if((Player-goal).sqrMagnitude<stop*stop)break;
                float angle=Atan2(x-Player.x,z-Player.z)*Rad2Deg;
                // Let go when turning. Camera yaw and a held course are independent.
                bool sprint=Abs(DeltaAngle(yaw,angle))<7 && (heldMove==Vector3.zero || Abs(DeltaAngle(travelYaw,angle))<6);
                yield return Frame(goal,run:sprint,walking:true);
            }
            yield return Frame();
            var delta=new Vector3(x,Player.y,z)-Player;
            if(!checkBend || delta.sqrMagnitude<=(stop+.3f)*(stop+.3f))yield break;
            string blocker="open";
            if(Physics.CapsuleCast(Player+Vector3.up*.45f,Player+Vector3.up*1.45f,.31f,delta.normalized,
                out var obstruction,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                blocker=obstruction.collider.name+" at "+obstruction.point;
            Verify(false,$"missed bend to {x:F1}, {z:F1} by {delta.magnitude:F1} m facing {blocker}");
        }
        IEnumerator Fight(Hunt.Mob enemy,bool mix=false)
        {
            int cooldown=6;
            for(int k=0;k<480 && enemy.Alive && !combat.Dead;k++)
            {
                bool tap=cooldown==0;
                bool swap=mix && cooldown==3;
                yield return Frame(enemy.Center,tap,right:swap);
                cooldown=tap?22:cooldown-1;
            }
            yield return Sit(47);
        }
        var guard=hunt.At(10);var husk=hunt.At(11);
        yield return Sit(135);
        if(window)timing=new FieldFrames(this);
        Verify(Physics.Raycast(transform.position,transform.forward,out var hit,57) && hunt.Owner(hit.collider)==guard,"initial crosshair stays on the guard");
        yield return PressKey(Key.E);
        yield return PressKey(Key.Tab);
        Verify(game.xp==15 && journal.Count==1 && !journal.Open,"read the first entry");
        yield return Frame(tap:true);
        yield return Sit(17);
        if(!window)Capture("RoadFirstCast",tick:false);
        yield return Sit(34);
        Verify(guard.hp<guard.MaxHP && guard.Alive,"first click hits from spawn without moving the crosshair");
        yield return Fight(guard);
        Verify(!guard.Alive && game.slain==1,"first pilgrim falls");
        yield return Run(0,-19);
        Verify(Player.z< -17 && Player.z> -22,"sprint through the gate");
        yield return Fight(husk);
        Verify(!husk.Alive && game.level==1 && game.Free==0,"the first two foes no longer buy a level");
        yield return Run(-6,-31);
        // Pass between the crag and the road to get a view of the patrol.
        yield return Run(-6,-38);
        Verify(Player.z< -28,"turn down the western shoulder of the road");
        if(!window)Capture("RoadApproach",tick:false);
        yield return Fight(hunt.At(12));
        Verify(!hunt.At(12).Alive,"clear the western pilgrim with water");
        yield return Run(1,-39);
        var foe=hunt.At(16);
        Vector3 home=foe.home;
        yield return Run(home.x,home.z,5);
        int before=combat.Health;
        bool incoming=false,dodge=false;
        for(int n=0;n<290 && !combat.Dead;n++)
        {
            bool evade=!dodge && combat.Threat!=null && combat.Threat.windup>0 && combat.Threat.windup<.13f;
            incoming|=combat.Threat!=null;
            yield return Frame(foe.Center,key:evade?Key.Space:Key.None,side:evade);
            if(evade && combat.Dodging){dodge=true;break;}
        }
        yield return Sit(27);
        Verify(incoming && dodge && before==combat.Health,"dodge a committed attack during actual pursuit");
        int kills=game.slain;
        yield return Fight(foe);
        yield return Fight(hunt.At(17));
        Verify(!combat.Dead && game.slain>=kills+2,"survive a two-opponent pull");
        yield return Run(-16,-49,3);
        yield return Fight(hunt.At(20));
        yield return Run(-24,-40,3);
        yield return Fight(hunt.At(14));
        yield return Fight(hunt.At(15));
        Verify(!combat.Dead && game.Potential>=2 && game.level==1 && game.Free==0,
            "eight real kills bank the first level without granting it on the road");
        var path=Marches.Trails[16];
        for(int j=3;j<path.Length;j++)
            yield return Run(path[j].x,path[j].y,j==path.Length-1?2.3f:1.12f,checkBend:true);
        if(journal.Prompt!=null){yield return PressKey(Key.E);yield return PressKey(Key.Tab);}
        yield return PressKey(Key.E);
        Verify(!combat.Dead && game.Lit(0) && game.camp==0,"reach and light the Western Graves hearth");
        for(int k=0;k<540 && InBattle;k++)yield return Frame();
        yield return PressKey(Key.X);
        for(int k=0;k<360 && !Seated && Meditating;k++)yield return Frame();
        Verify(Seated && game.level>=2 && game.Free>0 && guard.Alive && husk.Alive,
            "meditate at the western hearth to gain a level and revive the road patrols");
        if(!Seated){Application.Quit(1);yield break;}
        yield return PressKey(Key.G);
        yield return Frame(tap:true,button:StudyPoint(Lance));yield return Frame();
        yield return PressKey(Key.Enter);
        yield return PressKey(Key.G);yield return PressKey(Key.X);
        for(int k=0;k<360 && Meditating;k++)yield return Frame();
        Verify(!Paused && game.Knows(Lance) && game.selected==Lance && game.slots[1]==Lance,
            "spend the first point on fire and stand");
        for(int j=path.Length-2;j>=4;j--)
            yield return Run(path[j].x,path[j].y,1.12f,checkBend:true);
        yield return Run(-16,-49,3);
        int banked=game.xp;
        yield return Fight(hunt.At(20),true);
        Verify(!hunt.At(20).Alive && (game.reactions&1)!=0,"alternate right and left clicks to scald a returning foe");
        int expected=Studies.Reward(hunt.At(20).Level,game.Potential,false);
        Verify(lastReward==75 && game.xp-banked==(expected*75+50)/100,"one return since meditation pays three quarters");
        yield return Sit(60);
        Verify(files.Read(files.Slot) is Journey saved && saved.Knows(Lance) && saved.camp==0 &&
            saved.level==game.level && saved.slain==game.slain,"run persists to isolated save");
        InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keys);
        if(window)Verify(timing.Report(painted),"visible HUD measured");
        Debug.Log($"Road check passed={ok}");Application.Quit(ok?0:1);
    }
}
