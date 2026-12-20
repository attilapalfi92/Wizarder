using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class Courtyard
{
    IEnumerator PlanCheck()
    {
        yield return null;
        StartJourney(TestSlot("plans"),false);
        using var player=new FieldInput(this);
        bool ok=true;
        void Check(bool pass,string why)
        {
            ok&=pass;
            Debug.Log($"Floor {pass} {why}, region {province}, plan {planOpen}, floor {survey?.deck}, pin {game.pinFloor}, panel {panel}");
        }
        void MoveTo(Vector3 p)
        {
            walker.enabled=false;walker.transform.position=p;walker.enabled=true;
            Physics.SyncTransforms();FieldTick();
        }
        yield return player.Tap(Key.M);
        yield return player.Tap(Key.L);
        Check(planOpen && panel==Overlay.Chart && survey.site==plans[Hunt.Rook] && survey.deck==1,
            "open the nearest gate on its entrance floor in Orra");
        yield return player.Tap(Key.L);
        yield return player.Frame(at:Plot(plans[0].Entrance),left:true);yield return player.Frame();
        Check(planOpen && survey.site==plans[0],"open the Kilns from the gate marker");
        yield return player.Tap(Key.Escape);
        Vector3[] crossing={LanternKilns.P(0,LanternKilns.Gallery,30.5f),HangingAbbey.P(9,HangingAbbey.Top,106),SunkenCrown.P(0,16,86),
            Dawnwatch.P(0,10.08f,Dawnwatch.SpanAt),HeartwoodBarrow.Ring(1),Cistern.P(14,Cistern.Crown,50),Rookery.Crossing};
        // Leave Dawnwatch last to check the saved bridge pin after reload.
        foreach(int region in new[]{0,1,2,Hunt.Barrow,Hunt.Measures,Hunt.Rook,3})
        {
            var site=plans[region];
            yield return player.Click(ChartTab(site.province));
            if(region>=Hunt.Barrow)
            {
                yield return player.Frame(at:Plot(site.Entrance),left:true);
                yield return player.Frame();
                Check(planOpen && survey.site==site,"open the second gate from the map");
                yield return player.Tap(Key.Q);
                Check(planOpen && survey.site==plans[site.province],"previous dungeon");
                yield return player.Tap(Key.E);
                Check(planOpen && survey.site==site,"next dungeon");
                yield return player.Click(PlanTab(0,2));
                Check(planOpen && survey.site==plans[site.province],"first tab");
                yield return player.Click(PlanTab(1,2));
                Check(planOpen && survey.site==site,"second tab");
            }
            else
            {
                yield return player.Click(planButton);
                if(planOpen && survey.site!=site)yield return player.Click(PlanTab(0,PlanCount()));
            }
            Check(planOpen && survey.site==site && survey.deck==site.Arrival,"open "+site.title);
            if(!planOpen)continue;
            yield return player.Click(planGate);
            Check(!planOpen && game.pin==Journey.Waypoint && TrackedAt(site.Entrance) &&
                (new Vector2(game.pinX,game.pinZ)-site.Entrance).sqrMagnitude<.6f &&
                PinName().StartsWith(site.title) && OnSheet(Plot(site.Entrance)),"mark the entrance from the plan");
            yield return player.Tap(Key.L);
            yield return player.Click(planGate);
            Check(game.pin==0 && !planOpen,"clear entrance pin");
            yield return player.Tap(Key.L);
            int top=site.floors.Length-1;
            for(int i=0;i<=top;i++)
            {
                yield return player.Click(Storey(top-i));
                Check(survey.deck==i && survey.sections>0 && survey.triangles>20 && stairwells.Count>0,
                    "survey "+site.floors[i].room);
                int solid=0,misses=0;
                for(int x=1;x<80;x++)for(int y=1;y<80;y++)
                {
                    var uv=new Vector2(x/80f,y/80f);
                    if(!survey.PinSpot(uv,out var pos))continue;
                    var pin=new Vector3(pos.x,site.Height(i),pos.y);
                    solid++;
                    if(!survey.Clear(uv) || !survey.Clear(site.UV(pin)) || !site.Inside(pin) ||
                        Vector3.Distance(site.Position(uv,i),pin)>1.1f)misses++;
                }
                Check(solid>0 && misses==0,$"{solid} whole-metre pins, {misses} misses");
                yield return FieldPicture("Plan"+region+"Floor"+i);
                int first=-1;
                for(int j=0;j<stairwells.Count;j++)
                {
                    var step=stairwells[j];
                    Check(step.open && land.Contains(OnPlan(step.at)) && StairAt(OnPlan(step.at))==j,
                        $"stairs {step.at} to {step.to}");
                    if(step.open && first<0)first=j;
                }
                if(first<0)continue;
                var route=stairwells[first];
                yield return player.Frame(at:OnPlan(route.at),left:true);
                yield return player.Frame();
                Check(planOpen && survey.deck==route.to,"use stairs");
            }
            if(region==Hunt.Rook)yield return RookPlan(player,Check);
            yield return player.Click(Storey(0));
            Vector3 centre=crossing[region];
            var at=OnPlan(centre);
            Check(survey.Clear(site.UV(centre)),"floor under high crossing");
            yield return player.Frame(at:at,right:true);
            yield return player.Frame();
            Check(game.Valid() && game.pin==Journey.Waypoint && PinBuilding()==site &&
                game.pinFloor==top+1 && PinName()==site.floors[top].room &&
                Vector3.Distance(GoalPoint(goalIndex),centre)<.9f,"pin on crossing");
            yield return FieldPicture("PlanPin"+region);
            if(region==0 || region==1)
            {
                var intact=survey.Sample(centre);
                bool kiln=region==0;
                var pier=kiln?props.buildings.Find(LanternKilns.Joint,
                    LanternKilns.P(3.18f,LanternKilns.Gallery,27.15f)):
                    props.buildings.Find("Sky pier",HangingAbbey.P(10,0,106));
                var bridgeSpan=kiln?props.buildings.Find(LanternKilns.Span):
                    props.buildings.Find("Sky bridge",HangingAbbey.P(-1,HangingAbbey.Top,106));
                Vector3 strike=kiln?LanternKilns.P(3.18f,LanternKilns.Gallery+1.73f,27.15f):
                    HangingAbbey.P(10,1.5f,104.96f);
                if(pier!=null)for(int j=0;j<3 && !pier.Broken;j++)
                    props.Focus(pier.collider,strike,kiln?Vector3.forward:Vector3.back,
                        new(Grimoire.Meteor,SpellDamage.Meteor,3));
                Physics.SyncTransforms();
                Check(pier is {Broken:true} && bridgeSpan is {Broken:true},"remove matching span at "+site.title);
                yield return player.Tap(Key.L);
                yield return player.Tap(Key.L);
                yield return player.Click(Storey(0));
                Check(pier is {Broken:true} && !survey.Clear(site.UV(centre)) &&
                    !intact.Equals(survey.Sample(centre)),"collapsed bridge leaves a gap");
                yield return FieldPicture(kiln?"PlanKilnCollapse":"PlanCollapse");
                yield return player.Tap(Key.Backspace);
                yield return player.Frame(at:at,right:true);yield return player.Frame();
                Check(game.pinFloor==0 && game.pin==0,"cannot pin the void");
                ResetCourt();Physics.SyncTransforms();
                yield return player.Tap(Key.M);
                if(!Paused)yield return player.Tap(Key.M);
                yield return player.Click(ChartTab(region));
                yield return player.Tap(Key.L);
                if(planOpen && survey.site!=site)yield return player.Click(PlanTab(0,PlanCount()));
                yield return player.Click(Storey(0));
                Check(planOpen && survey.Clear(site.UV(centre)) && intact.Equals(survey.Sample(centre)),
                    "restored bridge redrawn");
            }
            else if(region==2)
            {
                yield return player.Frame(at:at,right:true);
                yield return player.Frame();
                Check(game.pin==0 && game.pinFloor==0,"clear with second right click");
                var lower=SunkenCrown.P(32,0,20);
                var upper=SunkenCrown.P(56,8,20);
                var step=props.buildings.Find("Processional steps",SunkenCrown.P(44,4,20));
                if(step!=null)for(int j=0;j<3 && !step.Broken;j++)
                    props.Focus(step.collider,SunkenCrown.P(46,4.66f,20),Vector3.down,
                        new(Grimoire.Meteor,SpellDamage.Meteor,3));
                Physics.SyncTransforms();
                yield return player.Click(Storey(top));
                int first=StairAt(OnPlan(lower));
                Check(step is {Broken:true} && first>=0 && !stairwells[first].open,"upper run missing at foot");
                yield return FieldPicture("PlanFallen");
                yield return player.Frame(at:OnPlan(lower),left:true);yield return player.Frame();
                Check(survey.deck==0,"broken stairs ignored");
                yield return player.Click(Storey(top-1));
                first=StairAt(OnPlan(upper));
                Check(first>=0 && !stairwells[first].open,"upper run missing at gallery");
            }
            if(region>=Hunt.Barrow)
            {
                yield return player.Tap(Key.M);
                MoveTo(new(centre.x,site.Height(site.ground),centre.z));
                Check(game.pinFloor==top+1 && !ReachedFloor(),"same place under "+site.title);
                yield return player.Tap(Key.M);yield return player.Tap(Key.L);
                Check(planOpen && survey.site==site && survey.deck==site.ground,"player floor in second dungeon");
                yield return player.Tap(Key.M);
                MoveTo(centre);
                Check(game.pinFloor==0 && game.pin==0,"arrive in second dungeon");
                yield return player.Tap(Key.M);
            }
            else yield return player.Tap(Key.Escape);
            Check(panel==Overlay.Chart && !planOpen,"return to map");
        }
        yield return player.Tap(Key.M);
        Check(SaveNow(),"save floor");
        int slot=files.Slot;
        LoadSlot((slot+1)%JourneyFiles.Count);
        yield return null;yield return null;
        Check(game.pinFloor==0,"other slot does not inherit floor");
        LoadSlot(slot);
        yield return null;yield return null;
        Check(game.Valid() && PinBuilding()==plans[3] && game.pinFloor==3,"floor on reload");
        Vector3 bridge=crossing[3];
        MoveTo(bridge-Vector3.up*5.04f);
        Check(game.pinFloor==3 && !ReachedFloor(),"below crossing");
        yield return player.Tap(Key.M);
        yield return player.Tap(Key.L);
        Check(planOpen && survey.deck==1 && survey.site==plans[3],"start on player floor");
        yield return FieldPicture("PlanBeneath");
        yield return player.Tap(Key.M);
        MoveTo(bridge);
        Check(game.pin==0 && game.pinFloor==0,"arrive on right floor");
        Debug.Log($"Plan check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
