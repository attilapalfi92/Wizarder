using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt;

// The shared attack profiles are constant data. Each combat instance
// owns its timers, target, health and audio.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed class Combat
{
    readonly struct Attack
    {
        public readonly string name;
        public readonly float range,wind,duration,speed,reach,cooldown;
        public readonly int damage;
        public readonly WorldAudio.Cue cue;
        public Attack(string name,float range,float wind,float duration,float speed,float reach,int damage,float cooldown,WorldAudio.Cue cue)
        {
            this.name=name;this.range=range;this.wind=wind;this.duration=duration;
            this.speed=speed;this.reach=reach;this.damage=damage;this.cooldown=cooldown;this.cue=cue;
        }
    }
    static readonly Attack[] moves={
        new("Antler rush",7.2f,.88f,.63f,11.5f,1.55f,19,3.2f,WorldAudio.Cue.Throat),
        new("Fang leap",5.3f,.69f,.44f,10,1.55f,14,2.6f,WorldAudio.Cue.Chitin),
        new("Bell dive",13,1.14f,1.26f,0,1.97f,23,4.7f,WorldAudio.Cue.ChoirBell),
        new("Grave slam",4.46f,1.37f,.59f,1.3f,4.48f,34,3.9f,WorldAudio.Cue.StoneBlow),
        new("Gore",6.6f,.84f,.56f,12.3f,1.61f,22,3.6f,WorldAudio.Cue.Throat),
        new("Barbed sting",3.69f,.9f,.45f,3.3f,3.3f,18,2.9f,WorldAudio.Cue.Chitin),
        new("Dirge",9.2f,1.28f,.58f,0,9.6f,17,4.1f,WorldAudio.Cue.Lament),
        new("Tongue lash",5.8f,.94f,.84f,0,6.25f,23,3.2f,WorldAudio.Cue.Throat),
        new("Salt tide",8.7f,1.08f,1.39f,0,9.1f,20,4.8f,WorldAudio.Cue.ChoirBell),
        new("Nerve snare",2.81f,.87f,.74f,0,2.95f,18,3.4f,WorldAudio.Cue.Lament),
        new("Rusty cleaver",2.47f,.87f,.63f,2.38f,2.02f,10,2.16f,WorldAudio.Cue.Chitin),
        new("Raking grasp",2.28f,1.13f,.83f,2.16f,1.84f,14,2.93f,WorldAudio.Cue.Throat),
        new("Spore mortar",12.5f,1.02f,1.05f,0,2.31f,17,3.5f,WorldAudio.Cue.Throat),
        new("Thorn furrow",13.7f,1.07f,1.12f,0,14.6f,21,3.2f,WorldAudio.Cue.Chitin),
        new("Glass pounce",8.1f,.79f,.58f,13.1f,1.86f,19,2.7f,WorldAudio.Cue.WingAir),
        new("Rime breath",8.8f,1.01f,1.24f,0,9.7f,22,3.5f,WorldAudio.Cue.Throat),
        new("Falling stars",21,.99f,1.17f,0,22,24,1.16f,WorldAudio.Cue.ChoirBell)
    };
    static readonly Attack knell=new("Funeral knell",17.5f,1.37f,1.36f,0,18.8f,23,3.7f,WorldAudio.Cue.ChoirBell);
    static readonly Attack fangs=new("Glass fangs",16.1f,.97f,.97f,0,18.4f,22,2.9f,WorldAudio.Cue.Sand);
    // A long cast is available only to a guardian already engaged by
    // proximity or a hit. This reach does not increase the patrol radius.
    const float response=39;
    static Attack Profile(Hunt.Mob m,HuntingArt.Form form)
    {
        switch(form)
        {
            case HuntingArt.Form.Refrain:return new("Briar refrain",response,1.19f,1.68f,0,0,21,1.12f,WorldAudio.Cue.Lament);
            case HuntingArt.Form.Whirlpool:return new("The turning well",response,1.13f,1.82f,0,0,22,1.28f,WorldAudio.Cue.Splash);
            case HuntingArt.Form.Arpeggio:return new("Glacial arpeggio",response,1.17f,1.58f,0,0,22,1.21f,WorldAudio.Cue.Ice);
            case HuntingArt.Form.Growth:return new("Rings of the ash",response,1.24f,1.99f,0,0,21,1.19f,WorldAudio.Cue.Throat);
            case HuntingArt.Form.Scales:return new("The last measure",response,1.19f,2.08f,0,0,22,1.34f,WorldAudio.Cue.ChoirBell);
            case HuntingArt.Form.Glassburst:return new("Glass burst",response,1.26f,1.73f,0,0,16,1.13f,WorldAudio.Cue.WingAir);
            // The elite's level bonus brings these to 21 and 20 HP here.
            // The blade closes 0.77 m before the authored impact at 35%.
            case HuntingArt.Form.Blackfeather:return new("Ink volley",response,1.18f,1.23f,0,18,17,1.06f,WorldAudio.Cue.WingAir);
            case HuntingArt.Form.None when m.Legacy==Hunt.Rook:
                return new("Counterstroke",2.8f,.86f,.65f,3.39f,2.12f,16,1.21f,WorldAudio.Cue.Chitin);
        }
        if(m.RegionalGuardian)
        {
            switch(form)
            {
                case HuntingArt.Form.Knell: return new("Funeral knell",response,1.06f,1.24f,0,18.8f,21,1.35f,WorldAudio.Cue.ChoirBell);
                case HuntingArt.Form.Surge: return new("Sluice surge",response,.84f,.91f,0,10.3f,17,1.11f,WorldAudio.Cue.Throat);
                case HuntingArt.Form.Mortar: return new("Spore mortar",response,1.02f,1.05f,0,2.31f,17,1.21f,WorldAudio.Cue.Throat);
                case HuntingArt.Form.Furrow: return new("Thorn furrow",response,.91f,1.02f,0,14.6f,20,1.16f,WorldAudio.Cue.Chitin);
                case HuntingArt.Form.Iris: return new("Closing eye",response,.94f,.93f,0,0,17,1.22f,WorldAudio.Cue.Lament);
                case HuntingArt.Form.Undertide: return new("Undertide",response,1.04f,1.38f,0,15,18,1.28f,WorldAudio.Cue.ChoirBell);
                case HuntingArt.Form.Fangs: return new("Glass fangs",response,.87f,.96f,0,18.4f,21,1.13f,WorldAudio.Cue.Sand);
                case HuntingArt.Form.Crownfall: return new("Crownfall",response,.95f,1.06f,0,0,21,1.11f,WorldAudio.Cue.Ice);
                case HuntingArt.Form.Snowslide: return new("Snowslide",response,.99f,1.19f,0,13,22,1.09f,WorldAudio.Cue.Crunch);
                case HuntingArt.Form.Avalanche: return new("Avalanche",response,1.01f,1.24f,0,9.7f,22,1.13f,WorldAudio.Cue.Throat);
            }
        }
        return form switch
        {
            HuntingArt.Form.Fangs when !m.Elite=>new("Glass fang",Hunt.SupportRange,1.08f,.97f,0,12,15,2.9f,WorldAudio.Cue.Sand),
            HuntingArt.Form.Crownfall when !m.Elite=>new("Rime spike",Hunt.SupportRange,1.13f,1.06f,0,0,16,3.5f,WorldAudio.Cue.Ice),
            HuntingArt.Form.Knell=>knell,HuntingArt.Form.Fangs=>fangs,_=>moves[(int)m.species]
        };
    }
    // Seek within the same attack on an isolated Archive model. The
    // unscaled clock never advances combat or emits a field sound.
    internal static string Preview(Hunt.Mob m,float seconds)
    {
        if(seconds<=0)
        {
            var form=m.art.Upcoming(m,7);
            m.art.Begin(m,Profile(m,form).reach,form);
        }
        var p=Profile(m,m.art.form);
        m.windup=Max(0,p.wind-seconds);
        m.tell=m.windup>0?seconds/p.wind:0;
        m.attack=m.windup>0?0:Max(0,p.duration+p.wind-seconds);
        m.strikePhase=m.attack>0?1-m.attack/p.duration:0;
        return m.windup>0 || m.attack>0?m.art.Name??p.name:null;
    }
    internal readonly WorldAudio audio=new();
    internal int Health{get;private set;}=100;
    internal bool Sandbox{get;private set;}
    internal bool Dead=>Health==0;
    internal bool Vulnerable=>!Sandbox && !Dead && protection<=0 && dash<=.036f;
    internal void Overwhelm(Vector3 player)
    {
        if(!Vulnerable || hurt>0)return;
        Health=Max(0,Health-31);quiet=0;hurt=.58f;
        audio.Play(WorldAudio.Cue.ChoirBell,player,.94f,.44f);
    }
    internal float Wince=>Clamp01(hurt/.58f);
    internal const float DashSeconds=.32f;
    internal static float DashDistance(float from,float to)=>
        5.1f*(from-to)+9.8f*DashSeconds/PI*(Cos(PI*to/DashSeconds)-Cos(PI*from/DashSeconds));
    internal bool Dodging=>dash>0;
    internal Vector3 DashDirection=>course;
    internal float DodgePhase=>Dodging?1-Clamp01(dash/DashSeconds):-1;
    internal float Dodge=>Dodging?Sin(PI*DodgePhase):0;
    internal float DodgeReady=>1-Clamp01(recovery/.94f);
    float dash,dashStart,stepSeconds,recovery,hurt,quiet,protection,personalSpace;
    Vector3 course;
    // A second attacker can be winding up behind the camera while a
    // shorter warning occupies the attack caption. Keep both bearings.
    internal readonly System.Collections.Generic.List<Hunt.Mob> Windups=new(4);
    internal Hunt.Mob Threat{get;private set;}
    internal string Warning=>Threat==null?"":Threat.art.Name??Profile(Threat,Threat.art.form).name;
    internal void Reset()
    {
        Health=100;Threat=null;Windups.Clear();
        dash=dashStart=stepSeconds=recovery=hurt=quiet=personalSpace=0;
        course=Vector3.zero;
        protection=1.2f;
        tracking=false;velocity=Vector3.zero;
        audio.Reset();
    }
    internal void Bless(){Health=100;protection=5;hurt=0;}
    // Challenging a guardian breaks the long hearth blessing. The player
    // still gets a second of grace and the full visible warning.
    internal void EngageGuardian()=>protection=Min(protection,1);
    internal void Toggle(){Sandbox=!Sandbox;Reset();}
    internal void Step(float dt)
    {
        Threat=null;Windups.Clear();
        stepSeconds=dt;dashStart=dash;
        dash=Max(0,dashStart-dt);
        recovery=Max(0,recovery-dt);hurt=Max(0,hurt-dt);
        protection=Max(0,protection-dt);
        personalSpace=Max(0,personalSpace-dt);
        quiet+=dt;
        if(!Dead && Health<100 && quiet>8.2f){Health++;quiet-=.2f;}
    }
    internal bool Evade(Vector3 direction)
    {
        if(recovery>0 || Dead)return false;
        course=direction.normalized;dashStart=dash=DashSeconds;recovery=.94f;
        return true;
    }
    // SimpleMove expects an average velocity over this update. Integrate
    // the speed curve, including partial frames at the end of the dodge.
    // An evade pressed after Step starts in this same interval.
    internal Vector3 Move(Vector3 normal)
    {
        if(dashStart<=0 || stepSeconds<=0)return normal;
        dash=Max(0,dashStart-stepSeconds);
        float span=dashStart-dash;
        float distance=DashDistance(dashStart,dash);
        return (course*distance+normal*Max(0,stepSeconds-span))/stepSeconds;
    }

    // Measure one course for the entire pack. Ignore the jump between
    // distant checkpoints and smooth changes of direction for the tell.
    Vector3 lastPlayer,velocity;
    bool tracking;
    internal void Track(Vector3 player,float dt)
    {
        var step=player-lastPlayer;step.y=0;
        float moveLimit=Max(1.2f,dt*16);
        if(!tracking || dt<=.0001f || step.sqrMagnitude>moveLimit*moveLimit)velocity=Vector3.zero;
        else velocity=Vector3.Lerp(velocity,Vector3.ClampMagnitude(step/dt,9),1-Exp(-dt*16));
        tracking=true;lastPlayer=player;
    }

    const int cover=Physics.DefaultRaycastLayers & ~(1<<12);
    // A frame can straddle either end of a lunge. Store exactly how much
    // of it belongs to the strike, including the slowing effect of frost.
    static void Advance(Hunt.Mob m,Attack profile,float step,float dt)
    {
        float elapsed=Min(m.attack,step);
        m.attackFrom=m.Center;
        m.rushPortion=dt>0?elapsed/dt:0;
        m.previousStrike=m.strikePhase;
        m.attack=Max(0,m.attack-step);
        m.strikePhase=Clamp01(1-m.attack/profile.duration);
        if(m.attack>0)return;
        m.finalStrike=true;
        m.cooldown=Max(0,profile.cooldown*(m.art.harder?.51f:1)-(step-elapsed));
    }
    internal void Prepare(Hunt.Mob m,Vector3 player,bool stalk,float dt)
    {
        m.finalStrike=false;
        m.rushPortion=0;
        if(Sandbox || Dead || !stalk)
        {
            m.windup=m.attack=0;
            return;
        }
        var offset=player-m.root.position;
        offset.y=0;
        float distance=offset.magnitude;
        var form=m.attack>0 || m.windup>0?m.art.form:m.art.Upcoming(m,distance);
        var profile=Profile(m,form);
        bool committed=m.RegionalGuardian && m.Committed;
        float step=dt*(m.ice>0 && !committed?1-.56f*m.ControlFactor:1);
        m.cooldown=Max(0,m.cooldown-step);
        if(m.art.WoundedReply(m))m.cooldown=Min(.19f,m.cooldown);
        if(m.stun>0 && !committed)return;
        if(m.attack>0)
        {
            Advance(m,profile,step,dt);
            return;
        }
        if(m.windup<=0)
        {
            m.tell=m.strikePhase=m.previousStrike=0;
            if(m.cooldown>0 || protection>.95f || personalSpace>0 || distance>(m.assist>0?Hunt.SupportRange:profile.range) ||
               Physics.Linecast(m.Center,player+Vector3.up,cover,QueryTriggerInteraction.Ignore))return;
            if(m.flight!=null && (distance<5 || Vector3.Dot(m.root.forward,offset.normalized)<-.36f))return;
            m.windup=profile.wind;
            m.course=distance>.001f?offset/distance:Vector3.forward;
            m.art.Begin(m,profile.reach,form,distance);
            m.connected=false;
            personalSpace=.56f;
            float pitch=m.species switch {Species.Tusk=>.78f,Species.Augur=>.53f,
                Species.Maw=>.62f, Species.Witness=>1.23f,Species.Pilgrim=>.83f,
                Species.Husk=>.59f,Species.Mire=>.42f,Species.Forester=>.66f,Species.Ram=>.84f,
                Species.Warden=>.37f,_=>1};
            audio.Play(profile.cue,m.Center,.79f,pitch);
        }
        // Commit to the line early enough to sidestep a rush.
        if(m.tell<HuntingArt.Commit)
        {
            // Anticipate a straight run when the creature is three to
            // six levels stronger. The final 42 percent of the tell, the
            // release and the hit all use the last visible mark.
            Vector3 mark=player;
            if(m.art.Live && !m.art.Ring && m.Gap>0 && velocity.sqrMagnitude>.01f)
            {
                Vector3 speed=velocity*Clamp01(m.Gap*.25f);
                var lead=m.art.Predict(offset,speed,m.windup,profile.duration,m.art.assisting?Hunt.SupportRange:profile.range);
                mark+=lead-offset;
                offset=lead;
            }
            if(offset.sqrMagnitude>.000001f)m.course=offset.normalized;
            if(m.art.Live)m.art.Trace(m,mark);
            if(m.species==Species.Maw)m.lash=(player+Vector3.up*.98f-m.Center).normalized;
        }
        float after=Max(0,step-m.windup);
        m.windup=Max(0,m.windup-step);
        m.tell=1-m.windup/profile.wind;
        if(m.windup<=0)
        {
            m.attack=profile.duration;m.tell=0;
            Advance(m,profile,after,dt);
            if(m.art.Live)m.art.Loose(m);
            if(m.flight!=null)audio.Play(WorldAudio.Cue.WingAir,m.Center,.85f,.81f);
            if(m.species==Species.Augur)audio.Play(WorldAudio.Cue.WingAir,m.Center,.81f,.59f);
            if(m.species==Species.Maw)audio.Play(m.art.Live?WorldAudio.Cue.Splash:WorldAudio.Cue.Chitin,m.Center,.64f,.83f);
            if(m.species==Species.Pilgrim)audio.Play(WorldAudio.Cue.WingAir,m.Center,.63f,1.57f);
            if(m.species==Species.Mire)audio.Play(WorldAudio.Cue.Splash,m.Center,.68f,1.16f);
            if(m.species==Species.Forester)audio.Play(WorldAudio.Cue.Rustle,m.Center,.91f,.64f);
            if(m.species==Species.Jackal)audio.Play(WorldAudio.Cue.Sand,m.root.position,.74f,1.16f);
            if(m.species==Species.Ram)audio.Play(WorldAudio.Cue.Ice,m.Center,.86f,.76f);
            if(m.species==Species.Warden)audio.Play(WorldAudio.Cue.Lament,m.Center,.89f,.68f);
        }
        else
        {
            Windups.Add(m);
            if(Threat==null || Threat.windup>m.windup)Threat=m;
        }
    }
    internal static float Rush(Hunt.Mob m)=>Profile(m,m.art.form).speed*m.rushPortion;
    // The same advancing edge drives the rendered tide and tongue. Test
    // the whole interval so even a dropped frame cannot skip the player.
    internal static float Tide(float t)=>Lerp(1.43f,moves[(int)Species.Augur].reach,InverseLerp(.12f,.89f,t));
    internal static float Lash(float t)=>SmoothStep(0,1,t/.35f)*(1-SmoothStep(0,1,InverseLerp(.43f,.92f,t)));
    internal static float TongueLength=>moves[(int)Species.Maw].reach-.34f;
    internal void Resolve(Hunt.Mob m,Vector3 player)
    {
        bool last=m.finalStrike;
        m.finalStrike=false;
        if(!Sandbox && !Dead && (m.attack>0 || last) && m.art.Signature)
            m.art.Voice(audio,m.previousStrike,m.strikePhase);
        if(Sandbox || Dead || m.attack<=0 && !last || m.connected ||
           m.stun>0 && !(m.RegionalGuardian && m.art.Live))return;
        var move=Profile(m,m.art.form);
        bool slam=m.species==Species.Colossus && !m.art.Live;
        bool pulse=!m.art.Live && (slam || m.species is Species.Mourner or Species.Scourge or Species.Witness or Species.Pilgrim or Species.Husk);
        if(pulse && m.strikePhase<.35f)return;
        if(pulse)m.connected=true;
        if(slam)audio.Play(WorldAudio.Cue.StoneBlow,m.root.position,.94f,.7f);
        var target=player+Vector3.up*.98f;
        var origin=m.Center;
        var facingFrom=origin;
        if(m.rushPortion>0 && (move.speed>0 || m.flight!=null))
        {
            // A single blow connects at its authored instant. A charge can
            // cross the whole player between poses. Use its nearest point,
            // testing approach direction before it passes the target.
            var travel=origin-m.attackFrom;
            float fraction=pulse?InverseLerp(m.previousStrike,m.strikePhase,.35f):
                Clamp01(Vector3.Dot(target-m.attackFrom,travel)/Max(.000001f,travel.sqrMagnitude));
            origin=m.attackFrom+travel*fraction;
            facingFrom=pulse?origin:m.attackFrom;
        }
        var to=target-origin;
        float facing=Vector3.Dot(Vector3.ProjectOnPlane(target-facingFrom,Vector3.up).normalized,m.course);
        if(m.art.Live)
        {
            if(m.art.form==HuntingArt.Form.Knell && m.previousStrike<.35f && m.strikePhase>=.35f)
                audio.Play(WorldAudio.Cue.StoneBlow,m.root.position,1,.64f);
            if(m.art.Aimed && !m.art.Signature && m.previousStrike<m.art.ContactTime && m.strikePhase>=m.art.ContactTime)
                audio.Play(m.art.form switch
                {
                    HuntingArt.Form.Mortar=>WorldAudio.Cue.Splash,HuntingArt.Form.Crownfall=>WorldAudio.Cue.Ice,
                    HuntingArt.Form.Iris=>WorldAudio.Cue.ChoirBell,_=>WorldAudio.Cue.StoneBlow
                },m.art.aim,.84f,.81f);
            if(!m.art.Contains(m.previousStrike,m.strikePhase,player))return;
        }
        else if(m.species==Species.Augur)
        {
            if(m.strikePhase<.12f || m.previousStrike>.89f)return;
            float range=Vector3.ProjectOnPlane(to,Vector3.up).magnitude;
            if(range<Tide(m.previousStrike)-.34f || range>Tide(m.strikePhase)+.34f || Abs(to.y+.96f)>1.27f)return;
        }
        else if(m.species==Species.Maw)
        {
            float along=Vector3.Dot(to,m.lash);
            if(m.previousStrike>.35f || along<0 || (to-along*m.lash).sqrMagnitude>.61f*.61f ||
               along>1.03f+(move.reach-1.03f)*Lash(Min(m.strikePhase,.35f)))return;
        }
        else if(to.sqrMagnitude>move.reach*move.reach || !slam && facing<(pulse?.69f:-.14f))return;
        if(m.layered && Abs(player.y-m.footing)>Max(2.7f,.49f*to.magnitude))return;
        if(Physics.Linecast(origin,player+Vector3.up,cover,QueryTriggerInteraction.Ignore))return;
        m.connected=true;
        if(protection>0 || dash>.036f || hurt>0)return;
        Health=Max(0,Health-RoundToInt(move.damage*m.Harm));
        quiet=0;hurt=.58f;
        audio.Play(WorldAudio.Cue.StoneBlow,player,.62f,1.14f);
    }
}
