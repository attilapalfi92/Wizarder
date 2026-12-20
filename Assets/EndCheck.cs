using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;
using static Grimoire;

// An in-process player for repeatable combat trials. Use Unity input events,
// including physical releases. It cannot modify damage, actors or progression.
public sealed partial class Courtyard
{
    // Buffer transitions, not formatted strings, during the timing run.
    // A stalled third pattern can otherwise look like a skipped attack.
    enum LensPhase { Ready, Approach, Recovery, Warn, Locked, Attack, Held, Dead }
    readonly struct LensBeat
    {
        internal readonly LensPhase phase;
        internal readonly HuntingArt.Form form;
        internal readonly float when,range,wait,stun,ice,altitude;
        internal readonly int hp;
        internal readonly bool first;
        internal LensBeat(Hunt.Mob m,Vector3 player,float time,int seen)
        {
            var offset=player-m.root.position;
            offset.y=0;
            range=offset.magnitude;
            when=time;hp=m.hp;stun=m.stun;ice=m.ice;altitude=m.altitude;
            wait=m.attack>0?m.attack:m.windup>0?m.windup:m.cooldown;
            form=m.attack>0 || m.windup>0?m.art.form:m.art.Upcoming(m,range);
            first=m.attack>0 && (seen&(1<<(int)form))==0;
            phase=!m.Alive?LensPhase.Dead:m.stun>0?LensPhase.Held:m.attack>0?LensPhase.Attack:
                m.windup>0?m.Committed?LensPhase.Locked:LensPhase.Warn:m.cooldown>0?
                LensPhase.Recovery:range>21?LensPhase.Approach:LensPhase.Ready;
        }
    }

