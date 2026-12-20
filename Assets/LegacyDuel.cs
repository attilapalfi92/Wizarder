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
        var folder=TestSlot("boss"+index);
        StartJourney(folder,false);
        var boss=props.hunt.Legacies[index];
        bool ok=true;
        void Check(bool condition,string reason)
        {
            ok&=condition;
            Debug.Log($"Duel {condition} {boss.Title} {reason} at {Player:F2}, HP {combat.Health}, target {boss.hp}/{boss.MaxHP}, casts {battle.Released}, chains {props.reactions.Events}");
        }
        // A legal build for the local area. Pay the normal rank costs,
        // then use only the starter spell and the other three roots.
        int level=boss.Level;
        Earn(Studies.CostBetween(1,level));
        game.Meditate();
        bool build=game.Learn(Lance) && game.Learn(Razor) && game.Learn(Orbit);
        for(int i=0;i<6;i++)build&=game.Learn(Studies.Power);
        for(int i=0;i<5;i++)build&=game.Learn(Studies.Speed);
        for(int i=0;i<4;i++)build&=game.MarkSlot(i);
        Check(build && game.Valid() && game.level==level && SaveNow(),"equip four roots");
        BeginReset();yield return null;yield return null;
        var spawn=index switch {
            0=>HangingAbbey.P(-18,0,145),
            1=>SunkenCrown.P(16,0,137),
            _=>Dawnwatch.P(0,0,19)};
        Travel(spawn.x,spawn.z,index==0?90:index==1?247:180);
        LookAtTarget(boss.Center);
        using var pilot=new Pilot(this);
        yield return pilot.Play(boss.Center,key:Key.Digit1);
        for(int i=0;i<4;i++)yield return pilot.Play(boss.Center);
        Check(!combat.Sandbox && boss.Alive && boss.root.gameObject.activeInHierarchy &&
            boss.hp==boss.MaxHP && !combat.Dead,"arrive in arena");
        var special=index==0?Refrain:index==1?Whirlpool:Arpeggio;
        bool sign=false,wounded=false,previous=false;
        float start=Time.time,clickAt=Time.time,report=start+6;
        int shots=0,eluded=0;
        Capture("Fight"+index+"Entry",tick:false);
        while(!combat.Dead && boss.Alive && Time.time<start+44)
        {
            if(!sign && boss.art.form==special && boss.attack>0 && !boss.art.harder)
            {
                sign=true;
                Capture("Fight"+index+"Answer",tick:false);
            }
            if(!wounded && boss.art.form==special && boss.art.harder && boss.attack>0 && boss.strikePhase>=.36f)
            {
                wounded=true;
                Capture("Fight"+index+"Wounded",tick:false);
            }
            if(Time.time>=report)
            {
                Debug.Log($"Duel {boss.Title} {Time.time-start:F1}s at {Player:F2} HP {combat.Health}, boss {boss.Center:F1}, HP {boss.hp} casting {boss.art.form}, target {target?.Title}, attempts {shots}");
                report+=6;
            }
            bool evade=boss.attack>0 && !boss.connected && combat.DodgeReady>=1 &&
                boss.art.Contains(boss.strikePhase,boss.strikePhase+.124f,Player);
            bool tap=!evade && !combat.Dodging && !previous && Time.time>=clickAt && castQueue.Count==0;
            yield return pilot.Play(boss.Center,tap,evade?Key.Space:Key.None,
                evade?((eluded&1)==0?Key.D:Key.A):Key.None,next:tap && shots>0);
            if(evade)eluded++;
            previous=tap;
            if(tap){shots++;clickAt=Time.time+.201f;}
        }
        int bit=Hunt.LegacyBit(index);
        Check(sign && wounded && pilot.Dodges>0 && props.reactions.Events>1,
            $"saw {special} {sign} and wounded {special} {wounded}, dodged {pilot.Dodges}");
        Check(!combat.Dead && !boss.Alive && game.Victory(bit) && Defeated==0 && !game.finished,
            $"duel took {Time.time-start:F1} seconds");
        var stand=Player;
        if(!combat.Dead && !boss.Alive)
        {
            for(int i=0;i<10;i++)yield return pilot.Play();
            Capture("Fight"+index+"Win",tick:false);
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
        Debug.Log($"Duel check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
