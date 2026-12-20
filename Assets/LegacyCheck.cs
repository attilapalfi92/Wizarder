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
            Vector3 toward=i==Hunt.Kiln?Vector3.right:i==Hunt.Rook?Vector3.left:Vector3.forward;
            Vector3 mark=m.home+toward*7.02f;
            Travel(mark.x,mark.z,i==Hunt.Kiln?-90:i==Hunt.Rook?90:180);
            for(int j=0;j<hunt.Count;j++)
                hunt.At(j).root.gameObject.SetActive(j==m.Id);
            m.root.SetPositionAndRotation(m.home+Vector3.up*Hunt.Hover(m),Quaternion.LookRotation(toward));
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
                var form=i switch {0=>Refrain,1=>Whirlpool,Hunt.Kiln=>Glassburst,
                    Hunt.Barrow=>Growth,Hunt.Measures=>Scales,Hunt.Rook=>Blackfeather,_=>Arpeggio};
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
                    1=>art.Breakwater(.641f)*art.Flood(.641f),
                    Hunt.Kiln=>Quaternion.AngleAxis(180f/art.Spokes,Vector3.up)*art.heading*2.52f,
                    Hunt.Barrow=>art.Across*((art.Outer(0)+art.Inner(1))*.5f),
                    Hunt.Measures=>art.heading*(art.BeamWidth+.73f),
                    Hunt.Rook=>art.Across*(7.02f*Tan(.5f*art.QuillAngle*Deg2Rad)),
                    _=>art.Across*(art.Pitch*.5f)};
                if(i==Hunt.Rook)
                {
                    pass&=art.Lanes==(hard?7:5) && !art.Contains(0,1,mark+step) &&
                        !art.Contains(0,1,mark-step) && !art.Contains(0,1,art.at+art.heading*(art.reach+1));
                    for(int k=0;k<art.Lanes;k++)
                    {
                        var dir=art.Lane(k);
                        var lane=art.at+dir*7.02f;
                        var beyond=lane+Vector3.Cross(Vector3.up,dir)*(art.LaneWidth+.031f);
                        pass&=art.Contains(0,1,lane) && !art.Contains(0,1,beyond) &&
                            !art.Contains(0,art.ContactTime-.034f,lane) &&
                            !art.Contains(art.ContactTime+.034f,1,lane);
                    }
                }
                if(i==Hunt.Barrow)
                {
                    pass&=!art.Contains(0,1,mark+step);
                    for(int k=0;k<art.Rings;k++)
                    {
                        var wood=mark+art.Across*art.Bark(k);
                        var safe=mark+art.Across*(art.Outer(k)+.065f);
                        pass&=art.Contains(0,1,wood) && !art.Contains(0,art.Bud(k)-.003f,wood)
                            && !art.Contains(art.Bud(k)+.003f,1,wood) && !art.Contains(0,1,safe);
                    }
                }
                if(i==Hunt.Measures)
                {
                    pass&=!art.Contains(0,1,mark+step);
                    for(int k=0;k<2;k++)
                    {
                        var disk=art.Pan(k)+art.heading*(art.PanRadius-.076f);
                        pass&=art.Contains(0,1,disk) && !art.Contains(0,art.Fall(k)-.002f,disk)
                            && !art.Contains(art.Fall(k)+.002f,1,disk) && !art.Contains(0,1,disk+art.heading*.13f);
                    }
                }
                if(i==Hunt.Kiln)
                {
                    pass&=!art.Contains(0,1,mark+step);
                    for(int k=0;k<art.Spokes;k++)
                    {
                        Vector3 lane=mark+art.Spoke(k)*5.8f;
                        pass&=art.Contains(0,1,lane) && !art.Contains(0,HuntingArt.BreakTime,lane)
                            && !art.Contains(.94f,1,lane);
                    }
                }
                Vector3 end=evade==1?mark+step:mark;
                bool rolled=false;
                float when=i==0?art.Toll(0):i==1?.817f:i==2?art.Pluck(art.Strings/2):art.ContactTime;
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
                if(i==Hunt.Rook)result&=m.art.Upcoming(m,1.95f)==None && m.art.Upcoming(m,12)==Blackfeather &&
                    (evade!=0 || combat.Health==79);
                if(!result)Debug.Log($"Missed legacy trial {form} {evade}, hard={hard} dt={dt} pass={pass} rolled={rolled} hp={combat.Health} at {mark}");
                return result;
            }
            foreach(int hz in new[]{24,60,120})
            for(int mode=0;mode<3;mode++)
                Check(Trial(1f/hz,mode,false) && Trial(1f/hz,mode,true),
                    $"{m.Title} {(mode==0?"contact":mode==1?"safe opening":"dodge")} at {hz} Hz");
            if(i==Hunt.Rook)
            {
                // Follow a released fan with the blade at the limit of its
                // stride. Use the normal movement, tell and contact clocks.
                bool Counter(int hz,int mode)
                {
                    float dt=1f/hz;
                    m.root.position=m.home;
                    m.hp=m.MaxHP;
                    m.art=default;
                    m.art.Begin(m,18,Blackfeather);
                    m.windup=m.cooldown=m.attack=m.stun=m.tell=0;
                    combat.Reset();combat.Step(2);
                    var spot=m.home+toward*2.795f;
                    combat.Prepare(m,spot,true,dt);
                    bool correct=m.windup>.79f && combat.Warning=="Counterstroke" && !m.art.Live;
                    bool roll=false,locked=false;
                    int ticks=0;
                    while((m.windup>0 || m.attack>0) && ticks++<=hz*2)
                    {
                        combat.Step(dt);
                        locked|=m.tell>=HuntingArt.Commit;
                        if(locked && mode==1)spot+=Vector3.forward*(dt*3.6f);
                        if(mode==2 && !roll && m.attack>0 && m.strikePhase>=.15f)
                            roll=combat.Evade(Vector3.back);
                        combat.Prepare(m,spot,true,dt);
                        m.root.position+=m.course*(Combat.Rush(m)*dt);
                        combat.Resolve(m,spot);
                        if(m.strikePhase<.35f)correct&=combat.Health==100;
                    }
                    correct&=locked && m.connected && (mode!=2 || roll) &&
                        combat.Health==(mode==0?80:100) && m.art.Upcoming(m,2)==Blackfeather;
                    m.root.position=m.home;
                    return correct;
                }
                foreach(int hz in new[]{24,60,120})
                for(int mode=0;mode<3;mode++)
                    Check(Counter(hz,mode),$"Postmaster blade {(mode==0?"contact":mode==1?"sidestep":"roll")} at {hz} Hz");
                m.hp=m.MaxHP/2;

                // The ink locks due north in the open. A real registry
                // pier stands exactly on that lane at the edge of court.
                var bait=Rookery.P(101,-23);
                var covered=Rookery.P(101,-16);
                combat.Reset();combat.Step(2);
                m.art=default;
                m.windup=m.cooldown=m.attack=m.stun=0;
                combat.Prepare(m,bait,true,.08f);
                for(int k=0;k<31 && m.windup>0;k++)
                {
                    combat.Step(.05f);
                    combat.Prepare(m,bait,true,.05f);
                }
                bool locked=m.attack>0 && m.art.Contains(0,1,covered) &&
                    Physics.Linecast(m.Center,covered+Vector3.up,1<<11,QueryTriggerInteraction.Ignore);
                for(int k=0;k<31 && m.attack>0;k++)
                {
                    combat.Step(.05f);
                    combat.Prepare(m,covered,true,.05f);
                    combat.Resolve(m,covered);
                }
                Check(locked && m.attack==0 && !m.connected && combat.Health==100,
                    "the north pier blocks a committed volley");
            }
            combat.Reset();combat.Step(2);
            m.art=default;m.windup=m.cooldown=m.attack=m.stun=0;
            combat.Prepare(m,mark,true,.01f);
            m.course=toward;
            m.tell=.86f;
            m.art.Trace(m,mark);
            foreach(float phase in new[]{0,i==0?.527f:i==1?.418f:i==Hunt.Barrow?.523f:i==Hunt.Measures?.493f:i==Hunt.Rook?.371f:.541f})
            {
                if(phase>0)
                {
                    m.windup=m.tell=0;
                    m.attack=.59f;
                    m.art.Loose(m);
                    m.strikePhase=phase;
                }
                hunt.Animate(m,false,true);
                var eye=mark+Quaternion.LookRotation(toward)*new Vector3(i==2?5.03f:4.49f,9.4f,9.8f);
                if(i==Hunt.Rook)eye=Rookery.P(91,-27,4.35f);
                transform.SetPositionAndRotation(eye,Quaternion.LookRotation(mark-toward*2.42f-eye));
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
