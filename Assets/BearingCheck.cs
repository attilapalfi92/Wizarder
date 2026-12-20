using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Watch=System.Diagnostics.Stopwatch;

internal sealed partial class Structures
{
    internal Section traceContact;
    internal string traceFamily;
}

public sealed partial class Courtyard
{
    // Exercise the intact floor, one surviving leg and then the exact loss
    // of the second leg. Only the originally supported span may descend.
    internal IEnumerator BearingCheck()
    {
        yield return null;
        StartJourney(TestSlot("bearing"),true);
        var world=props.buildings;
        bool ok=true;
        void Check(bool pass,string detail)
        {
            Debug.Log($"Bearing {pass} {detail}");
            ok&=pass;
        }
        static bool Intact(Section s)=>s!=null && s.obj.activeSelf && s.damage==0 && s.wear==0 &&
            s.collider.sharedMesh==s.original && s.filter.sharedMesh==s.original;
        void Arrive(Vector3 at)
        {
            Travel(at.x,at.z,180);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            props.reactions.Enabled=false;
            Physics.SyncTransforms();
        }
        void View(string name,Section s,Vector3 from,Vector3 at)
        {
            transform.position=s.obj.transform.TransformPoint(from);
            if(!Reviewing)Marches.GroundView(transform.position);
            transform.LookAt(s.obj.transform.TransformPoint(at));
            Capture("Bearing"+name,tick:false);
        }
        var shot=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor);
        var bolt=new SpellLoad(Grimoire.Spring,SpellDamage.Spring);
        static Ray Line(Section s,float x,float y)
        {
            var t=s.obj.transform;
            return new Ray(t.TransformPoint(x,y,3.17f),-t.forward);
        }
        static bool Solid(Section s,float x,float y)=>
            s.collider.Raycast(Line(s,x,y),out _,6.34f*s.obj.transform.lossyScale.z);
        bool Hit(Section s,float x,float y,SpellLoad load,bool rear=false)
        {
            var t=s.obj.transform;
            var ray=rear?new Ray(t.TransformPoint(x,y,-3.17f),t.forward):Line(s,x,y);
            if(!Physics.Raycast(ray,out var face,6.34f*t.lossyScale.z,1<<11,QueryTriggerInteraction.Ignore)
                || face.collider!=s.collider)
            {
                Check(false,$"clear shot at {s.obj.name} ({x},{y}), found {face.collider?.name}");
                return false;
            }
            var timer=Watch.StartNew();
            bool struck=props.Focus(face.collider,face.point,ray.direction,load);
            timer.Stop();
            Physics.SyncTransforms();
            Debug.Log($"Bearing hit {s.obj.name} at {t.InverseTransformPoint(face.point):F3}, "+
                $"world {face.point:F2}, {s.damage}/{s.capacity}, {timer.Elapsed.TotalMilliseconds:F2} ms");
            return struck;
        }
        List<Rigidbody> Fragments(Section s)
        {
            var bodies=new List<Rigidbody>();
            var t=s.obj.transform;
            float radius=Vector3.Scale(s.original.bounds.size,t.lossyScale).magnitude;
            foreach(var col in Physics.OverlapSphere(t.TransformPoint(s.original.bounds.center),radius))
                if(col.name=="Fallen "+s.obj.name && world.IsLoose(col) &&
                    col.attachedRigidbody is Rigidbody body && !body.isKinematic)bodies.Add(body);
            return bodies;
        }
        var cistern=world.Find(Cistern.Pile,Cistern.P(-5,0,44));
        var next=world.Find(Cistern.Pile,Cistern.P(10,0,44));
        var adjacent=world.Find(Cistern.Bend,Cistern.P(10,Cistern.Gallery,44));
        Arrive(Cistern.P(-2,0,39));
        if(cistern!=null && next!=null && adjacent!=null && cistern.above.Count==2)
        {
            var known=new[]{Cistern.P(-10,10,44),Cistern.P(7,10,44)};
            Check(WalkRoute("carried walk",known),"both carried slabs start walkable");
            View("HeapBefore",cistern,new(6.72f,3.3f,11.4f),new(0,5.21f,0));
            Check(Hit(cistern,0,3.77f,bolt) && cistern.damage==0 && cistern.wear>0 &&
                cistern.above.TrueForAll(Intact),"ordinary bolt leaves a loaded shaft intact");
            Check(Hit(cistern,0,3.77f,shot) && !cistern.Broken && cistern.damage==4 &&
                Solid(cistern,0,.57f) && !Solid(cistern,0,3.77f) && !Solid(cistern,0,7.1f) &&
                cistern.above.TrueForAll(s=>s.Broken && !s.obj.activeSelf) &&
                Intact(next) && Intact(adjacent),"the severed shaft keeps its foot, releasing only its two slabs");
            var chunks=Fragments(cistern);
            var falling=chunks.Find(body=>body.worldCenterOfMass.y>cistern.obj.transform.position.y+5.7f);
            float height=falling?falling.worldCenterOfMass.y:0;
            yield return new WaitForSeconds(.67f);
            Physics.SyncTransforms();
            float travel=falling?height-falling.worldCenterOfMass.y:0;
            Check(falling && travel>.24f,$"detached head descends {travel:F2} m, {chunks.Count} pieces");
            View("HeapAfter",cistern,new(6.72f,3.3f,11.4f),new(0,5.21f,0));
            Check(WalkRoute("west bypass",new[]{Cistern.P(-18,10,44),Cistern.P(-18,10,65)}),
                "an independent climbing lane still carries the controller");
            ResetCourt();
            Physics.SyncTransforms();
            Check(Intact(cistern) && cistern.above.TrueForAll(Intact) && Intact(next) &&
                Intact(adjacent) && chunks.TrueForAll(b=>!b || !b.gameObject.activeSelf) &&
                WalkRoute("restored slabs",known,true),"reset restores both slabs and retires the falling shaft");
        }
        else Check(false,"two Cistern piles and their linked decks");

