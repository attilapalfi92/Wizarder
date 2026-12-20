using System.Collections;
using UnityEngine;

public sealed partial class Courtyard
{
    // Read both real floors, including the difference between a bridge
    // that can still be lowered and a collapsed bridge.
    IEnumerator RookPlan(FieldInput player,System.Action<bool,string> check)
    {
        var site=plans[Hunt.Rook];
        var lift=Rookery.Drawbridge;
        var high=Rookery.HighPoint;
        var door=Rookery.LowPoint+Vector3.forward*1.2f;
        bool CanMark(Vector3 p)=>survey.PinSpot(site.UV(p),out _);
        bool Open(Vector3 p)=>survey.Clear(site.UV(p)) && CanMark(p);
        bool Locked(Vector3 p)=>!survey.Clear(site.UV(p)) && !CanMark(p);
        bool Break(Structures.Section piece,Vector3 start,Vector3 direction)
        {
            if(piece==null || !piece.collider.Raycast(new(start,direction),out var hit,4))return false;
            return props.Focus(piece.collider,hit.point,direction,new(Grimoire.Meteor,SpellDamage.Meteor,2))
                && piece.Broken;
        }
        IEnumerator Mark(Vector3 p)
        {
            yield return player.Frame(at:OnPlan(p),right:true);
            yield return player.Frame();
        }
        yield return player.Click(Storey(0));
        check(lift && survey.site==site && survey.deck==1 && !lift.UpperOpen && !lift.UpperBroken &&
            ShowPostSeal(lift) && Locked(high),"raised Rookery span leaves a gap");
        if(!lift)yield break;
        var outside=Rookery.P(83,0,Rookery.Deck);
        yield return Mark(outside);
        check(OnSheet(OnPlan(Rookery.Gate),9) && OnSheet(OnPlan(Rookery.EastGate[^1]),9) &&
            !site.Inside(outside) && !site.Inside(OnPath(CampPosition(1))) && Locked(outside) &&
            Locked(Rookery.P(38,18,Rookery.Deck)) && Locked(Rookery.P(77,-59,Rookery.Deck)) &&
            game.pin==0 && game.Valid(),"both ramps on the page, no home masonry or outlying turf");
        yield return player.Click(Storey(1));
        check(survey.deck==0 && Locked(door) && !lift.LowerOpen,"postern closed at the shutter");
        bool hit=props.Focus(lift.Seal.collider,Rookery.SealPoint,Vector3.right,new(Grimoire.Spring,SpellDamage.Spring));
        int struck=props.buildings.Revision;
        lift.Advance(3.5f);
        Physics.SyncTransforms();
        yield return player.Click(Storey(1));
        check(hit && lift.Seal.Broken && lift.LowerOpen && lift.UpperOpen && !lift.InMotion && !ShowPostSeal(lift) &&
            props.buildings.Revision>=struck+2 && Open(door) && Open(Rookery.LowPoint),
            "a Springbolt opens the lower gate and updates both plans");
        yield return FieldPicture("PlanRookPostern");
        yield return player.Click(Storey(0));
        yield return Mark(high);
        check(Open(high) && game.pinFloor==2 && PinBuilding()==site &&
            Vector3.Distance(high,GoalPoint(goalIndex))<.9f && game.Valid(),"pin the newly lowered bridge");
        yield return FieldPicture("PlanRookBridge");
        yield return Mark(high);
        check(game.pin==0 && game.pinFloor==0,"clear the pin on the lowered bridge");

        var world=props.buildings;
        var flight=Rookery.RoofRoute[0];
        var cat=Rookery.CatCentre;
        var bay=Rookery.P(75,-28.7f,Rookery.Deck);
        var latch=world.Find(Rookery.Latch,Rookery.P(flight.x,-35.28f,Rookery.Deck));
        var walk=world.Find(Rookery.Catwalk,cat);
        var vault=world.Find(Rookery.Rib,Rookery.P(bay.x,bay.z));
        yield return Mark(cat);
        check(survey.Wicket && survey.CarrierWalk && Open(cat) && Open(bay) && Open(Rookery.RoofApproach) &&
            game.pinFloor==2 && PinBuilding()==site && Vector3.Distance(cat,GoalPoint(goalIndex))<.9f,
            "carrier walk and vaulted roof take a high pin behind the wicket");
        yield return Mark(cat);
        bool open=Break(latch,flight+Vector3.up*.687f,Vector3.forward);
        Physics.SyncTransforms();
        yield return player.Click(Storey(0));
        yield return Mark(Rookery.RoofApproach);
        check(open && !survey.Wicket && survey.CarrierWalk && game.pinFloor==2 && game.Valid() &&
            Vector3.Distance(Rookery.RoofApproach,GoalPoint(goalIndex))<.9f,"pin the roof past the broken wicket");
        yield return FieldPicture("PlanRookRoof");
        yield return Mark(Rookery.RoofApproach);

        bool broken=Break(lift.Span,high+Vector3.up*2,Vector3.down);
        Physics.SyncTransforms();
        yield return player.Click(Storey(0));
        yield return Mark(high);
        check(broken && lift.UpperBroken && !lift.UpperOpen && Locked(high) && game.pin==0,
            "collapsed span no longer takes a marker");
        yield return FieldPicture("PlanRookCollapse");
        bool fallen=Break(vault,bay+Vector3.up*2,Vector3.down);
        Physics.SyncTransforms();
        yield return player.Click(Storey(0));
        yield return Mark(cat);
        check(fallen && walk is {Broken:true} && !survey.CarrierWalk && Locked(cat) && Locked(bay) &&
            Open(Rookery.RoofApproach) && game.pin==0,"lost vault and timber walk leave two real gaps");
        yield return FieldPicture("PlanRookLost");
        yield return player.Click(Storey(1));
        check(lift.LowerOpen && Open(Rookery.LowPoint),"the lower passage remains after losing the upper road");
    }
}
