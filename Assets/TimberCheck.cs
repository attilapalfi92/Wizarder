using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static HeartwoodBarrow;
using Section=Structures.Section;

public sealed partial class Courtyard
{
    // Find one actual painted leaf beyond a walking-height line of
    // sight. Aim through that leaf, avoiding wood and all other cover.
    static bool ThroughSpray(TimberFall tree,Section limb,Vector3 anchor,out Ray ray,out float range)
    {
        ray=default;range=0;
        if(!tree || limb==null)return false;
        var leaf=limb.obj.transform.Find("Ash sprays");
        if(!leaf)return false;
        var points=leaf.GetComponent<MeshFilter>().sharedMesh.vertices;
        for(int i=0;i<points.Length;i+=4*3)
        {
            var card=leaf.TransformPoint((points[i]+points[i+2])*.5f);
            var away=Vector3.ProjectOnPlane(card-anchor,Vector3.up).normalized;
            var origin=card+away*(anchor.z>3350?3.24f:7.8f);
            origin.y=(anchor.z>3350?0:Marches.Height(origin.x,origin.z))+1.56f;
            var delta=card-origin;
            if(delta.y<.31f || delta.magnitude>39)continue;
            ray=new Ray(origin,delta.normalized);
            range=delta.magnitude;
            if(!Physics.SphereCast(ray,.33f,Max(range+4,11),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                !Physics.CheckCapsule(origin-Vector3.up*1.14f,origin,.32f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
        }
        return false;
    }
    static bool TimberSolid(Section limb)
    {
        var wood=limb.obj.transform;
        var ray=new Ray(wood.TransformPoint(0,.44f,4),-wood.forward);
        return limb.collider.Raycast(ray,out _,8*wood.lossyScale.x);
    }

    // A travelling release uses its original power even if another study
    // is equipped during flight. Test both that path and actual fallen wood.
    internal IEnumerator TimberCheck()
    {
        yield return null;
        StartJourney(TestSlot("timber"),true);
        var world=props.buildings;
        bool ok=true;
        void Check(bool passed,string message)
        {
            Debug.Log($"Timber {passed} {message}");
            ok&=passed;
        }
        void Arrive(Vector3 at)
        {
            Travel(at.x,at.z,180);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            props.reactions.Enabled=false;
            Physics.SyncTransforms();
        }
        void Picture(string name,Vector3 from,Vector3 to)
        {
            transform.position=from;transform.LookAt(to);
            Capture("Timber"+name,tick:false);
        }
        bool Intact(Section s)=>s!=null && s.obj.activeSelf && s.damage==0 && s.wear==0 &&
            s.collider.sharedMesh==s.original && s.filter.sharedMesh==s.original;
        IEnumerator Shoot(Ray ray,int spell,int power)
        {
            craft.Set(power,100);
            int start=props.SurfaceHits;
            battle.Cast(spell,ray,ray.origin,craft.Strength);
            craft.Set(50,100);
            float until=Time.time+1.12f;
            do yield return null;
            while(Time.time<until && start==props.SurfaceHits);
            Physics.SyncTransforms();
        }

        var deck=world.Find(Cistern.Span);
        var grille=world.Find(Cistern.Grille);
        var chain=world.Find(Cistern.Link);
        if(deck!=null && chain!=null && grille!=null)
        {
            Arrive(Cistern.P(14,0,35));
            var sight=new Ray(Cistern.P(16,1.4f,34),Vector3.up);
            bool Open()=>!Physics.Raycast(sight,out var hit,9) || hit.collider!=deck.collider;
            Check(!Open() && Intact(chain) && Intact(grille) && Intact(deck),"clear aim at the underside of the measuring walk");
            yield return Shoot(sight,Grimoire.Spring,100);
            Check(!Open() && deck.damage==0 && Abs(deck.wear-SpellDamage.Spring)<.02f,
                $"one ordinary bolt stays at its release power, span wear={deck.wear:F2}");
            yield return Shoot(sight,Grimoire.Lance,100);
            Check(Open() && deck.Broken && Intact(chain) && Intact(grille),
                $"Ember Lance breaks the worn timber alone, span damage={deck.damage}/{deck.capacity}");
            ResetCourt();
            Check(!Open() && Intact(deck) && Intact(chain) && Intact(grille),"measuring walk and its lower mechanism restored");
        }
        else Check(false,"missing measuring walk, counterweight link or grille");

        var stump=world.Find(Stump);
        var stem=world.Find(Stem);
        var bridge=world.Find(Bridge);
        var tree=stem?.timber;
        var branches=new List<Section>();
        if(tree)foreach(var section in world.Originals)
            if(section.timber==tree && section.obj.name==Bough)branches.Add(section);
        if(!tree || stump==null || bridge==null || branches.Count<2)
        {
            Check(false,$"ash inventory incomplete, limbs={branches.Count}");
            Debug.Log("Timber check passed=False");
            Application.Quit(1);
            yield break;
        }
        var crown=stem.obj.transform.position;
        var angle=stem.obj.transform.rotation;
        bool Standing()=>Intact(stump) && Intact(stem) && Intact(bridge) && branches.TrueForAll(Intact) &&
            !tree.Down && !tree.Falling && tree.Released==0 && (stem.obj.transform.position-crown).sqrMagnitude<.0001f &&
            Quaternion.Angle(stem.obj.transform.rotation,angle)<.01f;
        Arrive(Ash+Vector3.forward*9);
        var eye=Ash+new Vector3(10,14,38);
        var look=Ash+new Vector3(-7,13,0);
        Picture("Standing",eye,look);
        Check(Standing() && branches.Count==12,"standing crown and west crossing, boughs="+branches.Count);

        // Front-on view of the amber knot. A hit must reveal the notch
        // even when the living roots intersect its irregular cut faces.
        var sightline=new Ray(Ash+new Vector3(0,2.34f,11.72f),Vector3.back);
        Arrive(Ash+new Vector3(4,0,12));
        if(stump.collider.Raycast(sightline,out var knot,14))
        {
            var nearEye=Ash+new Vector3(.51f,2.31f,7.68f);
            Picture("Knot",nearEye,knot.point);
            world.TraceTimber=true;
            props.Focus(stump.collider,knot.point,sightline.direction,new(Grimoire.Meteor,SpellDamage.Meteor));
            Physics.SyncTransforms();
            var chips=new Dictionary<Rigidbody,Vector3>();
            foreach(var col in Physics.OverlapSphere(knot.point,8))
            {
                if(col.name!="Fallen "+Stump || !world.IsLoose(col))continue;
                var body=col.attachedRigidbody;
                if(body && !body.isKinematic)chips[body]=body.worldCenterOfMass;
            }
            Check(chips.Count>=2 && chips.Count<=3 && stump.damage==6 && !tree.Falling && !bridge.Broken,
                $"knot divides into {chips.Count} physical splinters, stump damage={stump.damage}");
            yield return new WaitForSeconds(.17f);
            Picture("Splinters",Ash+new Vector3(4.63f,2.65f,9.44f),knot.point+Vector3.forward);
            yield return new WaitForSeconds(.65f);
            Physics.SyncTransforms();
            world.TraceTimber=false;
            float far=0;
            int clear=0;
            foreach(var (body,first) in chips)
            {
                if(!body || !body.gameObject.activeSelf)continue;
                float movement=(body.worldCenterOfMass-first).magnitude;
                far=Max(far,movement);
                if(movement>1.08f)clear++;
            }
            bool blocked=false;
            foreach(var col in Physics.OverlapSphere(knot.point,.143f))
                if(col.attachedRigidbody && chips.ContainsKey(col.attachedRigidbody))blocked=true;
            float gap=stump.collider.Raycast(sightline,out var back,20)?back.distance-knot.distance:9;
            Check(clear>=2 && !blocked && gap>.23f && stump.damage==6 && !tree.Falling && Intact(bridge) &&
                Intact(stem) && branches.TrueForAll(Intact),
                $"exposed knot depth={gap:F2} m, {clear} pieces clear, farthest={far:F2} m, blocked={blocked}");
            Picture("Notch",nearEye,knot.point);
            ResetCourt();
            Arrive(Ash+Vector3.forward*9);
            bool removed=Standing();
            foreach(var body in chips.Keys)removed&=!body || !body.gameObject.activeInHierarchy;
            Check(removed,"reset removes ejected splinters and restores all timber");
        }
        else Check(false,"no direct line to the amber knot");

        Section spray=null;
        Ray boughShot=default;float distance=0;
        foreach(var branch in branches)
            if(ThroughSpray(tree,branch,Ash,out boughShot,out distance)){spray=branch;break;}
        if(spray!=null)
        {
            float flight=(distance+1.3f)/59+.087f;
            var aim=boughShot.GetPoint(distance);
            var close=boughShot.GetPoint(distance-6);
            Picture("Leaf",close,aim);
            battle.Cast(Grimoire.Lance,boughShot,boughShot.origin,2);
            yield return new WaitForSeconds(flight);
            Check(tree.LeavesLost>0 && tree.LeavesLost<tree.LeavesTotal/2 && Standing() && TimberSolid(spray),
                $"Ember Lance burns a local opening through {tree.LeavesLost}/{tree.LeavesTotal} leaves, wood intact");
            var shower=GameObject.Find("Tumbling leaves")?.GetComponent<ParticleSystem>();
            var blades=shower?shower.GetComponent<ParticleSystemRenderer>():null;
            Check(blades && blades.renderMode==ParticleSystemRenderMode.Mesh && blades.mesh &&
                blades.mesh.vertexCount>16 && blades.mesh.bounds.size.z>.1f && blades.sharedMaterial.shader.isSupported &&
                shower.particleCount>0 && shower.particleCount<=208,
                $"a single bounded emitter carries {shower?.particleCount} curling leaves");
            Picture("Singe",close,aim);
            ResetCourt();
            Arrive(Ash+Vector3.forward*9);
            Check(tree.LeavesLost==0 && Standing() && shower && shower.particleCount==0,
                "leaf-only damage and its airborne debris reset without felling the tree");
            tempest.Cast(Wind(Grimoire.Shear),boughShot,Player,boughShot.origin,.8f);
            yield return new WaitForSeconds((distance+1.1f)/39+.067f);
            Check(tree.LeavesLost>0 && tree.LeavesLost<tree.LeavesTotal/2 && Standing() && TimberSolid(spray),
                $"a wind vane parts just the crossed foliage, lost={tree.LeavesLost}");
            ResetCourt();
            Arrive(Ash+Vector3.forward*9);
        }
        else Check(false,"no open ray into the high leaves");

        // Circle the trunk as each previous shot may leave a real cavity.
        bool AimWood(int pass,out Ray ray)
        {
            ray=default;
            for(int i=0;i<96;i++)
            {
                float a=pass*2.47f+i*.61f;
                var toward=new Vector3(Sin(a),0,Cos(a));
                var at=Ash+Vector3.up*(1.38f+(pass+i)%4*1.32f);
                ray=new(at+toward*8,-toward);
                // The root buttresses and ejected chips reach the firing
                // circle. A sweep omits contact at the muzzle whereas
                // the flying bolt also checks its centre line there.
                const int mask=Physics.DefaultRaycastLayers;
                const QueryTriggerInteraction ignore=QueryTriggerInteraction.Ignore;
                if(Physics.CheckSphere(ray.origin,.168f,mask,ignore))continue;
                if(Physics.SphereCast(ray,.157f,out var face,8,mask,ignore) &&
                    face.collider==stump.collider &&
                    Physics.Raycast(ray,out var centre,8.4f,mask,ignore) &&
                    centre.collider==stump.collider)return true;
            }
            return false;
        }
        int shots=0;
        world.TraceTimber=true;
        while(shots<10 && !tree.Falling && !tree.Down)
        {
            if(!AimWood(shots,out var ray))break;
            int art=shots<2?Grimoire.Spring:Grimoire.Lance;
            yield return Shoot(ray,art,shots==0?100:200);
            shots++;
            Debug.Log($"Timber shot {shots} damage={stump.damage}, wear={stump.wear:F1}, "+
                $"secondary hits={world.SecondaryHits}, falling={tree.Falling}");
            if(shots==1)
                Check(stump.damage==0 && Abs(stump.wear-32)<.02f && !tree.Falling,
                    $"100% Spring strikes supporting wood for {stump.wear:F2}");
            if(shots==2)
                Check(stump.damage==1 && Abs(stump.wear-47)<.02f && !tree.Falling,
                    $"200% bolt cuts one course and retains {stump.wear:F2} pressure");
        }
        world.TraceTimber=false;
        Check(stump.Broken && tree.Falling && shots>=4,$"support fails under {shots} travelling shots");
        float end=Time.time+4.6f;
        while(tree.Falling && tree.Angle<34 && Time.time<end)yield return null;
        Check(tree.Falling && !bridge.Broken && tree.Angle>=34 && stump.obj.activeSelf &&
            Quaternion.Angle(angle,stem.obj.transform.rotation)>31,
            $"the crown is turning before contact, angle={tree.Angle:F1}");
        Picture("Leaning",eye,look);
        while(tree.Falling && Time.time<end)yield return null;
        Physics.SyncTransforms();
        Check(tree.Down && tree.Released==branches.Count+1 && bridge.Broken && !stump.obj.activeSelf && tree.Trunk &&
            !tree.Trunk.isKinematic && tree.ReleaseSpeed>5,
            $"{tree.Released} moving timbers drop the western span, angle={tree.Angle:F1}, release={tree.ReleaseSpeed:F1} m/s");
        int limbs=0,leaves=0;
        Collider loose=null;
        foreach(var branch in branches)
        {
            var body=tree.Fallen(branch);
            if(!body || !body.gameObject.activeSelf)
            {
                Debug.Log($"Timber missing limb {branches.IndexOf(branch)} at {branch.obj.transform.position}, body present={!!body}");
                continue;
            }
            var contact=body.GetComponentInChildren<CapsuleCollider>();
            if(contact && contact.attachedRigidbody==body && world.IsLoose(contact))
            {
                limbs++;
                loose??=contact;
            }
            if(body.GetComponentsInChildren<MeshRenderer>().Length>=2)leaves++;
        }
        Check(limbs==branches.Count && leaves==limbs,$"capsules on {limbs} limbs, leaves carried by {leaves}");
        if(loose)
        {
            var body=loose.attachedRigidbody;
            Check(props.Focus(loose,loose.bounds.center,Vector3.up,new(Grimoire.Lance,SpellDamage.Lance,2)) &&
                !body.gameObject.activeSelf && !world.IsLoose(loose),"a blow recuts the fallen wood without a lingering canopy");
        }
        yield return new WaitForSeconds(.47f);
        Picture("Fallen",eye,look);
        ResetCourt();
        Check(Standing(),"reset restores exact timber pose, crown colliders and fallen bridge");

        // The first F12 entry must borrow the upright pose even when
        // entered mid-rotation. A detached arm must stay out of its fall.
        Arrive(Ash+Vector3.forward*9);
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,3);
        bool Break(Section s)=>s!=null && props.Focus(s.collider,s.collider.bounds.center,Vector3.left,heavy) && s.Broken;
        bool started=Break(stump);
        yield return new WaitForSeconds(.62f);
        Check(started && tree.Falling && tree.Angle>6,"entering the yard in mid-fall");
        EnterYard();
        do yield return null;while(restoring);
        Physics.SyncTransforms();
        Section modelStem=null,modelStump=null,arm=null;
        foreach(var s in world.Originals)
        {
            if(!yard || !s.obj.transform.IsChildOf(yard.transform))continue;
            if(s.obj.name==Stem)modelStem=s;
            if(s.obj.name==Stump)modelStump=s;
            if(s.obj.name==Bough)arm=s;
        }
        var miniature=modelStem?.timber;
        if(miniature && modelStump!=null && arm!=null)
        {
            bool Ready()=>miniature.Angle==0 && !miniature.Down && !miniature.Falling && Intact(modelStem) &&
                Intact(modelStump) && Intact(arm) && modelStem.original==stem.original &&
                Vector3.Dot(modelStem.obj.transform.up,Vector3.up)>.999f;
            Check(Standing() && Ready(),"field and exhibit both begin upright");
            var spot=modelStump.obj.transform.position;
            Picture("Model",spot+new Vector3(4,5,-9),spot+Vector3.up*3);
            if(ThroughSpray(miniature,arm,spot,out var ray,out var length))
            {
                var head=ray.origin;
                var side=Vector3.Cross(Vector3.up,ray.direction).normalized;
                // Use the live controller to strafe at the casting spot.
                walker.enabled=false;
                walker.transform.position=head-Vector3.up*1.51f;
                walker.enabled=true;
                var from=Player;
                walker.Move(side*.19f);
                Check(Vector3.Dot(Player-from,side)>.17f && Abs(head.y-1.56f)<.02f &&
                    !Physics.SphereCast(ray,.24f,length+1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),
                    "a player-height shot and shoulder camera are clear through the model foliage");
                battle.Cast(Grimoire.Lance,ray,head,1);
                yield return new WaitForSeconds((length+.47f)/59+.03f);
                Check(miniature.LeavesLost>0 && tree.LeavesLost==0 && Ready() && Standing() && TimberSolid(arm),
                    $"a scaled spray sheds {miniature.LeavesLost} leaves without hitting its limb or the campaign tree");
                ResetCourt();
                Check(Ready() && miniature.LeavesLost==0,"restored independent spray geometry");
            }
            else Check(false,"no player-height target in the miniature crown");
            bool separate=Break(arm);
            var body=miniature.Fallen(arm);
            Check(separate && body && miniature.Released==1 && !miniature.Falling && Standing(),
                "an independent cut frees one model limb only");
            bool tripped=Break(modelStump);
            end=Time.time+3.6f;
            while(miniature.Falling && Time.time<end)yield return null;
            Check(tripped && miniature.Down && miniature.Released==branches.Count+1 &&
                body==miniature.Fallen(arm) && Standing(),"scaled replica tips independently without duplicating a lost limb");
            ResetCourt();
            Check(Standing() && Ready() && miniature.Released==0,"F12 reset returns the exact model and field");
            LeaveYard();
            do yield return null;while(restoring);
            Check(Standing(),"campaign geometry survived the full review cycle");
        }
        else Check(false,"missing independent F12 ash replica");
        Debug.Log($"Timber check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
