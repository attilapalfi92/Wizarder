using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class Courtyard
{
    // Test the actual back buffer, including the journal's translation,
    // display scale and clipping. Map coordinates alone missed an offset
    // when drawing the diagonal sections of a route.
    bool RoadInk(out string message)
    {
        var page=land;float scale=UIScale;
        int x0=Mathf.FloorToInt((PageOffset.x+page.x)*scale);
        int y0=Screen.height-Mathf.CeilToInt((PageOffset.y+page.yMax)*scale);
        var capture=new Texture2D(Mathf.CeilToInt(page.width*scale),Mathf.CeilToInt(page.height*scale),
            TextureFormat.RGB24,false);
        capture.ReadPixels(new(x0,y0,capture.width,capture.height),0,0,false);
        var pixels=capture.GetPixels32();
        int w=capture.width,h=capture.height;
        Destroy(capture);
        bool Teal(Vector2 p)
        {
            var s=(p+PageOffset)*scale;
            int x=Mathf.FloorToInt(s.x)-x0,y=Screen.height-1-Mathf.FloorToInt(s.y)-y0;
            int radius=Mathf.CeilToInt(1.3f*scale);
            for(int j=y-radius;j<=y+radius;j++)
            for(int i=x-radius;i<=x+radius;i++)
            {
                if(i<0 || i>=w || j<0 || j>=h)continue;
                var c=pixels[i+w*j];
                if(c.g>=165 && c.b>=162 && c.g-c.r>37 && c.b-c.r>35)return true;
            }
            return false;
        }
        var path=ActiveRoad.path;
        int samples=0,touched=0;
        var start=Plot(path[0]);var end=Plot(path[^1]);
        for(int i=1;i<path.Length;i++)
        {
            var a=Plot(path[i-1]);var b=Plot(path[i]);
            float length=(b-a).magnitude;
            for(float t=2.5f;t<length;t+=5)
            {
                var p=Vector2.Lerp(a,b,t/length);
                if(!OnSheet(p,8) || (start-p).sqrMagnitude<400 || (end-p).sqrMagnitude<400)continue;
                samples++;if(Teal(p))touched++;
            }
        }
        message=$"on-screen trail {touched}/{samples} samples at {Screen.width}x{Screen.height}";
        return samples>8 && touched>=samples*.78f;
    }

    // Region travel and chart controls run against a disposable save.
    IEnumerator AtlasCheck()
    {
        yield return null;
        StartJourney(TestSlot("atlas"),false);
        using var player=new FieldInput(this);
        bool ok=true;
        void Verify(bool pass,string why)
        {
            ok&=pass;
            Debug.Log($"Atlas {pass} {why} area={province} menu={panel} camp={game.camp} hearth={hearths.Near} here={Player:F2}");
        }
        bool Mapped(Vector2 world)=>
            OnSheet(Plot(world),12) && (WorldAt(Plot(world))-world).sqrMagnitude<.001f;
        void MapVisible()
        {
            bool clear=!planButton.Overlaps(land);
            for(int i=0;i<4;i++)clear&=!MapTool(i).Overlaps(land) && !MapTool(i).Overlaps(planButton);
            var here=new Vector2(Player.x,Player.z);
            var scale=Plot(here+new Vector2(1,1))-Plot(here);
            Verify(clear && Mapped(here) && Mathf.Abs(scale.x+scale.y)<.001f,
                "north gate, controls and square grid at "+chartExtent);
        }
        Rect At(Vector2 spot)=>new(spot.x-1,spot.y-1,2,2);
        yield return player.Tap(Key.M);
        Verify(panel==Overlay.Chart && province==0,"open map on current area");
        MapVisible();
        yield return FieldPicture("Orra");
        yield return player.Click(ChartSite(0));
        yield return player.Click(MapTool(0));
        yield return player.Click(RouteButton(1));
        yield return player.Tap(Key.L);
        Verify(planOpen && survey.site==plans[Hunt.Rook] && game.pin==1 && goalIndex==0 &&
            !GuideToGate(Player,out _,out _,out _),"preview post road and plans without replacing a tracked hunt");
        yield return player.Tap(Key.L);
        yield return player.Tap(Key.Backspace);
        Verify(game.pin==0 && goalIndex==0 && !GuideToGate(Player,out _,out _,out _),
            "pass the home fork without a dungeon pin");
        yield return player.Click(MapTool(0));
        yield return FieldPicture("World");
        Verify(worldPage && SelectedDungeon==plans[Hunt.Rook] && chartExtent==mapSpan,
            "show the entire map and the earliest dungeon");
        MapVisible();
        for(int i=-1;i<Marches.Hearths.Length;i++)
        {
            var p=CampPosition(i);
            var hit=ChartHit(Plot(p));
            Verify(Mapped(p) && hit==(1,i) && ChartHint(hit).Contains(Hearthfires.Name(i)) &&
                (i<0 || Location(Plot(p),out var spot) && (new Vector2(spot.x,spot.y)-p).sqrMagnitude<1),
                "hearth marker "+Hearthfires.Name(i)+" "+p);
        }
        for(int i=0;i<plans.Length;i++)
        {
            var p=plans[i].Entrance;
            var hit=ChartHit(GateMark(plans[i]));
            Verify(Mapped(p) && OnSheet(GateMark(plans[i]),9) && hit==(6,i) &&
                ChartHint(hit).Contains(plans[i].title),"gate "+plans[i].title);
        }
        Verify(Vector2.Distance(GateMark(plans[Hunt.Rook]),Plot(CampPosition(-1)))>16,
            "first gate stands clear of the home marker");
        yield return player.Click(planButton);
        Verify(hidePlaceNames && !planOpen && worldPage,"hide place names");
        yield return player.Tap(Key.N);
        Verify(!hidePlaceNames && !planOpen,"show place names");
        int seen=0,previous=0;
        for(int i=0;i<approaches.Length;i++)
        {
            var way=approaches[i];
            var site=plans[way.building];
            int level=props.hunt.Legacies[site.legacy].Level;
            yield return player.Click(RouteRow(i));
            Verify(RouteRow(i).yMax<512 && (i==0 || RouteRow(i-1).yMax<RouteRow(i).y)
                && worldPage && !planOpen && site==SelectedDungeon && level>=previous &&
                game.pin==0 && ProvinceOf(way.camp)==site.province,"directory "+site.title);
            seen|=1<<site.legacy;previous=level;
            yield return player.Click(RouteButton(0));
            Verify(worldPage && TrackedAt(site.Entrance) && game.Valid(),"pin "+site.title);
            if(site.legacy==Hunt.Rook)
                Verify(GuideToGate(Player,out var lead,out var left,out var destination) &&
                    destination==Rookery.Title && Mathf.Abs(left-Turf.metres)<2 &&
                    Vector3.Angle(lead-Player,Vector3.back)<3,
                    "a fresh entrance pin leads south from home before turning east");
            yield return player.Click(MapTool(0));
            Verify(SelectedDungeon==site,"reopen on pin");
            if(site.legacy==Hunt.Barrow)yield return FieldPicture("WorldPin");
            if(i%2==0)yield return player.Click(RouteButton(2));
            else yield return player.Tap(Key.L);
            Verify(planOpen && survey.site==site && province==site.province,"read floor "+site.title);
            yield return player.Tap(Key.Escape);
            Verify(worldPage && !planOpen && SelectedDungeon==site,"return to directory");
            yield return player.Click(RouteButton(1));
            Verify(!worldPage && !planOpen && CurrentPlan()==site && chartIndex==way.camp &&
                Mapped(site.Entrance) && Mapped(CampPosition(way.camp)) && TrackedAt(site.Entrance) &&
                game.camp==-1 && !game.Lit(way.camp) && !restoring,"road and hearth "+site.title);
            if(!Application.isBatchMode)
            {
                yield return new WaitForEndOfFrame();
                bool traced=drawnRoad==i;
                string detail="incorrect selection";
                if(traced)traced=RoadInk(out detail);
                Verify(traced,site.title+" "+detail);
                if(site.legacy==Hunt.Barrow)CaptureInterface("Approach1");
                if(site.legacy==Hunt.Rook)CaptureInterface("ApproachRook");
                if(way.building==3)
                {
                    CaptureInterface("Approach5");
                    yield return player.Click(MapTool(3));
                    yield return player.Click(MapTool(3));
                    yield return new WaitForEndOfFrame();
                    Verify(RoadInk(out detail),"zoomed "+detail);
                    CaptureInterface("ApproachZoom");
                }
            }
            yield return player.Click(MapTool(0));
            yield return player.Click(RouteButton(0));
            Verify(game.pin==0 && !planOpen,"clear "+site.title);
        }
        Verify(seen==(1<<Hunt.LegacyCount)-1,"all legacy dungeons listed once");
        yield return player.Tap(Key.DownArrow);
        yield return player.Tap(Key.RightArrow);
        yield return player.Tap(Key.Enter);
        Verify(!worldPage && CurrentPlan()==plans[Hunt.Rook] && chartIndex==approaches[0].camp &&
            game.pin==0,"wrap keyboard selection and view approach without tracking");
        yield return player.Click(MapTool(0));
        yield return player.Click(At(Plot(CampPosition(27))));
        Verify(chartIndex==27 && province==3 && !planOpen,"select Dawnwatch from the world sheet");
        yield return player.Click(At(GateMark(plans[3])));
        Verify(planOpen && survey.site==plans[3],"select the key beside the Dawnwatch hearth");
        yield return player.Tap(Key.L);
        yield return player.Click(MapTool(0));
        yield return player.Click(At(Plot(CampPosition(-1))));
        Verify(chartIndex==-1 && province==0 && !planOpen && chartExtent==mapSpan,"select home near the top rim");
        yield return player.Click(MapTool(1));
        MapVisible();
        yield return player.Click(MapTool(0));
        yield return player.Click(MapTool(3));
        yield return player.Frame(at:land.center+new Vector2(7,16),left:true);
        var before=WorldAt(land.center);
        yield return player.Frame(at:land.center+new Vector2(29,29),left:true);
        yield return player.Frame();
        Verify(chartExtent<mapSpan && (before-WorldAt(land.center)).sqrMagnitude>2,"zoom and drag");
        for(int region=1;region<4;region++)
        {
            yield return player.Click(ChartTab(region));
            bool visible=true;
            for(int i=FirstCamp;i<StopCamp;i++)visible&=Mapped(CampPosition(i));
            foreach(var site in plans)if(site.province==region)visible&=Mapped(site.Entrance);
            Verify(visible,"local hearths and gates on "+provinces[region]);
            Verify(province==region && chartIndex==FirstCamp,"select "+provinces[region]);
            yield return FieldPicture(provinces[region]);
            if(region==3)
            {
                yield return player.Click(ChartSite(12));
                Verify(TrackedAt(BlueFault.Mouth) && PinName()==BlueFault.Title,"pin the glacier passage");
                yield return FieldPicture("TrackFault");
                yield return player.Tap(Key.Backspace);
                foreach(int stop in new[]{13,14})
                {
                    var local=excursions[3][stop];
                    var cell=ChartSite(stop);
                    yield return player.Click(cell);
                    Verify(TrackedAt(local.point) && PinName()==local.name && cell.yMax<=523,
                        "track "+local.name+" from the southern directory");
                    yield return FieldPicture(stop==13?"TrackConvoy":"TrackKite");
                    yield return player.Tap(Key.Backspace);
                }
            }
            if(PlanCount()>1)
            {
                var secondary=plans[region==1?Hunt.Barrow:Hunt.Measures];
                yield return player.Click(ChartSite(secondary.landmark));
                Verify(!planOpen && game.Valid() && TrackedAt(secondary.Entrance) &&
                    CurrentPlan()==secondary && PinName()==secondary.title,"track "+secondary.title);
                yield return FieldPicture("Track"+secondary.legacy);
                yield return player.Tap(Key.L);
                Verify(planOpen && survey.site==secondary,"follow tracked dungeon to floor plan");
                yield return player.Tap(Key.L);
                yield return player.Tap(Key.Backspace);
            }
            yield return player.Click(HuntRow(0));
            Verify(game.Valid() && game.pin==Journey.Waypoint && goalIndex==game.pin &&
                PinName()==excursions[region][0].name,"pin "+excursions[region][0].name);
            yield return FieldPicture("Track"+region);
            var centre=plans[region].centre;
            FocusOn(new(centre.x,centre.z),244);
            yield return FieldPicture("Outline"+region);
            if(!Application.isBatchMode)Verify(outlines[region] is {sections:>0}
                && surveyed[region]==props.buildings.Revision,"standing walls "+plans[region].title);
            yield return player.Tap(Key.Backspace);
            yield return player.Click(HearthRow(-1));
            yield return player.Click(travelButton);
            Verify(Paused && game.camp==-1 && !restoring,"unlit fast travel locked");
        }
        yield return player.Tap(Key.M);
        // At this hairpin, the gate is more than 100 degrees away
        // from the next turn. Use the original pin throughout.
        var shoulder=FarSouth.Roads[22];
        var bend=shoulder[2];
        var bearing=Quaternion.LookRotation(bend-shoulder[1]).eulerAngles.y;
        Travel(bend.x,bend.z,bearing);
        walker.Move(Vector3.down*.53f);
        Pin(plans[3].Entrance);
        yield return player.Frame();
        Verify(GuideToGate(Player,out var toe,out int remaining,out var label) &&
            Vector3.Angle(shoulder[3]-bend,toe-Player)<12 && Mathf.Abs(Relative(GoalPoint(goalIndex))-Relative(toe))>89 &&
            label==plans[3].title && remaining>870 && TrackedAt(plans[3].Entrance),
            "pinned gate follows the turn on the Dawnwatch spine");
        yield return FieldPicture("FollowDawn");
        Track(0);
        yield return KiteAtlas(player,Verify);
        for(int i=10;i<Marches.Hearths.Length;i++)
        {
            var p=CampPosition(i);
            Travel(p.x,p.y+2,180);
            walker.Move(Vector3.down*.41f);
            FieldTick();
            Verify(walker.isGrounded && hearths.Near==i && Mathf.Abs(Player.y-Hearthfires.At(i).y)<.34f,"approach "+Hearthfires.Name(i));
            yield return player.Tap(Key.E);
            Verify(game.level==1 && game.Lit(i) && game.camp==i && game.Valid(),"kindle "+Hearthfires.Name(i));
        }
        foreach(int next in new[]{10,16,23,HighPass.Camp,27})
        {
            yield return player.Tap(Key.M);
            int region=ProvinceOf(next);
            yield return player.Click(ChartTab(region));
            yield return player.Click(HearthRow(next-FirstCamp-1));
            yield return player.Click(travelButton);
            yield return null;yield return null;
            Verify(!restoring && !Paused && next==game.camp && Vector3.Distance(Player,Hearthfires.At(next))<2.7f,
                "chart travel to "+Hearthfires.Name(next));
        }
        int slot=files.Slot;
        int lit=game.kindled;
        LoadSlot((slot+1)%JourneyFiles.Count);
        yield return null;yield return null;
        Verify(game.camp==-1 && game.kindled==0,"second save is separate");
        LoadSlot(slot);
        yield return null;yield return null;
        Verify(game.Valid() && game.camp==27 && game.kindled==lit && hearths.Near==27 && game.Lit(10) && game.Lit(27) && game.Lit(HighPass.Camp),
            "farthest checkpoint and all new lamps restored from disk");
        yield return player.Tap(Key.E);yield return Settle(player);
        Verify(Seated && game.level>1 && game.Valid(),"rest and advance at Dawnwatch");
        Debug.Log($"Atlas check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
