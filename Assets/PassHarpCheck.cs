using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using Section=Structures.Section;

public sealed partial class Courtyard
{
    bool HarpHit(Section part,Vector3 target,SpellLoad load)
    {
        var t=part.obj.transform;
        var shot=new Ray(t.TransformPoint(target-Vector3.forward*1.2f),t.forward);
        return part.collider.Raycast(shot,out var hit,2) && props.Focus(part.collider,hit.point,shot.direction,load);
    }

    void HarpChecks(System.Action<bool,string> check,System.Action<string,Vector3,Vector3> photo)
    {
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        var path=System.Array.ConvertAll(FarSouth.Roads[22],p=>OnPath(new(p.x,p.z)));
        float start=routeMetres;
        bool outwards=WalkRoute("Harp road",path);
        bool back=WalkRoute("Harp road",path,true);
        check(outwards && back,$"Dawnwatch road past the harps, both ways {routeMetres-start:F0} m");

        // Compare three independent directions. The actual road leg, the
        // pointed end of the object, and the compass over the centre line.
        var itinerary=RoadTo(System.Array.FindIndex(approaches,a=>a.building==3));
        var feet=new List<Section>();
        foreach(var part in props.buildings.Originals)
            if(part.obj.name==PassHarp.Plinth && part.obj.transform.position.z<0)feet.Add(part);
        check(feet.Count==PassHarp.Bends.Length,$"{feet.Count} pass harps");
        Section study=null;
        int left=itinerary.metres;
        foreach(int k in PassHarp.Bends)
        {
            var point=path[k];
            var post=feet.Find(s=>(s.obj.transform.position-point).sqrMagnitude<15*15);
            if(post==null || post.above.Count!=2 || post.above[0].above.Count!=1 ||
                post.above[1].above.Count!=1 || post.above[0].above[0].above.Count!=1)
            {
                check(false,$"missing fork or span at Dawnwatch turn {k}");
                continue;
            }
            feet.Remove(post);
            var bar=post.above[0].above[0];
            var lamp=bar.above[0];
            var t=bar.obj.transform;
            Marches.GroundView(t.position);
            float gap=Marches.RoadDistance(t.position.x,t.position.z);
            var expected=Vector3.ProjectOnPlane(path[k+1]-point,Vector3.up).normalized;
            bool linked=post.above[1].above[0]==bar && bar.obj.name==PassHarp.Vane &&
                lamp.obj.name==PassHarp.Lamp && lamp.obj.transform.Find("Lamplight") &&
                lamp.obj.activeInHierarchy && t.gameObject.activeInHierarchy &&
                post.above.TrueForAll(s=>s.obj.name==PassHarp.Bow && s.collider.enabled);
            bool signed=itinerary.Guide(point,out var lead,out int m) && m<left &&
                Vector3.Dot(Vector3.ProjectOnPlane(lead-point,Vector3.up).normalized,t.right)>.9999f &&
                Vector3.Dot(expected,t.right)>.99999f && bar.original.bounds.max.x>1.6f;
            left=m;
            // Measure the clearance at the ends as well as the shaft. A
            // clear post alone does not guarantee a clear inside shoulder.
            foreach(float x in new[]{bar.original.bounds.min.x,0,bar.original.bounds.max.x})
            {
                var end=t.position+x*t.right;
                gap=Min(gap,Marches.RoadDistance(end.x,end.z));
            }
            var target=t.position+Vector3.up*PassHarp.Eye;
            bool InSight(int side)
            {
                var eye=PassHarp.Approach(k,side,13);
                return Physics.Linecast(eye,target,out var hit,Physics.DefaultRaycastLayers & ~(1<<12),
                    QueryTriggerInteraction.Ignore) && (hit.collider==lamp.collider ||
                    hit.collider==bar.collider || post.above.Exists(s=>s.collider==hit.collider));
            }
            bool visible=InSight(-1) && InSight(1);
            check(linked && signed && visible && gap>4,
                $"harp {k} at {t.position:F1}, clearance {gap:F2} m, lead {signed} ({m} m), visible both ways {visible}, linked {linked}");
            if(k==2)photo("HarpTurn",PassHarp.Approach(k,-1,21),target);
            if(k==7)
            {
                study=post;
                photo("HarpBend",PassHarp.Approach(k,-1,13),target);
                photo("HarpReturn",PassHarp.Approach(k,1,11),target);
                photo("Harp",target-t.forward*4.92f-t.right*1.42f,target+t.right*.21f);
            }
            if(k==11)photo("HarpSummit",PassHarp.Approach(k,-1,27),target);
        }
        if(study==null)return;
        var pos=study.obj.transform.position;
        var first=study.above[0];
        var other=study.above[1];
        var pointer=first.above[0];
        var chime=pointer.above[0];
        var halo=chime.obj.transform.Find("Lamplight");
        var bolt=new SpellLoad(Grimoire.Spring,SpellDamage.Spring);
        var meteor=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor);
        var centre=Vector3.up*PassHarp.Eye;
        void Ready()
        {
            Travel(path[7].x,path[7].z,0);
            Marches.GroundView(pos);
            Physics.SyncTransforms();
        }
        Ready();
        check(HarpHit(chime,centre,bolt) && chime.Broken && halo && !halo.gameObject.activeInHierarchy &&
            !pointer.Broken && !study.Broken,"a Springbolt shatters the chime, leaving its bearing intact");
        ResetCourt();
        Ready();
        var low=new Vector3(-.71f,2.22f,0);
        check(HarpHit(first,low,bolt) && !first.Broken && first.wear>0 &&
            HarpHit(first,low,meteor) && first.Broken && pointer.Broken && chime.Broken &&
            !other.Broken && !study.Broken,"a broken bronze bow drops the pointer without breaking the other bow");
        check(HarpHit(study,Vector3.up*.732f,meteor) && study.Broken && other.Broken,
            "the basalt socket brings down the remaining fork");
        ResetCourt();
        Ready();
        var parts=new[]{study,first,other,pointer,chime};
        check(halo && halo.gameObject.activeInHierarchy && System.Array.TrueForAll(parts,
            s=>!s.Broken && s.wear==0 && s.obj.activeInHierarchy && s.collider.enabled &&
            s.collider.sharedMesh==s.original),"all five fittings and the amber light return on reset");
    }

    IEnumerator HarpDisplay(FieldInput pilot,System.Action<bool,string> check,List<Section> pieces)
    {
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(YardTab(2));
        yield return pilot.Click(searchBar);
        yield return pilot.Text("Amber chime");
        int id=ResultCount==1?ResultId(0):-1;
        bool found=id>=0 && exhibits.Name(id)==PassHarp.Title;
        check(found,"find the harp through the amber chime");
        if(!found)yield break;
        yield return pilot.Click(YardEntry(0));
        Section bell=null;
        var world=props.buildings;
        foreach(var piece in exhibits.Pieces(id))
            if(piece.name==PassHarp.Lamp)world.Resolve(piece.GetComponent<MeshCollider>(),out bell);
        if(bell==null){check(false,"missing chime replica");yield break;}
        var halo=bell.obj.transform.Find("Lamplight");
        bool lit=halo && halo.gameObject.activeInHierarchy;
        bool hit=HarpHit(bell,Vector3.up*PassHarp.Eye,new(Grimoire.Spring,SpellDamage.Spring));
        int originals=0;
        foreach(var s in world.Originals)
            if(s.obj.name==PassHarp.Lamp && s.obj.transform.position.z<0 && !s.Broken && s.wear==0)originals++;
        check(lit && hit && bell.Broken && !halo.gameObject.activeInHierarchy && !exhibits.Intact(id) &&
            originals==PassHarp.Bends.Length,"the yard chime goes dark without extinguishing any on the road");
        pieces.Add(bell);
    }
}
