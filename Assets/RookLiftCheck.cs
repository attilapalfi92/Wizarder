using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;

// Test the messenger's shortcut through the same projectile, collision,
// reset and catalogue code used by a player. No direct writes to release
// state, mesh transforms, durability, or the cached floor map.
public sealed partial class Courtyard
{
    internal IEnumerator LiftCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool result,string message)
        {
            Debug.Log($"Drawbridge {result} {message}");
            ok&=result;
        }
        StartJourney(TestSlot("rooklift"),false);
        var world=props.buildings;
        var lift=Rookery.Drawbridge;
        Check(lift && lift.Sides.Length==2,"campaign mechanism assembled");
        if(!ok){Application.Quit(1);yield break;}
        var east=Vector3.right;
        var up=Vector3.up;
        const float road=Rookery.Base,high=Rookery.Deck;
        const int mask=Physics.DefaultRaycastLayers&~(1<<12);
        const QueryTriggerInteraction ignore=QueryTriggerInteraction.Ignore;
        Vector3 P(float x,float y,float z=0)=>new(x,y,-38+z);
        void ResetField()
        {
            ResetCourt();
            Travel(64,-38,90);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        void Picture(string name,Vector3 from,Vector3 to)
        {
            Marches.GroundView(from);
            transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
            Capture("Lift"+name,tick:false);
        }
        bool Solid(Part p)=>p.obj.activeSelf && !p.Broken && p.wear==0 &&
            p.damage==0 && p.collider.sharedMesh==p.original && p.filter.sharedMesh==p.original;
        bool Ready(RookLift kit)
        {
            if(kit.UpperOpen || kit.LowerOpen || kit.UpperBroken || kit.Released || kit.InMotion ||
                !Solid(kit.Span) || !Solid(kit.Bolt) || !Solid(kit.Seal))return false;
            foreach(var set in kit.Sides)
                if(!Solid(set.cable) || !Solid(set.rail) || !Solid(set.drum) || !Solid(set.door) ||
                    !Solid(set.tail) || !Solid(set.weight))return false;
            return Vector3.Dot(-kit.Span.obj.transform.right,up)>.98f;
        }
        bool Front(RookLift gear,out RaycastHit hit)
        {
            var dir=gear.Seal.obj.transform.right;
            var from=gear.Target-dir*3.16f;
            return Physics.Raycast(from,dir,out hit,3.33f,mask,ignore) && hit.collider==gear.Seal.collider;
        }
        var spring=new SpellLoad(Grimoire.Spring,SpellDamage.Spring);
        var weight=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
        bool Hit(Part piece,Ray sight,SpellLoad force)
        {
            if(!piece.collider.Raycast(sight,out var hit,17))return false;
            return props.Focus(piece.collider,hit.point,sight.direction,force);
        }
        bool HitCord(Part cable)
        {
            var strand=cable.obj.transform;
            var centre=strand.TransformPoint(0,.5f,0);
            return Hit(cable,new(centre+Vector3.forward,Vector3.back),weight) && cable.Broken;
        }
        bool Landing()=>Physics.Raycast(Rookery.HighPoint+up*.8f,-up,out var hit,1,mask,ignore) &&
            hit.collider==lift.Span.collider && Abs(hit.point.y-high)<.05f;
        bool Through()=>!Physics.SphereCast(P(66.1f,road+1.16f),.34f,east,out _,12.8f,mask,ignore);
        bool Walk(string title,float y,float offset)
        {
            var path=new[]{P(66.12f,y,offset),P(68.44f,y,offset),P(71.5f,y,offset),
                P(74.82f,y,offset),P(78.33f,y,offset)};
            return WalkRoute(title,path) && WalkRoute(title,path,true);
        }
        ResetField();
        yield return null;
        Check(Ready(lift) && !Landing() && !Through() && ShowPostSeal(lift),
            "raised span and locked postern mark the active seal");
        Check(Front(lift,out var face) && Vector3.Distance(face.point,Rookery.SealPoint)<.056f,
            $"eye-height ray at {face.point:F3} struck {face.collider?.name}");
        Picture("Seal",P(65.09f,-2.933f,.293f),P(70.5f,-2.611f));
        Picture("Raised",P(63.3f,3.418f,1.242f),P(74.619f,4.555f));
        Picture("Postern",P(67.92f,-2.74f,-.738f),Rookery.SealPoint);
        var first=lift.Sides[0];
        var home=first.weight.obj.transform.position;
        float shortLine=first.cable.obj.transform.lossyScale.y;
        var ray=new Ray(P(65,-2.96f),east);
        battle.Cast(Grimoire.Spring,ray,ray.origin,1);
        float deadline=Time.time+1.7f;
        do yield return null;while(!lift.Seal.Broken && Time.time<deadline);
        int strikeRevision=world.Revision;
        Check(lift.Seal.Broken && lift.Released && lift.InMotion && Solid(lift.Bolt) && Solid(lift.Span),
            $"one travelling Springbolt trips the mechanism, damage {lift.Seal.damage}/{lift.Seal.capacity}");
        bool staged=false,ordered=true;
        float last=home.y,old=shortLine;
        float largestError=0;
        deadline=Time.time+3.7f;
        do
        {
            yield return null;
            float y=first.weight.obj.transform.position.y;
            float cable=first.cable.obj.transform.lossyScale.y;
            var contact=first.cable.obj.transform.position-first.drum.obj.transform.position;
            var radius=contact.magnitude;
            var strand=first.cable.obj.transform.up;
            float turn=Vector3.SignedAngle(east,first.drum.obj.transform.right,Vector3.forward);
            float phase=Abs(DeltaAngle(turn,-(home.y-y)*2*Rad2Deg/RookLift.Radius));
            largestError=Max(largestError,Abs(Vector3.Dot(contact,strand)));
            ordered&=y<=last+.002f && cable>=old-.003f && Abs(radius-RookLift.Radius)<.002f &&
                phase<.1f && largestError<.003f;
            last=y;old=cable;
            if(!staged && lift.LowerOpen && !lift.UpperOpen)
            {
                staged=true;
                Picture("Descent",P(68.542f,5.23f,8.12f),P(73.47f,3.325f));
            }
        }while(lift.InMotion && Time.time<deadline);
        Physics.SyncTransforms();
        Check(staged && ordered && home.y-last>3.9f && Solid(first.weight) && Solid(first.cable),
            $"gates clear first and the twin drum drops {home.y-last:F3} m of counterweight, tangent error {largestError:F5} m");
        Check(lift.UpperOpen && lift.LowerOpen && !lift.InMotion && !ShowPostSeal(lift) && Landing() && Through() &&
            world.Revision>=strikeRevision+2,"two real paths open and the floor survey is invalidated");
        Picture("Landed",P(65.71f,2.527f,.26f),P(73.4f,1.13f));
        Picture("Passage",P(65.25f,-3.18f,-.44f),P(73.7f,-1.52f));
        if(lift.UpperOpen && lift.LowerOpen)
        {
            foreach(float offset in new[]{0,-1.273f,1.273f})
            {
                Check(Walk("delivery gallery",high,offset),$"upper walk both directions at {offset:F2} m");
                Check(Walk("open postern",road,offset),$"lower walk both directions at {offset:F2} m");
            }
            var breach=new Ray(Rookery.HighPoint+up*2,-up);
            Check(Hit(lift.Span,breach,weight) && lift.UpperBroken && !lift.UpperOpen && lift.LowerOpen,
                "the lowered span itself is destructible");
        }

        ResetField();
        Check(Ready(lift) && Vector3.Distance(home,first.weight.obj.transform.position)<.002f &&
            Abs(first.cable.obj.transform.lossyScale.y-shortLine)<.002f,"reset winds back both levels");
        bool one=HitCord(first.cable);
        lift.Advance(3.5f);
        Check(one && ReadyOne(lift),"a single stay holds the span with its opposite weight gone");
        bool ReadyOne(RookLift kit)=>!kit.InMotion && !kit.Released && !kit.LowerOpen && !kit.UpperOpen &&
            !kit.UpperBroken && kit.Sides[0].weight.Broken && Solid(kit.Sides[1].cable);
        bool both=HitCord(lift.Sides[1].cable);
        lift.Advance(3.5f);
        Physics.SyncTransforms();
        Check(both && lift.UpperOpen && Landing() && !lift.LowerOpen && !Through() && Solid(lift.Seal) &&
            ShowPostSeal(lift),
            "sever both stays to gain the gallery alone");

        // A hinge is a bearing even after its drum has gone. With one
        // tower left the road remains supported. With neither, it falls.
        ResetField();
        bool LoseTower(int sign)
        {
            var seat=P(74.89f,road,sign*3.962f);
            var pillar=world.Find(RookLift.Tower,seat);
            return pillar!=null && Hit(pillar,new Ray(seat+up*1.3f-east*2,east),weight) && pillar.Broken;
        }
        Check(LoseTower(-1) && ReadyOne(lift),"one winch tower still carries the raised span");
        Check(LoseTower(1) && lift.UpperBroken && !lift.UpperOpen && !lift.InMotion && ShowPostSeal(lift),
            "taking the final support shears the road off both hinges");

        ResetField();
        var lowRay=new Ray(P(66,road+1.056f,-1.11f),east);
        var leaf=first.door;
        bool forced=Hit(leaf,lowRay,spring) && !leaf.Broken && Abs(leaf.wear-SpellDamage.Spring)<.01f;
        forced&=Hit(leaf,lowRay,weight) && leaf.Broken;
        lift.Advance(3.5f);
        Physics.SyncTransforms();
        Check(forced && lift.LowerOpen && !lift.UpperOpen && !lift.Released && Solid(lift.Seal) &&
            ShowPostSeal(lift),
            $"the heavy leaf yields only under power, its low catch releases independently ({leaf.damage})");
        var here=P(68.11f,-2.96f,.25f);
        var sight=new Ray(here,Rookery.SealPoint-here);
        bool reclaimed=Physics.SphereCast(sight,.157f,out var perched,5,mask,ignore) &&
            perched.collider==lift.Seal.collider;
        battle.Cast(Grimoire.Spring,sight,here,1);
        deadline=Time.time+1.3f;
        do yield return null;while(!lift.Seal.Broken && Time.time<deadline);
        Check(reclaimed && lift.Seal.Broken,
            $"a second travelling bolt can release the parked signet, struck {perched.collider?.name}");
        lift.Advance(1.42f);
        Check(lift.InMotion && lift.LowerOpen && !ShowPostSeal(lift),"enter the yard during a partial release");

        EnterYard();
        do yield return null;while(restoring);
        if(Paused)SetPanel(Overlay.Field);
        Physics.SyncTransforms();
        var model=Rookery.StudyLift;
        Check(model && model!=lift && Ready(model) && Ready(lift) && model.Span.original==lift.Span.original &&
            model.Seal.collider!=lift.Seal.collider,"F12 restores the original raised study and independent colliders");
        if(model)
        {
            var forward=model.Seal.obj.transform.right;
            var eye=model.Target;
            bool seen=Front(model,out var aim);
            Picture("Yard",eye-forward*7.01f+up*1.19f,eye+up*2.536f);
            if(seen)props.Focus(aim.collider,aim.point,forward,spring);
            model.Advance(3.5f);
            Physics.SyncTransforms();
            var t=model.Span.obj.transform;
            var above=t.TransformPoint(-3.5f,0,0);
            bool across=Physics.Raycast(above+up,-up,out var landed,1.15f,mask,ignore) &&
                landed.collider==model.Span.collider;
            Check(seen && model.UpperOpen && model.LowerOpen && across && Ready(lift),
                $"display wax activates only its own high landing at {above:F2}");
            if(across)
            {
                var path=new[]{t.TransformPoint(-6.152f,0,0),above,t.TransformPoint(-.532f,0,0)};
                Check(WalkRoute("display gallery",path) && WalkRoute("display gallery",path,true),
                    "scaled high deck is solid in both directions");
            }
            BeginReset();
            do yield return null;while(restoring);
            Physics.SyncTransforms();
            Check(Ready(model) && Ready(lift) && Vector3.Distance(eye,model.Target)<.005f,
                "F12 reset parks both moving assemblies");
        }
        LeaveYard();
        do yield return null;while(restoring);
        Physics.SyncTransforms();
        Check(Ready(lift) && !Through() && !Landing(),"journey resumes with a closed gate and raised bridge");
        Debug.Log($"Lift check passed={ok}, walked {routeMetres:F1} m");
        Application.Quit(ok?0:1);
    }
}
