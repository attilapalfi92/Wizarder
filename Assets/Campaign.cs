using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Studies;

public sealed partial class Courtyard
{
    partial void ReadPanel(Keyboard keys,Mouse mouse);
    partial void DrawInterface(float w,float h);
    enum Overlay { Field, Studies, Pairs, Chart, Menu, Saves, Help, Refund, Victory, Hunts, Review, Meditation }
    Overlay panel;
    JourneyFiles files;
    HiddenTreasures treasures;
    Journey campaign;
    Hearthfires hearths;
    WaysideBells bells;
    int pairFocus;
    bool playing,dirty;
    float writeAt,returnHeld,lastCombat=-50,entered,levelAt=-50,noticeAt=-50,comboAt=-50,xpAt=-50;
    int lastReward=100;
    int gained,combo=-1,comboDepth,focusStudy,goalIndex,chartIndex=-1,slotFocus,menuFocus;
    string notice,region;
    float regionAt;
    readonly Journey[] previews=new Journey[JourneyFiles.Count];
    Hunt.Mob target;
    int lastDamage;
    float hitAt=-50;
    bool warnedDifficulty;
    bool NearHearth=>hearths!=null && (hearths.Near>=0 && hearths.Near<Hearthfires.LensStop ||
        (walker.transform.position-new Vector3(0,0,-6.35f)).sqrMagnitude<8*8);
    bool InBattle=>Time.time-lastCombat<5 || combat.Threat!=null;
    bool CanTravel=>!combat.Dead && !game.practice && !InBattle && !Meditating;
    bool Paused=>panel!=Overlay.Field;
    Vector2 Point(Mouse mouse)
    {
        var p=mouse.position.ReadValue();
        return new Vector2(p.x,Screen.height-p.y)/UIScale;
    }
    float UIScale=>Min(Screen.height/800f,Screen.width/1260f);
    float Width=>Screen.width/UIScale;
    float Height=>Screen.height/UIScale;
    internal static Vector2 CampPosition(int index)=>index<0?new Vector2(0,-6.35f):Marches.Hearths[index];
    Vector3 Player=>walker.transform.position;
    float Since(float time)=>Time.time-time;
    void Tell(string text){notice=text;noticeAt=Time.time;}
    void Chime(float pitch=1)=>combat.audio.Play(WorldAudio.Cue.ChoirBell,Player,.58f,pitch);

    void StartJourney(string directory,bool practice)
    {
        files=new JourneyFiles(directory);
        campaign=files.Resume();
        game=practice?Journey.Practice():campaign;
        playing=true;
        hearths=new Hearthfires(transform,props);
        treasures=new HiddenTreasures(props);
        props.hunt.Wounded=Wounded;
        props.hunt.Slain=Slain;
        props.reactions.Enabled=true;
        props.reactions.OnReaction=Reaction;
        if(game.practice!=combat.Sandbox)combat.Toggle();
        props.hunt.SetCampaign(!game.practice,game.level,game.ascended);
        RestoreJourney();
        if(!testing)Cursor.lockState=CursorLockMode.Locked;
        if(files.Problem!=null)Tell(files.Problem);
    }
    void RestoreJourney()
    {
        if(!playing)return;
        Shader.SetGlobalFloat("_LensAligned",game.Aligned?1:0);
        Shader.SetGlobalFloat("_Ascended",game.ascended?1:0);
        RestoreSignals();
        treasures.Tick(Player,game);
        elements.Dim=game.dimLightning;
        Select(game.selected);
        entered=Time.time;
        hitAt=comboAt=levelAt=xpAt=noticeAt=lastCombat=-50;
        target=null;returnHeld=0;warnedDifficulty=false;
        region=null;
        if(game.practice)
        {
            hearths.Hide();
            bells?.Hide();
            if(Reviewing){YardArrival();return;}
            Tell("Proving ground     /     F9  Return to your journey");
            return;
        }
        craft.Set(game.PowerPercent,game.SpeedPercent);
        var hunt=props.hunt;
        hunt.PlayerLevel=game.level;
        bells??=new WaysideBells(transform,hunt,combat.audio,props);
        bells.Hide();
        hunt.RestoreVictories(game);
        journal.Restore(game.relics);
        if(game.restored)graves.RestoreShrine();
        var camp=CampPosition(game.camp);
        if(game.camp<0)
        {
            yaw=bodyYaw=travelYaw=180;bodyPitch=0;pitch=2.6f;
            hunt.Tick(Player);
            Physics.SyncTransforms();
            // Start level one on the pilgrim guarding the road. This is
            // a single camera placement, never a lock-on or aim correction.
            LookAtTarget(game.level==1?hunt.At(hunt.Elites.Length).Center:new Vector3(0,1.12f,-24));
            bodyYaw=travelYaw=yaw;
        }
        else
        {
            Travel(camp.x,camp.y+2,180);
            pitch=1.8f;
            combat.Bless();
        }
        Physics.SyncTransforms();
        journal.Tick(Player);
        hearths.Tick(Player,game);
        bells.Tick(Player,game);
        Physics.SyncTransforms();
        PositionCamera();
        FindGoal();
    }

