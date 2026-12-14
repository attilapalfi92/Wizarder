using UnityEngine;

// Only a complete private pack replaces the bundled character. It shares
// the head pivot and all locomotion/casting animation with the stock rig.
internal sealed class Likeness
{
    readonly Material skin;
    readonly int lid=Shader.PropertyToID("_Blink");
    float lastBlink;
    readonly MeshFilter filter,fibres;
    readonly Mesh field,portrait,crop,groom;

    internal static Likeness Mount(Transform joint)
    {
        const string folder="PortraitLocal/";
        var face=Resources.Load<Mesh>(folder+"Sitting");
        if(!face)return null;
        var field=Resources.Load<Mesh>(folder+"Field");
        var pigment=Resources.Load<Texture2D>(folder+"Pigment");
        if(!field || !pigment)
        {
            Debug.LogWarning("Incomplete portrait pack, using the default wizard.");
            return null;
        }
        return new Likeness(joint,field,face,pigment);
    }

    Likeness(Transform joint,Mesh field,Mesh portrait,Texture2D pigment)
    {
        this.field=field;
        this.portrait=portrait;
        var subject=new GameObject("Fitted portrait");
        subject.transform.SetParent(joint,false);
        filter=subject.AddComponent<MeshFilter>();
        filter.sharedMesh=field;
        skin=new Material(Resources.Load<Shader>("Likeness"));
        skin.SetTexture("_Pigment",pigment);
        subject.AddComponent<MeshRenderer>().sharedMaterial=skin;
        crop=Resources.Load<Mesh>("PortraitLocal/Crop");
        groom=Resources.Load<Mesh>("PortraitLocal/Groom");
        if(!crop || !groom)return;
        var hair=new GameObject("Sweep and beard");
        hair.transform.SetParent(joint,false);
        fibres=hair.AddComponent<MeshFilter>();
        fibres.sharedMesh=crop;
        var renderer=hair.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=new Material(Resources.Load<Shader>("Groom"));
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Quick close, short rest, slower opening. The archive pauses game
    // time, so only the eyelids advance on real time in a still portrait.
    internal void Blink(float amount)
    {
        if(amount==lastBlink)return;
        skin.SetFloat(lid,amount);
        lastBlink=amount;
    }

    internal void Detail(bool near)
    {
        if(near && !Application.isBatchMode)
        {
            float t=Time.unscaledTime;
            float pulse=Mathf.Repeat(t+.31f*Mathf.Sin(t*1.04f),4.12f);
            Blink(Mathf.SmoothStep(0,1,Mathf.Min(pulse/.068f,(.212f-pulse)/.122f)));
        }
        else Blink(0);
        Mesh mesh=near?portrait:field;
        if(filter.sharedMesh==mesh)return;
        filter.sharedMesh=mesh;
        if(fibres)fibres.sharedMesh=near?groom:crop;
    }
}
