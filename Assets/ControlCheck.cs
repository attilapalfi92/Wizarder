using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;
using static Grimoire;

public sealed partial class Courtyard
{
    // Exercise the same update path as a player using isolated Unity devices.
    // The synthetic events are private to this process. No OS input is sent.
    IEnumerator ControlCheck()
    {
        yield return null;
        StartJourney(TestSlot("controls"),false);
        var keys=InputSystem.AddDevice<Keyboard>("Wizarder Test Keys");
        var mouse=InputSystem.AddDevice<Mouse>("Wizarder Test Pointer");
        bool ok=true;
        void Verify(bool works,string why)
        {
            ok&=works;
            Debug.Log($"Controls {works}  {why}");
        }
        IEnumerator Frame(Key key=Key.None,bool left=false,bool right=false,Vector2? at=null,
            Vector2 delta=default,Key also=Key.None,Key extra=Key.None,float scroll=0)
        {
            var keyboard=new KeyboardState();
            if(key!=Key.None)keyboard.Set(key,true);
            if(also!=Key.None)keyboard.Set(also,true);
            if(extra!=Key.None)keyboard.Set(extra,true);
            var p=(PageOffset+(at??new Vector2(600,366)))*UIScale;
            var state=new MouseState {position=new(p.x,Screen.height-p.y),delta=delta,scroll=Vector2.up*scroll}
                .WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right);
            InputSystem.QueueStateEvent(keys,keyboard);
            InputSystem.QueueStateEvent(mouse,state);
            yield return null;
            HandleInput(keys,mouse);
        }
        IEnumerator Tap(Key key=Key.None,bool left=false,bool right=false,Vector2? at=null)
        {
            yield return Frame(key,left,right,at);
            yield return Frame();
        }
        IEnumerator Advance(float seconds,Key key=Key.None,bool left=false,bool right=false,Key also=Key.None)
        {
            float end=Time.unscaledTime+seconds;
            do{yield return Frame(key,left,right,also:also);}while(Time.unscaledTime<end);
        }
        yield return Tap(Key.E);
        Verify(journal.Open && game.xp==15,"gate pickup, listen to E once");
        yield return Tap(Key.Tab);
        Verify(!journal.Open && Time.timeScale==1,"journal closes to field");
        yield return Tap(Key.G);
        yield return Tap(left:true,at:StudyPoint(Meteor));
        yield return Tap(Key.Enter);
        Verify(panel==Overlay.Studies && focusStudy==Meteor && !game.Knows(Meteor),"mouse points to Starfall but cannot bypass its prerequisites");
        yield return Tap(Key.C);
        Verify(panel==Overlay.Pairs,"reaction tab");
        yield return Tap(left:true,at:PairCard(0).center);
        Verify(game.pin==-1 && goalIndex==Hearthfires.Summit+1 && GoalPoint(goalIndex)==bells.Centre(0),"mark the first wayside bell on the compass");
        yield return Tap(Key.Enter);
        Verify(game.pin==0 && goalIndex==0,"deselect the bell and resume the first hunt");
        yield return Tap(Key.RightArrow);yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
        Verify(game.pin==-4 && GoalPoint(goalIndex)==bells.Centre(3),"track a different bell with arrow keys");
        yield return Tap(left:true,at:mapTab.center);
        Verify(panel==Overlay.Chart,"map tab");
        yield return Tap(left:true,at:HuntRow(8).center);
        Verify(goalIndex==8 && game.pin==9 && panel==Overlay.Chart,"replace the bell pin with a distant guardian");
        yield return Tap(left:true,at:new Vector2(700,113));
        Verify(goalIndex==8 && game.pin==9,"page margins leave tracking alone");
        var lookout=Marches.Signals[0];
        yield return Tap(right:true,at:Plot(lookout));
        Verify(game.pin==Journey.Waypoint && goalIndex==Journey.Waypoint && game.Valid() &&
            (Plain(GoalPoint(goalIndex))-lookout).magnitude<1.5f,"mark a route to the eastern observatory");
        yield return Tap(Key.M);
        var slot=files.Read(files.Slot);
        Verify(slot.pin==Journey.Waypoint && slot.pinX==game.pinX && slot.pinZ==game.pinZ,
            "closing the map remembers a custom compass pin");
        yield return Tap(Key.M);
        yield return Tap(right:true,at:Plot(lookout));
        Verify(game.pin==0 && goalIndex==0,"right click a pin again to resume the recommended route");
        yield return Tap(right:true,at:Plot(new Vector2(0,-10)));
        yield return Tap(Key.M);
        Verify(game.pin==0 && goalIndex==0 && notice=="Reached your map pin","arrival clears a nearby pin automatically");
        yield return Tap(Key.M);
        yield return Tap(right:true,at:Plot(lookout));
        yield return Tap(Key.Backspace);
        Verify(game.pin==0 && goalIndex==0,"clear a manual compass waypoint from the keyboard");
        yield return Tap(left:true,at:HearthRow(9).center);
        yield return Tap(left:true,at:travelButton.center);
        Verify(panel==Overlay.Chart && game.camp==-1 && !restoring,"unlit hearth refuses fast travel");
        yield return Tap(Key.Escape);
        yield return Tap(Key.Digit2);
        Verify(Selected==Spring && game.selected==Spring && panel==Overlay.Field,"empty hotkey leaves starter equipped");
        // Tap and let go. The cast must finish with no input held.
        float start=SpellClock.Now;
        yield return Tap(left:true);
        Verify(Charging && !mouse.leftButton.isPressed,"tapped Springbolt remains charging");
        yield return Advance(.43f);
        Verify(!Charging && gesture>start && releasedSpell==Spring,"release automatically");
        Earn(Studies.CostBetween(1,6));
        IEnumerator MeditateNow()
        {
            // Several real casts from the gate can strike the first
            // pilgrim. Let the last projectile and combat timer expire.
            for(int i=0;i<500 && InBattle;i++)yield return Frame();
            yield return Tap(Key.X);
            for(int i=0;i<360 && !Seated && Meditating;i++)yield return Frame();
            Verify(Seated,"settled for study");
        }
        IEnumerator StandNow()
        {
            yield return Tap(Key.X);
            for(int i=0;i<360 && Meditating;i++)yield return Frame();
            Verify(!Paused && !Meditating,"back on foot");
        }
        yield return MeditateNow();
        yield return Tap(Key.G);
        yield return Tap(left:true,at:StudyPoint(Lance));
        yield return Tap(left:true,at:learnAction.center);
        Verify(game.Knows(Lance) && game.slots[1]==Lance && focusStudy==Lance && game.selected==Lance,"click learns, equips and binds");
        bool digits=true;
        for(int i=0;i<10;i++)
        {
            yield return Tap((Key)((int)Key.Digit1+i));
            digits&=game.slots[i]==Lance && game.Valid();
        }
        Verify(digits && game.slots[9]==Lance,"all ten number keys bind, including zero");
        yield return Tap(right:true,at:StudySlot(9).center);
        Verify(game.slots[9]==-1 && game.Knows(Lance),"right click clears a slot without forgetting the art");
        yield return Tap(left:true,at:StudySlot(1).center);
        yield return Tap(left:true,at:StudyPoint(Spring));
        yield return Tap(Key.Digit1);
        yield return Tap(Key.G);
        yield return StandNow();
        yield return Tap(Key.Digit1);
        Verify(Selected==Spring && panel==Overlay.Field,"numeric selection after returning from a page");
        yield return Tap(right:true);
        Verify(Selected==Lance && !wheel.Visible,"short right click cycles");
        float initial=yaw;
        yield return Advance(.22f,right:true);
        yield return Frame(right:true,delta:new Vector2(0,90));
        Verify(wheel.Visible && wheel.Hover==Spring,"long right click opens the wheel");
        yield return Frame();
        Verify(Selected==Spring && yaw==initial,"wheel release selects without steering the camera");
        yield return Frame(scroll:120);
        yield return Frame();
        Verify(Selected==Lance,"mouse wheel cycles");
        yield return Tap(Key.Digit1);
        yield return Tap(left:true);
        yield return Tap(right:true);
        yield return Tap(left:true);
        Verify(Selected==Spring && Charging && game.selected==Lance && castQueue.Count==1,
            "switching during a cast preserves the current element and queues the next click");
        yield return Advance(.86f);
        Verify(Selected==Lance && !Charging && releasedSpell==Lance && castQueue.Count==0,"queue drains without a held button");
        yield return Frame(right:true);
        yield return Frame(right:true,left:true);
        yield return Frame(right:true);
        yield return Frame();
        Verify(Charging && Selected==Spring && game.selected==Spring && !wheel.Held,
            "an overlapping right-left tap selects the next spell exactly once before casting");
        yield return Frame(right:true,left:true);
        yield return Frame();
        Verify(Charging && Selected==Spring && game.selected==Lance && castQueue.Count==1 && castQueue.Peek()==Lance,
            "both buttons pressed on the same frame queue the next element");
        yield return Advance(.84f);
        Verify(!Charging && releasedSpell==Lance && game.selected==Lance && castQueue.Count==0,
            "a quick two-finger combo drains in the requested order");
        yield return MeditateNow();
        yield return Tap(Key.G);
        yield return Tap(left:true,at:StudyPoint(Halo));
        yield return Tap(Key.Enter);
        yield return Tap(Key.Escape);
        yield return StandNow();
        yield return Tap(left:true);
        Verify(!Charging && releasedSpell==Lance,"a short click cancels a heavy cast");
        yield return Advance(.74f,left:true);
        Verify(Charging && Charge>=1,"holding a heavy spell still works");
        yield return Frame();
        Verify(!Charging && releasedSpell==Halo,"release completes a charged spell");
        yield return Tap(Key.Digit1);
        yield return Frame(left:true);
        yield return Frame();
        yield return Frame(Key.Space,also:Key.D,extra:Key.LeftShift);
        Verify(combat.Dodging && !Charging && castQueue.Count==0,"dodge interrupts the current cast");
        yield return Advance(.39f);
        Verify(!combat.Dodging && !Charging,"no cast resurfaces after dodge");
        yield return Tap(Key.G);
        yield return Frame(Key.Digit1,also:Key.LeftShift);yield return Frame();
        yield return Frame(Key.LeftShift,left:true,at:StudySlot(1).center);yield return Frame();
        Verify(game.boundCycle && game.loop==3 && game.slots[2]==Halo,"mark a pair by Shift and number or mouse");
        yield return Tap(Key.G);
        yield return Tap(Key.Digit2);
        yield return Tap(right:true);
        Verify(Selected==Spring && files.Read(files.Slot)?.loop==3,"cycle skips an unmarked slot and saves the combo");
        yield return Tap(Key.Digit3);
        Verify(Selected==Halo,"all ordinary hotkeys still work outside the loop");
        yield return Tap(right:true);
        Verify(Selected==Spring,"a tap from outside the loop selects its first binding");
        yield return Advance(.24f,right:true);
        Verify(wheel.Count==3 && wheel.Visible,"wheel keeps unmarked learned spells");
        yield return Frame();
        yield return Tap(Key.G);
        yield return Tap(Key.V);
        yield return Tap(Key.G);
        yield return Tap(Key.Digit2);
        yield return Tap(right:true);
        Verify(Selected==Halo && !game.boundCycle && game.loop==3,"V restores every spell without losing the saved pair");
        yield return Tap(Key.Escape);
        yield return Tap(left:true,at:MenuItem(3).center);
        Verify(panel==Overlay.Help,"mouse opens field guide");
        yield return Tap(left:true,at:steeringOption.center);
        yield return Tap(Key.F10);
        Verify(game.followView && elements.Dim && game.dimLightning,"control preferences change from the field guide");
        yield return Tap(Key.Escape);
        yield return Tap(Key.Escape);
        yield return Frame(Key.W,also:Key.LeftShift);
        float heading=travelYaw;
        yield return Frame(Key.W,also:Key.LeftShift,delta:new Vector2(205,0));
        Verify(Abs(DeltaAngle(heading,travelYaw))>18 && Abs(DeltaAngle(travelYaw,yaw))<.1f,
            "camera steering turns a continuous sprint");
        yield return Frame();
        yield return Tap(Key.F9);
        yield return Frame();
        Verify(game.practice && game.Knows(Meteor) && !restoring,"F9 proving ground");
        yield return Tap(Key.F9);
        yield return Frame();
        Verify(!game.practice && !game.Knows(Meteor) && game.Knows(Halo) && !restoring,"return from proving ground");
        Verify(game.followView && elements.Dim && files.Read(files.Slot).followView,"camera and flash settings persist");
        yield return Tap(Key.T);
        yield return Tap(Key.F10);
        yield return Frame(Key.W,also:Key.LeftShift);
        heading=travelYaw;
        yield return Frame(Key.W,also:Key.LeftShift,delta:new Vector2(-205,0));
        Verify(!game.followView && !elements.Dim && Abs(DeltaAngle(heading,travelYaw))<.1f && Abs(DeltaAngle(travelYaw,yaw))>18,
            "orbit keeps the original sprint heading when toggled back");
        yield return Frame();
        yield return MeditateNow();
        yield return Tap(Key.G);
        yield return Tap(left:true,at:refundAction.center);
        yield return Tap(left:true,at:noAction.center);
        Verify(panel==Overlay.Studies && game.Knows(Halo),"cancel return of skill points");
        yield return Tap(left:true,at:refundAction.center);
        yield return Tap(Key.Enter);
        Verify(panel==Overlay.Studies && !game.Knows(Halo) && game.Free==game.level-1 &&
            craft.Power==100 && game.selected==Spring && game.loop==0,"confirmed refund");
        yield return Tap(Key.Escape);
        yield return StandNow();
        game.kindled=1;
        yield return Tap(Key.M);
        yield return Tap(left:true,at:Plot(CampPosition(0)));
        yield return Tap(left:true,at:travelButton.center);
        yield return Frame();
        Verify(game.camp==0 && panel==Overlay.Field && Vector3.Distance(Player,Hearthfires.At(0))<2.7f,"map symbol travels to a kindled hearth");
        InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keys);
        Debug.Log($"Controls check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