    void ChangeMode()
    {
        if(Reviewing){LeaveYard();return;}
        if(!game.practice)SaveNow();
        game=game.practice?campaign:Journey.Practice();
        if(game.practice)
        {
            game.followView=campaign.followView;
            game.dimLightning=campaign.dimLightning;
        }
        craft.Set(game.PowerPercent,game.SpeedPercent);
        if(game.practice!=combat.Sandbox)combat.Toggle();
        if(Paused)SetPanel(Overlay.Field);
        BeginReset();
        props.hunt.SetCampaign(!game.practice,game.level,game.ascended);
    }
    void Steering()
    {
        game.followView=!game.followView;
        if(!Paused)Tell(game.followView?"Movement follows the camera":"Hold a direction to look around while moving");
        SaveSoon();
    }
    void Lightning()
    {
        game.dimLightning=elements.Dim=!elements.Dim;
        if(!Paused)flashNotice=SpellClock.Now;
        SaveSoon();
    }
    void ChangeHunts()
    {
        if(!CanTravel || !game.SwitchHunts())return;
        SaveNow();
        SetPanel(Overlay.Field);BeginReset();
        props.hunt.SetCampaign(true,game.level,game.ascended);
    }
    void SaveSoon()
    {
        if(game.practice || files==null)return;
        if(!dirty)writeAt=Time.unscaledTime+.38f;
        dirty=true;
    }
    bool SaveNow()
    {
        if(files==null || game.practice)return false;
        if(files.Write(game)){dirty=false;return true;}
        Tell(files.Problem??"Save unavailable");
        dirty=files.Slot>=0;
        writeAt=Time.unscaledTime+6;
        return false;
    }
    void OnApplicationQuit()
    {
        if(playing)SaveNow();
    }
    void LoadSlot(int slot)
    {
        if(slot==files.Slot){SetPanel(Overlay.Field);return;}
        if(slot<0 || slot>=JourneyFiles.Count)return;
        var next=files.Read(slot);
        if(next==null && files.Exists(slot)){Tell("That slot cannot be read");return;}
        next??=new Journey();
        if(files.Slot>=0 && !SaveNow())return;
        if(!files.Write(next,slot)){Tell("Could not change save slot");return;}
        campaign=game=next;
        if(combat.Sandbox)combat.Toggle();
        SetPanel(Overlay.Field);
        BeginReset();
        props.hunt.SetCampaign(true,game.level,game.ascended);
    }
    void Earn(int amount,int share=100)
    {
        if(game.practice || amount<=0 || game.Mastered)return;
        int credit=game.Earn(amount);
        if(credit==0)return;
        gained=credit+(lastReward==share && Since(xpAt)<1.5f?gained:0);
        lastReward=share;xpAt=Time.time;
        SaveSoon();
    }
    void Wounded(Hunt.Mob m,int amount)
    {
        if(!playing)return;
        if(m.Elite && !game.practice && (m.Legacy>=0 || m.species!=CreatureArt.Species.Warden))combat.EngageGuardian();
        lastCombat=Time.time;
        lastDamage=amount+(target==m && Since(hitAt)<.27f?lastDamage:0);
        target=m;hitAt=Time.time;
    }
    void Slain(Hunt.Mob m)
    {
        if(game.practice || !playing)return;
        if(m.Elite)
        {
            int i=m.Legacy>=0?Hunt.LegacyBit(m.Legacy):Array.IndexOf(props.hunt.Elites,m);
            if(i<0 || game.Victory(i))return;
            if(game.ascended)game.ascendedVictories|=1<<i;
            else game.victories|=1<<i;
            Tell(m.Title+" defeated");
            FindGoal();
        }
        game.slain++;
        int award=game.DefeatXP(m,out int share);
        Earn(award,share);
        SaveSoon();
    }
    void Reaction(int id,int depth)
    {
        combo=id;comboDepth=depth;comboAt=Time.time;
        if((game.reactions&(1<<id))==0)
        {
            game.reactions|=1<<id;
            SaveSoon();
        }
        if(game.practice || game.Rung(id) || bells==null || !bells.RingBell(id,props.reactions.Origin))return;
        game.chimes|=1<<id;
        Earn(WaysideBells.Rewards[id]);
        Tell(WaysideBells.Name(id)+" awakened");
        FindGoal();SaveNow();
    }
    void Track(int pin)
    {
        game.pinFloor=0;
        game.pin=pin==game.pin?0:pin;
        FindGoal();SaveSoon();
    }
    void FindGoal()
    {
        goalIndex=-1;
        if(game.practice)return;
        if(game.pin==Journey.Waypoint){goalIndex=Journey.Waypoint;return;}
        if(game.pin<0 && !game.Rung(-1-game.pin))
        {
            goalIndex=Hearthfires.Summit-game.pin;
            return;
        }
        if(game.pin>0 && (game.pin==Hearthfires.Summit+1?!game.Aligned:!game.Victory(game.pin-1)))
        {
            goalIndex=game.pin-1;
            return;
        }
        game.pin=0;
        // The beacon suggests the next hunt, never a gate on movement.
        for(int i=0;i<props.hunt.Elites.Length;i++)if(!game.Victory(i)){goalIndex=i;break;}
        if(game.Victory(props.hunt.Elites.Length-1) && !game.Aligned)goalIndex=Hearthfires.Summit;
    }
    Vector3 GoalPoint(int index)
    {
        if(index<0)return Vector3.zero;
        if(index==Journey.Waypoint)
        {
            if(TrackedAt(KiteStair.Map))return KiteDestination;
            var site=PinBuilding();
            return new(game.pinX,site!=null?site.Height(game.pinFloor-1):Marches.Height(game.pinX,game.pinZ),game.pinZ);
        }
        if(index>Hearthfires.Summit)return bells.Centre(index-Hearthfires.Summit-1);
        if(index==Hearthfires.Summit)return Hearthfires.At(Hearthfires.LensStop);
        var m=props.hunt.Elites[index];
        return m.Alive?m.root.position:m.home;
    }
    string GoalName(int index)=>index<0?"All ten guardians defeated":
        index==Journey.Waypoint?PinName():
        index>Hearthfires.Summit?WaysideBells.Name(index-Hearthfires.Summit-1):
        index==Hearthfires.Summit?"Align the Last Lens":props.hunt.Elites[index].Title;
    void Rest(int camp)
    {
        if(camp< -1 || camp>=Marches.Hearths.Length || !game.Lit(camp))return;
        game.camp=camp;
        SaveNow();
        if(Paused)SetPanel(Overlay.Field);
        BeginReset();
    }
    void Interact()
    {
        if(!game.practice && treasures.Take(Player,game) is { } found)
        {
            int award=found.Reward(game);
            Earn(award);
            Chime(1.417f);
            Tell(found.name+"    /    "+award+" XP");
            SaveNow();
            return;
        }
        if(journal.Collect(combat.audio))
        {
            if(!game.practice)
            {
                game.relics=journal.Entries();
                Earn(15);SaveNow();
            }
            ToggleJournal();return;
        }
        if(game.practice || hearths.Near<0)return;
        int spot=hearths.Near;
        if(spot==Hearthfires.LensStop)
        {
            if(!game.Victory(props.hunt.Elites.Length-1)){Tell("The Keeper still holds the Lens");return;}
            if(game.ascended)game.crowned=true;
            else game.finished=true;
            Shader.SetGlobalFloat("_LensAligned",1);
            FindGoal();SaveNow();Chime(.83f);SetPanel(Overlay.Victory);
        }
        else if(!game.Lit(spot))
        {
            game.kindled|=1<<spot;
            game.camp=spot;
            Earn(55);
            SaveNow();
            combat.Bless();
            var bell=props.buildings.refugeBell;
            if(spot!=HighPass.Camp || !bell || !bell.Toll(combat.audio,1.41f,false))Chime(1.26f);
            Tell(Hearthfires.Name(spot)+" kindled     /     Progress saved");
        }
        else BeginMeditation(spot);
    }
    void FieldTick()
    {
        if(dirty && Time.unscaledTime>=writeAt)SaveNow();
        if(combat.Wince>.7f)lastCombat=Time.time;
        if(game.practice)return;
        treasures.Tick(Player,game);
        hearths.Tick(Player,game);
        bells.Tick(Player,game);
        if(graves.Complete && !game.restored)
        {
            game.restored=true;Earn(140);SaveNow();
        }
        string current=Marches.Region(Player.x,Player.z);
        if(current!=region){regionAt=Time.time;region=current;}
        if(game.pin==Journey.Waypoint && (GoalPoint(goalIndex)-Player).sqrMagnitude<6*6 && ReachedFloor())
        {
            Track(0);
            Tell("Reached your map pin");
        }
        if(Player.y<Marches.Height(Player.x,Player.z)-5 || Player.y< -80)
        {
            Rest(game.camp);
            return;
        }
        if(!warnedDifficulty && target is {Alive:true} && target.Gap>=3)
        {
            warnedDifficulty=true;Tell("Outmatched     /     Seek a lower-level hunt on the map");
        }
    }
    void Died()
    {
        ClearEffects();
        Time.timeScale=0;
        SaveNow();
    }
    void SetPanel(Overlay next)
    {
        if(Meditating && next==Overlay.Field)next=Overlay.Meditation;
        if(next==panel)return;
        if(panel==Overlay.Review)StopSearch();
        if(next==Overlay.Field)
        {
            SpellClock.Resume();
            Time.timeScale=combat.Dead?0:1;
            if(!testing)Cursor.lockState=CursorLockMode.Locked;
            if(!restoring)PositionCamera();
            if(dirty)SaveNow();
        }
        else
        {
            if(panel==Overlay.Field)
            {
                CancelHold();
                SpellClock.Pause();Time.timeScale=0;
                if(!testing)Cursor.lockState=CursorLockMode.None;
            }
            if(next==Overlay.Studies){focusStudy=panel==Overlay.Meditation && studyAfterRest>=0?studyAfterRest:game.selected;studyAfterRest=-1;doubleClick=-1;}
            if(next==Overlay.Pairs)pairFocus=game.pin<0?-1-game.pin:0;
            if(next==Overlay.Chart)OpenChart();
            if(next==Overlay.Menu)menuFocus=0;
            if(next==Overlay.Saves)
            {
                SaveNow();
                slotFocus=Max(0,files.Slot);
                for(int i=0;i<previews.Length;i++)previews[i]=files.Read(i);
            }
        }
        panel=next;
    }
    void BuyOrEquip()
    {
        doubleClick=-1;
        if(game.Knows(focusStudy))
        {
            Choose(focusStudy);SetPanel(Overlay.Field);return;
        }
        if(!Meditating)
        {
            if(!game.practice && game.Available(focusStudy))BeginMeditation(study:focusStudy);
            return;
        }
        if(!Seated || !game.Learn(focusStudy))return;
        craft.Set(game.PowerPercent,game.SpeedPercent);
        if(focusStudy<Grimoire.Book.Length)Choose(focusStudy);
        Chime(1.22f);SaveNow();
    }
    void Refund()
    {
        if(!Seated || game.practice || !NearHearth || InBattle)return;
        game.ClearStudies();craft.Set(100,100);Select(game.selected);
        SaveNow();SetPanel(Overlay.Studies);
    }
}
