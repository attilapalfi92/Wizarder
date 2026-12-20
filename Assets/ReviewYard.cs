using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Studies;
using static Grimoire;

public sealed partial class Courtyard
{
    const float YardZ=3500;
    bool Reviewing=>props!=null && props.hunt.Reviewing;
    GameObject yard;
    ReviewObjects exhibits;
    ReviewStudy[] objectStudies;
    bool yardStudy;
    float previousFar;
    Journey previousGame;
    bool previousFree;
    int previousPower,previousSpeed;
    int reviewTab,reviewPage,viewKind,viewIndex=-1;
    int BatchSize=>reviewTab==1?36:30;
    bool AbsOutsideYard()=>Abs(Player.x)>47 || Player.z<YardZ-57 || Player.z>YardZ+YardNorth+1;
    static readonly int[] yardKeys={Spring,Lance,Razor,Orbit,Jet,Rime,Halo,Fracture,Meteor,Blade};

    void EnterYard()
    {
        if(Reviewing){SetPanel(Overlay.Review);return;}
        if(!game.practice && dirty && !SaveNow())return;
        previousGame=game;
        var camera=GetComponent<Camera>();
        previousFar=camera.farClipPlane;camera.farClipPlane=600;
        previousFree=combat.Sandbox;
        previousPower=craft.Power;previousSpeed=craft.Speed;
        if(Paused)SetPanel(Overlay.Field);
        game=Journey.Practice();
        game.followView=previousGame.followView;
        game.dimLightning=previousGame.dimLightning;
        game.selected=Spring;
        yardKeys.CopyTo(game.slots,0);
        ForgetSearch();
        reviewTab=reviewPage=viewKind=0;
        viewIndex=-1;
        // Restore every original, including broken props, after registering
        // the new catalogue. The campaign actors have their own roster.
        BeginReset();
        var hunt=props.hunt;
        hunt.SetCampaign(false,1);
        hunt.SetReview(true);
        if(!combat.Sandbox)combat.Toggle();
        hunt.ReviewAttacks=false;
        LevelInYard(previousGame.practice?1:previousGame.level);
        if(!yard)
        {
            yard=new GameObject("The assay court");
            bells??=new WaysideBells(transform,hunt,combat.audio,props);
            bells.Hide();
            exhibits=new ReviewObjects(props,stone,yard.transform);
            objectStudies=new ReviewStudy[exhibits.Count];
            for(int i=0;i<objectStudies.Length;i++)objectStudies[i]=new ReviewStudy(exhibits,i);
            BuildYard();
            Debug.Log($"Developer yard built with {hunt.Count} creatures and {exhibits.Count} exhibits");
        }
        yard.SetActive(true);
    }

    void LeaveYard()
    {
        if(!Reviewing)return;
        ForgetSearch();
        if(Paused)SetPanel(Overlay.Field);
        BeginReset();
        yard.SetActive(false);
        GetComponent<Camera>().farClipPlane=previousFar;
        props.hunt.SetReview(false);
        game=previousGame;previousGame=null;
        if(combat.Sandbox!=previousFree)combat.Toggle();
        craft.Set(previousPower,previousSpeed);
        props.hunt.SetCampaign(!game.practice,game.level,game.ascended);
        viewIndex=-1;
    }

    void LevelInYard(int value)
    {
        // Level controls the actual level gap in combat. Approximate a
        // balanced build for the two stats, then allow separate overrides.
        game.level=props.hunt.PlayerLevel=Clamp(value,1,MaxLevel);
        int budget=game.level-1,p=0,s=0;
        while(p<PowerCosts.Length || s<SpeedCosts.Length)
        {
            bool power=s==SpeedCosts.Length || p<PowerCosts.Length && p<=s;
            budget-=(power?PowerCosts[p]:SpeedCosts[s])+1;
            if(budget<0)break;
            if(power)p++;else s++;
        }
        craft.Set(PowerValue(p),SpeedValue(s));
    }

