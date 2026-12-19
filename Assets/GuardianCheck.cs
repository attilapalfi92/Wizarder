using UnityEngine;
using static UnityEngine.Mathf;
using static HuntingArt.Form;

public sealed partial class Courtyard
{
    // All nine regional guardians versus a wizard at the same level with
    // an unobstructed 29 m shot. Simulate a fast sequence of root impacts,
    // then repeat behind cover and with a dodge just before contact.
    void GuardianChallenges(Hunt hunt,Vector3 stage,System.Action<bool,string> check)
    {
        var attacks=new[]{Knell,Surge,Mortar,Furrow,Iris,Undertide,Fangs,Crownfall,Snowslide};
        var screen=new GameObject("Guardian cover check");
        screen.transform.position=stage+Vector3.forward*13;
        screen.AddComponent<BoxCollider>().size=new(9,12,.67f);
        screen.SetActive(false);
        bool Trial(Hunt.Mob m,int tactic,float dt,out float when)
        {
            hunt.PlayerLevel=m.Level;
            m.root.SetPositionAndRotation(stage,Quaternion.identity);
            m.root.gameObject.SetActive(true);
            m.hp=m.MaxHP;m.art=default;m.connected=false;
            m.attack=m.windup=m.strikePhase=m.cooldown=m.stun=m.ice=0;
            m.grit=m.staggerDelay=m.pursuit=0;
            combat.Reset();combat.Bless();
            Vector3 player=stage+Vector3.forward*29;
            combat.Prepare(m,player,false,dt);
            bool valid=m.windup==0 && !combat.Vulnerable;
            combat.EngageGuardian();
            bool locked=false,flight=false,dodged=false;
            Vector3 mark=default,course=default;
            float next=0;
            when=0;
            for(int i=0;i*dt<3.6f;i++)
            {
                when=(i+1)*dt;
                m.Recover(dt);
                if(i==0 || tactic==0 && i*dt>=next && next<2.7f)
                {
                    // About a quarter of the bar before most tells lock.
                    // Keep firing to test stagger during release as well.
                    int damage=RoundToInt(m.MaxHP*.083f);
                    hunt.Hit(m.hitbox,damage,Vector3.back);
                    next+=.26f;
                }
                combat.Step(dt);
                if(tactic==1 && !dodged && m.attack>0 &&
                   m.art.Contains(m.strikePhase,m.strikePhase+.108f,player))
                {
                    // Cross a wave against its travel. Moving inwards
                    // with the Augur's return tide can leave you in it.
                    var direction=m.art.form==Undertide?Vector3.forward:m.art.Ring?Vector3.back:Vector3.right;
                    dodged=combat.Evade(direction);
                }
                player+=combat.Move(Vector3.zero)*dt;
                combat.Track(player,dt);
                combat.Prepare(m,player,true,dt);
                combat.Resolve(m,player);
                if(m.windup>0)
                    valid&=combat.Threat==m && combat.Warning.Length>0 && combat.Health==100;
                if(!locked && m.Committed)
                {
                    valid&=m.art.form==attacks[m.Id] && m.art.harder==hunt.Ascended;
                    locked=true;mark=m.art.aim;course=m.art.heading;
                    // A late frost or pull cannot move the published mark.
                    m.stun=.22f;m.ice=1.42f;
                    if(tactic==2)
                    {
                        screen.SetActive(true);
                        Physics.SyncTransforms();
                    }
                }
                if(locked)valid&=m.art.aim==mark && m.art.heading==course;
                flight|=m.attack>0;
                if(m.connected || flight && m.attack==0)break;
            }
            screen.SetActive(false);
            m.root.gameObject.SetActive(false);
            valid&=locked && flight && m.Alive && when>=1 && when<3.58f;
            if(tactic==0)return valid && m.connected && combat.Health<100;
            if(tactic==1)return valid && dodged && combat.Health==100;
            return valid && !m.connected && combat.Health==100;
        }
        foreach(bool ascended in new[]{false,true})
        {
            hunt.SetCampaign(true,1,ascended);
            for(int id=0;id<attacks.Length;id++)
            {
                var m=hunt.Elites[id];
                bool pressure=Trial(m,0,1f/60,out float hit);
                bool dodge=Trial(m,1,1f/24,out _);
                bool covered=Trial(m,2,1f/60,out _);
                check(pressure && dodge && covered,
                    $"{m.Title} level {m.Level} replies to sustained fire at 29 m in {hit:F2} s, hit {pressure}, dodge {dodge}, cover {covered}");
            }
        }
        Destroy(screen);
        hunt.SetCampaign(true,1);
        combat.Reset();
    }
}
