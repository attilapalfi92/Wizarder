using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Query the GPU at the road coordinates. CPU texture sampling and
    // HLSL have different conventions for the centre of texel (0,0).
    // One row avoids any dependence on render target Y orientation.
    static Color[] CaravanSurvey(Vector2 a,Vector2 b,Vector2 right,Material query)
    {
        const int count=121*3;
        var marks=new Color[count];
        for(int k=0;k<=120;k++)
        for(int side=-1;side<=1;side++)
        {
            var p=Vector2.Lerp(a,b,.27f+.45f*k/120)+right*(side*.816f);
            marks[k*3+side+1]=new(p.x,p.y,0,1);
        }
        var previous=RenderTexture.active;
        var probe=new Texture2D(count,1,TextureFormat.RGBAFloat,false,true){filterMode=FilterMode.Point};
        var result=RenderTexture.GetTemporary(count,1,0,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
        try
        {
            probe.SetPixels(marks);
            probe.Apply(false);
            // Bind explicitly. Graphics.Blit only supplies _MainTex
            // to materials which expose it as a texture property.
            query.SetTexture("_Samples",probe);
            Graphics.Blit(Texture2D.blackTexture,result,query,0);
            RenderTexture.active=result;
            probe.ReadPixels(new Rect(0,0,count,1),0,0,false);
            return probe.GetPixels();
        }
        finally
        {
            query.SetTexture("_Samples",null);
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(result);
            Destroy(probe);
        }
    }

    IEnumerator CaravanCheck()
    {
        yield return null;
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        bool ok=true;
        void Check(bool value,string text)
        {
            ok&=value;
            Debug.Log($"Caravan {value} {text}");
        }
        var roads=Eastreach.Trails;
        var sheet=Shader.GetGlobalVector("_CaravanSheet");
        var tracks=Shader.GetGlobalTexture("_CaravanTracks") as Texture2D;
        var survey=Resources.Load<Shader>("CaravanSurvey");
        Check(tracks && survey && survey.isSupported && sheet.z>0 && sheet.w>0,"road sheet and survey bound");
        if(!ok){Application.Quit(1);yield break;}
        var query=new Material(survey);
        float worst=0;
        int samples=0;
        foreach(var (index,j,tag) in new[]{(1,5,"Dunes"),(5,1,"Market"),(9,7,"Rift"),(16,2,"Crown")})
        {
            var route=roads[index];
            var a=route[j];var b=route[j+1];
            var axis=(b-a).normalized;
            var right=Vector2.Perpendicular(axis);
            var marks=CaravanSurvey(a,b,right,query);
            float local=0,registration=0;
            for(int s=0;s<marks.Length;s++)
            {
                var sample=marks[s];
                var p=Vector2.Lerp(a,b,.27f+.45f*(s/3)/120)+right*((s%3-1)*.816f);
                registration=Max(registration,(p-new Vector2(sample.b,sample.a)).magnitude);
                var d=new Vector2(sample.r-.5f,sample.g-.5f)*10;
                local=Max(local,(d-right*((s%3-1)*.816f)).magnitude);
                samples++;
            }
            worst=Max(worst,local);
            Check(registration<.001f && local<.07f,$"{tag} probe error {registration*1000:F2} mm, lateral {local*1000:F1} mm, centre {marks[181]:F2}");
            var eye=OnPath(Vector2.Lerp(a,b,.26f))+Vector3.up*1.79f;
            var target=OnPath(Vector2.Lerp(a,b,.64f))+Vector3.up*.42f;
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            var ssao=FindOcclusion();
            if(ssao)ssao.SetActive(false);
            var weather=Marches.Atmosphere;
            weather.enabled=false;
            ReadFrame();
            var clear=ReadFrame();
            var repeat=ReadFrame();
            Shader.SetGlobalVector("_CaravanSheet",Vector4.zero);
            var unmarked=ReadFrame();
            Shader.SetGlobalVector("_CaravanSheet",sheet);
            int diff=0,noise=0;
            for(int k=0;k<clear.Length;k++)
            {
                if(Abs(clear[k].r-unmarked[k].r)>7)diff++;
                if(Abs(clear[k].r-repeat[k].r)>3)noise++;
            }
            if(ssao)ssao.SetActive(true);
            weather.enabled=true;
            Check(diff>170 && noise<40,$"{tag} marks {diff} pixels, noise {noise}");
            Capture("Caravan"+tag,tick:false);
            yield return null;
        }
        Destroy(query);
        Check(worst<.07f,$"{samples} lateral samples, largest error {worst*1000:F1} mm");
        // This bearing passes directly over x=720, the border between
        // two independent outer tiles. Hit the furrow on that border.
        var start=roads[1][5];var end=roads[1][6];
        var crossing=Vector2.Lerp(start,end,InverseLerp(start.x,end.x,720));
        var foot=OnPath(crossing);
        var heading=(OnPath(end)-OnPath(start)).normalized;
        var camera=foot-heading*5.4f+Vector3.up*3.78f;
        Marches.GroundView(foot);
        transform.SetPositionAndRotation(camera,Quaternion.LookRotation(foot-camera));
        Capture("CaravanIntact",tick:false);
        props.GroundImpact(foot,4.7f,new(Grimoire.Meteor,SpellDamage.Meteor,2));
        Marches.ApplyCraters();
        Physics.SyncTransforms();
        float depth=foot.y-OnPath(crossing).y;
        float error=0;
        for(int i=-9;i<=9;i++)
        {
            var p=OnPath(crossing+Vector2.right*(.127f*i));
            float gap=99;
            foreach(var hit in Physics.RaycastAll(p+Vector3.up*2,Vector3.down,4))
                if(hit.collider.name=="Mountain ways")gap=Min(gap,Abs(hit.point.y-p.y));
            error=Max(error,gap);
        }
        Capture("CaravanCut",tick:false);
        Check(depth>.71f && error<.008f,$"crater {depth:F2} m across seam, error {error*1000:F2} mm");
        ResetCourt();
        Check(Abs(foot.y-OnPath(crossing).y)<.001f,"restored crossing");
        Debug.Log("Caravan check passed="+ok);
        Application.Quit(ok?0:1);
    }
}