    void YardSpells(int mask,int preferred=-1)
    {
        CancelHold();
        game.known=mask;
        for(int i=0;i<game.slots.Length;i++)if(!game.Knows(game.slots[i]))game.Unbind(i);
        if(game.Knows(preferred) && game.SlotOf(preferred)<0)
        {
            int free=System.Array.IndexOf(game.slots,-1);
            if(free>=0)game.Bind(preferred,free);
        }
        foreach(int id in yardKeys)
        {
            if(!game.Knows(id) || game.SlotOf(id)>=0)continue;
            int free=System.Array.IndexOf(game.slots,-1);
            if(free<0)break;
            game.Bind(id,free);
        }
        int count=game.Order(cycleOrder);
        if(game.Knows(preferred))game.selected=preferred;
        else if(!game.Knows(game.selected))game.selected=count>0?cycleOrder[0]:Spring;
        Select(game.selected);
    }
    void YardAttacks()
    {
        if(combat.Dead)return;
        combat.Toggle();
        props.hunt.ReviewAttacks=!combat.Sandbox;
        Tell(combat.Sandbox?"Attacks off    /    Creatures are roaming":"Attacks on    /    Approach a creature");
    }
    int ReviewTotal(int kind)=>kind==1?props.hunt.Count:exhibits.Count;
    string ReviewTitle(int kind,int i)=>kind==1?props.hunt.ReviewName(i):exhibits.Name(i);
    bool Present(int kind,int i)=>kind==1?props.hunt.At(i).Alive:exhibits.Intact(i);
    void Visit(int kind,int index)
    {
        if(Paused)SetPanel(Overlay.Field);
        viewKind=kind;
        int count=ReviewTotal(kind);
        viewIndex=(index+count)%count;ReviewAt(kind,viewIndex);
        yardDirectory.Mark(kind==2?viewIndex:-1);
        Vector3 spot,target;
        if(kind==1)
        {
            var m=props.hunt.At(viewIndex);
            target=m.Alive?m.Center:m.home+Vector3.up;
            var approach=target-Player;approach.y=0;
            spot=target+(approach.sqrMagnitude<.1f?Vector3.forward:-approach.normalized)*Max(3.9f,m.data.Radius*m.data.Size+3);
            spot.x=Clamp(spot.x,-43,43);spot.z=Clamp(spot.z,YardZ-52,YardZ-5);
        }
        else
        {
            spot=exhibits.Stand(viewIndex);
            target=exhibits.Centre(viewIndex);
        }
        var delta=target-spot;
        Travel(spot.x,spot.z,Atan2(delta.x,delta.z)*Rad2Deg);
        LookAtTarget(target);bodyYaw=travelYaw=yaw;PositionCamera();
        hitAt=comboAt=noticeAt=-50;this.target=null;
    }

    void YardArrival()
    {
        journal.Tick(new(0,0,YardZ));viewIndex=-1;viewKind=0;
        yardDirectory.Mark(-1);
        Travel(0,YardZ-2,180);
        props.hunt.PlayerLevel=game.level;
        pitch=4.1f;PositionCamera();
    }
    int AimedExhibit()
    {
        if(Player.z<YardZ-2 || yardDirectory==null)return -1;
        var ray=Sightline(Player+Vector3.up*1.6f);
        bool solid=Physics.Raycast(ray,out var hit,19,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        var soft=props.SoftExhibit(ray,solid?hit.distance:19,hit.collider);
        if(soft)return yardDirectory.Identify(soft);
        if(!solid)return -1;
        int id=yardDirectory.Identify(hit.transform);
        if(id!=AssayDirectory.Paver)return id;
        return hit.point.y>-.01f?yardDirectory.AtPlate(new(hit.point.x,hit.point.z-YardZ)):-1;
    }
    void StudyExhibit(int kind,int id)
    {
        SetPanel(Overlay.Field);
        yardStudy=true;
        ToggleArchive();
        if(kind==1)archive.ReviewCreature(id,Filtering?matches.ToArray():null);
        else if(kind==2)archive.ReviewObject(objectStudies,id,Filtering?matches.ToArray():null,query.TrimEnd());
        else if(kind==3)OpenMotionStudy();
        else {archive.Show(0);archive.Inspect(0);}
    }
    bool YardControls(Keyboard keys)
    {
        if(keys.f12Key.wasPressedThisFrame && !combat.Dead)
        {
            if(!Reviewing)EnterYard();
            else SetPanel(Overlay.Review);
            return true;
        }
        if(!Reviewing)return false;
        if(keys.f9Key.wasPressedThisFrame){LeaveYard();return true;}
        if(combat.Dead)return false;
        if(keys.f11Key.wasPressedThisFrame){YardAttacks();return true;}
        if(keys.homeKey.wasPressedThisFrame){YardArrival();return true;}
        int step=(keys.pageDownKey.wasPressedThisFrame?1:0)-(keys.pageUpKey.wasPressedThisFrame?1:0);
        if(step!=0)
        {
            int current=viewIndex<0?AimedExhibit():viewIndex;
            int group=viewKind==0?(current>=0 || Player.z>YardZ+2?2:1):viewKind;
            if(group==reviewTab && Filtering && matches.Count>0)
            {
                int row=matches.IndexOf(current);
                if(row<0)row=step>0?-1:0;
                Visit(group,matches[(row+step+matches.Count)%matches.Count]);
                return true;
            }
            Visit(group,current<0?(step>0?0:ReviewTotal(group)-1):current+step);
            return true;
        }
        return false;
    }
}