    sealed class Pilot : System.IDisposable
    {
        readonly Courtyard c;
        readonly Keyboard keys=InputSystem.AddDevice<Keyboard>("Field trial keys");
        readonly Mouse mouse=InputSystem.AddDevice<Mouse>("Field trial pointer");
        internal int Clicks,Dodges;
        internal FieldFrames timing;
        internal Pilot(Courtyard game){c=game;}
        public void Dispose(){InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keys);}
        internal IEnumerator Play(Vector3? aim=null,bool click=false,Key key=Key.None,
            Key motion=Key.None,bool sprint=false,bool steer=false,bool next=false,Vector2? button=null)
        {
            var state=new KeyboardState();
            if(key!=Key.None)state.Set(key,true);
            if(motion!=Key.None)state.Set(motion,true);
            if(sprint)state.Set(Key.LeftShift,true);
            Vector2 movement=default;
            if(aim.HasValue)
            {
                var v=aim.Value-(steer?c.Player:c.transform.position);
                if(v.sqrMagnitude>.0001f)
                {
                    var e=Quaternion.LookRotation(v).eulerAngles;
                    float pitch=steer?3:DeltaAngle(0,e.x)+c.recoil;
                    movement=Vector2.ClampMagnitude(new(DeltaAngle(c.yaw,e.y)/.105f,(c.pitch-pitch)/.105f),122);
                }
            }
            var p=(c.PageOffset+(button??new Vector2(600,366)))*c.UIScale;
            var m=new MouseState{position=new(p.x,Screen.height-p.y),delta=movement}
                .WithButton(MouseButton.Left,click).WithButton(MouseButton.Right,next);
            InputSystem.QueueStateEvent(keys,state);InputSystem.QueueStateEvent(mouse,m);
            yield return null;
            if(c.restoring)yield break;
            if(timing==null)c.HandleInput(keys,mouse);else timing.Drive(keys,mouse);
            if(key==Key.Space && c.combat.Dodging)Dodges++;
            if(click && !button.HasValue)Clicks++;
        }
        internal IEnumerator Press(Key key)
        {
            yield return Play(key:key);yield return Play();
        }
        internal IEnumerator Point(Vector2 at)
        {
            yield return Play(click:true,button:at);yield return Play();
        }
        internal IEnumerator Run(Vector2 target,float stop=2,float limit=12,bool tighten=false)
        {
            float end=Time.unscaledTime+limit;
            while(Time.unscaledTime<end && !c.combat.Dead)
            {
                var goal=new Vector3(target.x,c.Player.y,target.y);
                var delta=goal-c.Player;
                if(delta.sqrMagnitude<stop*stop)break;
                float heading=Atan2(delta.x,delta.z)*Rad2Deg;
                bool straight=Abs(DeltaAngle(c.yaw,heading))<6 &&
                    (c.heldMove==Vector3.zero || Abs(DeltaAngle(c.travelYaw,heading))<5);
                // Release Shift on the last few paces before hairpins
                // and narrow gallery landings. W still moves at a walk.
                bool sprint=straight && (!tighten || delta.sqrMagnitude>2.16f*2.16f);
                yield return Play(goal,motion:straight?Key.W:Key.None,sprint:sprint,steer:true);
            }
            yield return Play();
        }
    }

    IEnumerator EndCheck()
    {
        bool window=!Application.isBatchMode;
        if(window)QualitySettings.vSyncCount=0;
        yield return null;
        string folder=TestSlot("lens");
        StartJourney(folder,false);
        using var pilot=new Pilot(this);
        var hunt=props.hunt;
        int last=hunt.Elites.Length-1;
        var keeper=hunt.Elites[last];
        bool ok=true;
        void Verify(bool condition,string reason)
        {
            ok&=condition;
            Debug.Log($"Lens {condition} {reason}, lv={game.level}, player={Player:F1}, hp={combat.Health}, guardian={keeper.hp}/{keeper.MaxHP}, casts={battle.Released}, reactions={props.reactions.Events}, dodges={pilot.Dodges}");
        }
        var lens=Hearthfires.Lens;
        Travel(lens.x,lens.y+1,180);
        yield return pilot.Press(Key.E);
        Verify(!game.finished && panel==Overlay.Field && hearths.Near==Hearthfires.LensStop && notice.Contains("Keeper"),
            "walking past the guardian and reaching the Lens early is allowed");
        var camp=Marches.Hearths[9];
        Travel(camp.x,camp.y+1,180);
        yield return pilot.Press(Key.E);
        Verify(game.Lit(9) && game.camp==9 && game.kindled==(1<<9),"there is no region gate or forced order");
        Travel(keeper.home.x,keeper.home.z+21,180);
        LookAtTarget(keeper.Center);
        yield return pilot.Play(keeper.Center,true);
        float until=Time.time+1.23f;
        do{yield return pilot.Play(keeper.Center);}while(Time.time<until);
        Verify(keeper.MaxHP-keeper.hp==1 && !CanTravel,"a level one shot barely scratches the Keeper");
        // Set up a plausible level 38 save at the last hearth. The combat
        // that follows runs at actual speed, with the entire hunt enabled.
        int grant=-game.xp;
        for(int i=game.level;i<38;i++)grant+=Studies.Threshold(i);
        Earn(grant);game.Meditate();
        bool learned=true;
        for(int i=0;i<6;i++)learned&=game.Learn(Studies.Power);
        for(int i=0;i<5;i++)learned&=game.Learn(Studies.Speed);
        foreach(int id in new[]{Lance,Razor,Orbit,Reverse,Fracture,Hole,Crush,Meteor})learned&=game.Learn(id);
        game.boundCycle=true;
        game.Bind(Meteor,9);
        Track(last+1);SaveNow();
        BeginReset();
        yield return null;yield return null;
        Verify(game.level==38 && learned && game.Valid() && craft.Power==175 && craft.Speed==150 &&
            keeper.Alive && keeper.hp==keeper.MaxHP && goalIndex==last,"load trained wizard, watch the right guardian");
        yield return pilot.Run(new(keeper.home.x,keeper.home.z+18),1.6f);
        float dist=Vector3.Distance(keeper.Center,Player);
        Verify(dist<26 && !combat.Dead,"run from Starfall to the Keeper's arena");
        if(!window)Capture("LensApproach",tick:false);
        for(int i=0;i<7;i++)yield return pilot.Play(keeper.Center);
        // Lead with a meteor, then rotate the four roots. Keep the
        // reticle on the moving target and dodge during the locked tell.
        var beats=new LensBeat[192];
        int used=0,patterns=0;
        float start=Time.time;
        void Trace()
        {
            var beat=new LensBeat(keeper,Player,Time.time-start,patterns);
            if(beat.first)patterns|=1<<(int)beat.form;
            if(used>=beats.Length)return;
            if(used>0 && !beat.first)
            {
                var lastBeat=beats[used-1];
                if(lastBeat.phase==beat.phase && lastBeat.form==beat.form && beat.when-lastBeat.when<.72f)return;
            }
            beats[used++]=beat;
        }
        Trace();
        FieldFrames timing=pilot.timing=window?new FieldFrames(this):null;
        int before=painted;
        timing?.Tick();
        do
        {
            yield return pilot.Play(keeper.Center,true,Key.Digit0);
            Trace();
            timing?.Tick();
        }
        while(Time.time<start+1.05f);
        yield return pilot.Play(keeper.Center);
        timing?.Tick();
        int cycle=0;
        float clickAt=0;
        bool up=true,phase=false,plume=false;
        while(!combat.Dead && keeper.Alive && Time.time<start+38)
        {
            Trace();
            bool dodge=keeper.attack>0 && !keeper.connected && combat.DodgeReady>=1 &&
                keeper.art.Contains(keeper.strikePhase,keeper.strikePhase+.139f,Player);
            bool tap=!dodge && !combat.Dodging && up && Time.time>=clickAt && castQueue.Count==0;
            var hotkey=(Key)((int)Key.Digit1+cycle%4);
            yield return pilot.Play(keeper.Center,tap,dodge?Key.Space:tap?hotkey:Key.None,
                dodge?(pilot.Dodges%2==0?Key.D:Key.A):Key.None);
            timing?.Tick();
            up=!tap;
            if(!window && !plume && Time.time-start>=2.42f)
            {
                plume=true;
                Capture("LensPlume",tick:false);
            }
            if(tap){cycle++;clickAt=Time.time+.197f;}
            if(!window && !phase && keeper.hp<keeper.MaxHP*.48f)
            {
                phase=true;
                Capture("LensDuel",tick:false);
            }
        }
        pilot.timing=null;
        if(window)Verify(timing.Report(painted-before),"visible HUD measured during the duel");
        Trace();
        for(int j=0;j<used;j++)
        {
            var beat=beats[j];
            if(beat.first)Debug.Log($"Lens {beat.form} launched at {beat.when:F2}s, {beat.hp}/{keeper.MaxHP} hp");
            Debug.Log($"Lens beat {beat.when:F2}s {beat.form} {beat.phase}, HP {beat.hp}, range {beat.range:F2}, left {beat.wait:F2} stun {beat.stun:F3} ice {beat.ice:F3} altitude {beat.altitude:F2}");
        }
        int full=(1<<(int)HuntingArt.Form.Stars)|(1<<(int)HuntingArt.Form.Meridian)|(1<<(int)HuntingArt.Form.Nova);
        Verify((patterns&full)==full && pilot.Dodges>0,$"all three attacks released, pattern bits={patterns}");
        Verify(!combat.Dead && !keeper.Alive && game.Victory(last) && Defeated==1 &&
            goalIndex==Hearthfires.Summit && props.reactions.Events>1,$"four-school duel took {Time.time-start:F1} seconds");
        if(!combat.Dead && !keeper.Alive)
        {
            yield return pilot.Run(lens,2.3f,16);
            yield return pilot.Press(Key.E);
            Verify(game.finished && panel==Overlay.Victory && Shader.GetGlobalFloat("_LensAligned")>.99f,
                "align the Lens after one guardian");
            yield return pilot.Press(Key.Enter);
            Verify(!Paused && !combat.Dead && goalIndex==0 && !game.Victory(0),"continue freely or seek the other nine");
            var loaded=new JourneyFiles(folder).Resume();
            Verify(loaded.finished && loaded.Victory(last) && !loaded.Victory(0) && loaded.Valid(),"completion is durable");
            if(!Paused)
            {
                game=campaign=loaded;
                BeginReset();yield return null;yield return null;
                yield return pilot.Play();
                Verify(!keeper.Alive && hunt.Elites[0].Alive && game.finished && Shader.GetGlobalFloat("_LensAligned")>.99f,
                    "a return to Starfall keeps the aligned sky and the slain guardian away");
                if(!window)Capture("LensReturn",tick:false);
            }
        }
        Debug.Log($"Lens check passed={ok}");Application.Quit(ok?0:1);
    }
}
