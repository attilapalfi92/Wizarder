using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Section=Structures.Section;

internal sealed partial class Breakables
{
    internal bool YardStone(MeshFilter filter,out Vector3 stone)
    {
        stone=default;
        if(studyGravel==null || studyGravel.study!=filter || studyGravel.stones.Count!=11)return false;
        stone=studyGravel.stones[^1].at;
        return true;
    }
}

public sealed partial class Courtyard
{
    Func<bool> StrikeScree(int id,Action<bool,string> verify)
    {
        if(id<0 || !exhibits.Pieces(id)[0].TryGetComponent<MeshFilter>(out var grit) ||
            !props.YardStone(grit,out var p))
        {
            verify(false,"missing individual gravel hit volumes");
            return ()=>false;
        }
        var full=grit.sharedMesh;
        uint indices=full.GetIndexCount(0);
        int count=props.StonesRemoved;
        var start=p+Vector3.up*.61f;
        var end=p+Vector3.up*.041f;
        var sight=new Ray(start,Vector3.down);
        verify(props.SoftExhibit(sight,.61f,null)==grit.transform && !props.SoftExhibit(sight,.12f,null),
            "the reticle can identify a pebble but cannot see it through a solid obstacle");
        props.CutGrowth(start,end,.096f,new(Grimoire.Spring,23));
        bool clean=grit.sharedMesh==full && props.StonesRemoved==count;
        props.CutGrowth(start,end,.096f,new(Grimoire.Spring,SpellDamage.Spring));
        var cut=grit.sharedMesh;
        verify(clean && !props.SoftExhibit(sight,.61f,null) && props.StonesRemoved==count+1 &&
            cut!=full && cut.GetIndexCount(0)*11==indices*10 &&
            Physics.Raycast(start,Vector3.down,out var pavement,1,1<<11,QueryTriggerInteraction.Ignore) &&
            pavement.collider.name=="Inlaid court paving",
            "a glancing bolt chips one of eleven stones and can still reach the tile below");
        props.Burst(grit.transform.position+Vector3.up*.04f,Vector3.down,2,new(Grimoire.Spring,SpellDamage.Spring));
        var study=objectStudies[id].Mount(new Vector3(0,-100,0));
        verify(!exhibits.Intact(id) && props.StonesRemoved==count+11 && cut.GetIndexCount(0)==0 &&
            full.GetIndexCount(0)==indices && study.GetComponentInChildren<MeshFilter>().sharedMesh==full,
            "a ground pulse clears the scree while the turntable keeps all eleven stones");
        study.gameObject.SetActive(false);
        Destroy(study.gameObject);
        return ()=>exhibits.Intact(id) && grit.sharedMesh==full && full.GetIndexCount(0)==indices &&
            props.StonesRemoved==0 && !cut;
    }

