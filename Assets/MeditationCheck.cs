using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Studies;
using static Grimoire;

public sealed partial class Courtyard
{
    IEnumerator Settle(FieldInput input)
    {
        for(int i=0;i<360 && restPose is RestPose.SittingDown or RestPose.Rising;i++)
            yield return input.Frame();
    }

    IEnumerator MeditationCheck()
    {
        yield return null;
        StartJourney(TestSlot("meditation"),false);
        var hunt=props.hunt;
        using var input=new FieldInput(this);
        bool ok=true;
        void Check(bool result,string message)
        {
            ok&=result;
            Debug.Log($"Meditation {result} {message} level={game.level} xp={game.xp} free={game.Free} {panel} {restPose} t={restTime:F2}");
        }
        yield return input.For(.23f);
        var opening=Player;
        var camera=GetComponent<Camera>();
        var lens=camera.fieldOfView;
        var foe=hunt.At(hunt.Elites.Length);
        var guardian=hunt.Elites[0];
        hunt.Hit(foe.hitbox,20000,Vector3.up);
        guardian.root.gameObject.SetActive(true);
        hunt.Hit(guardian.hitbox,50000,Vector3.up);
        combat.Step(6);combat.Overwhelm(Player);
        int bank=CostBetween(1,4)+17;
        Earn(bank-game.xp);
        SaveNow();
        Check(!foe.Alive && !guardian.Alive && game.Victory(0) && game.Valid() &&
            game.level==1 && game.Free==0 && game.Potential==4 && files.Read(files.Slot)?.xp==bank,
            "kill rewards are banked and can be loaded before sitting");
        yield return input.Tap(Key.X);
        Check(!Meditating && !Paused && game.level==1 && !foe.Alive,"combat prevents resting");
        yield return input.For(5.51f);
        yield return input.Tap(Key.X);
        yield return input.For(.76f);
        Check(Meditating && !Seated && mage.Meditation>.1f && !foe.Alive && combat.Health<100,
            "entering the pose has no effect yet");
        yield return input.Tap(Key.Escape);
        yield return Settle(input);
        Check(!Meditating && !Paused && !foe.Alive && game.level==1 && combat.Health<100 &&
            game.xp==bank && Time.timeScale==1,"cancel keeps the bank and the original world");
        yield return input.For(.16f);
        yield return FieldPicture("ReadyToMeditate");
        yield return input.Tap(Key.X);
        yield return input.For(1.28f);
        if(!Application.isBatchMode)yield return FieldPicture("Kneeling");
        yield return Settle(input);
        if(Application.isBatchMode)Capture("Meditation",tick:false);
        else yield return FieldPicture("Meditation");
        Check(Seated && mage.Meditation==1 && panel==Overlay.Meditation && combat.Health==100 &&
            Time.timeScale==0 && foe.Alive && !guardian.Alive && game.Victory(0) && game.slain==2 &&
            game.level==4 && hunt.PlayerLevel==4 && game.xp==17 && game.Free==3 &&
            (Player-opening).sqrMagnitude<.04f,"lotus restores health and common enemies and grants three levels once");
        if(!Seated){Debug.LogError("Meditation failed to settle");Application.Quit(1);yield break;}
        yield return input.Click(restBook);
        yield return input.Click(HitNode(Fire,0));
        yield return input.Click(learnAction);
        yield return input.Click(AttributeRect(0));yield return input.Tap(Key.Enter);
        yield return input.Click(AttributeRect(1));yield return input.Tap(Key.Enter);
        Check(Seated && game.Knows(Lance) && game.Free==0 && game.power==1 && game.speed==1 &&
            craft.Power==113 && craft.Speed==110 && files.Read(files.Slot)?.speed==1,"study a new school and both common stats");
        yield return FieldPicture("SeatedStudies");
        yield return input.Tap(Key.M);
        yield return input.Tap(Key.F12);
        Check(Seated && panel==Overlay.Studies && !game.practice,"cannot switch to travel or the yard mid-pose");
        yield return input.Tap(Key.Escape);
        yield return input.For(.33f);
        Check(Seated && panel==Overlay.Meditation && game.Free==0 && game.xp==17,"book returns to same meditation");
        yield return input.Click(rise);
        yield return Settle(input);
        Check(!Meditating && !Paused && Time.timeScale==1 && mage.Meditation==0 &&
            Mathf.Abs(lens-camera.fieldOfView)<.01f && game.Valid(),"stand and restore the field lens");
        game.ClearStudies();
        craft.Set(100,100);Select(Spring);
        yield return input.Tap(Key.G);
        yield return input.Click(HitNode(Fire,0));
        yield return input.Tap(Key.Enter);
        Check(Meditating && !game.Knows(Lance),"outside the pose, studying starts meditation without buying");
        yield return Settle(input);
        Check(Seated && panel==Overlay.Studies && focusStudy==Lance && game.Free==3,"resume the requested branch");
        yield return input.Tap(Key.Enter);
        yield return input.Tap(Key.G);yield return input.Tap(Key.X);yield return Settle(input);
        var p=Marches.Hearths[0];
        Travel(p.x,p.y+2,180);FieldTick();
        game.kindled|=1;
        yield return input.Tap(Key.E);
        yield return Settle(input);
        Check(Seated && game.camp==0 && game.Knows(Lance) && game.Free==2 && game.level==4 &&
            files.Read(files.Slot)?.camp==0,"meditate with E by a lit hearth");
        if(!Application.isBatchMode)yield return FieldPicture("HearthMeditation");
        yield return input.Tap(Key.X);yield return Settle(input);
        Check(!Paused && !Meditating && !Charging && game.Valid(),"controls resume");
        Debug.Log($"Meditation check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
