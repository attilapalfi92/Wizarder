using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class Courtyard
{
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
        yield return player.Tap(Key.M);
        Verify(panel==Overlay.Chart && province==0,"open map on current area");
        yield return FieldPicture("Orra");
        yield return player.Click(MapTool(0));
        yield return FieldPicture("World");
        Verify(chartExtent==mapSpan,"show the entire map");
        foreach(var p in Marches.Hearths)
            Verify(Location(Plot(p),out var spot) && (new Vector2(spot.x,spot.y)-p).sqrMagnitude<1,
                "marker "+p);
        yield return player.Click(MapTool(3));
        yield return player.Frame(at:land.center+new Vector2(7,16),left:true);
        var before=WorldAt(land.center);
        yield return player.Frame(at:land.center+new Vector2(29,29),left:true);
        yield return player.Frame();
        Verify(chartExtent<mapSpan && (before-WorldAt(land.center)).sqrMagnitude>2,"zoom and drag");
        for(int region=1;region<4;region++)
        {
            yield return player.Click(ChartTab(region));
            Verify(province==region && chartIndex==FirstCamp,"select "+provinces[region]);
            yield return FieldPicture(provinces[region]);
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
        foreach(int next in new[]{10,16,23,27})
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
        Verify(game.Valid() && game.camp==27 && game.kindled==lit && hearths.Near==27 && game.Lit(10) && game.Lit(27),
            "farthest checkpoint and all new lamps restored from disk");
        yield return player.Tap(Key.E);yield return Settle(player);
        Verify(Seated && game.level>1 && game.Valid(),"rest and advance at Dawnwatch");
        Debug.Log($"Atlas check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
