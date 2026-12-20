using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Exercise each sealed room separately. Walk the real distance from the
// outside of its door to the vessel and use the ordinary E interaction.
public sealed partial class Courtyard
{
    IEnumerator TreasureCheck()
    {
        yield return null;
        StartJourney(TestSlot("seals"),false);
        bool ok=true;
        void Check(bool result,string why)
        {
            ok&=result;
            Debug.Log($"Treasure {result} {why}");
        }
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.RemoveSlain(i);
        int earned=0;
        int slot=files.Slot;
        using var input=new FieldInput(this);
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,3);
        foreach(var s in treasures.sites)
        {
            Vector3 dir=s.facing*Vector3.forward;
            var at=s.point;
            var approach=s.approach;
            Travel(approach.x,approach.z,s.facing.eulerAngles.y+180);
            var reach=at+dir*1.32f;
            var ray=new Ray(approach+Vector3.up*1.42f,-dir);
            float length=Vector3.Distance(approach,at);
            bool hit=Physics.Raycast(ray,out var solid,length,1<<11,QueryTriggerInteraction.Ignore);
            Check(hit && solid.collider.name==s.door && s.vessel is {Broken:false},
                $"{s.id} {s.door} is sealed by {solid.collider?.name} on approach");
            if(!hit || solid.collider.name!=s.door)continue;
            Check(treasures.Take(solid.point+dir*.33f-Vector3.up*1.42f,game)==null,!s.Taken(game)?
                "sealed room cannot be collected from outside":"unexpected reward");
            props.Focus(solid.collider,solid.point,ray.direction,heavy);
            Physics.SyncTransforms();
            // A shattered lintel can leave another slab lower than the
            // aiming ray. Recut any debris in the actual walking corridor.
            void ClearRubble()
            {
                for(int n=0;n<2;n++)
                {
                    foreach(var c in Physics.OverlapCapsule(approach+Vector3.up*.91f,reach+Vector3.up*.91f,1.2f))
                        if(props.buildings.IsLoose(c))props.Focus(c,c.bounds.center,-dir,heavy);
                    Physics.SyncTransforms();
                }
            }
            ClearRubble();
            Check(WalkRoute(s.door,new[]{approach,reach}),s.name+" reachable after a breach");
            treasures.Tick(Player,game);
            Check(treasures.Near==s && s.fragment.gameObject.activeSelf,$"in reach at {Player}, relic {s.fragment.position}");
            var eye=at+s.facing*new Vector3(.58f,1.32f,2.29f);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at+Vector3.up*.836f-eye));
            Capture("Find"+s.id,tick:false);

            if((s.id&1)==0)
            {
                props.Focus(s.vessel.collider,at+Vector3.up*.46f,-dir,heavy);
                Physics.SyncTransforms();
                treasures.Tick(Player,game);
                Check(s.vessel.Broken && treasures.Near==s && s.fragment.gameObject.activeSelf,
                    "the prize survives the vessel");
            }
            earned+=s.Reward(game);
            yield return input.Tap(Key.E);
            yield return input.Tap(Key.E);
            Check(s.Taken(game) && game.Valid() && game.xp==earned && game.level==1 &&
                files.Read(slot) is {} saved && s.Taken(saved) && !s.fragment.gameObject.activeSelf &&
                !s.Taken(new Journey{ascended=true,finds=game.finds}),
                $"collect {s.id} once, bank {game.xp}/{earned}, independent ascended copy");
            ClearRubble();
            Check(WalkRoute(s.door,new[]{approach,reach},true),s.name+" return");
            yield return null;
        }
        for(int i=0;i<=3;i++)
        {
            int count=treasures.Tally(game,i,-1,out int total);
            Check(count==total && count==(i==0?3:i==1?5:i==2?6:8),$"regional tally {i}: {count}/{total}");
        }
        Check(game.finds==HiddenTreasures.Mask && !new Journey{finds=1<<HiddenTreasures.Count}.Valid(),
            "the save accepts exactly the known chambers");
        LoadSlot(1);
        yield return input.For(.12f);
        Check(game.finds==0 && game.highFinds==0 && game.xp==0,"a new wizard can still claim every chamber");
        LoadSlot(slot);
        yield return input.For(.12f);
        Check(game.finds==HiddenTreasures.Mask && game.xp==earned,"discoveries survive rest, travel and a reload");
        Debug.Log($"Treasure check passed={ok}, seals={HiddenTreasures.Count}, xp={earned}");
        Application.Quit(ok?0:1);
    }
}
