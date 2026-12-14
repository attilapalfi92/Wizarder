using UnityEngine;

// Only a complete private pack replaces the bundled character. It shares
// the head pivot and all locomotion/casting animation with the stock rig.
internal sealed class Likeness
{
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
        var material=new Material(Resources.Load<Shader>("Likeness"));
        material.SetTexture("_Pigment",pigment);
        subject.AddComponent<MeshRenderer>().sharedMaterial=material;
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

    internal void Detail(bool near)
    {
        Mesh mesh=near?portrait:field;
        if(filter.sharedMesh==mesh)return;
        filter.sharedMesh=mesh;
        if(fibres)fibres.sharedMesh=near?groom:crop;
    }
}
