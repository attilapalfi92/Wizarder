using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Grimoire;
using static HuntingArt.Form;

public sealed partial class Courtyard
{
    // Each run starts outside one guardian's striking range on a separate
    // profile. The regular hunt AI, damage, cover and other patrols stay on.
    IEnumerator LegacyDuel(int index)
    {
        yield return null;
        bool ok=true;
        yield return GuardianAttempt(index,false,result=>ok&=result);
        if(index==Hunt.Rook)yield return GuardianAttempt(index,true,result=>ok&=result);
        Debug.Log($"Duel check passed={ok}");
        Application.Quit(ok?0:1);
    }

    IEnumerator GuardianAttempt(int index,bool stepThrough,System.Action<bool> finish)
    {
        var folder=TestSlot("boss"+index+(stepThrough?"-early":""));
        if(stepThrough)
        {
            // Only change the slot. Use the existing camp fires, treasure
            // and roster, then restore them for the new journey as usual.
            files=new JourneyFiles(folder);
            game=campaign=files.Resume();
            BeginReset();yield return null;yield return null;
        }
        else StartJourney(folder,false);
        var boss=props.hunt.Legacies[index];
        int level=stepThrough?4:boss.Level;
        string shot="Fight"+index+(stepThrough?"L4":"");
        string label=boss.Title+" (player level "+level+")";
        bool ok=true;
        void Check(bool condition,string reason)
        {
            ok&=condition;
            Debug.Log($"Duel {condition} {label} {reason} at {Player:F2}, HP {combat.Health}, target {boss.hp}/{boss.MaxHP}, casts {battle.Released}, chains {props.reactions.Events}");
        }
        // The early post house must be beatable before committing to
        // any other spell. Later duels cycle the four elemental roots.
        Earn(Studies.CostBetween(1,level));
        game.Meditate();
        bool solo=index==Hunt.Rook;
        bool build=solo || game.Learn(Lance) && game.Learn(Razor) && game.Learn(Orbit);
        int power=index switch {Hunt.Kiln or Hunt.Rook=>2,Hunt.Barrow or Hunt.Measures=>5,_=>6};
        int speed=index switch {Hunt.Kiln=>2,Hunt.Barrow=>4,Hunt.Rook=>1,_=>5};
        for(int i=0;i<power;i++)build&=game.Learn(Studies.Power);
        for(int i=0;i<speed;i++)build&=game.Learn(Studies.Speed);
        if(!solo)for(int i=0;i<4;i++)build&=game.MarkSlot(i);
        else build&=game.known==(1<<Spring) && game.power==2 && game.speed==1 && boss.Level==5 && game.Free==level-4;
        Check(build && game.Valid() && game.level==level && SaveNow(),solo?"Springbolt only, power 2, speed 1":"equip four roots");
        BeginReset();yield return null;yield return null;
        var spawn=index switch {
            0=>HangingAbbey.P(-18,0,145),
            1=>SunkenCrown.P(16,0,137),
            Hunt.Kiln=>LanternKilns.P(0,0,54),
            Hunt.Barrow=>HeartwoodBarrow.P(14,0,61),
            Hunt.Measures=>Cistern.P(48,0,23),
            Hunt.Rook=>Rookery.P(stepThrough?95.5f:93,-30),
            _=>Dawnwatch.P(0,0,19)};
        Travel(spawn.x,spawn.z,index==0 || solo?90:index==1?247:index==Hunt.Kiln?-90:180);
        LookAtTarget(boss.Center);
        using var pilot=new Pilot(this);
        yield return pilot.Play(boss.Center,key:Key.Digit1);
        for(int i=0;i<4;i++)yield return pilot.Play(boss.Center);
        Check(!combat.Sandbox && boss.Alive && boss.root.gameObject.activeInHierarchy &&
            boss.hp==boss.MaxHP && !combat.Dead,"arrive in arena");
        var special=index switch {0=>Refrain,1=>Whirlpool,Hunt.Kiln=>Glassburst,
            Hunt.Barrow=>Growth,Hunt.Measures=>Scales,Hunt.Rook=>Blackfeather,_=>Arpeggio};
        bool sign=false,wounded=false,previous=false;
        float start=Time.time,clickAt=Time.time,report=start+6;
        int shots=0,eluded=0;
        int turn=0;
        bool gap=false,cleaver=false,riposte=false,secondRoll=false;
        Capture(shot+"Entry",tick:false);
        while(!combat.Dead && boss.Alive && Time.time<start+44)
        {
            int phase=boss.windup>0?1:boss.attack>0?2:0;
            if(turn!=phase)
            {
                turn=phase;
                Debug.Log($"Duel {label} {Time.time-start:F2}s {boss.art.form} phase={phase}, wounded={boss.art.harder}, HP {boss.hp}, cooldown {boss.cooldown:F2}");
            }
            if(!sign && boss.art.form==special && boss.attack>0 && !boss.art.harder)
            {
                sign=true;
                Capture(shot+"Answer",tick:false);
            }
            if(!wounded && boss.art.form==special && boss.art.harder && boss.attack>0 && boss.strikePhase>=.36f)
            {
                wounded=true;
                Capture(shot+"Wounded",tick:false);
            }
            if(Time.time>=report)
            {
                Debug.Log($"Duel {label} {Time.time-start:F1}s at {Player:F2} HP {combat.Health}, boss {boss.Center:F1}, HP {boss.hp} casting {boss.art.form}, target {target?.Title}, attempts {shots}");
                report+=6;
            }
            Key motion=Key.None;
            bool opening=stepThrough && !gap;
            if(opening && boss.art.form==Blackfeather && (boss.tell>=HuntingArt.Commit || boss.attack>0))
            {
                // Walk left once the ink stops tracking. Stand between the
                // centre stripe and its neighbour until the pens pass.
                var delta=Player-boss.art.at;
                float marked=Vector3.Dot(delta,boss.art.heading);
                float stride=Vector3.Dot(delta,boss.art.Across);
                float middle=marked*Mathf.Tan(.5f*boss.art.QuillAngle*Mathf.Deg2Rad);
                if(stride<middle-.04f)motion=Key.A;
                if(boss.attack>0 && boss.art.Front(boss.strikePhase)>marked+.64f)
                {
                    gap=true;
                    Check(combat.Health==100 && combat.Vulnerable && pilot.Dodges==0 &&
                        Mathf.Abs(stride-middle)<.24f && !boss.art.Contains(0,1,Player),
                        $"walked safely between the first two lines, step {stride:F2} m");
                    Capture(shot+"Gap",tick:false);
                }
            }
            bool blade=solo && boss.art.form==None;
            if(stepThrough && !cleaver && blade && boss.windup>0 && boss.tell>=.73f)
            {
                cleaver=true;
                Capture(shot+"Blade",tick:false);
            }
            bool evade=!opening && boss.attack>0 && !boss.connected && combat.DodgeReady>=1 &&
                (blade?boss.strikePhase+.124f>=.35f:boss.art.Contains(boss.strikePhase,boss.strikePhase+.124f,Player));
            if(evade)motion=blade?Key.S:(eluded&1)==0?Key.D:Key.A;
            // The second approach gives the guardian time to get close.
            // Take two shots, then hold the next cast for his blade.
            bool tap=(!stepThrough || shots<2 || riposte) && !evade && !combat.Dodging &&
                !previous && Time.time>=clickAt && castQueue.Count==0;
            yield return pilot.Play(boss.Center,tap,evade?Key.Space:Key.None,motion,next:!solo && tap && shots>0);
            if(stepThrough && evade && combat.Dodging)
            {
                if(blade)riposte=true;
                else if(riposte)secondRoll=true;
            }
            if(evade)eluded++;
            previous=tap;
            if(tap){shots++;clickAt=Time.time+(stepThrough?.52f:.201f);}
        }
        int bit=Hunt.LegacyBit(index);
        bool spells=solo?props.reactions.Events==0 && game.known==(1<<Spring) && game.selected==Spring:props.reactions.Events>1;
        Check(sign && wounded && pilot.Dodges>0 && spells,
            $"saw {special} {sign} and wounded {special} {wounded}, dodged {pilot.Dodges}");
        if(stepThrough)Check(gap && cleaver && riposte && secondRoll,
            $"walked opening {gap}, saw cleaver {cleaver}, rolled blade {riposte} and later quill {secondRoll}");
        Check(!combat.Dead && !boss.Alive && game.Victory(bit) && Defeated==0 && !game.finished,
            $"duel took {Time.time-start:F1} seconds");
        var stand=Player;
        if(!combat.Dead && !boss.Alive)
        {
            for(int i=0;i<10;i++)yield return pilot.Play();
            Capture(shot+"Win",tick:false);
            Check(SaveNow(),"write victory");
            var loaded=new JourneyFiles(folder).Resume();
            Check(loaded.Valid() && loaded.Victory(bit) && loaded.victories==(1<<bit) &&
                !loaded.finished && loaded.slain>0 && loaded.xp>0,"only the optional guardian is marked");
            game=campaign=loaded;
            BeginReset();yield return null;yield return null;
            Travel(stand.x,stand.z,180);
            yield return pilot.Play();
            Check(!boss.Alive && !combat.Dead,"reload arena");
        }
        finish(ok);
    }
}
