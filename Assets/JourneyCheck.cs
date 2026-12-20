using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Grimoire;
using static Studies;

public sealed partial class Courtyard
{
    static string TestSlot(string id)=>Path.GetFullPath(Path.Combine(Application.dataPath,
        "../../../Logs/JourneyTests",id+"-"+System.Guid.NewGuid().ToString("N")));

    // Freeze the indices and JSON of a journey from before the Rookery.
    // Constructing this through Journey would hide any renamed fields.
    bool BeforeRookery()
    {
        var path=TestSlot("old-hunts");
        var storage=new JourneyFiles(path);
        const string previous=@"{
            ""version"":1, ""level"":42, ""xp"":421, ""power"":3, ""speed"":2,
            ""known"":655360, ""selected"":17, ""slots"":[19,-1,-1,-1,-1,-1,-1,-1,-1,17],
            ""boundCycle"":true, ""loop"":513, ""camp"":27, ""kindled"":536870911,
            ""victories"":65535, ""ascendedVictories"":32768, ""slain"":348,
            ""pin"":100, ""pinX"":-178, ""pinZ"":-1208, ""pinFloor"":0,
            ""eastSignal"":1, ""westSignal"":3, ""otherHearth"":15,
            ""finds"":1048575, ""highFinds"":524288, ""ascended"":false,
            ""finished"":true, ""relics"":[0], ""dimLightning"":true
        }";
        File.WriteAllText(Path.Combine(path,"journey-1.json"),previous);
        var old=storage.Read(0);
        bool BuildIntact(Journey g)=>g!=null && g.level==42 && g.xp==421 && g.power==3 &&
            g.speed==2 && g.selected==Lance && g.slots[9]==Lance && g.slots[0]==Spring &&
            g.boundCycle && g.InLoop(0) && g.InLoop(9) && g.slain==348 && g.dimLightning &&
            g.eastSignal==1 && g.westSignal==3 && g.relics.Length==1 && g.relics[0]==0;
        if(!BuildIntact(old) || old.ascended || old.camp!=27 || old.pin!=Journey.Waypoint ||
            old.pinX!=-178 || old.pinZ!=-1208 || old.kindled!=536870911)return false;
        var letter=treasures.sites[20];
        int post=Hunt.LegacyBit(Hunt.Rook);
        if(post!=16 || letter.name!="The last letter" || letter.Taken(old) || old.Victory(post))return false;
        for(int i=0;i<16;i++)if(!old.Victory(i))return false;
        for(int i=0;i<20;i++)if(!treasures.sites[i].Taken(old))return false;
        old.victories|=1<<post;
        old.finds|=1<<letter.id;
        if(!old.SwitchHunts() || old.camp!=14 || !storage.Write(old))return false;
        var next=new JourneyFiles(path).Read(0);
        if(!BuildIntact(next) || !next.ascended || next.camp!=14 || next.otherHearth!=28 ||
            !next.Victory(Hunt.LegacyBit(Hunt.Measures)) || !treasures.sites[19].Taken(next) ||
            letter.Taken(next) || next.Victory(post) || next.highFinds!=524288 ||
            next.ascendedVictories!=32768 || !next.SwitchHunts())return false;
        return next.camp==27 && next.otherHearth==15 && next.Victory(post) && letter.Taken(next) &&
            next.victories==131071 && next.finds==2097151 && next.Valid();
    }

    static bool Returns(Hunt hunt)
    {
        // Compare two starters after reloading, same road after a rest,
        // a fresh post, a guardian, and the length of a full patrol.
        var run=new Journey();
        var file=new JourneyFiles(TestSlot("foes"));
        var a=hunt.At(10);var b=hunt.At(11);
        var posts=new System.Collections.Generic.HashSet<int>();
        for(int i=0;i<hunt.Count;i++)
            if(!hunt.At(i).Elite && !posts.Add(run.PostKey(hunt.At(i).home)))return false;
        int RewardAt(Hunt.Mob who,int expected)
        {
            int value=run.DefeatXP(who,out int pc);
            return pc==expected?value:-1;
        }
        if(RewardAt(a,100)!=45 || RewardAt(b,100)!=45 || !file.Write(run))return false;
        run=file.Read(file.Slot);
        if(run==null || RewardAt(a,75)!=34 || RewardAt(a,50)!=23 || RewardAt(a,25)!=11)return false;
        int before=run.recentFoes[0];
        if(RewardAt(hunt.Elites[0],100)<=45 || run.recentFoes[0]!=before)return false;
        run.Meditate();
        if(RewardAt(a,25)!=11)return false;
        int n=0;
        for(int i=12;i<hunt.Count && n<Journey.Memory;i++)
        {
            var mob=hunt.At(i);
            if(mob.Elite)continue;
            if(RewardAt(mob,100)<=0)return false;
            n++;
        }
        if(n!=Journey.Memory || RewardAt(a,100)!=45)return false;
        run.ascended=true;
        if(RewardAt(a,100)!=45)return false;
        return !new Journey{recentFoes=new int[Journey.Memory+1]}.Valid();
    }

    IEnumerator JourneyCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool valid,string message)
        {
            Debug.Log($"Journey {valid}  {message}");
            ok&=valid;
        }
        bool totals=true;
        for(int i=0;i<Book.Length;i++)
        {
            string baseValue=SpellDamage.Preview(i,1);
            string trained=SpellDamage.Preview(i,2);
            totals&=!string.IsNullOrWhiteSpace(baseValue) && baseValue!=trained;
        }
        Check(totals,"damage estimates for all 25 spells change with power");
        var fresh=new Journey();
        var order=new int[Book.Length];
        Check(fresh.PathCost(Meteor)==10 && fresh.PathCost(Bell)==9 && fresh.PathCost(Blade)==3,
            "total price includes a shared root once and excludes learned prerequisites");
        Check(fresh.Valid() && fresh.level==1 && fresh.Free==0 && fresh.Order(order)==1 && order[0]==Spring,
            "level one, exactly one unlocked spell");
        Check(!fresh.Learn(Lance) && !fresh.Bind(Fracture,0) && !fresh.Available(Meteor),"locked skills cannot slip through");
        fresh.Earn(Threshold(1)+Threshold(2)+49);
        Check(fresh.Valid() && fresh.Potential==3 && fresh.level==1 && fresh.Free==0,"no levelling before meditation");
        int gainedLevels=fresh.Meditate();
        Check(gainedLevels==2 && fresh.level==3 && fresh.xp==49 && fresh.Free==2,"XP carry and banked points");
        Check(fresh.Learn(Lance) && fresh.Learn(Halo) && !fresh.Learn(Halo) && !fresh.Learn(Magma) &&
            fresh.Available(Magma) && fresh.Free==0,"separate prerequisite and point checks");
        for(int i=0;i<2;i++){fresh.Earn(fresh.ToNext);fresh.Meditate();}
        Check(fresh.Learn(Magma) && !fresh.Available(Crown) && fresh.Available(Blade),"two-point branch, staff and capstone gates");
        fresh.ClearStudies();
        Check(fresh.Free==4 && fresh.Knows(Spring) && !fresh.Knows(Halo) && fresh.Valid(),"safe respecialisation");
        Check(fresh.Learn(Power) && fresh.Learn(Power) && fresh.Price(Power)==2 &&
            fresh.Learn(Speed) && fresh.Learn(Speed) && fresh.Price(Speed)==2 &&
            fresh.PowerPercent==125 && fresh.SpeedPercent==120 && fresh.Free==0,"progressive stat costs");
        fresh.Earn(int.MaxValue);
        Check(fresh.Potential==MaxLevel && fresh.Valid() && fresh.Earn(int.MaxValue)==0,"XP bank cannot overflow at mastery");
        fresh.Meditate();
        bool reachable=fresh.Mastered;
        foreach(var school in Paths)foreach(int id in school)
            if(!fresh.Knows(id))reachable&=fresh.Learn(id);
        reachable&=fresh.Learn(Blade);
        for(int i=fresh.power;i<PowerCosts.Length;i++)reachable&=fresh.Learn(Power);
        for(int i=fresh.speed;i<SpeedCosts.Length;i++)reachable&=fresh.Learn(Speed);
        Check(reachable && fresh.Free==0 && fresh.PowerPercent==200 && fresh.SpeedPercent==160 &&
            fresh.Valid() && fresh.Order(order)==Book.Length,"all 25 spells and all ranks attainable at "+fresh.level);
        bool binds=true;
        for(int slot=0;slot<10;slot++)
        for(int spellIndex=0;spellIndex<Book.Length;spellIndex++)
        {
            binds&=fresh.Bind(spellIndex,slot) && fresh.slots[slot]==spellIndex && fresh.Valid();
            binds&=fresh.Order(order)==Book.Length;
        }
        Check(binds && fresh.Cycle(fresh.slots[0],1,order)==fresh.slots[1],"250 bindings, no duplicates, assigned order first");
        var ids=new System.Collections.Generic.HashSet<int>();
        int idNow=fresh.selected;
        for(int i=0;i<Book.Length;i++){ids.Add(idNow);idNow=fresh.Cycle(idNow,1,order);}
        Check(ids.Count==Book.Length && idNow==fresh.selected,"cycle visits every learned art once");
        var radial=new SpellWheel();
        radial.Update(fresh,true,true,false,default,0);
        Check(radial.Update(fresh,false,false,true,default,.08f)==fresh.Cycle(fresh.selected,1,order),"tap cycles");
        bool allWedges=true;
        for(int i=0;i<Book.Length;i++)
        {
            float a=2*Mathf.PI*(i<10?i/10f:(i-10)/(Book.Length-10f));
            var v=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(i<10?SpellWheel.Inner:SpellWheel.Outer);
            radial.Update(fresh,true,true,false,default,0);
            radial.Update(fresh,false,true,false,v,.23f);
            allWedges&=radial.Visible && radial.Hover==order[i] && radial.Update(fresh,false,false,true,default,.26f)==order[i];
        }
        radial.Update(fresh,true,true,false,default,0);
        Check(allWedges && radial.Update(fresh,false,false,true,default,.33f)==-1,"two radial rings, release selection, dead zone");
        fresh.boundCycle=true;
        int last=fresh.slots[9],first=fresh.slots[0];
        Check(fresh.Cycle(last,1,order)==first && fresh.Cycle(first,-1,order)==last &&
            fresh.Order(order)==Book.Length,"optional hotbar loop preserves full wheel");
        int middle=fresh.slots[5];
        Check(fresh.MarkSlot(9) && fresh.MarkSlot(0) && fresh.MarkSlot(5) &&
            fresh.Cycle(last,1,order)==first && fresh.Cycle(first,1,order)==middle &&
            fresh.Cycle(middle,1,order)==last && fresh.Cycle(first,-1,order)==last &&
            fresh.Order(order)==Book.Length,"marked slots repeat by hotkey order in both directions");
        fresh.Unbind(5);
        Check(fresh.Cycle(first,1,order)==last && fresh.Valid() && !fresh.MarkSlot(5) &&
            fresh.Bind(last,5) && fresh.InLoop(5) && !fresh.InLoop(9) && fresh.Valid(),
            "unbinding removes a mark and moving to an empty slot carries the active binding");
        fresh.MarkSlot(5);fresh.MarkSlot(0);
        fresh.Bind(last,9);fresh.Bind(middle,5);
        fresh.boundCycle=false;
        var folder=TestSlot("save");
        var storage=new JourneyFiles(folder);
        Check(storage.Write(fresh) && storage.Write(fresh) && storage.Read(0)?.Valid()==true,"atomic update and reload");
        File.WriteAllText(Path.Combine(folder,"journey-1.json"),"{");
        Check(storage.Resume().level==MaxLevel && storage.Write(fresh) && storage.Read(0)?.level==MaxLevel,"corrupt primary recovers from validated backup");

        string failure=TestSlot("invalid");
        var bad=new JourneyFiles(failure);
        bad.Write(fresh);bad.Write(fresh);
        string invalid=Path.Combine(failure,"journey-1.json");
        File.WriteAllText(invalid,"{\"version\":2}");
        Check(bad.Read(0)==null && !bad.Write(fresh,0) && File.Exists(invalid+".bak"),
            "a readable old backup cannot overwrite a newer slot");
        var survivor=bad.Resume();
        survivor.Earn(survivor.ToNext);survivor.Meditate();
        bool protectedSave=bad.Slot==1 && bad.Write(survivor);
        var secondLaunch=new JourneyFiles(failure);
        Check(protectedSave && secondLaunch.Slot==1 && secondLaunch.Resume().level==2 &&
            File.ReadAllText(invalid)=="{\"version\":2}","preserve incompatible slot and remember safe destination");
        var invalidStudy=new Journey{pin=Journey.Waypoint,pinX=20000,pinZ=-208};
        Check(!invalidStudy.Valid() && !new Journey{finished=true}.Valid() &&
            !new Journey{loop=2}.Valid() && !new Journey{chimes=1}.Valid(),
            "invalid waypoints, victories, empty combo slots and impossible bell progress rejected");

        StartJourney(TestSlot("play"),false);
        var hunt=props.hunt;
        Check(Returns(hunt),"repeat kills taper, fresh patrols restore full returns and saving keeps the history");
        Check(BeforeRookery(),"both pre-Rookery hunts keep their independent guardians, finds, spells and camps across a save");
        Check(hunt.Count>175 && hunt.Elites.Length==10 && hunt.PlayerLevel==1 && Selected==Spring,"campaign population and loadout");
        Check(!game.practice && !combat.Sandbox && journal.Prompt!=null,"campaign enabled without practice benefits");
        Choose(Fracture);
        Check(Selected==Spring && game.selected==Spring,"locked hotkey rejected");
        Capture("JourneyGate",tick:false);
        Interact();
        Check(journal.Open && game.relics.Length==1 && game.xp==15 && Time.timeScale==0,"collect at gate, journal pauses");
        ToggleJournal();
        IEnumerator TimeStep(float seconds,bool input=true)
        {
            float end=Time.time+seconds;
            do
            {
                if(input)CastInput(false,false,false);
                PositionCamera();
                yield return null;
            }while(Time.time<end);
        }
        // Use the real first two road spawns, shoulder ray, travel and kill
        // callbacks. Freeze only AI decision-making during the aiming fixture.
        for(int i=10;i<=11;i++)
        {
            var enemy=hunt.At(i);
            var p=enemy.home;
            Travel(p.x,p.z+8,180);
            enemy.root.SetPositionAndRotation(new(p.x,Marches.Height(p.x,p.z),p.z),Quaternion.identity);
            enemy.root.gameObject.SetActive(true);
            hunt.Animate(enemy,false);
            Physics.SyncTransforms();
            LookAtTarget(enemy.Center);
            bodyYaw=yaw;PositionCamera();
            Capture("JourneyEnemy"+i,tick:false);
            int taps=0;
            while(enemy.Alive && taps++<5)
            {
                CastInput(true,true,false);CastInput(false,false,true);
                yield return TimeStep(.62f);
            }
            Check(!enemy.Alive && taps is >=2 and <=4,"starter fight "+enemy.Title+" in "+taps+" taps");
        }
        Check(game.slain==2 && game.level==1 && game.xp==105 && game.Free==0 && hunt.PlayerLevel==1,"real kills bank XP once");
        Earn(Threshold(1)+5-game.xp);
        Travel(0,-6.35f,180);
        lastCombat=-50;
        using var keys=new FieldInput(this);
        yield return keys.Tap(Key.X);
        yield return Settle(keys);
        Check(Seated && game.level==2 && game.xp==5 && game.Free==1 && hunt.PlayerLevel==2,"meditation pays the first point");
        yield return keys.Tap(Key.G);
        focusStudy=Lance;BuyOrEquip();
        Check(game.Knows(Lance) && game.Free==0 && game.slots[1]==Lance && game.selected==Lance,"learn and equip fire");
        game.Bind(Lance,9);
        yield return keys.Tap(Key.G);
        yield return keys.Tap(Key.X);
        yield return Settle(keys);
        if(Paused){Debug.LogError("Journey failed to resume field");Application.Quit(1);yield break;}
        CastInput(true,true,false);
        yield return TimeStep(.38f);
        float frozen=SpellClock.Now;
        SetPanel(Overlay.Chart);
        yield return new WaitForSecondsRealtime(.51f);
        Check(Mathf.Abs(SpellClock.Now-frozen)<.002f && Time.timeScale==0 && battle.Active>0,"map freezes flight without losing the cast");
        SetPanel(Overlay.Field);
        var camp=Marches.Hearths[0];
        Travel(camp.x,camp.y+2,180);FieldTick();
        Capture("JourneyHearth",tick:false);
        Interact();
        Check(game.Lit(0) && game.camp==0 && game.xp==60 && combat.Health==100,"kindling sets checkpoint and heals");
        var elite=hunt.Elites[0];
        elite.root.gameObject.SetActive(true);
        int before=game.slain;
        hunt.Hit(elite.hitbox,100000,Vector3.up);
        Check(game.Victory(0) && game.slain==before+1 && !hunt.Hit(elite.hitbox,100,Vector3.up),"guardian defeated once");
        SaveNow();
        int level=game.level;
        var loaded=files.Read(files.Slot);
        Check(loaded!=null && loaded.level==level && loaded.Victory(0) && loaded.camp==0 &&
            loaded.slots[9]==Lance && loaded.relics.Length==1,"checkpoint, guardian, build, keys and relics persist");
        for(int j=0;j<5;j++){combat.Step(6);combat.Overwhelm(Player);}
        Check(combat.Dead,"campaign has real lethal damage");
        Died();BeginReset();yield return null;yield return null;
        Check(!restoring && !combat.Dead && !hunt.Elites[0].Alive && hunt.At(10).Alive && game.level==level &&
            journal.Count==1 && game.slots[9]==Lance && Vector3.Distance(Player,Hearthfires.At(0))<2.6f,"respawn keeps progress, restores common foes");
        ChangeMode();yield return null;yield return null;
        Check(game.practice && combat.Sandbox && game.Order(order)==Book.Length && !files.Write(game),"isolated practice");
        craft.Set(200,160);game.Bind(Meteor,0);
        ChangeMode();yield return null;yield return null;
        Check(!game.practice && !combat.Sandbox && game.level==level && craft.Power==100 && game.slots[0]==Spring &&
            !game.Knows(Meteor) && !hunt.Elites[0].Alive,"practice leaves campaign unchanged");
        LoadSlot(1);yield return null;yield return null;
        Check(game.level==1 && game.camp<0 && game.Order(order)==1 && hunt.Elites[0].Alive && journal.Count==0,"independent second wizard");
        LoadSlot(0);yield return null;yield return null;
        Check(game.level==level && game.camp==0 && game.Victory(0),"return to original wizard");
        Debug.Log($"Journey check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
