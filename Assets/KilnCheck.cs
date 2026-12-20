using System.Collections;
using UnityEngine;
using static LanternKilns;

public sealed partial class Courtyard
{
    IEnumerator KilnCheck()
    {
        yield return null;
        StartJourney(TestSlot("kiln"),false);
        bool ok=true;
        var hunt=props.hunt;
        var buildings=props.buildings;
        void Ready()
        {
            Travel(-194,-97,-90);
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            hearths.Tick(Hearthfires.At(2),game);
            treasures.Tick(Secrets[0],game);
            Physics.SyncTransforms();
        }
        void Check(bool pass,string label)
        {
            ok&=pass;
            Debug.Log($"Kiln {pass} {label}");
        }
        void Both(string name,Vector3[] path)
        {
            Check(WalkRoute("Kilns "+name,path),name+" out");
            Check(WalkRoute("Kilns "+name,path,true),name+" back");
        }
        void View(string title,Vector3 eye,Vector3 target)
        {
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            Capture("Kiln"+title,tick:false);
        }
        Ready();
        var fork=OnPath(Marches.Trails[14][0]);
        var hearth=OnPath(Marches.Trails[15][0]);
        View("Fork",fork+Vector3.up*2.11f,P(4,10,-19));
        View("Hearth",hearth+Vector3.up*2.22f,P(0,9,-3));
        View("Approach",P(8,2.24f,-32),P(0,13,5));
        View("Gate",P(-1,2.04f,-12),P(0,5.2f,1));
        View("Junction",P(-.91f,1.91f,1),P(0,4.12f,14));
        var galleryEye=P(-.91f,7.57f,22.32f);
        var galleryTarget=P(0,8.21f,35);
        View("Gallery",galleryEye,galleryTarget);
        View("Descent",P(.36f,7.74f,38),P(0,4.51f,66));
        View("North",P(17,2.03f,5.78f),P(16,3.1f,22));
        View("Race",P(17.7f,2.11f,31.27f),P(21.32f,2.9f,38.48f));
        View("Culvert",P(10.61f,1.99f,30.14f),P(-7,2.25f,30));
        View("Vessels",P(19.76f,2.71f,15.54f),P(21.65f,1.57f,13.57f));
        View("Crucible",P(.71f,2.06f,53.4f),P(0,3.4f,68));
        View("Mould",P(-1,25,62),Boss);
        View("Vault",P(9.18f,2.13f,65.58f),P(16,2.61f,65));
        View("Overview",P(43,46,8),P(0,3.5f,34));
        var fireEye=P(-7.62f,3.76f,60.09f);
        var fireTarget=P(-13.16f,1.1f,64);
        View("Firebars",fireEye,fireTarget);
        var eye=P(-16,1.84f,12.1f);
        var target=P(-16.31f,3.39f,20);
        View("Hoist",eye,target);

        Check(Vector3.Distance(hearth,Hearthfires.At(2))<.08f,"hearth departure point");
        for(int i=14;i<=15;i++)
        {
            var approach=System.Array.ConvertAll(Marches.Trails[i],OnPath);
            Both("approach "+i,approach);
            Check(Vector3.Distance(approach[^1],Gate)<.12f,"dry gate arrival "+i);
        }
        for(int i=0;i<3;i++)
        {
            Both("route "+i,Routes[i]);
            yield return null;
        }
        int samples=0;
        for(int j=-12;j<=12;j++)
        for(int k=-12;k<=12;k++)
        {
            if(j*j+k*k>144)continue;
            var p=Boss+new Vector3(j,0,k);
            if(Mathf.Abs(Hunt.Support(p,p.y)-p.y)<.124f &&
                !Physics.CheckCapsule(p+.51f*Vector3.up,p+2.2f*Vector3.up,.351f,1<<11))samples++;
            else Check(false,"arena obstruction at "+p);
        }
        Check(samples==441,$"clear 12m arena, {samples} samples");
        foreach(var p in Watch)
        {
            float ground=Hunt.Support(p,p.y);
            var inside=Physics.OverlapCapsule(p+.69f*Vector3.up,p+1.86f*Vector3.up,.526f,1<<11);
            Check(Mathf.Abs(ground-p.y)<.147f && inside.Length==0,
                $"watch at {p} support {ground:F2}, nearby {(inside.Length>0?inside[0].name:"clear")}");
        }

        // Both unlocking paths begin at the same natural approach.
        var controller=buildings.Find(KilnHoist.Frame)?.obj.GetComponent<KilnHoist>();
        var trigger=buildings.Find(Chain);
        var shutter=buildings.Find(Lift);
        var weight=buildings.Find(KilnHoist.Ballast);
        var wheel=buildings.Find(KilnHoist.Sheave);
        var start=P(-16,1.48f,14);
        var line=new Ray(start,Vector3.left);
        bool Closed()=>Physics.Raycast(line,out var hit,9,1<<11) && hit.collider.name==Lift;
        Check(Closed() && controller && !trigger.Broken,"shutter latched");
        var direction=(P(-19.6f,1.61f,18.9f)-start).normalized;
        bool clear=Physics.Raycast(start,direction,out var pin,9,1<<11) && pin.collider.name==Chain;
        Check(clear,$"red trip chain reachable from the south approach, found {pin.collider}");
        if(controller && clear)
        {
            var wt=weight.obj.transform.position;
            var rot=wheel.obj.transform.rotation;
            for(int i=0;i<4;i++)
            {
                props.Focus(pin.collider,pin.point,direction,new(Grimoire.Spring,SpellDamage.Spring));
                Check(trigger.Broken==(i==3),"springbolt "+(i+1));
            }
            controller.Advance(.45f);
            Physics.SyncTransforms();
            Check(controller.Raised>.8f && controller.Raised<1 && Closed() &&
                wt.y-weight.obj.transform.position.y>.81f &&
                Quaternion.Angle(rot,wheel.obj.transform.rotation)>22,"weight and drum in motion");
            controller.Advance(.63f);
            Physics.SyncTransforms();
            Check(controller.Raised>=KilnHoist.Travel && !shutter.Broken && !Closed() &&
                !Physics.Raycast(line,9,1<<11),"complete shutter retraction");
            yield return new WaitForSeconds(.73f);
            View("Open",eye,target);
            Both("unlatched south wing",Routes[3]);
        }
        yield return null;
        Check(Breach(SecretDoors[0],SecretApproaches[0],Secrets[0]-Vector3.forward*1.17f),
            "open the glassmaker's vault");
        View("Prize",P(14.12f,1.91f,64.76f),P(20,1.23f,65));
        var deck=buildings.Find(Span);
        var ropeOrigin=P(0,Gallery+1.73f,27.15f);
        bool aim=Physics.Raycast(ropeOrigin,Vector3.forward,out var hanger,4,1<<11) && hanger.collider.name==LanternKilns.Joint;
        Check(aim,"gallery hanger exposed, found "+hanger.collider);
        if(aim)
        {
            props.Focus(hanger.collider,hanger.point,Vector3.forward,new(Grimoire.Meteor,SpellDamage.Meteor));
            Physics.SyncTransforms();
            Check(deck is {Broken:true},"gallery released");
            yield return new WaitForSeconds(.39f);
            View("Falling",galleryEye,galleryTarget);
            yield return new WaitForSeconds(1.96f);
            Physics.SyncTransforms();
            View("Shattered",galleryEye,galleryTarget);
            View("Underfall",P(10.61f,1.99f,30.14f),P(-7,2.25f,30));
            // Query every layer. Released pieces have their own dynamic
            // collision layer and a masonry-only ray would miss them.
            Collider[] GalleryAir()=>Physics.OverlapBox(P(0,Gallery+.36f,30.5f),new(4.89f,1.1f,1.84f),
                Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            var remaining=GalleryAir();
            // A bow can fall after the deck hits a pier. Allow it to
            // finish its descent, without helping it by shooting it down.
            for(int i=0;remaining.Length>0 && i<10;i++)
            {
                yield return new WaitForSeconds(.18f);
                Physics.SyncTransforms();
                remaining=GalleryAir();
            }
            foreach(var c in remaining)Debug.Log($"Kiln high feature {c.name} {c.bounds}");
            Check(remaining.Length==0,"clear air at former gallery height after free fall");
            Both("north bypass after collapse",Routes[0]);
            // A slab that lands across the lower corridor is still a real
            // physical target. Recut only pieces in the player's path.
            int recut=0,overlap=0,quiet=0,blocking=0;
            Collider[] InPassage()=>Physics.OverlapBox(P(0,1.03f,30),new(.81f,.98f,9.13f));
            var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
            // Removing a slab can let a supported fragment drop into
            // the gap. Budget for a 12 m bow falling, then a 5.4 m
            // landing and three consecutive clear probes at 160 ms.
            for(int i=0;i<=20;i++)
            {
                blocking=0;
                foreach(var piece in InPassage())
                {
                    if(!buildings.IsLoose(piece))continue;
                    blocking++;
                    if(i==20)continue;
                    if(i==0)overlap++;
                    var origin=P(9,1.37f,30);
                    var point=piece.ClosestPoint(origin);
                    if(i>=3)Debug.Log($"Kiln secondary fall {piece.name} at {point}, pass {i+1}");
                    if(props.Focus(piece,point,(point-origin).normalized,heavy))recut++;
                }
                quiet=blocking==0?quiet+1:0;
                if(quiet==3 || i==20)break;
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.16f);
            }
            Check(blocking==0 && recut>=overlap && quiet>=3,
                $"lower passage after fall, {overlap} pieces, {recut} recuts, {blocking} remaining, {quiet} clear probes");
            Both("culvert after recutting debris",new[]{P(10,0,30),P(-9,0,30)});
            View("Reopened",P(10.61f,1.99f,30.14f),P(-7,2.25f,30));
        }
        var pot=buildings.Find("Melting pots",P(-17.8f,0,64));
        bool GrilleCasts()
        {
            if(pot==null)return false;
            var lights=pot.obj.GetComponent<MeshRenderer>().sharedMaterial.GetVectorArray("_KilnPots");
            if(lights!=null)
                foreach(var p in lights)
                    if(p.w>0 && Vector3.Distance((Vector3)p,pot.obj.transform.position)<.04f)return true;
            return false;
        }
        bool grate=Physics.Raycast(P(-10.45f,2.61f,64),Vector3.back,out var coals,7,1<<11) &&
            pot!=null && coals.collider==pot.collider;
        Check(grate && GrilleCasts(),"south furnace grille projects on the arena");
        if(grate)
        {
            props.Focus(coals.collider,coals.point,Vector3.back,new(Grimoire.Meteor,SpellDamage.Meteor));
            Physics.SyncTransforms();
            Check(pot.Broken && !GrilleCasts(),"breaking the grille extinguishes its projected light");
            yield return new WaitForSeconds(1.13f);
            View("Ashes",fireEye,fireTarget);
        }
        ResetCourt();
        Ready();
        Check(GrilleCasts(),"reset restores the furnace projection");
        Check(controller && Mathf.Approximately(controller.Raised,0) && Closed() &&
            !trigger.Broken && !deck.Broken && !buildings.Find(SecretDoors[0]).Broken,
            "reset restores the gallery, vault, brake and shutter");
        Both("rebuilt gallery",Routes[1]);
        Check(Breach(Lift,P(-16,0,14),P(-16,0,23)) && !trigger.Broken,
            "breach shutter directly without operating the crane");
        Debug.Log($"Kiln check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}
