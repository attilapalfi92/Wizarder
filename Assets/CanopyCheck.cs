using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Part=Breakables.Part;

public sealed partial class Courtyard
{
    static bool SightBough(Part p,out RaycastHit hit)
    {
        hit=default;
        if(p==null || !p.crown || !p.leaves || !p.obj.activeInHierarchy)return false;
        var f=p.crown.bounds;
        var d=new Vector3(.39f,.614f,1).normalized;
        float range=f.extents.magnitude+.37f;
        return p.crown.Raycast(new Ray(f.center+d*range,-d),out hit,range*2);
    }
    static bool Thinner(Mesh original,Mesh now)=>now && now!=original && now.GetIndexCount(0)>0 &&
        now.GetIndexCount(0)<original.GetIndexCount(0) && now.bounds==original.bounds;
    static float Remaining(Mesh original,Mesh now)=>(float)now.GetIndexCount(0)/original.GetIndexCount(0);

    // Compare the actual near and distant index buffers, canopy sprites,
    // and every sample of the GPU woodland projection through one reset.
    bool CheckCanopies(List<Mesh> generated)
    {
        ResetCourt();
        var shade=Marches.daylight;
        var samples=new List<(MeshFilter owner,Mesh original)>();
        bool ok=true;
        void Verify(bool pass,string report)
        {
            ok&=pass;
            Debug.Log($"Canopy {pass} {report}");
        }
        byte[] Read()
        {
            shade.Flush();
            var scan=AsyncGPUReadback.Request(shade.Woods,0);
            scan.WaitForCompletion();
            return scan.hasError?null:scan.GetData<byte>().ToArray();
        }
        var before=Read();
        if(before==null){Verify(false,"unreadable shadow atlas");return false;}
        var watch=new System.Diagnostics.Stopwatch();
        foreach(string name in new[]{"Amber ash","Silver fir","Fen cypress","Hartwood ash","Date palm","Doum palm"})
        {
            var p=props.Find(name);
            if(p==null){Verify(false,"missing "+name);continue;}
            Vector3 spot=p.obj.transform.position;
            Travel(spot.x+5,spot.z+7,180);
            Marches.GroundView(spot);
            Physics.SyncTransforms();
            if(!SightBough(p,out var hit)){Verify(false,"missing contact on "+name);continue;}
            var lod=p.obj.GetComponent<LODGroup>();
            var near=p.leaves.GetComponent<MeshFilter>();
            MeshFilter far=null;
            foreach(var r in lod.GetLODs()[1].renderers)
                if(r.gameObject!=p.obj)far=r.GetComponent<MeshFilter>();
            if(!far){Verify(false,"missing distant foliage on "+name);continue;}
            var a=near.sharedMesh;var b=far.sharedMesh;
            samples.Add((near,a));samples.Add((far,b));
            bool photograph=name is "Amber ash" or "Date palm" or "Silver fir";
            void Photo(string suffix)
            {
                if(!photograph)return;
                string id=name.Split(' ')[0];
                var bounds=near.GetComponent<Renderer>().bounds;
                float size=Max(bounds.extents.x,bounds.extents.z);
                var eye=bounds.center+new Vector3(.17f*size,bounds.extents.y+1.32f*size,.27f*size);
                transform.SetPositionAndRotation(eye,Quaternion.LookRotation(bounds.center-eye,Vector3.forward));
                Capture("Canopy"+id+suffix,tick:false);
            }
            PortraitTrees(p);
            Photo("Before");
            watch.Restart();
            bool touched=props.Focus(hit.collider,hit.point,-hit.normal,new(Grimoire.Lance,SpellDamage.Lance,.55f));
            watch.Stop();
            float visible=Remaining(a,near.sharedMesh);
            Verify(touched && p.obj.activeInHierarchy && p.crown.enabled && p.shape.enabled &&
                Thinner(a,near.sharedMesh) && Thinner(b,far.sharedMesh) &&
                Abs(shade.LeafCover(p)-visible)<.0001f && !p.body,
                $"{name} retains {visible:P1} near and {Remaining(b,far.sharedMesh):P1} far, shade={shade.LeafCover(p):P1}, {watch.Elapsed.TotalMilliseconds:F2} ms");
            if(near.sharedMesh!=a)generated.Add(near.sharedMesh);
            if(far.sharedMesh!=b)generated.Add(far.sharedMesh);
            Photo("After");
            if(name is "Amber ash" or "Date palm" or "Hartwood ash" or "Silver fir")
                Verify(CheckFringe(p,name=="Amber ash",out var info),info);
        }
        int changed=0,unexpected=0;
        var after=Read();
        if(after!=null)for(int i=0;i<after.Length;i++)
        {
            if(after[i]<before[i])changed++;
            if(after[i]>before[i])unexpected++;
        }
        Verify(changed>0 && unexpected==0 && shade.Missing==0,
            $"pruned crowns admit light at {changed} texels, {unexpected} unexpected shadows");

        var last=props.Find("Doum palm");
        if(last!=null && last.leaves && last.obj.activeInHierarchy)
        {
            var top=last.leaves.GetComponent<MeshFilter>().sharedMesh;
            var at=last.obj.transform.position;
            var point=last.shape.ClosestPoint(last.shape.bounds.center+Vector3.forward*2);
            bool felled=props.Focus(last.shape,point,Vector3.back,new(Grimoire.Meteor,SpellDamage.Meteor));
            var moving=props.Targets().Find(p=>!p.original && p.body && p.leaves &&
                (p.obj.transform.position-at).sqrMagnitude<.01f);
            Verify(felled && !last.obj.activeSelf && shade.LeafCover(last)==0 &&
                moving!=null && moving.leaves.GetComponent<MeshFilter>().sharedMesh==top,
                "the detached palm carries the damaged crown and drops only its own remaining stamp");
        }
        else Verify(false,"no palm to fell");
        ResetCourt();
        var rebuilt=Read();
        int mismatches=0;
        if(rebuilt!=null)for(int i=0;i<rebuilt.Length;i++)if(rebuilt[i]!=before[i])mismatches++;
        Verify(samples.Count==12 && samples.TrueForAll(t=>t.owner && t.owner.sharedMesh==t.original) &&
            rebuilt!=null && mismatches==0 && shade.Missing==0,
            $"reset restores all original LOD meshes and shadows, {mismatches} altered texels");

        // Exercise the real radial path at five separated sites in one
        // frame. Neither a large radius nor the trunk's second collider
        // can count a single spell twice. Dormant trees keep their cuts.
        var struck=new List<(MeshFilter owner,Mesh scar,uint count)>();
        var charge=new SpellLoad(Grimoire.Orbit,SpellDamage.Orbit,1.31f);
        int changes=0;
        foreach(string name in new[]{"Amber ash","Silver fir","Fen cypress","Hartwood ash","Date palm"})
        {
            var tree=props.Find(name);
            if(tree==null || !tree.crown || !tree.leaves){Verify(false,"missing "+name+" for a volley");continue;}
            var spot=tree.obj.transform.position;
            Travel(spot.x,spot.z+11,180);
            Marches.GroundView(spot);
            Physics.SyncTransforms();
            var f=tree.leaves.GetComponent<MeshFilter>();
            var source=f.sharedMesh;
            var centre=tree.crown.bounds.center;
            float radius=struck.Count%2==0?8:12;
            watch.Restart();
            props.Burst(centre,Vector3.forward,radius,charge,ground:false);
            watch.Stop();
            int count=props.PrunedViews-changes;
            changes+=count;
            Verify(tree.obj.activeInHierarchy && Abs(tree.wear-charge.energy)<.01f &&
                Thinner(source,f.sharedMesh) && count>=1 &&
                struck.TrueForAll(t=>t.owner.sharedMesh==t.scar && t.scar.GetIndexCount(0)==t.count),
                $"{radius:F0} m burst on {name}, wear={tree.wear:F2}, {count} new foliage meshes, "+
                $"no interference, {watch.Elapsed.TotalMilliseconds:F2} ms");
            if(f.sharedMesh!=source)
            {
                generated.Add(f.sharedMesh);
                struck.Add((f,f.sharedMesh,f.sharedMesh.GetIndexCount(0)));
            }
        }
        ResetCourt();
        var final=Read();
        int damage=0;
        if(final!=null)for(int i=0;i<final.Length;i++)if(final[i]!=before[i])damage++;
        Verify(struck.Count==5 && props.PrunedViews==0 && final!=null && damage==0 &&
            samples.TrueForAll(t=>t.owner && t.owner.sharedMesh==t.original),
            $"five burst sites reset in one pass, {changes} edited meshes released, {damage} shadow mismatches");
        return ok;
    }
    bool InspectYardAsh(out System.Func<bool> restored)
    {
        restored=null;
        var sample=props.YardPart("Amber ash");
        if(!SightBough(sample,out var hit))return false;
        var leaves=sample.leaves.GetComponent<MeshFilter>();
        var intact=leaves.sharedMesh;
        MeshFilter source=null;
        foreach(var part in props.Originals)
            if(part.leaves && part.leaves.GetComponent<MeshFilter>().sharedMesh==intact)
            {
                source=part.leaves.GetComponent<MeshFilter>();
                break;
            }
        if(!source || !props.Focus(sample.crown,hit.point,-hit.normal,
            new(Grimoire.Spring,SpellDamage.Spring)))return false;
        var scar=leaves.sharedMesh;
        restored=()=>!scar && leaves.sharedMesh==intact && source.sharedMesh==intact;
        bool grazed=CheckFringe(sample,false,out var info);
        Debug.Log($"Audit fringe {info}");
        return grazed && sample.obj.activeSelf && Thinner(intact,scar) && source.sharedMesh==intact;
    }

