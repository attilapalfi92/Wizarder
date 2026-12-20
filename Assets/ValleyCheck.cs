using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Compare GPU memory before and after a real trunk cut, including
    // every distant texel. This catches a flipped texture, an incorrect
    // subregion copy or a reset that clears a neighbouring tree.
    IEnumerator ValleyCheck()
    {
        yield return null;
        StartJourney(TestSlot("valley"),false);
        bool ok=true;
        void Check(bool pass,string what)
        {
            Debug.Log($"Valley {pass} {what}");
            ok&=pass;
        }
        var shade=Marches.daylight;
        var grid=Shader.GetGlobalVector("_ValleyGrid");
        int side=shade.Woods.width;
        byte[] Read()
        {
            var request=AsyncGPUReadback.Request(shade.Woods,0);
            request.WaitForCompletion();
            return request.hasError?null:request.GetData<byte>().ToArray();
        }
        var before=Read();
        Check(shade.Count>1800 && shade.Missing==0 && before?.Length==side*side,
            $"{shade.Count} field crowns, {before?.Length} projected samples");
        if(!ok){Application.Quit(1);yield break;}
        var relief=Shader.GetGlobalTexture("_ValleyHorizon");
        var read=AsyncGPUReadback.Request(relief,0);
        read.WaitForCompletion();
        int occluded=0;
        if(!read.hasError)
        {
            var heights=read.GetData<ushort>();
            for(int i=0;i<relief.height;i+=3)
            for(int j=0;j<relief.width;j+=3)
            {
                float h=Marches.Height(j*2-grid.x,i*2-grid.y);
                int k=2*(i*relief.width+j);
                if(HalfToFloat(heights[k])>h+3 || HalfToFloat(heights[k+1])>h+3)occluded++;
            }
        }
        Check(occluded>500,$"{occluded} sampled slopes screened by high ground");

        foreach(var m in props.hunt.Legacies)m.root.gameObject.SetActive(false);
        void Photo(string tag,float x,float z,float altitude,float facing,float tilt)
        {
            var eye=new Vector3(x,Marches.Height(x,z)+altitude,z);
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.Euler(tilt,facing,0));
            // Same camera, geometry and time. Only the two new shadow
            // terms change between these frames.
            Shader.SetGlobalVector("_ValleyGrid",Vector4.zero);
            Capture("Valley"+tag+"Before",tick:false);
            Shader.SetGlobalVector("_ValleyGrid",grid);
            Capture("Valley"+tag,tick:false);
        }
        Photo("Meadow",163,-325,5.2f,140,6);
        Photo("Hartwood",-558,-173,21,226,24);
        Photo("Glacier",-56,-1771,108,156,21);
        Photo("Jade",783,-277,26,96,18);
        yield return null;
        Breakables.Part candidate=null;
        float best=0;
        foreach(var p in props.Originals)
        {
            if(!p.tree || !p.leaves || !p.obj.activeInHierarchy || p.obj.transform.position.x> -411)continue;
            var foliage=p.leaves.GetComponent<Renderer>();
            if(!foliage)continue;
            float width=foliage.bounds.size.x;
            if(width<best || width>19)continue;
            best=width;candidate=p;
        }
        Check(candidate!=null,"western forest specimen");
        if(candidate!=null)
        {
            Vector3 root=candidate.obj.transform.position;
            var center=candidate.shape.bounds.center;
            center.y=candidate.shape.bounds.min.y+1.26f;
            Vector3 hit=candidate.shape.ClosestPoint(center+Vector3.forward*3);
            props.Focus(candidate.shape,hit,Vector3.back,new(Grimoire.Shear,SpellDamage.Shear,2.2f));
            int edits=shade.Blocks;
            Marches.GroundView(root);
            var after=Read();
            Check(!candidate.obj.activeSelf && shade.Missing==1 && edits>0 && edits<=4 &&
                after?.Length==before.Length && shade.Blocks==0,
                $"cut at {root}, refreshed {edits} blocks, removed {shade.Missing}");
            if(after!=null)
            {
                int lost=0,extra=0;
                for(int k=0;k<after.Length;k++)
                {
                    if(before[k]==after[k])continue;
                    float dx=k%side+.5f-grid.x-16-root.x,dz=k/side+.5f-grid.y-16-root.z;
                    if(dx*dx+dz*dz>45*45 || after[k]>before[k])extra++;
                    else lost++;
                }
                Check(lost>4 && extra==0,$"lit {lost} samples near the tree, {extra} unexpected changes");
            }
            ResetCourt();Marches.GroundView(root);
            var restored=Read();
            int changed=0;
            if(restored!=null)
                for(int k=0;k<before.Length;k++)if(restored[k]!=before[k])changed++;
            Check(candidate.obj.activeSelf && shade.Missing==0 && restored!=null && changed==0,
                $"canopy restored, {changed} mismatches");
        }
        Debug.Log($"Valley check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
