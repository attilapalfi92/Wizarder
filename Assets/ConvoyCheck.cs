using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    IEnumerator ConvoyCheck()
    {
        yield return null;
        StartJourney(TestSlot("caravan"),false);
        bool ok=true;
        void Check(bool result,string message)
        {
            ok&=result;
            Debug.Log($"Convoy {result} {message}");
        }
        var s=FarSouth.Roads[19];
        var hunt=props.hunt;
        int locals=0;
        for(int i=0;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            if(m.Level>=34 && Vector3.Distance(m.home,s[3])<48)locals++;
            m.root.gameObject.SetActive(false);
        }
        Physics.SyncTransforms();
        Check(locals>=4,$"{locals} highland sentries at the turn");
        var road=new[]{s[1],s[2],s[3],s[4],s[5]};
        Check(WalkRoute("Choir",road) && WalkRoute("Choir",road,true),"long snow road in both directions");
        var buildings=props.buildings;
        var hold=HighPass.KeelPoint;
        var up=Vector3.up;
        var bow=HighPass.FleetApproach;
        var cargo=HighPass.FleetPrize;
        var amid=OnPath(hold);
        var reach=OnPath(hold+Vector2.down*.42f);
        var hinge=amid+Vector3.forward*3.403f+up*1.169f;
        var slab=buildings.Find(HighPass.Door);
        var mast=buildings.Find(HighPass.Mast,amid+up*4.42f-Vector3.forward*1.026f);
        var pilot=buildings.Find(HighPass.Shutter);
        var back=buildings.Find(HighPass.Cabin);
        if(slab==null || mast==null || pilot==null || back==null)
        {
            Check(false,"the missing sledge");
            Application.Quit(1);yield break;
        }
        int ships=0,lamps=0,sheets=0,cords=0,crates=0;
        foreach(var t in buildings.Originals)
        {
            if(Hunt.InYard(t.obj.transform.position))continue;
            switch(t.obj.name)
            {
                case HighPass.Sail:sheets++;break;
                case HighPass.Rig:cords++;break;
                case HighPass.Lantern:lamps++;break;
                case HighPass.Mast:ships++;break;
                case HighPass.Crate:crates++;break;
            }
        }
        Check(ships==3 && lamps==5 && cords==5 && sheets==5 && crates==6,
            $"{ships} sledges, {lamps} lamps, {cords} stays, {sheets} sails and {crates} coffers");
        Check(WalkRoute("Loading bay",new[]{s[3],bow}),"turn off the high road to the stern");
        var relic=treasures.sites[18];
        Check(relic.point==cargo && relic.approach==bow && !relic.Taken(game),"sealed mariner’s star");
        var grate=new Ray(bow+up*1.46f,Vector3.back);
        bool Door()=>Physics.Raycast(grate,out var hit,5.8f,1<<11) && hit.collider==slab.collider;
        Check(Door() && (hinge-slab.obj.transform.position).sqrMagnitude<.004f,"the hold is blocked");
        Vector3 Eye(float x,float z,float height=1.72f)=>OnPath(new(x,z))+up*height;
        // Test the shallow ridge across the face, and both faces of
        // the same solid door. Thin actual walls must block a chain.
        var outward=Vector3.forward;
        var lip=hinge+outward*.386f;
        var inside=hinge-outward*.53f;
        var a=lip-Vector3.right*.902f;var b=lip+Vector3.right*.902f;
        Check(Physics.Linecast(a,b,out var ridge,1<<11) && ridge.collider==slab.collider &&
            Reactions.Connected(a,b,slab.collider,slab.collider,outward,outward) &&
            !Reactions.Connected(lip+outward*.31f,inside,slab.collider,slab.collider,outward,-outward) &&
            !Reactions.Connected(a,b,null,null,outward,outward),"only two marks on the same exposed face connect across the ice ribs");
        void Look(string title,Vector3 from,Vector3 to)
        {
            Marches.GroundView(from);
            transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
            Capture("Convoy"+title,tick:false);
        }
        Look("Ascent",Eye(892,-1775),amid+up*10.5f);
        Look("Eastern",Eye(871,-1792),amid+up*7.34f);
        Look("West",Eye(799,-1814),amid+up*5.75f);
        Look("Stern",Eye(833,-1810),amid+up*5.47f);
        Look("Runners",Eye(841,-1811,.96f),Eye(839,-1825,2.84f));
        Look("Snow",Eye(847,-1799,16.4f),Eye(838,-1819,.27f));
        Look("Cutter",Eye(825,-1818),Eye(820,-1808,3.46f));
        Look("Wreck",Eye(851,-1806),Eye(864,-1811,2.739f));
        Look("Runner",Eye(860,-1798),Eye(864,-1809,2.72f));
        Look("High",Eye(829,-1849,31),Eye(840,-1816,2.69f));
        Look("Hold",Eye(837,-1817),hinge+up*.28f);

        // Fire real bolts through the same line of ice. Only a mixed pair
        // should reach the breach threshold in two shots at base power.
        var sparks=props.reactions;
        void Repair()
        {
            ClearEffects();
            sparks.Enabled=true;
            buildings.ClearDebris();
            buildings.Restore();
            Physics.SyncTransforms();
        }
        IEnumerator Bolt(int art,float dx=0)
        {
            battle.Clear();
            var line=new Ray(grate.origin+Vector3.right*dx,grate.direction);
            battle.Cast(art,line,line.origin,1);
            for(int f=0;f<120;f++)
            {
                yield return null;
                if(battle.WaterHitAge(art)>=.048f)break;
            }
            var contact=battle.Contact;
            Check(battle.WaterHitAge(art)>=0 && (contact-hinge).sqrMagnitude<2.1f &&
                Abs(contact.y-grate.origin.y)<.21f,$"shot {art} hit the ice at {contact:F2}");
        }
        Repair();
        yield return Bolt(Grimoire.Spring);
        yield return Bolt(Grimoire.Spring);
        Check(Door() && !slab.Broken && slab.damage==0 && slab.wear>60 && sparks.Events==0,
            $"pure water leaves the ice standing, wear {slab.wear:F1}");
        Repair();
        yield return Bolt(Grimoire.Spring);
        yield return Bolt(Grimoire.Lance);
        yield return new WaitForSeconds(.063f);
        Look("Steam",Eye(837,-1817),hinge+up*.28f);
        Check(sparks.Events==1 && (sparks.Origin-hinge).sqrMagnitude<2.1f && slab.Broken && !Door() && !back.Broken,
            $"Scald thaws the glazed door, {sparks.Events} reactions, damage {slab.damage}/{slab.capacity}, wear {slab.wear:F2}");
        yield return new WaitForSeconds(.82f);
        Look("Open",Eye(837,-1817),hinge+up*.28f);
        Physics.SyncTransforms();
        if(slab.Broken)
        {
            Check(WalkRoute("To the star",new[]{bow,reach}) && WalkRoute("From the star",new[]{bow,reach},true),
                "return to the road on foot after melting the door");
            Look("Cargo",Eye(838.66f,-1823.83f,1.966f),cargo+up*1.31f);
        }

        // Alternate sides of the aperture. A second shot through a hole
        // would hit the inside wall and correctly miss the seal.
        Repair();
        yield return Bolt(Grimoire.Lance,-.91f);
        yield return Bolt(Grimoire.Lance,.91f);
        Check(!slab.Broken && slab.damage==2 && sparks.Events==0,
            $"two fire bolts breach the surface without melting the entire door ({slab.damage}/{slab.capacity})");
        Repair();
        yield return Bolt(Grimoire.Lance,-.91f);
        yield return Bolt(Grimoire.Spring,.91f);
        Physics.SyncTransforms();
        Check(sparks.Events==1 && slab.Broken && !back.Broken &&
            WalkRoute("Water last",new[]{bow,reach}),
            $"water last, events {sparks.Events}, door {slab.damage}/{slab.capacity} wear {slab.wear:F2}, cabin {back.damage}/{back.capacity}");
        // A direct strike should take only the cloth down. Removing the
        // spar carries its stays. The mast drops the second sheet too.
        Repair();
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2.11f);
        bool Strike(Structures.Section part,Vector3 local)
        {
            if(part==null || part.Broken)return false;
            var t=part.obj.transform;
            var ray=new Ray(t.TransformPoint(local)+t.forward*7,-t.forward);
            if(!part.collider.Raycast(ray,out var hit,13))return false;
            return props.Focus(hit.collider,hit.point,ray.direction,heavy);
        }
        Structures.Section Above(Structures.Section x,string id)=>x?.above.Find(y=>y.obj.name==id);
        var head=Above(mast,HighPass.Foremast);
        var lower=Above(mast,HighPass.Spar);
        var bottom=Above(lower,HighPass.Sail);
        var stay=Above(lower,HighPass.Rig);
        var upper=Above(Above(head,HighPass.Spar),HighPass.Sail);
        Check(Strike(bottom,new(.68f,-1.61f,0)) && bottom.Broken && !lower.Broken && !stay.Broken && !mast.Broken,
            "an independent sail can come away from its yardarm");
        Repair();
        Check(Strike(lower,Vector3.right*1.251f) && bottom.Broken && stay.Broken && !upper.Broken &&
            !mast.Broken && !pilot.Broken,"the lower sail and its stays fall together");
        Repair();
        var eye=Eye(847,-1801,2.73f);
        var crest=amid+up*10.52f;
        Look("Before",eye,crest);
        Check(Strike(mast,up*2.4f) && upper.Broken && bottom.Broken && !pilot.Broken &&
            !slab.Broken,"the tall mast falls without opening the hold");
        yield return new WaitForSeconds(1.23f);
        Look("After",eye,crest);
        Check(WalkRoute("Clear of the wreck",road,true),"the road remains usable with debris in place");
        Repair();
        Check(Door() && !bottom.Broken && !upper.Broken && !stay.Broken && !mast.Broken && !relic.Taken(game),
            "fresh convoy and working sail mounts");
        // Test the primary material response at the centre and rim of
        // all six real pulse profiles. Spell falloff must preserve the pair.
        var materials=new[]{SpellLoad.Material.Ice,SpellLoad.Material.Glass,SpellLoad.Material.Wood,
            SpellLoad.Material.Wood,SpellLoad.Material.Ice,SpellLoad.Material.Rock};
        for(int j=0;j<Reactions.Pairs.Length;j++)
        {
            var pair=Reactions.Pairs[j];
            var impulse=new SpellLoad(-1,pair.Damage(0,1),reaction:j);
            var edge=impulse.At(.626f);
            var material=materials[j];
            Check(edge.Reaction==j && edge.Against(material)>edge.energy*1.4f &&
                edge.Against(material)<impulse.Against(material) && impulse.Against(SpellLoad.Material.Iron)==impulse.energy,
                $"{pair.title} on {material} centre {impulse.Against(material):F1} edge {edge.Against(material):F1}");
        }
        Debug.Log($"Convoy check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}
