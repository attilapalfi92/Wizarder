using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

// A cut through the wall, a shallow crater and a deep excavation are
// different events. Prove that a local hit alone doesn't release a stack
// and that a real travelling Meteor can make it tip into the lost ground.
public sealed partial class Courtyard
{
    internal IEnumerator FoundationCheck()
    {
        yield return null;
        StartJourney(TestSlot("foundations"),false);
        var world=props.buildings;
        bool ok=true;
        void Check(bool pass,string message)
        {
            Debug.Log($"Foundation {pass} {message}");
            ok&=pass;
        }
        var up=Vector3.up;
        var west=Vector3.left;
        var north=Vector3.forward;
        var centre=Rookery.Gate+north*5.74f;
        var seat=centre+west*3.246f;
        var tower=world.Find(Rookery.Drum,centre);
        var twin=world.Find(Rookery.Drum,Rookery.Gate-north*5.74f);
        var arch=world.Find(Rookery.Portal);
        var loft=world.Find(Rookery.LoftName,centre+up*11.4f);
        var roof=world.Find(Rookery.SpireName,centre+up*15.925f);
        var other=world.Find(Rookery.LoftName,Rookery.Gate-north*5.74f+up*9.65f);
        Check(tower!=null && twin!=null && arch!=null && loft!=null && roof!=null && other!=null,
            "both gate towers and portal registered");
        if(!ok){Application.Quit(1);yield break;}
        Vector3 Soil(Vector3 p)=>new(p.x,Marches.Height(p.x,p.z),p.z);
        float original=Soil(seat).y;
        void Prepare()
        {
            ResetCourt();
            Travel(33,-31,90);
            var hunt=props.hunt;
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        bool Intact(Section s)=>!s.Broken && s.damage==0 && s.wear==0 && s.obj.activeSelf &&
            s.collider.sharedMesh==s.original && s.filter.sharedMesh==s.original;
        void Picture(string name,Vector3 eye,Vector3 aim)
        {
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
            Capture("Foundation"+name,tick:false);
        }
        int Broken(out int far)
        {
            int total=0;
            far=0;
            foreach(var s in world.Originals)
            {
                if(!s.Broken || !Rookery.Contains(s.obj.transform.position))continue;
                total++;
                if(s.obj.transform.position.x>56)far++;
            }
            return total;
        }
        bool Accumulate(Section wall)
        {
            var t=wall.obj.transform;
            var ray=new Ray(t.TransformPoint(-7,3.177f,.71f),t.right);
            if(!wall.collider.Raycast(ray,out var face,11))return false;
            var spring=new SpellLoad(Grimoire.Spring,SpellDamage.Spring);
            for(int i=1;i<=3;i++)
            {
                if(!props.Focus(wall.collider,face.point,ray.direction,spring))return false;
                if(i<3 && (wall.damage!=0 || Abs(wall.wear-i*SpellDamage.Spring)>.01f))return false;
            }
            return wall.damage==1 && wall.filter.sharedMesh!=wall.original && !wall.Broken;
        }

        Prepare();
        Check(Accumulate(tower) && Intact(loft) && Intact(roof),
            $"three basic bolts scar then cut one local course, damage {tower.damage}/{tower.capacity}");
        Picture("Course",centre+west*6.77f+up*2.54f,centre+west*2.48f+up*3.17f);
        // No splash into the wall. Verify that a bowl on the near side
        // cannot tip the drum while it retains earth beneath its centre.
        bool dig=props.GroundImpact(Soil(seat),3.71f,new(Grimoire.Meteor,SpellDamage.Meteor));
        Marches.ApplyCraters();
        Check(dig && !tower.Broken && world.FallingCount==0 && world.Undermined==0 &&
            original-Soil(seat).y>.86f && Intact(twin) && Intact(arch),
            $"near-side excavation {original-Soil(seat).y:F2} m deep still leaves the load on stone");

        Prepare();
        Check(Accumulate(tower),"the restored drum accepts a fresh local opening");
        // Send the star from outside the eaves. The nine-course tower can
        // survive the full frontal pressure of this shot after the chip.
        var palm=Soil(seat)+west*3.387f+up*5.39f;
        var sight=new Ray(palm,Soil(seat)-palm);
        Check(Physics.Raycast(sight,out var face,9,Physics.DefaultRaycastLayers&~(1<<12),
            QueryTriggerInteraction.Ignore) && Vector3.Distance(face.point,Soil(seat))<.12f,
            $"line of fire meets the earth by the plinth at {face.point:F2} ({face.collider?.name})");
        battle.Cast(Grimoire.Meteor,sight,palm,2);
        float deadline=Time.time+3.4f;
        do yield return null;while(!tower.Broken && Time.time<deadline);
        var falling=GameObject.Find("Falling "+Rookery.Drum);
        bool cut=falling && falling.GetComponent<MeshFilter>().sharedMesh==tower.filter.sharedMesh &&
            tower.filter.sharedMesh!=tower.original;
        float drop=original-Soil(seat).y;
        Check(cut && world.FallingCount>0 && world.Undermined==1 && world.TiltedBases==1 &&
            tower.Broken && roof.Broken && loft.Broken && drop>1.9f,
            $"foot left the centre unsupported, soil loss={drop:F2}, pressure={tower.damage}/{tower.capacity}, "+
            $"local cuts retained={cut}, unseated={world.Undermined}, overbalanced={world.TiltedBases}, contact={battle.Contact:F2}");
        Check(Intact(twin) && !arch.Broken && Intact(other),"opposite stack and the shared gateway still stand");
        float peak=0;
        bool toward=false,picture=false;
        deadline=Time.time+7.2f;
        while(world.FallingCount>0 && Time.time<deadline)
        {
            peak=Max(peak,world.Tip);
            if(falling && world.Tip>12)
            {
                toward|=Vector3.Dot(falling.transform.up,west)>.154f;
                if(!picture && world.Tip>26)
                {
                    picture=true;
                    Picture("Lean",new(24,8,-48),centre+up*9+west*4);
                }
            }
            yield return null;
        }
        Check(peak>18 && toward && world.FallingCount==0 && world.ReleasedBlocks>6,
            $"tips into the crater at {peak:F1} degrees, releases {world.ReleasedBlocks} blocks "+
            $"from the cut floors, peak mesh split {world.SplitMilliseconds:F2} ms");
        yield return new WaitForSeconds(3.65f);
        int affected=Broken(out int remote);
        Check(!twin.Broken && !other.Broken && !arch.Broken && remote==0 && affected<18 &&
            !Rookery.Drawbridge.UpperBroken && !Rookery.Drawbridge.Released,
            $"after settling, {affected} lost courses at the gate, {remote} distant, {world.SecondaryHits} impacts");
        Picture("Ruins",new(23,8,-36),centre+up*2);
        Prepare();
        Check(Intact(tower) && Intact(twin) && Intact(loft) && Intact(roof) && Intact(arch) &&
            world.FallingCount==0 && world.Undermined==0 && tower.cells==null && loft.cells==null &&
            roof.cells==null && Abs(original-Soil(seat).y)<.002f,"reset releases temporary fragments and restores the foot");

        // The old storey kit has pre-split cells. It must keep its own
        // motion path, pooled debris, and unaffected neighbouring stack.
        var old=Soil(new(-67,0,-72));
        Travel(-64,-59,180);
        var early=world.Find("Tower",old-up*.55f);
        var adjacent=world.Find("Tower",Soil(new(-53,0,-72))-up*.55f);
        bool hit=props.GroundImpact(old,4.7f,new(Grimoire.Meteor,SpellDamage.Meteor,3));
        Marches.ApplyCraters();
        Check(hit && early!=null && early.Broken && adjacent!=null && !adjacent.Broken &&
            world.FallingCount>0 && world.Undermined>0,"wholly unsupported old tower keeps its original fracture kit");

        EnterYard();
        do yield return null;while(restoring);
        Physics.SyncTransforms();
        Section model=null;
        foreach(var wall in world.Originals)
            if(wall.original==tower.original && wall.obj.transform.IsChildOf(yard.transform)){model=wall;break;}
        Check(model!=null && Intact(model) && model.cells==null && Accumulate(model) &&
            Intact(tower) && world.Undermined==0,"F12 turret receives independent cuts at display scale");
        LeaveYard();
        do yield return null;while(restoring);
        Check(Intact(tower) && model!=null && Intact(model),"leaving the yard restores both tower shells");
        Debug.Log($"Foundation check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
