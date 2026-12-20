using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Inventory the actual Windows scene, including dormant zones and distant
// LOD children. A renderer follows a parent when the support is removed.
internal sealed partial class Wizard
{
    internal Transform AuditRoot=>root;
}

internal sealed partial class Hunt
{
    internal void CollectActorRoots(HashSet<Transform> roots)
    {
        foreach(var obj in originals)if(obj)roots.Add(obj.transform);
        foreach(var m in court)roots.Add(m.root);
        foreach(var m in wilds)roots.Add(m.root);
        foreach(var m in pack)roots.Add(m.root);
    }
}

internal sealed partial class Breakables
{
    internal Part YardPart(string title)=>exhibits.Find(p=>p.obj.name==title);
    internal bool AuditExhibit(string title,SpellLoad.Material surface)=>
        exhibits.Exists(p=>p.obj.name==title && p.material==surface) ||
        surface==SpellLoad.Material.Leaves && garden.Exists(bed=>bed.display.name==title && bed.foliage.Count>0);
    internal int AuditRoots(HashSet<Transform> scenery,HashSet<Mesh> gravel,string area)
    {
        int defects=0;
        void Inspect(GameObject obj,Collider hit,string kind)
        {
            if(obj)scenery.Add(obj.transform);
            if(obj && hit && (!obj.activeInHierarchy || hit.enabled) &&
                hit.gameObject.layer!=2 && (hit is not MeshCollider mesh || mesh.sharedMesh))return;
            Debug.LogError($"Audit {area} missing collision on {kind} {obj}");
            defects++;
        }
        void CheckPart(Part p)
        {
            Inspect(p.obj,p.shape,"prop");
            if(p.crown)Inspect(p.obj,p.crown,"tree crown");
            if(!p.shape || !byShape.TryGetValue(p.shape,out var part) || part!=p || p.tree && !p.crown ||
                p.crown && (!byShape.TryGetValue(p.crown,out var tree) || tree!=p) ||
                p.leaves && !p.leaves.transform.IsChildOf(p.obj.transform))
            {
                Debug.LogError($"Audit {area} unlinked collision or foliage on {p.obj}");
                defects++;
            }
        }
        foreach(var p in originals)CheckPart(p);
        foreach(var p in exhibits)CheckPart(p);
        foreach(var s in buildings.Originals)
        {
            Inspect(s.obj,s.collider,"structure");
            if(!s.collider || !buildings.Resolve(s.collider,out var hit) || hit!=s ||
                s.obj.layer!=11 || s.capacity<=0)
            {
                Debug.LogError($"Audit {area} unlinked or fragile structure {s.obj}");
                defects++;
            }
        }
        foreach(var patch in growth.Values)
        foreach(var plant in patch)
        {
            if(plant.owner is GameObject shrub)scenery.Add(shrub.transform);
            if(plant.owner is Scree bed)gravel.Add(bed.mesh);
        }
        if(monuments!=null)foreach(var piece in monuments)scenery.Add(piece.obj.transform);
        return defects;
    }
}

public sealed partial class Courtyard
{
    sealed class AuditCase
    {
        internal string example;
        internal int count,live;
    }

    // Keep this list narrow. Every new visible field mesh and every solid
    // collider must either be handled by the damage code or reviewed here.
    static bool ExemptArtwork(MeshRenderer r,string shader)
    {
        if(r.name is "Cobbles" or "Court foundation" or "Assay bed")return shader=="Wizarder/Close";
        if(r.name is "Cirques" or "Escarpment")return shader is "Wizarder/Ranges" or "Wizarder/Outcrop";
        if(r.name is "Mineral spring" or "Black water" or "Glassmere")
            return shader is "Wizarder/EastreachWater" or "Wizarder/Fen" or "Wizarder/GlassmereWater";
        if(r.name=="Breaking water")
            return r.gameObject.layer==10 && shader=="Wizarder/WaterSpray" && !r.GetComponent<Collider>();
        if(r.name=="Underfoot")
            return r.gameObject.layer==12 && shader=="Wizarder/Underfoot" && !r.GetComponent<Collider>();
        if(r.name=="Lamplight")
            return shader is "Wizarder/Lantern glass" or "Wizarder/Southern beacons";
        if(TreasureArt.PrizeIndex(r.gameObject)>=0)return shader=="Wizarder/EastreachStone";
        if(!r.gameObject.activeInHierarchy && r.name is "Loose shale" or "Bloodstain" or "Bloodstain(Clone)")return true;
        return shader is "Wizarder/Arc" or "Wizarder/CinderVolume" or "Wizarder/Pyre" or "Wizarder/Radiance"
            or "Wizarder/Rift" or "Wizarder/Sole in snow" or "Wizarder/Starlight" or "Wizarder/TempestSpire"
            or "Wizarder/Weather";
    }

