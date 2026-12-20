using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Walk each arrival with the normal controller. Damage the support and
// interact with the surviving light through the same entry points as E.
public sealed partial class Courtyard
{
    internal IEnumerator HearthCheck()
    {
        yield return null;
        StartJourney(TestSlot("hearths"),false);
        using var input=new FieldInput(this);
        bool ok=true;
        void Verify(bool result,string name)
        {
            Debug.Log($"Hearth {result} {name}");
            ok&=result;
        }
        var up=Vector3.up;
        var first=Hearthfires.At(0);
        var stand=hearths.Stand(0);
        var dial=hearths.Dial(0);
        int count=Hearthfires.LensStop;
        for(int i=count-1;i>=0;i--)
        {
            var centre=Hearthfires.At(i);
            var arrival=OnPath(Marches.Hearths[i]+Vector2.up*2);
            Marches.GroundView(arrival);
            hearths.Tick(arrival,game);
            Physics.SyncTransforms();
            var foot=hearths.Stand(i);
            var head=hearths.Dial(i);
            var bearing=foot.obj.transform.position;
            bool Clear(Vector3 point)=>foot.collider.bounds.SqrDistance(point+up*.7f)>.81f &&
                head.collider.bounds.SqrDistance(point+up*1.35f)>.81f;
            bool geometry=foot.obj.activeInHierarchy && head.obj.activeInHierarchy && foot.above.Contains(head)
                && foot.original==stand.original && head.original==dial.original && Clear(arrival) && Clear(centre);
            var path=new[]{arrival,centre};
            string name=Hearthfires.Name(i);
            bool route=WalkRoute(name,path) && WalkRoute(name,path,true);
            Verify(hearths.Near==i && hearths.Beacon(i) && geometry && route,
                $"{i} {name} visible and clear both ways, instrument {bearing:F2}");
        }
        hearths.Tick(first+Vector3.right*156,game);
        Verify(hearths.Beacon(0) && !stand.obj.activeInHierarchy,"light visible beyond brass detail range");
        hearths.Tick(first+Vector3.right*250,game);
        Verify(!hearths.Beacon(0) && !stand.obj.activeInHierarchy,"far beacon culled");
        Travel(first.x,first.z+2,180);
        walker.Move(-up*.47f);
        journal.Tick(Player);
        hearths.Tick(Player,game);
        Physics.SyncTransforms();
        mage.Advance(Vector3.zero,bodyYaw,.017f,true);
        mage.Pose(Player,bodyYaw,0,10,true,0,0,transform);
        var t=stand.obj.transform;
        var mid=(t.position+first)*.5f;
        void Frame(string name,Vector3 eye,Vector3 target)
        {
            transform.position=eye;
            transform.LookAt(target);
            hearths.Tick(Player,game);
            Capture("Hearth"+name,tick:false);
        }
        void Site(string name)=>Frame(name,mid+Vector3.forward*6.18f+up*2.46f,mid+up*1.18f);
        float Spill()=>Shader.GetGlobalVector(Hearthfires.GlowKey).w;
        hearths.Tick(first+Vector3.right*20,game);
        float far=Spill();
        Site("Arrival");
        Verify(Spill()<-.8f && far<0 && far>-.34f,"nearby fire warms its surroundings and fades beyond the circle");
        Frame("Dial",t.TransformPoint(new Vector3(-1.05f,2.11f,3.13f)),t.position+up*1.43f);
        var shot=new Ray(t.position+up*.89f+t.forward*3,-t.forward);
        bool Hit(SpellLoad load)=>stand.collider.Raycast(shot,out var hit,4) &&
            props.Focus(stand.collider,hit.point,shot.direction,load);
        var mark=new MaterialPropertyBlock();
        float WearRadius()
        {
            stand.obj.GetComponent<Renderer>().GetPropertyBlock(mark);
            return mark.GetVector("_WearMark").w;
        }
        Verify(Hit(new(Grimoire.Spring,SpellDamage.Spring)) && stand.damage==0 && stand.wear>0 &&
            WearRadius()>.1f && stand.obj.activeInHierarchy && dial.obj.activeInHierarchy,
            "Springbolt leaves a visible wear mark without severing the support");
        Verify(Hit(new(Grimoire.Meteor,SpellDamage.Meteor,2)) && stand.Broken && dial.Broken,
            "Starfall brings down the support and its astrolabe");
        hearths.Tick(first+Vector3.right*171,game);
        hearths.Tick(Player,game);
        Verify(hearths.Beacon(0) && hearths.Near==0 && game.kindled==0 && game.camp<0 &&
            !game.Aligned && !stand.obj.activeInHierarchy && !dial.obj.activeInHierarchy,
            "leaving and returning preserves broken metal and unclaimed fire");
        yield return input.Tap(Key.E);
        Verify(game.Lit(0) && game.camp==0 && !game.Aligned,"kindle a ruined hearth");
        yield return input.For(.81f);
        Site("Kindled");
        Verify(Spill()>.8f,"kindling changes the light to cool blue");
        yield return input.Tap(Key.E);
        Verify(restPose==RestPose.SittingDown,"enter meditation through the surviving light");
        if(restPose==RestPose.SittingDown)
        {
            yield return Settle(input);
            Verify(Seated && game.camp==0 && stand.Broken && dial.Broken && hearths.Beacon(0),
                "lotus preserves damage and checkpoint");
            Capture("HearthLotus",tick:false);
            yield return input.Tap(Key.Escape);
            yield return Settle(input);
        }
        Verify(CanTravel && !Meditating,"rise from meditation ready to travel");
        Rest(-1);
        yield return null;
        Verify(!restoring && game.camp==-1 && game.Lit(0) && !stand.Broken && !dial.Broken,
            "travel clears damage but keeps the kindled light");
        Rest(0);
        yield return null;
        Verify(!restoring && hearths.Near==0 && game.camp==0 && game.Lit(0) &&
            stand.obj.activeInHierarchy && dial.obj.activeInHierarchy && stand.wear==0 && WearRadius()==0 &&
            stand.collider.sharedMesh==stand.original && (Player-first).magnitude<2.67f &&
            stand.collider.bounds.SqrDistance(Player+up)>.81f && StableSeat,
            "return to the relit hearth on a safe seat clear of restored brass");
        var wheelRay=new Ray(dial.obj.transform.position+3*t.forward,-t.forward);
        bool StrikeHub()=>dial.collider.Raycast(wheelRay,out var hub,4) &&
            props.Focus(dial.collider,hub.point,wheelRay.direction,new(Grimoire.Spring,SpellDamage.Spring));
        bool accumulated=StrikeHub() && StrikeHub() && StrikeHub() && !dial.Broken && StrikeHub();
        hearths.Tick(Player,game);
        Verify(accumulated && dial.Broken && !stand.Broken && hearths.Beacon(0),
            "four ordinary Springbolts shear just the wheel, preserving the pedestal and light");
        props.GroundImpact(first,4.7f,new(Grimoire.Meteor,SpellDamage.Meteor,2));
        Marches.ApplyCraters();
        Travel(first.x,first.z+2,180);
        walker.Move(-up*.57f);
        hearths.Tick(Player,game);
        float drop=first.y-Hearthfires.At(0).y;
        Verify(drop>.7f && stand.Broken && hearths.Near==0 && hearths.Beacon(0) && Spill()>.8f &&
            StableSeat && game.Lit(0),$"fire follows a {drop:F2} m excavation and stays usable after footing loss");
        Rest(0);
        yield return null;
        Verify(!restoring && Mathf.Abs(first.y-Hearthfires.At(0).y)<.001f && !stand.Broken && !dial.Broken &&
            StableSeat && hearths.Near==0,"travel restores crater and instrument without clipping");
        // The real final duel has its own test. Here the question is
        // whether a ruined instrument can bypass or block the quest gate.
        var lens=Hearthfires.At(count);
        var basePlate=hearths.Stand(count);
        var upper=hearths.Dial(count);
        Travel(lens.x,lens.z+1,180);
        hearths.Tick(Player,game);
        journal.Tick(Player);
        Physics.SyncTransforms();
        var pathIn=new[]{OnPath(Hearthfires.Lens+Vector2.up*3),lens};
        Verify(WalkRoute("Last Lens",pathIn) && WalkRoute("Last Lens",pathIn,true) &&
            basePlate.obj.activeInHierarchy && upper.obj.activeInHierarchy &&
            basePlate.collider.bounds.SqrDistance(lens+up)>.81f,"Last Lens arrival stays clear of its brass plinth");
        var origin=basePlate.obj.transform.position;
        void LensView(string name)=>Frame(name,origin+new Vector3(2.55f,2.36f,8.87f),origin+up*1.72f);
        LensView("Lens");
        Physics.SyncTransforms();
        var axis=upper.obj.transform;
        var rimRay=new Ray(axis.TransformPoint(new(.51f,0,1.5f)),-axis.forward);
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
        Verify(upper.collider.Raycast(rimRay,out var contact,5) &&
            props.Focus(upper.collider,contact.point,rimRay.direction,heavy) && hearths.Projected && !basePlate.Broken,
            "breaking the moving rim leaves the projection above intact metal");
        var baseRay=new Ray(origin+up*.17f+Vector3.forward*4,Vector3.back);
        Verify(basePlate.collider.Raycast(baseRay,out var target,6) &&
            props.Focus(basePlate.collider,target.point,baseRay.direction,heavy) && basePlate.Broken,
            "a separate impact fractures the plinth");
        yield return new WaitForSeconds(.56f);
        hearths.Tick(first,game);
        yield return input.Tap(Key.E);
        Verify(!game.Aligned && !Paused && notice.Contains("Keeper") && hearths.Projected &&
            hearths.Near==count && !basePlate.obj.activeInHierarchy,"wreckage cannot bypass the Keeper");
        yield return input.For(.85f);
        LensView("Projection");
        var keeper=props.hunt.Elites[^1];
        game.Earn(999999);
        game.Meditate();
        props.hunt.PlayerLevel=game.level;
        keeper.root.gameObject.SetActive(true);
        props.hunt.Hit(keeper.hitbox,keeper.MaxHP*3,Vector3.back);
        yield return input.Tap(Key.E);
        Verify(game.Aligned && panel==Overlay.Victory && game.camp==0 && files.Read(files.Slot)?.Aligned==true,
            "after the Keeper falls the projection accepts and saves alignment");
        yield return input.Tap(Key.Enter);
        Rest(0);
        yield return null;
        hearths.Tick(lens,game);
        Verify(!restoring && !hearths.Projected && basePlate.obj.activeInHierarchy &&
            upper.obj.activeInHierarchy && game.Aligned && Spill()>.8f,"travel restores the Lens without undoing alignment");
        hearths.Hide();
        Verify(Spill()==0 && !hearths.Beacon(0),"leaving the field clears local firelight");
        Debug.Log($"Hearth check passed={ok}, sites={count}");
        Application.Quit(ok?0:1);
    }
}
