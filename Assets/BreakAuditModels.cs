using System;
using System.Collections.Generic;
using UnityEngine;
using Section=Structures.Section;

public sealed partial class Courtyard
{
    // Cast against the registered pieces that the player can aim at in
    // F12. Keep witnesses from the scene so the caller can check the same
    // objects again after the standard Archive and world reset sequence.
    Func<bool> StrikeYardModels(Action<bool,string> verify)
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
        Physics.SyncTransforms();
        const string bridge="Upper meridian";
        var west=Part(bridge,"West clock pier");
        var east=Part(bridge,"East clock pier");
        var span=Part(bridge,"The high meridian");
        var original=world.Find("The high meridian",SunkenCrown.P(0,16,86));
        if(west!=null && east!=null && span!=null)
        {
            var eye=transform.position;
            var bearing=transform.rotation;
            int model=Display(bridge);
            transform.position=exhibits.Stand(model)+Vector3.up*3.74f-Vector3.forward*.89f;
            transform.LookAt(exhibits.Centre(model));
            Capture("YardMeridian",tick:false);
            transform.SetPositionAndRotation(eye,bearing);
        }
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
        verify(Isolated(),"all "+field.Count+" field sections and campaign finds unchanged by the yard");

        return ()=>Isolated() && witnesses.TrueForAll(s=>s.obj.activeInHierarchy && s.damage==0 &&
            s.wear==0 && s.collider.enabled && s.collider.sharedMesh==s.original && s.filter.sharedMesh==s.original) &&
            jewels.TrueForAll(p=>p && p.activeInHierarchy && TreasureArt.PrizeIndex(p)>=0);
    }
}
