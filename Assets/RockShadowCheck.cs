using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Section=Structures.Section;

internal sealed partial class Marches
{
    // The visibility index is renderer-only. Moving from the desert to
    // the foothills and back must leave every bed available to a raycast.
    internal static void BedrockCheck(System.Action<bool,string> check)
    {
        var old=viewpoint;
        foreach(var eye in new[]{new Vector2(1,-24),new Vector2(-171,-359),new Vector2(112,-537),
            new Vector2(794,-342)})
        {
            GroundView(new(eye.x,0,eye.y));
            int count=0,drawn=0,missing=0,triangles=0;
            foreach(var entry in groups)
            {
                int tier=entry.Key.y;
                if(tier!=4 && tier!=5)continue;
                float range=tier==4?235:620;
                foreach(var body in entry.Value.pieces)
                {
                    count++;
                    var collider=body.GetComponent<MeshCollider>();
                    var box=body.bounds;
                    var dx=Max(0,Abs(eye.x-box.center.x)-box.extents.x);
                    var dz=Max(0,Abs(eye.y-box.center.z)-box.extents.z);
                    if(!collider || !collider.enabled || !collider.gameObject.activeInHierarchy ||
                        body.forceRenderingOff && dx*dx+dz*dz<range*range)missing++;
                    if(body.forceRenderingOff)triangles+=(int)collider.sharedMesh.GetIndexCount(0)/3;
                    else drawn++;
                }
            }
            check(missing==0 && count>0 && triangles>0,
                $"rock detail from {eye} rendered {drawn}/{count} beds, {triangles} triangles culled, {missing} missing");
        }
        GroundView(new(old.x,0,old.y));
    }
}

// Part of -jadeCheck. Read all 4 MiB back from the GPU, including tiles
// far from each strike, so a mirrored upload cannot silently pass.
public sealed partial class Courtyard
{
    void RockShadowCheck(System.Action<bool,string> check)
    {
        Marches.BedrockCheck(check);
        var shade=Marches.daylight;
        int size=shade.Woods.width;
        var grid=Shader.GetGlobalVector("_ValleyGrid");
        byte[] Read()
        {
            shade.Flush();
            var task=AsyncGPUReadback.Request(shade.Woods,0);
            task.WaitForCompletion();
            return task.hasError?null:task.GetData<byte>().ToArray();
        }
        var first=Read();
        check(first?.Length==size*size && shade.RockCount>1000,
            $"rock contact atlas contains {shade.RockCount} stone and ice footprints");
        if(first==null)return;
        var sites=new string[]{"Wind pillar","Glacier serac","Jade talus"};
        foreach(var name in sites)
        {
            Section target=null;
            Structures.Seam seam=null;
            float score=float.NegativeInfinity;
            foreach(var s in props.buildings.Originals)
            {
                if(name=="Jade talus")
                {
                    if(s.original.name!=name || s.rocks==null)continue;
                    foreach(var piece in s.rocks)
                    {
                        float span=piece.bounds.size.y;
                        if(span<=score)continue;
                        score=span;target=s;seam=piece;
                    }
                    continue;
                }
                if(s.obj.name!=name)continue;
                var p=s.obj.transform.position;
                var centre=name=="Wind pillar"?new Vector2(615.15f,-1071.48f):new Vector2(-368.5f,-1837.2f);
                float closeness=-(centre-new Vector2(p.x,p.z)).sqrMagnitude;
                if(closeness<=score)continue;
                score=closeness;target=s;
            }
            if(target==null){check(false,"no ground sample for "+name);continue;}
            var box=seam?.bounds??target.collider.bounds;
            var at=box.center;
            at.y=Marches.Height(at.x,at.z);
            float spread=new Vector2(box.extents.x,box.extents.z).magnitude;
            float height=Max(2,box.max.y-at.y);
            var approach=Vector3.zero;
            for(int j=0;j<24;j++)
            {
                var q=at+Quaternion.Euler(0,15*j,0)*Vector3.forward*Clamp(height*2.42f,37,74);
                q.y=Max(Marches.Height(q.x,q.z)+2,at.y+height*.89f);
                if(approach!=Vector3.zero && q.y>=approach.y)continue;
                if(Physics.Linecast(q,at+Vector3.up*(.29f*height),out var hit,TourScenery,QueryTriggerInteraction.Ignore) &&
                    hit.collider!=target.collider)continue;
                approach=q;
            }
            if(name=="Wind pillar")approach=new(661.71f,109.19f,-1034.32f);
            if(approach!=Vector3.zero)
            {
                Marches.GroundView(approach);
                transform.SetPositionAndRotation(approach,Quaternion.LookRotation(at+Vector3.up*(height*.32f)-approach));
                var file="JadeShadow"+name.Split(' ')[0];
                Shader.SetGlobalTexture("_ValleyCrown",Texture2D.blackTexture);
                try{Capture(file+"Before",tick:false);}
                finally{Shader.SetGlobalTexture("_ValleyCrown",shade.Woods);}
                Capture(file,tick:false);
            }
            if(seam!=null)
            {
                // First chip off part of a block without taking the
                // neighbouring seams. The remainder still needs shade.
                props.buildings.Damage(target,seam.bounds.center,Vector3.zero,Vector3.zero);
                shade.Flush();
                bool promoted=seam.loose && seam.replacement is {Broken:false};
                check(promoted,"a cut seam retains its standing core");
                if(promoted)
                {
                    var body=seam.replacement;
                    props.buildings.Damage(body,body.obj.transform.position,Vector3.zero,Vector3.zero,body.capacity);
                }
            }
            else props.buildings.Damage(target,at,Vector3.up,Vector3.zero,target.capacity);
            var dim=Read();
            int lit=0,bad=0;
            if(dim!=null)
            for(int i=0;i<first.Length;i++)
            {
                if(dim[i]==first[i])continue;
                float x=i%size+.5f-grid.x-16-at.x;
                float z=i/size+.5f-grid.y-16-at.z;
                float limit=spread+7;
                if(dim[i]>first[i] || x*x+z*z>limit*limit)bad++;
                else lit++;
            }
            check(lit>0 && bad==0 && shade.Blocks==0 && (seam!=null?seam.replacement is {Broken:true}:target.Broken),
                $"{name} at {at:F1} removed, {lit} samples lit, {bad} unrelated changes");
            ResetCourt();
            var restored=Read();
            int changes=0;
            if(restored!=null)for(int i=0;i<first.Length;i++)if(restored[i]!=first[i])changes++;
            check(restored!=null && changes==0 && !target.Broken,
                $"{name} reset, {changes} different pixels across every atlas tile");
        }
    }
}