        var west=world.Find("West clock pier");
        var east=world.Find("East clock pier");
        var bridge=world.Find("The high meridian");
        Arrive(SunkenCrown.P(-17,0,85));
        if(west!=null)
        {
            // Confirm a continuous back wall can still bear the lintel
            // after a deep front hit. The next hit comes from behind.
            var site=SunkenCrown.P(-17,75,85);
            Section Sample(string name,Vector3 centre,Vector3 size,Section below=null)
            {
                var block=new Masonry();
                block.Block(centre,size,new(.38f,.29f,.135f));
                var obj=block.Build(name,west.obj.GetComponent<MeshRenderer>().sharedMaterial);
                obj.transform.SetPositionAndRotation(site,Quaternion.Euler(0,26,0));
                return world.Register(obj,8,below);
            }
            var shaft=Sample("Shaft for opposing cuts",new(0,3,0),new(1.34f,6,2.92f));
            var cap=Sample("Cap for opposing cuts",new(0,6.21f,0),new(5,.42f,3.21f),shaft);
            Physics.SyncTransforms();
            var focused=new SpellLoad(Grimoire.Spring,SpellDamage.Spring,3.1f);
            var ray=Line(shaft,0,2.87f);
            Check(Hit(shaft,0,2.87f,focused) && shaft.damage==1 && Intact(cap) &&
                shaft.collider.Raycast(ray,out var back,6) && back.distance>3,
                "a deep notch keeps the solid back of the pier under load");
            Check(Hit(shaft,0,2.87f,focused,true) && shaft.damage==2 && !shaft.Broken && cap.Broken &&
                Solid(shaft,0,.6f) && !Solid(shaft,0,2.87f) && !Solid(shaft,0,5.67f),
                "the second notch joins the first and releases the cap");
            Check(Hit(shaft,0,.6f,bolt) && shaft.wear>SpellDamage.Spring,
                "the remaining foot is still a target");
            ResetCourt();
            Check(Intact(shaft) && Intact(cap),"reset repairs both sides");
            shaft.obj.SetActive(false);
            cap.obj.SetActive(false);

            var triple=new Masonry();
            for(int i=-1;i<=1;i++)
                triple.Block(new(4.75f*i,7.2f,0),new(1.61f,14.4f,1.72f),Color.gray);
            triple.Block(new(0,14.58f,0),new(11.32f,.36f,1.81f),Color.gray);
            var gallery=triple.Build("Arcade with central bearing",west.obj.GetComponent<MeshRenderer>().sharedMaterial);
            var t=gallery.transform;
            t.SetPositionAndRotation(site,Quaternion.Euler(0,26,0));
            var feet=world.Register(gallery,9);
            var roof=Sample("Walk on three feet",new(0,14.97f,0),new(10.8f,.42f,3.21f),feet);
            Physics.SyncTransforms();
            var spine=new[]{t.TransformPoint(-4,15.18f,0),t.TransformPoint(4,15.18f,0)};
            Check(Hit(feet,-4.75f,3.48f,shot) && Hit(feet,4.75f,9.77f,shot) &&
                !Solid(feet,-4.75f,3.48f) && !Solid(feet,4.75f,9.77f) && Solid(feet,0,6.6f) &&
                feet.damage==7 && Intact(roof) && WalkRoute("central load",spine),
                "a real third leg between the staggered cuts still bears a walkable roof");
            ResetCourt();
            gallery.SetActive(false);
            roof.obj.SetActive(false);
            Arrive(SunkenCrown.P(-17,0,85));
        }
        IEnumerator Arcade(Section a,Section b,Section span,string name,bool model,int stagger=0)
        {
            if(a==null || b==null || span==null || !a.above.Contains(span) || !b.above.Contains(span))
            {
                Check(false,name+" missing linked arcade");
                yield break;
            }
            var lane=new[]{SunkenCrown.P(-9,16,86),SunkenCrown.P(9,16,86)};
            float scale=a.obj.transform.lossyScale.y;
            const float x=4.75f;
            world.traceContact=b;
            float first=stagger>0?3.48f:stagger<0?9.77f:6.18f;
            // A second impact cuts a larger plug in weakened masonry.
            // Keep that strike above the plinth when the slope reverses.
            float last=stagger>0?9.77f:stagger<0?4.76f:6.18f;
            Check(Intact(a) && Intact(b) && Intact(span) && Solid(a,-x,first) &&
                Solid(a,x,last) && !Solid(a,0,first),$"{name} arch starts open between two legs at scale {scale:F3}");
            Check(Hit(a,-x,first,shot) && !Solid(a,-x,first) && Solid(a,x,last) && Solid(a,-x,12.12f) &&
                Intact(span) && a.damage==3 && Intact(b),name+" one leg removed, other carries the arch");
            if(!model)Check(WalkRoute("remaining leg",lane) && WalkRoute("remaining leg",lane,true),
                "the real crossing works in both directions on the remaining column");
            yield return new WaitForSeconds(.47f*Sqrt(scale));
            Physics.SyncTransforms();
            Check(Intact(b),$"{name} opposite pier isolated during first release, "+
                $"damage {b.damage} queued {b.queuedDamage} last contact {b.point:F2} t={Time.fixedTime:F3}");
            world.traceContact=null;
            // The working water clock sits just east of the actual arch.
            var view=model?new Vector3(-6.1f,5.61f,17.65f):new Vector3(2.88f,5.91f,-15.55f);
            var look=new Vector3(0,7.21f,0);
            View(name+"One",a,view,look);
            // Each impact applies 370 stone damage. The 82 left over on
            // the first leg counts toward a fourth unit on the second.
            bool hit=Hit(a,x,last,shot);
            Check(hit && !a.Broken && a.damage==7 && span.Broken && Intact(b),
                $"{name} second leg releases the upper arcade below its numeric limit, hit={hit}, "+
                $"damage={a.damage}/{a.capacity} span={span.damage}/{span.capacity} neighbour={b.damage}+{b.wear:F1}");
            void Probe(float column,float height,bool expected)
            {
                var line=Line(a,column,height);
                bool found=a.collider.Raycast(line,out var block,6.34f*a.obj.transform.lossyScale.z);
                var position=found?a.obj.transform.InverseTransformPoint(block.point):Vector3.zero;
                Check(found==expected,$"{name} {(expected?"solid":"clear")} x={column:F2} y={height:F2} "+
                    $"face={position:F3} retained bounds {a.collider.sharedMesh.bounds}");
            }
            foreach(float side in new[]{-x,x})
            {
                Probe(side,.46f,true);
                Probe(side,side<0?first:last,false);
                Probe(side,12.12f,false);
            }
            var chunks=Fragments(a);
            int high=chunks.FindAll(body=>body.GetComponent<MeshFilter>().sharedMesh.bounds.max.y>14.8f).Count;
            Check(high==2,$"{name} {high} independent upper sides, {chunks.Count} total pieces");
            if(model)Check(Intact(west) && Intact(east) && Intact(bridge),
                "the F12 break leaves the campaign bridge alone");
            Rigidbody looseFoot=null;
            float y=0;
            if(!model && stagger!=0)
            {
                float column=stagger>0?-x:x;
                var p=a.obj.transform.TransformPoint(column,0,0);
                p.y=Marches.Height(p.x,p.z);
                var old=a.filter.sharedMesh;
                bool divided=world.SeparateFeet(a,out _);
                bool dug=props.GroundImpact(p,2.8f,new(Grimoire.Meteor,SpellDamage.Meteor,2));
                Marches.ApplyCraters();
                var pieces=Fragments(a);
                looseFoot=pieces.Find(candidate=>!chunks.Contains(candidate));
                if(looseFoot)
                {
                    y=looseFoot.worldCenterOfMass.y;
                    chunks.Add(looseFoot);
                }
                float depth=p.y-Marches.Height(p.x,p.z);
                Check(divided && dug && depth>.95f && looseFoot && !a.Broken && !world.SeparateFeet(a,out _) &&
                    a.filter.sharedMesh!=old && a.collider.sharedMesh==a.filter.sharedMesh &&
                    !Solid(a,column,.46f) && Solid(a,-column,.46f),
                    $"{name} losing soil at {column:F2} drops only that foot, depth={depth:F2} m, "+
                    $"divided={divided} detached={looseFoot!=null} damage={a.damage}");
            }
            yield return new WaitForSeconds(.58f*Sqrt(scale));
            Physics.SyncTransforms();
            if(looseFoot)
            {
                float fall=y-looseFoot.worldCenterOfMass.y;
                Check(fall>.18f,$"{name} released foot falls {fall:F2} m into the crater");
            }
            View(name+"Drop",a,view,look);
            if(!model)
            {
                var detour=new[]{SunkenCrown.P(17,0,68),SunkenCrown.P(17,0,103)};
                Check(WalkRoute("river detour",detour),"a lower route stays traversable during the loss");
            }
            ResetCourt();
            Physics.SyncTransforms();
            Check(Intact(a) && Intact(b) && Intact(span) && !world.SeparateFeet(a,out _) &&
                Solid(a,x,last) && Solid(a,-x,first) &&
                chunks.TrueForAll(body=>!body || !body.gameObject.activeSelf),name+" bridge and supports restored");
        }
        yield return Arcade(west,east,bridge,"Crown",false);
        Arrive(SunkenCrown.P(-17,0,85));
        yield return Arcade(west,east,bridge,"Staggered",false,1);
        Arrive(SunkenCrown.P(-17,0,85));
        yield return Arcade(west,east,bridge,"Reversed",false,-1);
        EnterYard();
        do yield return null;while(restoring);
        Physics.SyncTransforms();
        Section Model(string name)
        {
            foreach(var s in world.Originals)
                if(s.obj.name==name && s.obj.transform.IsChildOf(yard.transform))return s;
            return null;
        }
        yield return Arcade(Model("West clock pier"),Model("East clock pier"),Model("The high meridian"),"Model",true);
        LeaveYard();
        do yield return null;while(restoring);
        Check(Intact(west) && Intact(east) && Intact(bridge),"the campaign bridge survived F12");
        Debug.Log($"Bearing check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
