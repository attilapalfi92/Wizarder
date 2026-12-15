using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt;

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
        new("Grave slam",4.8f,1.37f,.59f,1.3f,4.48f,34,3.9f,WorldAudio.Cue.StoneBlow),
        new("Gore",6.6f,.84f,.56f,12.3f,1.61f,22,3.6f,WorldAudio.Cue.Throat),
        new("Barbed sting",4.4f,.9f,.45f,3.3f,3.3f,18,2.9f,WorldAudio.Cue.Chitin),
        new("Dirge",9.2f,1.28f,.58f,0,9.6f,17,4.1f,WorldAudio.Cue.Lament),
        new("Tongue lash",5.8f,.94f,.84f,0,6.25f,23,3.2f,WorldAudio.Cue.Throat),
        new("Salt tide",8.7f,1.08f,1.39f,0,9.1f,20,4.8f,WorldAudio.Cue.ChoirBell),
        new("Nerve snare",2.81f,.87f,.74f,0,2.95f,18,3.4f,WorldAudio.Cue.Lament)
    };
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
    internal float Dodge=>Sin(PI*Clamp01(dash/.32f));
    internal float DodgeReady=>1-Clamp01(recovery/.94f);
    float dash,recovery,hurt,quiet,protection,personalSpace;
    Vector3 course;
    internal Hunt.Mob Threat{get;private set;}
    internal string Warning=>Threat==null?"":moves[(int)Threat.species].name;
    internal void Reset()
    {
        Health=100;Threat=null;dash=recovery=hurt=quiet=personalSpace=0;
        protection=1.2f;
        audio.Reset();
    }
    internal void Bless(){Health=100;protection=5;hurt=0;}
    internal void Toggle(){Sandbox=!Sandbox;Reset();}
    internal void Step(float dt)
    {
        Threat=null;
        dash=Max(0,dash-dt);
        recovery=Max(0,recovery-dt);hurt=Max(0,hurt-dt);
        protection=Max(0,protection-dt);
        personalSpace=Max(0,personalSpace-dt);
        quiet+=dt;
        if(!Dead && Health<100 && quiet>8.2f){Health++;quiet-=.2f;}
    }
    internal bool Evade(Vector3 direction)
    {
        if(recovery>0 || Dead)return false;
        course=direction.normalized;dash=.32f;recovery=.94f;
        return true;
    }
    internal Vector3 Move(Vector3 normal)=>dash>0?course*(5.1f+9.8f*Dodge):normal;

    const int cover=Physics.DefaultRaycastLayers & ~(1<<12);
    internal void Prepare(Hunt.Mob m,Vector3 player,bool stalk,float dt)
    {
        if(Sandbox || Dead || !stalk)
        {
            m.windup=m.attack=0;
            return;
        }
        var profile=moves[(int)m.species];
        var offset=player-m.root.position;
        offset.y=0;
        float distance=offset.magnitude;
        float step=dt*(m.ice>0?.44f:1);
        m.cooldown=Max(0,m.cooldown-step);
        if(m.stun>0)return;
        if(m.attack>0)
        {
            m.previousStrike=m.strikePhase;
            m.attack=Max(0,m.attack-step);
            m.strikePhase=1-m.attack/profile.duration;
            if(m.attack<=0)m.cooldown=profile.cooldown;
            return;
        }
        if(m.windup<=0)
        {
            m.tell=m.strikePhase=m.previousStrike=0;
            if(m.cooldown>0 || protection>.95f || personalSpace>0 || distance>profile.range ||
               Physics.Linecast(m.Center,player+Vector3.up,cover,QueryTriggerInteraction.Ignore))return;
            if(m.flight!=null && (distance<5 || Vector3.Dot(m.root.forward,offset.normalized)<-.36f))return;
            m.windup=profile.wind;
            m.course=offset.normalized;
            m.connected=false;
            personalSpace=.56f;
            float pitch=m.species switch {Species.Tusk=>.78f,Species.Augur=>.53f,
                Species.Maw=>.62f, Species.Witness=>1.23f,_=>1};
            audio.Play(profile.cue,m.Center,.79f,pitch);
        }
        // Commit to the line early enough to sidestep a rush.
        if(m.windup>profile.wind*.42f)
        {
            m.course=offset.normalized;
            if(m.species==Species.Maw)m.lash=(player+Vector3.up*.98f-m.Center).normalized;
        }
        m.windup=Max(0,m.windup-step);
        m.tell=1-m.windup/profile.wind;
        if(m.windup<=0)
        {
            m.attack=profile.duration;m.tell=0;
            if(m.flight!=null)audio.Play(WorldAudio.Cue.WingAir,m.Center,.85f,.81f);
            if(m.species==Species.Augur)audio.Play(WorldAudio.Cue.WingAir,m.Center,.81f,.59f);
            if(m.species==Species.Maw)audio.Play(WorldAudio.Cue.Chitin,m.Center,.64f,.83f);
        }
        else if(Threat==null || Threat.windup>m.windup)Threat=m;
    }
    internal static float Rush(Hunt.Mob m)=>moves[(int)m.species].speed;
    // The same advancing edge drives the rendered tide and tongue. Test
    // the whole interval so even a dropped frame cannot skip the player.
    internal static float Tide(float t)=>Lerp(1.43f,moves[(int)Species.Augur].reach,InverseLerp(.12f,.89f,t));
    internal static float Lash(float t)=>SmoothStep(0,1,t/.35f)*(1-SmoothStep(0,1,InverseLerp(.43f,.92f,t)));
    internal static float TongueLength=>moves[(int)Species.Maw].reach-.34f;
    internal void Resolve(Hunt.Mob m,Vector3 player)
    {
        if(Sandbox || Dead || m.attack<=0 || m.connected || m.stun>0)return;
        var move=moves[(int)m.species];
        var to=player+Vector3.up*.98f-m.Center;
        bool slam=m.species==Species.Colossus;
        bool pulse=slam || m.species==Species.Mourner || m.species==Species.Scourge || m.species==Species.Witness;
        if(pulse && m.strikePhase<.35f)return;
        if(pulse)m.connected=true;
        if(slam)audio.Play(WorldAudio.Cue.StoneBlow,m.root.position,.94f,.7f);
        float facing=Vector3.Dot(Vector3.ProjectOnPlane(to,Vector3.up).normalized,m.course);
        if(m.species==Species.Augur)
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
        if(Physics.Linecast(m.Center,player+Vector3.up,cover,QueryTriggerInteraction.Ignore))return;
        m.connected=true;
        if(protection>0 || dash>.036f || hurt>0)return;
        Health=Max(0,Health-move.damage);
        quiet=0;hurt=.58f;
        audio.Play(WorldAudio.Cue.StoneBlow,player,.62f,1.14f);
    }
}
