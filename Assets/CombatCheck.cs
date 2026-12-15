using System.Collections;
using UnityEngine;

public sealed partial class Courtyard
{
    IEnumerator CombatCheck()
    {
        yield return null;
        var hunt=props.hunt;
        bool ok=true;
        void Check(bool result,string name)
        {
            Debug.Log($"Combat {result} {name}");
            ok &= result;
        }
        Hunt.Mob Place(int index,Vector3 at)
        {
            var m=hunt.At(index);
            m.root.SetPositionAndRotation(at,Quaternion.identity);
            m.root.gameObject.SetActive(true);
            Physics.SyncTransforms();
            return m;
        }
        // Separate these targets from the landscape and other creatures.
        var stage=new Vector3(0,80,8);
        var scorpion=Place(5,stage);
        var center=scorpion.mouth.bounds.center;
        var ray=new Ray(center+Vector3.forward*8,Vector3.back);
        elements.Begin(1);
        yield return new WaitForSecondsRealtime(.34f);
        elements.Release(ray,ray.origin);
        Check(scorpion.hp==scorpion.data.Health-38 && scorpion.stun>.7f,"raised mouth hit once");
        ResetCourt();
        var prey=Place(0,stage);
        var from=prey.Center+Vector3.forward*12+Vector3.right*(prey.hitbox.bounds.extents.x+.55f);
        elements.Begin(0);
        yield return new WaitForSecondsRealtime(.19f);
        elements.Release(new Ray(from,Vector3.back),from);
        yield return new WaitForSecondsRealtime(.55f);
        Check(prey.hp==69 && prey.ice>0,"outer ice hits once");
        ResetCourt();
        var keeper=Place(3,stage);
        var wall=new GameObject("Solid cover");
        wall.AddComponent<BoxCollider>().size=new Vector3(8,9,.5f);
        wall.transform.position=keeper.Center-Vector3.forward*2.15f;
        var blast=wall.transform.position-Vector3.forward*.49f;
        Physics.SyncTransforms();
        hunt.Blast(blast,Vector3.forward);
        Check(keeper.hp==keeper.data.Health,"intact cover stops fire");
        wall.SetActive(false);Destroy(wall);
        hunt.Blast(blast,Vector3.forward);
        Check(keeper.hp<keeper.data.Health,"fire through breach");
        ResetCourt();
        prey=Place(0,new Vector3(0,Marches.Height(0,-25),-25));
        var drop=new GameObject("Falling stone");
        drop.transform.position=prey.Center+Vector3.up*6;
        drop.AddComponent<BoxCollider>().size=new(1.7f,.8f,1.7f);
        drop.AddComponent<Rigidbody>().mass=600;
        float deadline=Time.unscaledTime+3;
        while(prey.contact.energy<=0 && Time.unscaledTime<deadline)yield return null;
        hunt.Tick(walker.transform.position);
        Check(!prey.Alive,"600 kg slab kills Palehart");
        drop.SetActive(false);Destroy(drop);
        ResetCourt();
        Check(prey.Alive && prey.contact.energy==0 && hunt.Kills==0,"reset clears queued contacts");
        var player=stage+Vector3.forward*1.25f;
        for(int i=0;i<CreatureArt.Catalog.Length;i++)
        {
            combat.Reset();combat.Step(2);
            var enemy=Place(i,stage);
            var stand=i==2?stage+Vector3.forward*8:player;
            combat.Prepare(enemy,stand,true,.02f);
            bool warns=enemy.windup>0 && combat.Threat==enemy;
            for(int frame=0;frame<90 && !enemy.connected;frame++)
            {
                combat.Step(.02f);
                combat.Prepare(enemy,stand,true,.02f);
                combat.Resolve(enemy,player);
            }
            Check(warns && combat.Health<100,enemy.species+" warns and strikes");
        }
        combat.Reset();combat.Step(2);
        var maw=Place((int)CreatureArt.Species.Maw,stage);
        var mark=stage+Vector3.forward*5;
        maw.connected=false;maw.attack=.5f;maw.lash=Vector3.forward;
        maw.previousStrike=0;maw.strikePhase=.11f;
        combat.Resolve(maw,mark);
        Check(!maw.connected && combat.Health==100,"tongue has not reached five metres");
        maw.previousStrike=.11f;maw.strikePhase=.38f;
        combat.Resolve(maw,mark+Vector3.right);
        Check(!maw.connected && combat.Health==100,"lateral step clears the committed line");
        combat.Resolve(maw,mark);
        Check(maw.connected && combat.Health==77,"tongue reaches five metres across a long frame");
        combat.Reset();combat.Step(2);
        var augur=Place((int)CreatureArt.Species.Augur,stage+Vector3.up*.94f);
        augur.connected=false;augur.attack=.5f;
        augur.previousStrike=0;augur.strikePhase=.27f;
        combat.Resolve(augur,stage+Vector3.right*.85f);
        combat.Resolve(augur,stage+Vector3.back*5);
        Check(!augur.connected && combat.Health==100,"inside and outside the moving tide are safe");
        augur.previousStrike=.27f;augur.strikePhase=.71f;
        combat.Resolve(augur,stage+Vector3.back*5);
        combat.Step(.65f);
        combat.Resolve(augur,stage+Vector3.back*5);
        Check(augur.connected && combat.Health==80,"rear arc of the tide hits only once");
        combat.Reset();combat.Step(2);
        combat.Evade(Vector3.right);
        prey.attack=.5f;prey.course=Vector3.forward;prey.connected=false;
        combat.Resolve(prey,player);
        Check(prey.connected && combat.Health==100 && !combat.Evade(Vector3.right),"dodge and recovery");
        combat.Toggle();combat.Step(2);prey.connected=false;
        combat.Resolve(prey,player);
        Check(combat.Health==100 && !prey.connected,"sandbox");
        combat.Toggle();
        ResetCourt();
        Travel(-38,-48,222);PositionCamera();Capture("WesternGraves");
        var gate=graves.Door+Vector3.up*1.16f;
        bool Blocked()=>Physics.Raycast(gate+Vector3.forward,Vector3.back,2);
        Check(Blocked() && !graves.Open,"grille blocks approach");
        var guardian=hunt.GraveKeeper;
        Check(guardian.species==CreatureArt.Species.Colossus,"keeper on duty");
        hunt.Hit(guardian.hitbox,guardian.hp,Vector3.left);
        graves.Tick(gate,combat,2);
        Physics.SyncTransforms();
        Check(!Blocked() && graves.Open,"guardian unlock");
        Travel(-60,-79,180);LookAtTarget(graves.Shrine+Vector3.up*1.9f);Capture("Reliquary");
        graves.Tick(graves.Shrine,combat,.02f);
        Check(graves.Complete,"shrine reached");
        ResetCourt();
        Check(Blocked() && !graves.Unlocked && !graves.Complete,"graves reset");
        var west=props.buildings.Find("Tower",new Vector3(-67,Marches.Height(-67,-72)-.55f,-72));
        props.buildings.Damage(west,west.obj.transform.position+Vector3.up,Vector3.right,Vector3.back,west.capacity);
        graves.Tick(gate,combat,2);
        Physics.SyncTransforms();
        Check(graves.Open && !Blocked() && guardian.Alive,"tower unlock");
        ResetCourt();
        Debug.Log($"Combat check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