    bool StrikeBareBranch()
    {
        var winter=props.Find("Tree");
        if(winter?.crown is not MeshCollider crown || !crown.sharedMesh)return false;
        var t=crown.transform;
        var vertices=crown.sharedMesh.vertices;
        var faces=crown.sharedMesh.triangles;
        // Probe the centroid of a physical branch at least a metre from
        // the trunk. Use the same spell impact path as a normal projectile.
        for(int i=0;i<faces.Length;i+=3)
        {
            var a=t.TransformPoint(vertices[faces[i]]);
            var b=t.TransformPoint(vertices[faces[i+1]]);
            var c=t.TransformPoint(vertices[faces[i+2]]);
            var normal=Vector3.Cross(b-a,c-a);
            var p=(a+b+c)/3;
            if(normal.sqrMagnitude<.000009f || winter.shape.bounds.SqrDistance(p)<1)continue;
            normal.Normalize();
            if(!Physics.Raycast(p+normal*.117f,-normal,out var hit,.14f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.collider!=crown)continue;
            return props.Focus(hit.collider,hit.point,-normal,new(Grimoire.Lance,SpellDamage.Lance,2))
                && !winter.obj.activeSelf && props.Targets().Exists(part=>part.hasCanopy && part.body);
        }
        return false;
    }

    internal IEnumerator BreakAudit()
    {
        yield return null;
        StartJourney(TestSlot("break-audit"),false);
        using var input=new FieldInput(this);
        int defects=0;
        var actors=new HashSet<Transform>{mage.AuditRoot,walker.transform};
        void Inspect(string area)
        {
            props.hunt.CollectActorRoots(actors);
            var scenery=new HashSet<Transform>();
            var gravel=new HashSet<Mesh>();
            defects+=props.AuditRoots(scenery,gravel,area);
            var missing=new SortedDictionary<string,AuditCase>();
            int owned=0,batches=0,ignored=0;
            bool Physical(Transform t)
            {
                for(var node=t;node;node=node.parent)
                {
                    if(scenery.Contains(node)){owned++;return true;}
                    if(actors.Contains(node)){ignored++;return true;}
                }
                return false;
            }
            bool Outside(Component component)
            {
                if(Reviewing)return !component.transform.IsChildOf(yard.transform);
                return game.practice && !component.gameObject.activeInHierarchy;
            }
            void Note(Component item,string source)
            {
                string key=source+" / "+item.name+" / layer "+item.gameObject.layer;
                if(!missing.TryGetValue(key,out var group))missing.Add(key,group=new AuditCase());
                if(group.count==0 || group.live==0 && item.gameObject.activeInHierarchy)
                {
                    var t=item.transform;
                    string path=t.name;
                    while(t.parent){t=t.parent;path=t.name+" > "+path;}
                    group.example=path+" at "+item.transform.position.ToString("F1");
                }
                group.count++;
                if(item.gameObject.activeInHierarchy)group.live++;
            }
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if(Outside(r) || Physical(r.transform))continue;
                if(!r.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh || filter.sharedMesh.vertexCount==0)continue;
                var mesh=filter.sharedMesh;
                string shader=r.sharedMaterial?r.sharedMaterial.shader.name:"no material";
                bool rooted=r.name is "Ground cover" or "Bentgrass" or "Fescue" or "Dry rye";
                if(gravel.Contains(mesh) || rooted && mesh.HasVertexAttribute(VertexAttribute.TexCoord1) ||
                    r.name is "Downland" or "Mountain ways")
                {
                    batches++;
                    continue;
                }
                if(!ExemptArtwork(r,shader))Note(r,shader);
            }
            foreach(var hit in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
            {
                if(Outside(hit) || Physical(hit.transform))continue;
                if(hit.name is "Downland" or "Mountain ways" or "Mountain pass limits" or "Paving" or "Cathedral close" or "Assay bed")continue;
                if(!hit.gameObject.activeInHierarchy && hit.name is "Fallen masonry" or "Remains")continue;
                Note(hit,hit.GetType().Name);
            }
            foreach(var pair in missing)
            {
                var entry=pair.Value;
                Debug.Log($"Audit {area} inspect {pair.Key}  {entry.live}/{entry.count} active  {entry.example}");
            }
            defects+=missing.Count;
            Debug.Log($"Audit {area} registered={scenery.Count} covered components={owned} batches={batches} "+
                $"actor parts={ignored} other groups={missing.Count} defects={defects}");
        }
        Inspect("campaign");
        void Verify(bool result,string name)
        {
            if(!result)defects++;
            Debug.Log($"Audit {result} {name}");
        }
        Physics.SyncTransforms();
        float fieldGap=CheckWinterPressure(props.Find("Tree"),"campaign",Verify);
        Verify(StrikeBareBranch(),"Ember Lance can fell a bare tree by hitting its outer branches");
        // The stand parents the bronze and clapper. The broken metal must
        // still fall after disabling the parent object, without a reward.
        var site=bells.Centre(0);
        Travel(site.x,site.z+6,180);
        FieldTick();
        Physics.SyncTransforms();
        var frame=bells.Target(0).transform.parent;
        bool struck=props.Focus(frame.GetComponent<Collider>(),site+frame.right*1.13f,Vector3.back,
            new(Grimoire.Meteor,SpellDamage.Meteor,2));
        Verify(struck && !frame.gameObject.activeSelf && GameObject.Find("Fallen Resonant bronze") &&
            GameObject.Find("Fallen Clapper") && !game.Rung(0),"the falling bell stays visible as its stand breaks");
        yield return input.Tap(Key.F9);
        yield return null;
        if(!game.practice || Reviewing)defects++;
        Inspect("practice");
        yield return DamageClockBeforeCatalogue(Verify);
        yield return input.Tap(Key.F12);
        yield return null;
        if(!Reviewing || !yard.activeInHierarchy)defects++;
        Inspect("yard");
        if(exhibits!=null && yard)defects+=props.AuditYardCoverage(exhibits,yard.transform);
        else Verify(false,"missing developer catalogue");
        float yardGap=CheckWinterPressure(props.YardPart("Tree"),"exhibit",Verify);
        Verify(fieldGap>0 && Mathf.Abs(fieldGap-yardGap)<.005f,
            $"the winter tree preserves local splash distance between field and F12 ({fieldGap:F3}/{yardGap:F3})");
        System.Func<bool> restored=null;
        if(exhibits!=null && yard)yield return StrikeYardModels(Verify,check=>restored=check);
        Verify(InspectYardAsh(out var restoreAsh),"a bolt removes leaves only on the displayed ash");
        Verify(props.AuditExhibit("Alpine flowers",SpellLoad.Material.Leaves) &&
            props.AuditExhibit("The last ember",SpellLoad.Material.Glass) &&
            props.buildings.Find("A pair of swimming floats") is {} floats &&
            props.AuditExhibit("A pair of swimming floats",floats.material),
            "exhibits preserve plant, glass and relic materials");
        // Toppling the display must not retire the original mesh borrowed
        // by a falling figure, by the field, and by the Archive turntable.
        var baseStone=props.YardPart("Plinth");
        var statue=props.YardPart("Sentinel");
        int study=System.Array.FindIndex(objectStudies,item=>item.name=="Sentinel");
        if(baseStone==null || statue==null || study<0)Verify(false,"missing shared statue study");
        else
        {
            var mesh=statue.mesh;
            props.Focus(baseStone.shape,baseStone.shape.bounds.center,Vector3.forward,
                new(Grimoire.Meteor,SpellDamage.Meteor,2));
            var loose=props.Targets().Find(p=>!p.original && p.body && p.mesh==mesh);
            Verify(!statue.obj.activeSelf && loose!=null && !loose.ownsMesh,"detached Sentinel borrows its original mesh");
            if(loose!=null)
            {
                Physics.SyncTransforms();
                props.Focus(loose.shape,loose.shape.bounds.center,Vector3.forward,
                    new(Grimoire.Crush,SpellDamage.Crush,2));
                Verify(!loose.obj.activeSelf,"a second hit recuts the detached statue");
            }
            yield return null;
            StudyExhibit(2,study);
            var turntable=GameObject.Find("Sentinel study");
            Verify(mesh && archive.ObjectOpen && turntable &&
                System.Array.Exists(turntable.GetComponentsInChildren<MeshFilter>(true),f=>f.sharedMesh==mesh),
                "the Archive still mounts the original after a recut");
            ToggleArchive();
            ResetCourt();
            yield return null;
            Verify(mesh && statue.obj.activeSelf && statue.obj.GetComponent<MeshFilter>().sharedMesh==mesh &&
                props.Find("Sentinel")?.mesh==mesh,"field and yard retain the shared geometry after reset");
            Verify(restored!=null && restored(),"reset restores all miniature structures, wires and vessels");
            Verify(restoreAsh!=null && restoreAsh(),"the ash study released its cut foliage and shares the intact crown again");
        }
        Debug.Log($"Break audit passed={defects==0}");
        Application.Quit(defects==0?0:1);
    }
}
