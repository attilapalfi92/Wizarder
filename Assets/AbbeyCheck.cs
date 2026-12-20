using System.Collections;
using UnityEngine;
using static HangingAbbey;

public sealed partial class Courtyard
{
    bool Breach(string name,Vector3 from,Vector3 to)
    {
        var d=to-from;d.y=0;
        var beam=new Ray(from+1.4f*Vector3.up,d.normalized);
        bool closed=Physics.Raycast(beam,out var hit,d.magnitude,1<<11) && hit.collider.name==name;
        if(!closed)
        {
            Debug.LogError($"Breach {name}, expected closed door. Found {hit.collider} instead");
            return false;
        }
        props.Focus(hit.collider,hit.point,beam.direction,new(Grimoire.Spring,SpellDamage.Spring));
        bool ok=hit.collider.gameObject.activeInHierarchy && hit.collider.Raycast(beam,out _,d.magnitude);
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
        props.Focus(hit.collider,hit.point,beam.direction,heavy);
        Physics.SyncTransforms();
        if(Physics.Raycast(beam,out var stopped,d.magnitude,1<<11))
        {
            Debug.LogError("Breach "+name+" obstructed by "+stopped.collider.name);
            ok=false;
        }
        for(int pass=0;pass<2;pass++)
        {
            foreach(var c in Physics.OverlapCapsule(beam.origin,to+Vector3.up*1.25f,1.33f))
                if(props.buildings.IsLoose(c))props.Focus(c,c.bounds.center,d.normalized,heavy);
            Physics.SyncTransforms();
        }
        ok&=WalkRoute(name,new[]{from,to});
        ok&=WalkRoute(name,new[]{from,to},true);
        Debug.Log($"Breach {ok} {name}");
        return ok;
    }
    IEnumerator AbbeyCheck()
    {
        yield return null;
        Travel(-778,-1196,180);
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        bool ok=true;
        void Check(bool pass,string title)
        {
            ok&=pass;Debug.Log($"Abbey {pass} {title}");
        }
        void View(string name,Vector3 eye,Vector3 at)
        {
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye));
            Capture("Abbey"+name,tick:false);
        }
        View("Approach",P(-9,9,-42),P(0,19,26));
        View("Court",P(-7,2.3f,13),P(1,13,36));
        View("Choice",P(0,2.06f,13),P(0,4,34));
        View("GalleryFoot",P(64,2.12f,18),P(48,3.46f,16));
        View("CryptMouth",P(-60,2,61),P(-43,-1.5f,62));
        View("Nave",P(3,2.1f,40),P(0,11,82));
        View("Clerestory",P(-18.4f,12.3f,58),P(-30,14.8f,64.9f));
        View("Sunlight",P(-15,6.3f,56),P(-13,2,75.5f));
        View("Aisle",P(-13,12,49),P(1,15,81));
        View("High",P(98,89,-6),P(0,9,81));
        View("Gable",P(51,22,105),P(-12,27,105));
        View("Crypt",P(-4,-7.3f,64),P(4,-6,96));
        View("Descent",P(-23,-8.33f,62),P(1,-8.1f,62));
        View("Ossuary",P(2,-8.13f,101),P(1,-6.79f,113));
        View("Seal",P(0,-8.33f,63),P(0,-7.6f,54));
        View("Cantor",P(-11,2,132),P(0,12,160));
        View("Marquetry",P(-4,15,131),Boss);
        for(int i=0;i<Routes.Length;i++)
        {
            Check(WalkRoute("Abbey "+i,Routes[i]),"out "+i);
            Check(WalkRoute("Abbey "+i,Routes[i],true),"return "+i);
            yield return null;
        }
        var inlay=new[]{P(-24,-10,62),P(0,-10,62),P(0,-10,98),P(24,-10,98)};
        Check(WalkRoute("Undercroft inlay",inlay),"follow brass to the east stairs");
        Check(WalkRoute("Undercroft inlay",inlay,true),"follow brass to the west stairs");
        foreach(var at in Watch)
        {
            int mask=Physics.DefaultRaycastLayers & ~(1<<12);
            bool floor=Physics.Raycast(at+Vector3.up*.41f,Vector3.down,out var hit,.72f,mask)
                && Mathf.Abs(hit.point.y-at.y)<.19f;
            var nearby=Physics.OverlapCapsule(at+Vector3.up*.69f,at+Vector3.up*1.95f,.51f,mask);
            Check(floor && nearby.Length==0,$"post {at}, floor {hit.point.y}, nearby {(nearby.Length>0?nearby[0].name:"clear")}");
        }
        Check(Breach(SecretDoors[0],P(0,-10,60),Secrets[0]),"ossuary");
        Check(Breach(SecretDoors[1],P(55,Top,106),Secrets[1]),"gable");
        Check(Breach(Lattice,P(0,0,25),P(0,0,39)),"central entrance");
        Check(Breach(Choir,P(0,0,120),P(0,0,136)),"choir shortcut");
        var pier=props.buildings.Find(Bearing);
        var deck=props.buildings.Find("The vesper bridge");
        if(pier!=null)
        {
            props.Focus(pier.collider,P(0,1.5f,78.96f),Vector3.back,new(Grimoire.Meteor,SpellDamage.Meteor,3));
            Physics.SyncTransforms();
        }
        Check(pier is {Broken:true} && deck is {Broken:true},"collapse");
        Check(WalkRoute("crypt bypass",Routes[0]),"recover after losing bridge");
        var ray=new Ray(P(-25,14.32f,62.75f),Vector3.left);
        var pane=Physics.Raycast(ray,out var window,7,1<<11) && window.collider.name=="Clerestory glass"
            ?window.collider:null;
        var shaft=pane?pane.transform.Find("Light through clerestory"):null;
        Check(shaft && shaft.gameObject.activeInHierarchy,"intact pane projects light");
        if(pane)props.Focus(pane,window.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring));
        Physics.SyncTransforms();
        Check(shaft && !shaft.gameObject.activeInHierarchy && !Physics.Raycast(ray,7,1<<11),
            "single springbolt opens west lancet and extinguishes its light");
        Check(TestInlay(Boss,ArenaInlay.Rose,true),"break one lancet of the choir floor");
        ResetCourt();
        Physics.SyncTransforms();
        Check(TestInlay(Boss,ArenaInlay.Rose,false),"restore all eight choir stones");
        Check(shaft && shaft.gameObject.activeInHierarchy && Physics.Raycast(ray,out var restored,7,1<<11)
            && restored.collider==pane,"restore glass and light");
        Check(deck!=null && !deck.Broken && !props.buildings.Find(Lattice).Broken,"restore");
        Debug.Log($"Abbey check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}
