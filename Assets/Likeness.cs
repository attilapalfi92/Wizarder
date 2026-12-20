using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Only a complete private pack replaces the bundled character. It shares
// the head pivot and all locomotion/casting animation with the stock rig.
internal sealed partial class Likeness
{
    readonly Material skin;
    readonly int lid=Shader.PropertyToID("_Blink");
    readonly int jawFrame=Shader.PropertyToID("_JawFrame");
    float lastBlink;
    readonly SkinnedMeshRenderer filter;
    readonly MeshFilter fibres;
    readonly MeshRenderer whiskers;
    readonly Mesh field,portrait,crop,groom;
    internal Material Skin=>skin;
    internal Material Hair { get; }
    internal void InspectCrop(bool visible)
    {
        if(fibres)fibres.gameObject.SetActive(visible);
    }

    internal static Likeness Mount(Transform joint)
    {
        if(Application.isBatchMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-stockHead")>=0)
            return null;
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
        // Fit all parts as a unit before registering the shoulder attachment.
        joint.localScale=Vector3.one*.901f;
        return new Likeness(joint,field,face,pigment);
    }

    // The nape curves into the base of the skull, then flares into the
    // trapezius. The two oblique ridges start under the ears and converge
    // towards the breastbone. Dimensions are local metres before head scale.
    static Vector3 Neck(float a,float y)
    {
        static float Bump(float x)=>Exp(-x*x);
        float side=Abs(a),front=Cos(a);
        float baseWidth=SmoothStep(0,1,InverseLerp(.018f,-.096f,y));
        float upper=SmoothStep(0,1,InverseLerp(.009f,.084f,y));
        float width=.0553f+.033f*baseWidth+.0039f*upper-.0015f*Bump(36*(y-.007f));
        // The nape starts to turn under the short cut well before
        // reaching the collar. Blend it into the trapezius on both sides.
        float sweep=SmoothStep(0,1,InverseLerp(.052f,-.046f,y));
        float back=-.093f-.027f*baseWidth-.009f*upper-.009f*sweep-.0021f*Bump(31*(y-.034f));
        // Roll forward beneath the beard. The plane from the chin turns
        // into the throat before the larynx, then recedes at the collar.
        float under=SmoothStep(0,1,InverseLerp(-.018f,.034f,y));
        float throat=.0163f+.0018f*Bump((y+.015f)*43)+.005f*baseWidth+.0095f*under;
        float axis=(back+throat)*.5f;
        float band=side-(1.16f+6.79f*y);
        float ridge=.0049f*Bump(band/.273f)-.00236f*Bump((band-.38f)/.262f);
        float groove=.003f*Bump((PI-side)/.24f);
        float larynx=.0044f*Bump(side/.29f)*Bump(61*(y+.023f));
        float hollow=.0026f*Bump(side/.32f)*Bump(62*(y+.055f));
        float r=ridge-groove+larynx-hollow;
        return new(-(width+r)*Sin(a),y,axis+front*((throat-back)*.5f+r));
    }

    static Vector3 NeckNormal(float a,float height)
    {
        var y=Neck(a,height+.0005f)-Neck(a,height-.0005f);
        var arc=Neck(a+.005f,height)-Neck(a-.005f,height);
        // Millimetre-sized differences have a cross product below
        // Vector3.normalized's epsilon in metres.
        return Vector3.Cross(y.normalized,arc.normalized).normalized;
    }

    // The fitted pack has one ring every two centimetres through the
    // bending portion of the throat. Subdivide its separate UV island
    // vertically, before computing muscle shape, normals and bone weights.
    // The face, duplicated seam and original registration stay intact.
    static void RefineNeck(Mesh mesh,ref Vector3[] vertices,ref Vector3[] normals,ref Vector2[] uv)
    {
        const int bands=10,cols=53,steps=4;
        static bool OnNeck(Vector2 q)=>q.x>.5f && q.y<.184f;
        var atlas=uv;
        var section=new List<int>((bands+1)*cols);
        for(int i=0;i<atlas.Length;i++)if(OnNeck(atlas[i]))section.Add(i);
        if(section.Count!=(bands+1)*cols)return;
        section.Sort((i,j)=>atlas[i].y!=atlas[j].y?atlas[i].y.CompareTo(atlas[j].y):
            atlas[i].x.CompareTo(atlas[j].x));
        for(int j=0;j<=bands;j++)
            if(atlas[section[j*cols]].y!=atlas[section[(j+1)*cols-1]].y)return;
        var old=mesh.triangles;
        var indices=new List<int>(old.Length+bands*(steps-1)*(cols-1)*6);
        for(int i=0;i<old.Length;i+=3)
        {
            if(OnNeck(atlas[old[i]]))continue;
            indices.Add(old[i]);indices.Add(old[i+1]);indices.Add(old[i+2]);
        }
        int next=vertices.Length;
        int size=next+bands*(steps-1)*cols;
        System.Array.Resize(ref vertices,size);
        System.Array.Resize(ref normals,size);
        System.Array.Resize(ref uv,size);
        var lower=new int[cols];
        var upperRing=new int[cols];
        for(int row=0;row<=bands*steps;row++)
        {
            for(int x=0;x<cols;x++)
            {
                int k=row/steps*cols+x;
                int lo=section[k];
                if(row%steps==0){upperRing[x]=lo;continue;}
                int hi=section[k+cols];
                float s=row%steps/(float)steps;
                uv[next]=Vector2.Lerp(uv[lo],uv[hi],s);
                vertices[next]=Vector3.Lerp(vertices[lo],vertices[hi],s);
                upperRing[x]=next++;
            }
            if(row!=0)for(int x=0;x<cols-1;x++)
            {
                indices.Add(lower[x]);indices.Add(upperRing[x]);indices.Add(lower[x+1]);
                indices.Add(lower[x+1]);indices.Add(upperRing[x]);indices.Add(upperRing[x+1]);
            }
            (lower,upperRing)=(upperRing,lower);
        }
        mesh.vertices=vertices;
        mesh.uv2=uv;
        mesh.SetTriangles(indices,0,false);
    }

    static Mesh Fit(Mesh source,Transform head,bool fitted)
    {
        // Read-only imported resources are also used in the Archive. Bind a
        // runtime copy once per detail level and never rewrite the source.
        var mesh=fitted?Object.Instantiate(source):WizardArt.StockHead(source);
        var points=mesh.vertices;
        var normals=mesh.normals;
        var uv=mesh.uv2;
        if(fitted)
        {
            var fittedPoints=(Vector3[])points.Clone();
            var axes=(Vector3[])normals.Clone();
            PortraitAnatomy.Face(fittedPoints,axes,uv);
            if(Stitch(mesh,points,fittedPoints,axes,uv))
            {
                mesh.RecalculateBounds();
                mesh.bindposes=new[]{Matrix4x4.identity,head.parent.worldToLocalMatrix*head.localToWorldMatrix};
                return mesh;
            }
            Debug.LogWarning("Portrait has a nonstandard chin chart. Keeping the independent throat.");
            RefineNeck(mesh,ref points,ref normals,ref uv);
        }
        var weights=new BoneWeight[points.Length];
        var pigment=fitted?(Vector3[])points.Clone():null;
        if(fitted)PortraitAnatomy.Face(points,normals,uv);
        for(int i=0;i<points.Length;i++)
        {
            var p=points[i];
            float baseWeight=0;
            if(fitted)
            {
                // Separate UV island in the portrait atlas, shared by both LODs.
                if(uv[i].x>.5f && uv[i].y<.184f)
                {
                    float a=((2048*uv[i].x-1040)/494-1)*PI;
                    pigment[i]=points[i]=Neck(a,p.y);
                    normals[i]=NeckNormal(a,p.y);
                    baseWeight=SmoothStep(0,1,InverseLerp(.052f,-.033f,p.y));
                }
            }
            else if(p.y<.064f)
            {
                // The stock face and neck share topology. Leave the jaw and
                // hairline rigid and restore the taper under the jaw.
                float w=SmoothStep(0,1,InverseLerp(.056f,-.024f,p.y))*
                        SmoothStep(0,1,InverseLerp(.036f,.013f,p.z));
                float a=Atan2(-p.x,p.z+.032f);
                var neck=Neck(a,p.y);
                points[i]=Vector3.Lerp(p,neck,w);
                normals[i]=Vector3.Lerp(normals[i],NeckNormal(a,p.y),w).normalized;
                baseWeight=w;
            }
            weights[i]=new BoneWeight{boneIndex0=0,weight0=1-baseWeight,boneIndex1=1,weight1=baseWeight};
        }
        mesh.vertices=points;
        mesh.normals=normals;
        // The skinner bakes root scale into POSITION. Keep the measured
        // orbital and neck coordinates for the eyelid and pigment shaders.
        if(fitted)mesh.SetUVs(2,pigment);
        mesh.RecalculateBounds();
        mesh.bindposes=new[]{Matrix4x4.identity,head.parent.worldToLocalMatrix*head.localToWorldMatrix};
        mesh.boneWeights=weights;
        return mesh;
    }

    internal static SkinnedMeshRenderer BindHead(GameObject subject,Mesh mesh,Material skin,bool fitted=false)
    {
        var head=subject.transform.parent;
        var renderer=subject.AddComponent<SkinnedMeshRenderer>();
        renderer.sharedMesh=Fit(mesh,head,fitted);
        renderer.sharedMaterial=skin;
        renderer.rootBone=head;
        renderer.bones=new[]{head,head.parent};
        renderer.localBounds=new Bounds(new Vector3(0,.083f,0),Vector3.one*.51f);
        renderer.forceMatrixRecalculationPerRender=true;
        return renderer;
    }

    Likeness(Transform joint,Mesh field,Mesh portrait,Texture2D pigment)
    {
        var subject=new GameObject("Fitted portrait");
        subject.transform.SetParent(joint,false);
        skin=new Material(Resources.Load<Shader>("Likeness"));
        skin.SetTexture("_Pigment",pigment);
        filter=BindHead(subject,field,skin,true);
        this.field=filter.sharedMesh;
        this.portrait=Fit(portrait,joint,true);
        crop=PortraitAnatomy.Hair(Resources.Load<Mesh>("PortraitLocal/Crop"),this.field,false);
        groom=PortraitAnatomy.Hair(Resources.Load<Mesh>("PortraitLocal/Groom"),this.portrait,true);
        if(!crop || !groom)return;
        var hair=new GameObject("Sweep and beard");
        hair.transform.SetParent(joint,false);
        fibres=hair.AddComponent<MeshFilter>();
        fibres.sharedMesh=crop;
        var renderer=hair.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=Hair=new Material(Resources.Load<Shader>("Groom"));
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        // The portrait groom ends at the jaw line. A few shorter strands
        // on its downward-facing return soften the edge against the throat.
        var beard=new GameObject("Chin whiskers");
        beard.transform.SetParent(joint,false);
        beard.AddComponent<MeshFilter>().sharedMesh=WizardArt.Hair(this.portrait,true,true);
        whiskers=beard.AddComponent<MeshRenderer>();
        whiskers.sharedMaterial=Hair;
        whiskers.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        whiskers.enabled=false;
    }

    // Quick close, short rest, slower opening. The archive pauses game
    // time, so only the eyelids advance on real time in a still portrait.
    internal void Blink(float amount)
    {
        if(amount==lastBlink)return;
        skin.SetFloat(lid,amount);
        lastBlink=amount;
    }

    internal static float BlinkWeight(bool near)
    {
        if(!near || Application.isBatchMode)return 0;
        float t=Time.unscaledTime;
        float pulse=Repeat(t+.31f*Sin(t*1.04f),4.12f);
        return SmoothStep(0,1,Min(pulse/.068f,(.212f-pulse)/.122f));
    }

    internal void Detail(bool near,Transform head)
    {
        skin.SetMatrix(jawFrame,head.worldToLocalMatrix);
        Mesh mesh=near?portrait:field;
        if(filter.sharedMesh==mesh)return;
        filter.sharedMesh=mesh;
        if(fibres)fibres.sharedMesh=near?groom:crop;
        if(whiskers)whiskers.enabled=near;
    }
}
