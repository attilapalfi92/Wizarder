using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Grimoire;
using static Studies;

public sealed partial class Courtyard
{
    // This check stages the first clear, then changes worlds only through
    // the same map, keyboard and confirmation controls used in play.
    IEnumerator AscendCheck()
    {
        yield return null;
        string folder=TestSlot("secondsky");
        StartJourney(folder,false);
        using var pilot=new Pilot(this);
        bool ok=true;
        var hunt=props.hunt;
        var first=hunt.Elites[0];
        var last=hunt.Elites[^1];
        int original=last.MaxHP;
        void Check(bool good,string why)
        {
            ok&=good;
            Debug.Log($"Ascend {good}  {why}, panel={panel}, lv={game.level}, second={game.ascended}, camp={game.camp}, other={game.otherHearth-1}, wins={game.victories}/{game.ascendedVictories}");
        }
        IEnumerator ReturnToPlay()
        {
            yield return null;
            yield return null;
            yield return pilot.Play();
        }
        yield return pilot.Press(Key.M);
        yield return pilot.Press(Key.V);
        Check(panel==Overlay.Chart && !game.SwitchHunts(),"unavailable before alignment");
        yield return pilot.Press(Key.M);
        // A first clear with eight optional guardians still alive.
        game.Earn(CostBetween(1,40));game.Meditate();
        game.kindled=game.victories=(1<<9)|1;game.finished=true;game.camp=9;
        game.chimes=13;game.reactions=15;
        game.Learn(Lance);game.Learn(Orbit);game.Learn(Power);game.Learn(Speed);
        game.Bind(Orbit,9);game.selected=Orbit;
        SaveNow();BeginReset();
        yield return ReturnToPlay();
        Check(game.Valid() && !last.Alive && !first.Alive && game.Aligned && Defeated==2 &&
            craft.Power==113 && craft.Speed==110,"normal completion at the last hearth");
        yield return pilot.Press(Key.M);
        yield return pilot.Press(Key.V);
        Check(panel==Overlay.Hunts,"show the choice on a completed save");
        yield return pilot.Point(noAction.center);
        Check(panel==Overlay.Chart && game.Aligned && !game.ascended,"cancel without changing the world");
        yield return pilot.Point(huntsButton.center);
        yield return pilot.Point(yesAction.center);
        yield return ReturnToPlay();
        Check(!Paused && game.ascended && !game.Aligned && hunt.Ascended && game.camp==-1 && game.otherHearth==10 &&
            Shader.GetGlobalFloat("_Ascended")==1 && Shader.GetGlobalFloat("_LensAligned")==0,
            "return to the court under the second sky");
        Check(game.Valid() && game.chimes==13 && game.reactions==15 && game.level==40 && game.selected==Orbit &&
            game.slots[9]==Orbit && game.kindled==513 && game.Knows(Lance) && craft.Power==113 && craft.Speed==110,
            "carry studies, bells, discovery, bindings and hearths");
        bool scaled=hunt.Count>=221;
        int min=999,max=0;
        var route=new System.Collections.Generic.List<Hunt.Mob>();
        for(int j=0;j<hunt.Count;j++)
        {
            var m=hunt.At(j);
            scaled&=m.Level==m.BaseLevel+37 && m.Alive;
            min=Mathf.Min(m.Level,min);max=Mathf.Max(m.Level,max);
            route.Add(m);
        }
        Check(scaled && min==38 && max==75 && first.Level==42 && hunt.Witness.Host.Level==53 && last.Level==75 &&
            last.MaxHP>original && Defeated==0,$"all inhabitants return at levels {min} to {max}, Keeper {original} to {last.MaxHP} HP");
        var sim=new Journey{level=38};
        route.Sort((a,b)=>a.Level.CompareTo(b.Level));
        int kills=0;
        // Walk through the actual level bands. Meditation revives regular
        // opponents, so a player can train at a pass before moving on.
        var defeated=new System.Collections.Generic.HashSet<int>();
        for(int rest=0;rest<90 && !sim.Mastered;rest++)
        {
            foreach(var m in route)
            {
                if(m.Level<sim.level-4 || m.Level>sim.level+2 || m.Elite && !defeated.Add(m.Id))continue;
                sim.Earn(Reward(m.Level,sim.Potential,m.Elite));kills++;
                if(sim.Potential>=sim.level+2 || sim.Potential==MaxLevel)break;
            }
            sim.Meditate();
        }
        Check(sim.Mastered && sim.Free==MaxLevel-1 && kills is >225 and <610,$"level 38 reaches {sim.level} after {kills} kills and meditation");
        pitch=-16;PositionCamera();Capture("SecondSky",tick:false);
        yield return pilot.Press(Key.F9);
        yield return ReturnToPlay();
        Check(game.practice && !hunt.Ascended && hunt.Count==73 && hunt.GraveKeeper.Level==1 &&
            hunt.Witness.Host.Level==1 && Shader.GetGlobalFloat("_Ascended")==0,"proving ground stays independent");
        yield return pilot.Press(Key.F9);
        yield return ReturnToPlay();
        Check(game.ascended && first.Level==42 && last.Level==75 && game.camp==-1 && game.Valid(),
            "practice round trip never applies the bonus twice");
        var p=Marches.Hearths[1];
        Travel(p.x,p.y+1,180);
        yield return pilot.Press(Key.E);
        Check(game.Lit(1) && game.camp==1,"light an extra hearth on the second hunt");
        Travel(first.home.x,first.home.z+9,180);LookAtTarget(first.Center);
        yield return pilot.Play();
        Capture("SecondSexton",tick:false);
        var expected=new Journey{level=game.level,xp=game.xp};
        expected.Earn(Reward(first.Level,game.level,true));
        hunt.Hit(first.hitbox,first.MaxHP*2,Vector3.back);
        Check(!first.Alive && game.Victory(0) && game.ascendedVictories==1 && !game.Victory(9) &&
            Defeated==1 && game.xp==expected.xp && game.level==expected.level,"second Sexton earns its own reward");
        yield return pilot.Press(Key.M);
        yield return pilot.Press(Key.V);
        Check(panel==Overlay.Chart && game.ascended && !CanTravel,"no retreat through the map while in battle");
        yield return pilot.Press(Key.M);
        // Staging the last defeat isolates completion flags and the save
        // path. EndCheck separately plays the actual duel in real time.
        game.Earn(999999);game.Meditate();hunt.PlayerLevel=game.level;
        Travel(last.home.x,last.home.z+14,180);
        hunt.Hit(last.hitbox,last.MaxHP*2,Vector3.back);
        var lens=Hearthfires.Lens;
        Travel(lens.x,lens.y+1,180);
        yield return pilot.Press(Key.E);
        Check(game.crowned && game.Aligned && game.finished && panel==Overlay.Victory && game.Valid() &&
            Shader.GetGlobalFloat("_LensAligned")==1,"second alignment keeps the first ending");
        yield return pilot.Press(Key.Enter);
        var reload=new JourneyFiles(folder).Resume();
        Check(reload.ascended && reload.crowned && reload.Victory(9) && reload.camp==1 && reload.otherHearth==10 &&
            reload.Mastered && reload.Valid(),"second completion reloads");
        game=campaign=reload;BeginReset();
        yield return ReturnToPlay();
        yield return pilot.Press(Key.M);
        yield return pilot.Press(Key.V);
        yield return pilot.Press(Key.Enter);
        yield return ReturnToPlay();
        Check(!game.ascended && !hunt.Ascended && game.camp==9 && game.Lit(1) && first.Level==5 && last.Level==38 &&
            last.MaxHP==original && !first.Alive && !last.Alive && game.Aligned && game.Mastered && game.Valid(),
            "return to original difficulty and original checkpoint, keep earned levels");
        yield return pilot.Press(Key.M);
        yield return pilot.Press(Key.V);
        yield return pilot.Press(Key.Enter);
        yield return ReturnToPlay();
        Check(game.ascended && game.camp==1 && game.otherHearth==10 && !first.Alive && !last.Alive &&
            last.Level==75 && game.Valid(),"both checkpoints remain stable after another round trip");
        Debug.Log($"Ascend check passed={ok}");Application.Quit(ok?0:1);
    }
}