    void StrikeBoulder(Section rock,int id,Action<bool,string> verify)
    {
        if(rock==null || id<0){verify(false,"missing yard boulder");return;}
        float height=rock.original.bounds.size.y;
        float chip=Mathf.Clamp(55+height*13,59,161);
        int strength=Mathf.Clamp(Mathf.CeilToInt(height/2.7f),1,8);
        int shots=Mathf.CeilToInt(chip/SpellDamage.Spring);
        var bounds=rock.collider.bounds;
        var ray=new Ray(bounds.center+Vector3.up*(bounds.extents.y+.6f),Vector3.down);
        bool Cast()
        {
            Physics.SyncTransforms();
            return rock.collider.Raycast(ray,out var hit,bounds.size.y+1) &&
                props.Focus(rock.collider,hit.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring));
        }
        bool valid=strength>1 && rock.capacity==strength;
        for(int i=1;i<shots;i++)valid&=Cast() && rock.damage==0;
        valid&=Cast() && rock.damage==1 && !rock.Broken && rock.collider.sharedMesh!=rock.original &&
            yardDirectory.Identify(rock.collider.transform)==id;
        float left=shots*SpellDamage.Spring-chip;
        verify(valid && Mathf.Abs(rock.wear-left)<.02f,
            $"{rock.obj.name} chips on shot {shots} at field seam strength {chip:F1}, left {rock.wear:F1}/{left:F1}");
        var foot=new Ray(bounds.center-Vector3.up*(bounds.extents.y+.26f),Vector3.up);
        verify(rock.collider.Raycast(foot,out var bottom,bounds.size.y) && bottom.normal.y<-.1f &&
            bottom.point.y<bounds.center.y,
            $"{rock.obj.name} has a solid underside after the exposed crown breaks");
        int more=Mathf.CeilToInt((152-left)/SpellDamage.Spring);
        for(int i=1;i<more;i++)valid&=Cast() && rock.damage==1;
        verify(valid && Cast() && rock.damage==2,
            $"{rock.obj.name} keeps its numbered collider and takes {more} further bolts to lose another layer");
    }

    IEnumerator DamageClockBeforeCatalogue(Action<bool,string> verify)
    {
        // Open F12 for the very first time with the Crown shutter
        // physically underground and a missing ring at the summit.
        var world=props.buildings;
        var wheel=world.Find("Tidal hand");
        var door=world.Find(SunkenCrown.Throne);
        var hoop=world.Find("Sighting rings");
        bool Drop(Section s)=>s!=null && props.Focus(s.collider,s.collider.bounds.center,
            Vector3.right,new(Grimoire.Meteor,SpellDamage.Meteor,3)) && s.Broken;
        bool broken=Drop(wheel) && Drop(hoop);
        yield return new WaitForSeconds(1.94f);
        verify(broken && door!=null && !door.Broken &&
            Mathf.Abs(door.obj.transform.position.y-(SunkenCrown.P(0,0,122).y-10.96f))<.01f,
            "the first F12 catalogue starts from a lowered shutter and damaged summit");
    }

    // Cast against the registered pieces that the player can aim at in
    // F12. Keep witnesses from the scene so the caller can check the same
    // objects again after the standard Archive and world reset sequence.
    IEnumerator StrikeYardModels(Action<bool,string> verify,Action<Func<bool>> remember)
    {
        var world=props.buildings;
        var witnesses=new List<Section>();
        var jewels=new List<GameObject>();
        int finds=campaign.finds,high=campaign.highFinds;
        var field=new List<(Section site,int damage,float wear,Mesh shape,bool active)>();
        foreach(var s in world.Originals)
            if(!s.obj.transform.IsChildOf(yard.transform))
                field.Add((s,s.damage,s.wear,s.filter.sharedMesh,s.obj.activeSelf));
        bool Isolated()
        {
            if(campaign.finds!=finds || campaign.highFinds!=high)return false;
            foreach(var (s,damage,wear,shape,active) in field)
                if(s.damage!=damage || s.wear!=wear || s.filter.sharedMesh!=shape ||
                    s.collider.sharedMesh!=shape || s.obj.activeSelf!=active)
                {
                    Debug.Log($"Audit changed field object {s.obj.name} at {s.obj.transform.position:F1} "+
                        $"damage={s.damage}/{damage}, wear={s.wear}/{wear}, active={s.obj.activeSelf}/{active}");
                    return false;
                }
            return true;
        }

        int Display(string label)
        {
            for(int i=0;i<exhibits.Count;i++)if(exhibits.Name(i)==label)return i;
            return -1;
        }
        Section Part(string group,string name,int index=0)
        {
            int id=Display(group);
            if(id<0)return null;
            foreach(var obj in exhibits.Pieces(id))
                if(obj.name==name && index--==0 && obj.TryGetComponent<MeshCollider>(out var col) &&
                    world.Resolve(col,out var part))
                {
                    witnesses.Add(part);
                    return part;
                }
            return null;
        }
        bool Strike(Section target)
        {
            if(target==null || target.Broken || !target.obj.activeInHierarchy || !target.original.isReadable)return false;
            // Probe real surface triangles. The centre of an arch, perforated
            // reliquary or hollow frame is often completely empty.
            var t=target.obj.transform;
            var p=target.original.vertices;
            var faces=target.original.triangles;
            int count=faces.Length/3;
            int samples=Mathf.Min(count,96);
            for(int i=0;i<samples;i++)
            {
                int j=3*(i*count/samples);
                var a=t.TransformPoint(p[faces[j]]);
                var b=t.TransformPoint(p[faces[j+1]]);
                var c=t.TransformPoint(p[faces[j+2]]);
                var n=Vector3.Cross(b-a,c-a).normalized;
                if(n.sqrMagnitude<.9f)continue;
                var ray=new Ray((a+b+c)/3+n*.137f,-n);
                if(!Physics.Raycast(ray,out var hit,.18f,1<<11,QueryTriggerInteraction.Ignore) ||
                    hit.collider!=target.collider)continue;
                if(!props.Focus(hit.collider,hit.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring)) ||
                    target.Broken || target.wear<=0)
                {
                    Debug.Log($"Audit failed weak impact on {target.obj.name}, wear={target.wear}");
                    return false;
                }
                if(!props.Focus(hit.collider,hit.point,ray.direction,
                    new(Grimoire.Meteor,SpellDamage.Meteor,3)))return false;
                Physics.SyncTransforms();
                return target.Broken && !target.obj.activeSelf &&
                    (!Physics.Raycast(ray,out var next,.18f,1<<11,QueryTriggerInteraction.Ignore) ||
                        next.collider!=target.collider);
            }
            Debug.Log($"Audit no visible physical face on {target.obj.name} at {t.position:F2}");
            return false;
        }
        bool Fallen(Section s)
        {
            var piece=GameObject.Find("Fallen "+s.obj.name);
            return s.Broken && !s.obj.activeSelf && piece && piece.transform.IsChildOf(yard.transform) &&
                piece.TryGetComponent<Rigidbody>(out _) && world.IsLoose(piece.GetComponent<Collider>());
        }
        void View(string name,string group,Vector3 offset)
        {
            int model=Display(group);
            if(model<0)return;
            var eye=transform.position;
            var bearing=transform.rotation;
            transform.position=exhibits.Stand(model)+offset;
            transform.LookAt(exhibits.Centre(model));
            Capture(name,tick:false);
            transform.SetPositionAndRotation(eye,bearing);
        }
        Physics.SyncTransforms();
        const string mill="Noria and windcatcher";
        var rotor=Part(mill,NoriaDrive.Wheel);
        var left=Part(mill,NoriaDrive.Bearing);
        var right=Part(mill,NoriaDrive.Bearing,1);
        var channel=Part(mill,NoriaDrive.Flume);
        if(rotor!=null && left!=null && right!=null && channel!=null &&
            rotor.obj.TryGetComponent<NoriaDrive>(out var drive))
        {
            var axis=new Ray(drive.transform.position+drive.Face*1.65f,-drive.Face);
            bool Shoot(SpellLoad load)=>Physics.Raycast(axis,out var hit,2.4f,1<<11,QueryTriggerInteraction.Ignore) &&
                hit.collider==rotor.collider && props.Focus(hit.collider,hit.point,axis.direction,load);
            bool struck=Shoot(new(Grimoire.Spring,SpellDamage.Spring)) && rotor.damage==0 &&
                Shoot(new(Grimoire.Lance,SpellDamage.Lance));
            var plug=world.LastLoose;
            verify(struck && rotor.damage==2 && plug && world.IsLoose(plug) &&
                world.Recoil(left,plug,100000) && world.Recoil(right,plug,100000) &&
                !world.Recoil(channel,plug,100000),
                "the cut axle shares recoil only with the two bearings of its own model");
            yield return new WaitForSeconds(.28f);
            verify(!drive.Turning && rotor.damage==2 && !rotor.Broken && left.damage==0 &&
                right.damage==0 && channel.damage==0 && Isolated(),
                $"the seized model survives initial chip recoil, rotor {rotor.damage}, bearings {left.damage}/{right.damage}");
        }
        else verify(false,"missing model wheel or bearing");
        var culvert=Part("Kilns · culvert","Cooling culvert");
        if(culvert==null)verify(false,"missing miniature culvert");
        else
        {
            // The exposed spring course starts 2.06 m from the centre
            // in the source module. The intervening air carries no load.
            var t=culvert.obj.transform;
            var centre=t.TransformPoint(1.22f,2.03f,0);
            var spring=t.TransformPoint(2.06f,2.03f,0);
            float range=1.72f*t.lossyScale.x;
            var pressure=new SpellLoad(Grimoire.Spring,SpellDamage.Spring);
            float expected=pressure.At((centre-spring).magnitude/range).Against(culvert.material);
            bool contact=world.Contact(culvert,centre,0,range,out _,out var point);
            props.Burst(centre,t.right,range,pressure,ground:false);
            verify(contact && (point-spring).sqrMagnitude<.000004f &&
                Mathf.Abs(culvert.wear-expected)<.023f && culvert.damage==0 && Isolated(),
                $"model arch receives splash at its scaled inner edge, wear={culvert.wear:F2}/{expected:F2}");
        }
        const string clock="Dry water clock",sky="Suspended orrery",chime="Wayside bell";
        var hand=Part(clock,"Tidal hand");
        var pivot=Part(clock,clock);
        var beacon=Part(clock,"Sluice beacon");
        var door=Part(clock,SunkenCrown.Throne);
        var fieldDoor=world.Find(SunkenCrown.Throne,SunkenCrown.P(0,0,122));
        bool Lamp(bool open)
        {
            if(beacon==null)return false;
            var post=beacon.obj.transform;
            return post.childCount==2 && post.GetChild(0).GetComponent<Renderer>().enabled!=open &&
                post.GetChild(1).GetComponent<Renderer>().enabled==open;
        }
        Func<bool> closed=()=>false;
        var rings=new List<Section>();
        for(int i=0;i<4;i++)
        {
            var ring=Part(sky,"Sighting rings",i);
            if(ring!=null)rings.Add(ring);
        }
        var poses=rings.ConvertAll(s=>s.obj.transform.rotation);
        var pupil=Part(sky,"The eclipsed star");
        bool star=Strike(pupil);
        if(hand!=null && pivot!=null && beacon!=null && door!=null && fieldDoor!=null)
        {
            var t=door.obj.transform;
            float height=pivot.obj.transform.position.y,scale=t.lossyScale.y;
            var probe=new Ray(t.TransformPoint(0,1.241f,3),-t.forward);
            bool Shut()=>door.collider.Raycast(probe,out _,6*scale);
            bool Intact()=>!fieldDoor.Broken &&
                (fieldDoor.obj.transform.position-SunkenCrown.P(0,0,122)).sqrMagnitude<.001f;
            closed=()=>!hand.Broken && !door.Broken && Mathf.Abs(t.position.y-height)<.001f &&
                Shut() && Lamp(false) && Intact();
            verify(closed(),"a fresh model, red lights and a raised field shutter after F12");
            View("YardWaterClock",clock,new Vector3(1,5.32f,-5.81f));
            bool hit=Strike(hand);
            yield return new WaitForSeconds(1.94f);
            Physics.SyncTransforms();
            verify(hit && !door.Broken && !Shut() && Lamp(true) && Intact() &&
                Mathf.Abs(t.position.y-height+10.96f*scale)<.01f,
                "the model regulator changes its own lamps and lowers only its own shutter");
            View("YardOpenClock",clock,new Vector3(1,5.32f,-5.81f));
        }
        else verify(false,"missing physical water clock parts");
        bool turning=star && rings.Count==4;
        for(int i=0;i<rings.Count;i++)
            turning&=!rings[i].Broken && rings[i].obj.activeInHierarchy &&
                Quaternion.Angle(poses[i],rings[i].obj.transform.rotation)>1;
        verify(turning,"four independently suspended orrery rings still turn after the pupil breaks");
        var bell=Part(chime,"Resonant bronze");
        var tongue=Part(chime,"Clapper");
        var frame=Part(chime,"Scald bell");
        bool rung=campaign.Rung(0);
        verify(bell!=null && tongue!=null && frame!=null && bell.above.Contains(tongue) &&
            Strike(bell) && Fallen(tongue) && !frame.Broken && campaign.Rung(0)==rung,
            "hitting the display bell drops the clapper without breaking its stand or ringing the campaign bell");

        const string hoist="Kilns · working hoist";
        var crane=Part(hoist,KilnHoist.Frame)?.obj.GetComponent<KilnHoist>();
        var fieldCrane=world.Find(KilnHoist.Frame,LanternKilns.P(-16,0,20))?.obj.GetComponent<KilnHoist>();
        var chain=Part(hoist,LanternKilns.Chain);
        var shutter=Part(hoist,LanternKilns.Lift);
        var weight=Part(hoist,KilnHoist.Ballast);
        bool Balanced(float rise)
        {
            if(!crane || !fieldCrane || crane==fieldCrane || shutter==null || weight==null)return false;
            var t=crane.transform;
            var distance=t.TransformVector(Vector3.up*rise);
            return fieldCrane.Raised==0 && crane.Raised==rise && !shutter.Broken && !weight.Broken &&
                (shutter.obj.transform.position-t.position-distance).sqrMagnitude<.00001f &&
                (weight.obj.transform.position-t.position+distance).sqrMagnitude<.00001f;
        }
        bool tripped=Balanced(0) && Strike(chain);
        if(tripped)crane.Advance(1.01f);
        Physics.SyncTransforms();
        verify(tripped && Balanced(KilnHoist.Travel) && Isolated(),
            "cutting the model crane chain lowers its counterweight and raises only its own shutter");

        const string bridge="Upper meridian";
        var west=Part(bridge,"West clock pier");
        var east=Part(bridge,"East clock pier");
        var span=Part(bridge,"The high meridian");
        var original=world.Find("The high meridian",SunkenCrown.P(0,16,86));
        View("YardMeridian",bridge,new Vector3(-5,10,-5));
        verify(west!=null && east!=null && span!=null && original!=null && original!=span &&
            original.original==span.original && west.above.Contains(span) && east.above.Contains(span) &&
            Strike(west) && Fallen(span) && !east.Broken && east.obj.activeInHierarchy && !original.Broken,
            "the west model pier drops its crossing while the east pier and field crossing survive");

        const string abbey="The vesper bridge";
        var pier=Part(abbey,HangingAbbey.Bearing);
        var nave=Part(abbey,abbey);
        verify(pier!=null && nave!=null && pier.above.Contains(nave) && Strike(pier) && Fallen(nave),
            "the model Vesper bridge shears off its central pier");

        const string lyre="The great lyre";
        var wire=Part(lyre,"Harp string",12);
        var neighbour=Part(lyre,"Harp string",13);
        var note=wire?.above.Find(s=>s.obj.name=="Harmonic");
        if(note!=null)witnesses.Add(note);
        verify(wire!=null && neighbour!=null && note!=null && wire.kgPerMetre>0 &&
            Strike(wire) && Fallen(note) && !neighbour.Broken && neighbour.wear==0,
            "one severed string releases its own harmonic and leaves the next string intact");

        for(int k=0;k<TreasureArt.CaseNames.Length;k++)
        {
            string label=TreasureArt.CaseNames[k];
            var box=Part(label,label);
            int id=Display(label);
            GameObject prize=null;
            if(id>=0)foreach(var item in exhibits.Pieces(id))
                if(TreasureArt.PrizeIndex(item)==k)prize=item;
            if(prize)jewels.Add(prize);
            verify(prize && Strike(box) && prize.activeInHierarchy && TreasureArt.PrizeIndex(prize)==k,
                "the "+label+" breaks without taking its magical prize");
        }
        var restoredScree=StrikeScree(Display("Scree"),verify);
        string[] herbs={"Bentgrass","Wood ferns","Alpine flowers","Fen rushes","Water lilies","Desert thorn","Fescue",
            ReviewObjects.RyeBed,ReviewObjects.RushBed};
        var fromRight=new Vector3(.79f,1.07f,.59f);
        View("YardPetals","Alpine flowers",fromRight);
        foreach(string plant in herbs)verify(props.InspectPlant(plant,true),"local plant damage and aim on "+plant);
        View("YardPetalsCut","Alpine flowers",fromRight);
        verify(props.ClearPlanting("Alpine flowers",false),"a broad wave clears the flowers without breaking the pot");
        verify(props.ClearPlanting("Fen rushes",true),"the remaining rushes fall with a shattered planter");
        foreach(string label in new[]{"Granite","Sandstone"})
            StrikeBoulder(Part(label,label),Display(label),verify);
        verify(Isolated(),"all "+field.Count+" field sections and campaign finds unchanged by the yard");

        remember(()=>Isolated() && closed() && Balanced(0) && restoredScree() &&
            Array.TrueForAll(herbs,name=>props.InspectPlant(name,false)) && witnesses.TrueForAll(s=>s.obj.activeInHierarchy && s.damage==0 &&
            s.wear==0 && s.collider.enabled && s.collider.sharedMesh==s.original && s.filter.sharedMesh==s.original) &&
            jewels.TrueForAll(p=>p && p.activeInHierarchy && TreasureArt.PrizeIndex(p)>=0));
    }
}
