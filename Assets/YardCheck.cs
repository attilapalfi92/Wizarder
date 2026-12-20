using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Grimoire;
using static Studies;

public sealed partial class Courtyard
{
    IEnumerator YardCheck()
    {
        yield return null;
        StartJourney(TestSlot("yard"),false);
        var hunt=props.hunt;
        var wizard=game;
        bool ok=true;
        void Test(bool result,string detail)
        {
            ok&=result;Debug.Log($"Yard {result} {detail}");
        }
        using var pilot=new FieldInput(this);
        game.level=12;game.xp=82;game.Learn(Lance);SaveNow();
        string before=JsonUtility.ToJson(wizard);
        yield return pilot.Tap(Key.F12);
        Test(Reviewing && game!=wizard && game.practice && combat.Sandbox && hunt.ReviewValid() &&
            Mathf.Abs(Player.z-(YardZ-2))<.3f && hunt.PlayerLevel==12,"enter through F12 with a separate roster");
        yield return FieldPicture("Yard");
        var start=new Vector3[hunt.Count];
        for(int i=0;i<hunt.Count;i++)start[i]=hunt.At(i).root.position;
        yield return pilot.For(1.78f);
        int moving=0;
        for(int i=0;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            if(m.root.gameObject.activeSelf && Vector3.Distance(m.root.position,start[i])>.06f &&
               m.windup<=0 && m.attack<=0)moving++;
            else Debug.Log($"Yard stationary {m.Title} {m.root.position} from {start[i]}");
        }
        Test(moving==hunt.Count && combat.Health==100,$"{moving}/{hunt.Count} moving with attacks off");
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(YardLevel(4));
        Test(game.level==MaxLevel && hunt.PlayerLevel==MaxLevel && craft.Power==200 && craft.Speed==160,"max level affects the build");
        yield return pilot.Click(YardStep(0,false));
        yield return pilot.Click(YardStep(1,false));
        yield return pilot.Click(YardStep(2,false));
        Test(game.level==MaxLevel-1 && craft.Power==190 && craft.Speed==150,"individual overrides");
        yield return FieldPicture("YardWizard");
        yield return pilot.Click(showHead);
        Test(archive.Open && archive.Subject==null && !archive.ObjectOpen,"open wizard portrait");
        yield return FieldPicture("YardPortrait");
        yield return pilot.Tap(Key.Escape);
        Test(panel==Overlay.Review && !archive.Open,"return directly to developer controls");
        yield return pilot.Click(YardToggle(2));
        yield return pilot.Tap(Key.Escape);
        yield return pilot.Frame(Key.Q,left:true);
        yield return pilot.Frame();
        Test(game.known==0 && Ready && castQueue.Count==0 && !blade.Busy,"unarmed mode rejects spell and blade inputs");
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(YardSkill(3,5));
        Test(game.known==1<<Meteor && game.selected==Meteor && game.slots[0]==Meteor,"independent master spell");
        yield return pilot.Click(YardSkill(3,5));
        yield return pilot.Click(YardToggle(0));
        Test(game.known==1<<Blade && game.selected==Blade,"individual disable and blade enable");
        yield return pilot.Click(YardSkill(0,0),true);
        Test(!Paused && game.known==1<<Spring && game.selected==Spring,"right click isolates a spell");
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(YardToggle(1));
        Test(game.Order(cycleOrder)==Book.Length,"all spells");
        yield return pilot.Click(YardTab(1));
        yield return FieldPicture("YardCreatures");
        yield return pilot.Frame(Key.F,also:Key.LeftCtrl);
        yield return pilot.Frame();
        yield return pilot.Text("GUARDIAN");
        Test(ResultCount==13 && searchKeyboard!=null,$"find all guardians with Ctrl F ({ResultCount})");
        yield return FieldPicture("YardGuardians");
        yield return pilot.Tap(Key.Escape);
        Test(!Filtering && searchKeyboard==null && ResultCount==32 && panel==Overlay.Review,"clear creature search with Esc");
        for(int i=0;i<hunt.Count;i++)
        {
            var entry=hunt.At(i);
            if(entry.Legacy<0 && entry.outfit<0)continue;
            yield return pilot.Click(YardEntry(i),true);
            Test(archive.Open && archive.Subject?.Title==hunt.ReviewName(i),"turntable for "+hunt.ReviewName(i));
            yield return FieldPicture(entry.Legacy>=0?"YardLegacy"+entry.Legacy:"YardKit"+entry.outfit);
            yield return pilot.Tap(Key.F8);
        }
        int pilgrim=(int)CreatureArt.Species.Pilgrim;
        yield return pilot.Click(YardEntry(pilgrim));
        Test(!Paused && viewIndex==pilgrim && viewKind==1 && Vector3.Distance(Player,hunt.At(pilgrim).Center)<6,"click to visit an enemy");
        yield return FieldPicture("YardPilgrim");
        yield return pilot.Tap(Key.PageDown);
        Test(viewIndex==pilgrim+1,"browse forward");
        yield return pilot.Tap(Key.PageUp);
        yield return pilot.Tap(Key.F11);
        float until=Time.time+7;
        while(combat.Threat==null && Time.time<until)yield return pilot.Frame();
        Test(!combat.Sandbox && hunt.ReviewAttacks && combat.Threat!=null,"visible attack windup after enabling attacks");
        yield return pilot.Tap(Key.F11);
        var foe=hunt.At(pilgrim);
        Test(combat.Sandbox && !hunt.ReviewAttacks && foe.windup==0 && foe.attack==0,"turn off during a windup");
        hunt.Hit(foe.hitbox,50000,Vector3.forward);
        Test(!foe.Alive && game.slain==0,"yard death does not award progress");
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(YardTab(2));
        yield return FieldPicture("YardObjects");
        yield return pilot.Click(searchBar);
        yield return pilot.Text("Harp neck");
        Test(ResultCount==1 && exhibits.Name(ResultId(0))=="The great lyre",$"find a hidden component by name ({ResultCount})");
        yield return pilot.Click(YardEntry(0),true);
        Test(archive.Open && archive.ObjectOpen && archive.DisplayedPart=="Harp neck","isolate the matching part");
        yield return FieldPicture("YardPart");
        float originalTilt=archive.StudyTilt;
        yield return pilot.Frame(Key.LeftShift,look:new Vector2(0,82));
        Test(archive.StudyTilt>originalTilt+12,"orbit above an object");
        yield return pilot.Tap(Key.R);
        Test(Mathf.Abs(archive.StudyTilt-originalTilt)<.01f,"reset the object camera");
        yield return pilot.Tap(Key.Space);
        Test(archive.PartIndex==-1 && archive.ObjectOpen,"see the whole exhibit");
        yield return pilot.Tap(Key.DownArrow);
        Test(archive.PartIndex==0,"step to an individual part");
        yield return pilot.Tap(Key.UpArrow);
        Test(archive.PartIndex==-1,"step back to the whole exhibit");
        yield return pilot.Tap(Key.F8);
        Test(panel==Overlay.Review && query=="Harp neck" && PageCount==1 && searchKeyboard==null,"return to the filtered directory");
        yield return pilot.Click(searchBar);
        yield return pilot.Text("xz");
        yield return pilot.Tap(Key.Enter);
        Test(ResultCount==0 && panel==Overlay.Review && searchKeyboard!=null,"no selection for empty search results");
        yield return pilot.Tap(Key.Backspace);
        yield return pilot.Tap(Key.Backspace);
        Test(ResultCount==1,"restore results with backspace");
        yield return pilot.Click(clearBar);
        Test(ResultCount==exhibits.Count && !Filtering && searchKeyboard==null,"clear the object filter");
        yield return pilot.Click(YardEntry(0),true);
        Test(archive.Open && archive.ObjectOpen && archive.ObjectIndex==0,"object close-up");
        yield return FieldPicture("YardLantern");
        if(!Application.isBatchMode)
            for(int i=0;i<exhibits.Count;i++)
            {
                string shot=exhibits.Name(i) switch
                {
                    "West signal"=>"YardWest",
                    "East signal"=>"YardEast",
                    "Hunting lodge"=>"YardLodge",
                    "Ravine footbridge"=>"YardBridge",
                    "Sun Canal"=>"YardCanal",
                    "Date palm"=>"YardDate",
                    "Doum palm"=>"YardDoum",
                    "Mirror pavilion"=>"YardPavilion",
                    "Surveyor's fingerpost"=>"YardGuide",
                    "Clerestory glass"=>"YardGlass",
                    "Ossuary and processional"=>"YardOssuary",
                    "The vesper organ"=>"YardOrgan",
                    "The Hanging Abbey"=>"YardVesper",
                    "The hanging pyx"=>"YardLamp",
                    "The riven nave"=>"YardNave",
                    "Processional stair"=>"YardFlight",
                    "Crypt side aisle"=>"YardCrypt",
                    "Splintered choir stalls"=>"YardStalls",
                    "High watercourse"=>"YardAqueduct",
                    Marches.Meridian=>"YardCairn",
                    "Dry water clock"=>"YardClock",
                    "Glacial astrolabe"=>"YardTreasure",
                    "Harp of dawn"=>"YardHarp",
                    ArenaInlay.Rose=>"YardRose",
                    ArenaInlay.Dial=>"YardDial",
                    _=>null
                };
                if(shot==null)continue;
                archive.ReviewObject(objectStudies,i);
                yield return FieldPicture(shot);
            }
        yield return pilot.Tap(Key.Escape);
        var names=new HashSet<string>();
        var footprints=new List<(string title,Bounds bounds)>();
        Physics.SyncTransforms();
        int clear=0;
        for(int i=0;i<exhibits.Count;i++)
        {
            var pos=exhibits.Stand(i);
            var aim=exhibits.Centre(i);
            var size=objectStudies[i].size;
            bool valid=size.sqrMagnitude>.0001f && size.magnitude<100 && exhibits.Intact(i) && names.Add(exhibits.Name(i)) && Mathf.Abs(pos.x)<46 &&
                pos.z>=YardZ && pos.z<YardZ+YardNorth && (pos-aim).sqrMagnitude>.25f;
            foreach(var obstruction in Physics.OverlapCapsule(pos+Vector3.up*.35f,pos+Vector3.up*1.5f,
                walker.radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                Debug.Log($"Yard stand {exhibits.Name(i)} blocked by {obstruction.name} at {obstruction.bounds.center}");
                valid=false;
            }
            if(aim.z>YardZ+56)
            {
                var pieces=exhibits.Pieces(i);
                var footprint=pieces[0].GetComponent<Renderer>().bounds;
                foreach(var piece in pieces)footprint.Encapsulate(piece.GetComponent<Renderer>().bounds);
                // A rotated arch may have empty space within its box. Flag
                // close neighbours for review without assuming contact.
                foreach(var other in footprints)
                {
                    float gap=Mathf.Abs(footprint.center.x-other.bounds.center.x)-footprint.extents.x-other.bounds.extents.x;
                    if(gap<.28f && Mathf.Abs(footprint.center.z-other.bounds.center.z)<1)
                        Debug.Log($"Yard neighbours {other.title} and {exhibits.Name(i)}, horizontal clearance {gap:F2} m");
                }
                footprints.Add((exhibits.Name(i),footprint));
            }
            if(valid)clear++;
            else Debug.Log($"Yard exhibit {i} {exhibits.Name(i)} at {aim} stand {pos} intact={exhibits.Intact(i)}");
        }
        Test(clear==exhibits.Count && clear>30,$"{clear}/{exhibits.Count} distinct objects with viewing spots");
        yield return pilot.Click(searchBar);
        yield return pilot.Text("stair");
        Test(ResultCount>1,$"find stairs in multiple exhibits ({ResultCount})");
        if(ResultCount>1)
        {
            int first=ResultId(0),second=ResultId(1);
            yield return pilot.Click(YardEntry(0),true);
            yield return pilot.Tap(Key.D);
            Test(archive.ObjectOpen && archive.ObjectIndex==second,"cycle filtered turntable");
            yield return pilot.Tap(Key.Escape);
            yield return pilot.Click(searchBar);
            yield return pilot.Tap(Key.Enter);
            Test(!Paused && viewIndex==first && viewKind==2,"Enter visits first search result");
            yield return pilot.Tap(Key.PageDown);
            Test(viewIndex==second && Filtering,"browse filtered exhibits in the yard");
            yield return pilot.Tap(Key.F12);
        }
        yield return pilot.Click(clearBar);
        if(PageCount>1)yield return pilot.Click(YardPages(1));
        int page=reviewPage;
        yield return pilot.Click(YardEntry(0));
        Test(!Paused && viewKind==2 && viewIndex==page*BatchSize,"visit object from directory");
        yield return FieldPicture("YardObject");
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(yardLighting);
        yield return pilot.Click(YardNavigation(3));
        yield return FieldPicture("YardNight");
        yield return pilot.Tap(Key.Home);
        var tile=props.buildings.Find("Inlaid court paving",new Vector3(0,0,YardZ));
        props.buildings.Damage(tile,new Vector3(0,0,YardZ),Vector3.down,Vector3.zero,4);
        Test(!tile.obj.activeSelf,"destroy paving");
        yield return pilot.Tap(Key.R);
        Test(tile.obj.activeInHierarchy && hunt.ReviewValid() && game.level==MaxLevel-1 &&
            combat.Sandbox,"reset the collection and keep the developer build");
        yield return pilot.Tap(Key.F9);
        Test(!Reviewing && !yard.activeSelf && hunt.Count>73 && wizard==game && game.Valid() &&
            before==JsonUtility.ToJson(wizard) && before==JsonUtility.ToJson(files.Read(files.Slot)) &&
            Player.z<0 && !combat.Sandbox,"restore original campaign and save exactly");
        yield return pilot.Tap(Key.F9);
        yield return pilot.Tap(Key.Escape);
        yield return pilot.Click(MenuItem(6));
        Test(Reviewing && hunt.ReviewValid() && yard.activeInHierarchy,"re-enter from practice using the menu");
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(YardNavigation(2));
        Test(!Reviewing && !yard.activeSelf && game.practice && combat.Sandbox && hunt.Count==73,"leave to intact proving ground");
        if(!Application.isBatchMode)Test(painted>12,"visible interface");
        Debug.Log($"Yard check passed={ok}");Application.Quit(ok?0:1);
    }
}