    // Find a visible card beyond both core colliders. The test uses a
    // real projectile and a stop behind the branch to catch early hits.
    bool CheckFringe(Part tree,bool shot,out string info)
    {
        var f=tree.leaves.GetComponent<MeshFilter>();
        var mesh=f.sharedMesh;
        var v=mesh.vertices;var faces=mesh.triangles;
        var sphere=(SphereCollider)tree.crown;
        var centre=sphere.transform.TransformPoint(sphere.center);
        float gap=.47f;
        Vector3 tip=default,line=default;
        for(int j=0;j<faces.Length;j+=6)
        {
            int i=faces[j];
            var point=f.transform.TransformPoint((v[i]+v[i+2])*.5f);
            float distance=(point-sphere.ClosestPoint(point)).magnitude;
            if(distance<=gap)continue;
            var tangent=Vector3.Cross(point-centre,Vector3.up).normalized;
            if(tangent.sqrMagnitude==0 || Physics.CheckCapsule(point-tangent,point+tangent,.38f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            tip=point;line=tangent;gap=distance;
        }
        if(line==Vector3.zero){info="no exposed sprig on "+tree.obj.name;return false;}
        uint count=mesh.GetIndexCount(0);
        float wear=tree.wear;
        bool through=true;
        if(shot)
        {
            var stop=new GameObject("Canopy backstop");
            stop.transform.position=tip+line*.86f;
            var shape=stop.AddComponent<BoxCollider>();
            shape.size=Vector3.one*.29f;
            Physics.SyncTransforms();
            var ray=new Ray(tip-line*.91f,line);
            battle.Cast(Grimoire.Spring,ray,ray.origin,1);
            through=false;
            for(int j=0;j<128 && !through;j++)
            {
                battle.Tick(-1,0,ray,ray.origin);
                through=shape.bounds.SqrDistance(battle.Contact)<.0001f;
            }
            battle.Clear();
            stop.SetActive(false);
            Destroy(stop);
        }
        else props.Burst(tip,Vector3.up,.29f,new(Grimoire.Shear,SpellDamage.Shear),ground:false);
        uint left=f.sharedMesh.GetIndexCount(0);
        // An empty corner of the visible bounds is still in the lookup
        // grid. It must not shed more leaves in response to near misses.
        var corner=f.GetComponent<Renderer>().bounds.max-Vector3.one*.003f;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<80;i++)
            props.CutGrowth(corner,corner+Vector3.up*.19f,.021f,new(Grimoire.Razor,SpellDamage.Razor));
        timer.Stop();
        info=$"{tree.obj.name} {(shot?"through shot":"grazing burst")} {gap:F2} m past core, "+
            $"removed {(count-left)/6} cards, reached target={through}, 80 empty shots {timer.Elapsed.TotalMilliseconds:F2} ms";
        return through && left<count && left>0 && left==f.sharedMesh.GetIndexCount(0) &&
            tree.obj.activeInHierarchy && tree.wear==wear;
    }
}
