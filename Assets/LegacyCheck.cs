using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static HuntingArt.Form;

public sealed partial class Courtyard
{
    IEnumerator LegacyCheck()
    {
        yield return null;
        StartJourney(TestSlot("legacy"),false);
        var hunt=props.hunt;
        game.level=hunt.PlayerLevel=38;
        bool ok=true;
        void Check(bool result,string label)
        {
            ok&=result;
            Debug.Log($"Legacy {result} {label}");
        }
        foreach(var m in hunt.Legacies)
        {
            int i=m.Legacy;
            Vector3 mark=m.home+Vector3.forward*7.02f;
            Travel(mark.x,mark.z,180);
            for(int j=0;j<hunt.Count;j++)
                hunt.At(j).root.gameObject.SetActive(j==m.Id);
            m.root.SetPositionAndRotation(m.home+Vector3.up*(i==1?.94f:0),Quaternion.identity);
            m.footing=m.home.y;
            Physics.SyncTransforms();

            // Bare hits, sidesteps, and a roll timed to cover first contact.
            bool Trial(float dt,int evade,bool hard)
            {
                combat.Reset();combat.Step(2);
                m.hp=hard?m.MaxHP/2:m.MaxHP;
                m.attack=m.windup=m.ice=m.cooldown=m.stun=m.tell=m.strikePhase=0;
                m.art=default;
                combat.Prepare(m,mark,true,dt);
                var form=i==0?Refrain:i==1?Whirlpool:Arpeggio;
                bool pass=combat.Threat==m && m.art.form==form && m.art.harder==hard && m.windup>.7f;
                int cap=0;
                while(m.windup>0 && cap++<200)
                {
                    combat.Step(dt);
                    combat.Prepare(m,mark,true,dt);
                    combat.Resolve(m,mark);
                }
                var art=m.art;
                pass&=art.Contains(0,1,mark) && (art.aim-mark).sqrMagnitude<.001f;
                // From the centre of the pattern these are safe steps in
                // the respective gaps, including each wounded variation.
                Vector3 step=i switch {
                    0=>Quaternion.AngleAxis(hard?30:45,Vector3.up)*art.heading*(hard?2.43f:2.57f),
                    1=>art.Breakwater(.641f)*art.Flood(.641f),_=>art.Across*(art.Pitch*.5f)};
                Vector3 end=evade==1?mark+step:mark;
                bool rolled=false;
                float when=i==0?art.Toll(0):i==1?.817f:art.Pluck(art.Strings/2);
                while(m.attack>0 && cap++<420)
                {
                    combat.Step(dt);
                    if(!rolled && evade==2 && m.strikePhase>=when-.079f)
                        rolled=combat.Evade(Vector3.right);
                    combat.Prepare(m,end,true,dt);
                    combat.Resolve(m,end);
                }
                bool result=pass && cap<420 && (evade==0?combat.Health<100:combat.Health==100) &&
                    (evade!=2 || rolled) && m.art.Upcoming(m,7)!=form;
                if(!result)Debug.Log($"Missed legacy trial {form} {evade}, hard={hard} dt={dt} pass={pass} rolled={rolled} hp={combat.Health} at {mark}");
                return result;
            }
            foreach(int hz in new[]{24,60,120})
            for(int mode=0;mode<3;mode++)
                Check(Trial(1f/hz,mode,false) && Trial(1f/hz,mode,true),
                    $"{m.Title} {(mode==0?"contact":mode==1?"safe opening":"dodge")} at {hz} Hz");
            combat.Reset();combat.Step(2);
            m.art=default;m.windup=m.cooldown=m.attack=m.stun=0;
            combat.Prepare(m,mark,true,.01f);
            m.course=Vector3.forward;
            m.tell=.86f;
            m.art.Trace(m,mark);
            foreach(float phase in new[]{0,i==0?.527f:i==1?.418f:.541f})
            {
                if(phase>0)
                {
                    m.windup=m.tell=0;
                    m.attack=.59f;
                    m.art.Loose(m);
                    m.strikePhase=phase;
                }
                hunt.Animate(m,false,true);
                var eye=mark+new Vector3(i==2?5.03f:4.49f,9.4f,9.8f);
                transform.SetPositionAndRotation(eye,Quaternion.LookRotation(mark+Vector3.back*2.42f-eye));
                hunt.signals.Draw(m);hunt.signals.Flush();
                Capture("Legacy"+i+(phase==0?"Tell":"Impact"),tick:false);
                pitch=13;
                PositionCamera();
                hunt.signals.Draw(m);hunt.signals.Flush();
                Capture("Duel"+i+(phase==0?"Tell":"Impact"),tick:false);
                yield return null;
            }
            hunt.signals.Flush();
        }
        Debug.Log($"Legacy check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
