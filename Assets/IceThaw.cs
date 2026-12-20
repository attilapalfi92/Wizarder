using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Structures
{
    // Only the ice actually liberated by the hit can flash off. An
    // enormous serac still sheds heavy blocks even from a fire spell.
    bool Thaw(Section section,Mesh fragment,Vector3 point,Vector3 wave)
    {
        var t=section.obj.transform;
        var size=Vector3.Scale(t.lossyScale,fragment.bounds.size);
        if(Min(size.x,Min(size.y,size.z))>1.49f || size.sqrMagnitude>69)return false;
        owner.Vent(t,fragment.bounds,point,wave);
        return true;
    }
}

internal sealed partial class Breakables
{
    internal void Vent(Transform local,Bounds ice,Vector3 point,Vector3 wave)=>
        (spall??=new Spall()).Vent(local,ice,point,wave);
}

internal sealed partial class Spall
{
    ParticleSystem vapour;
    static ParticleSystem MakeSteam()
    {
        var p=new GameObject("Vapour and sleet").AddComponent<ParticleSystem>();
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=p.main;
        main.maxParticles=144;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emitter=p.emission;emitter.enabled=false;
        var shape=p.shape;shape.enabled=false;
        var spin=p.rotationOverLifetime;
        spin.enabled=true;
        spin.z=.82f;
        var spread=p.sizeOverLifetime;
        spread.enabled=true;
        spread.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.33f,1,1));
        var fade=p.colorOverLifetime;
        fade.enabled=true;
        var tint=new Gradient();
        tint.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new(.69f,.81f,.94f),1)},
            new[]{new GradientAlphaKey(.1f,0),new GradientAlphaKey(.92f,.12f),new GradientAlphaKey(.56f,.43f),
                new GradientAlphaKey(0,1)});
        fade.color=tint;
        const int size=48;
        var texture=new Texture2D(size,size,TextureFormat.R8,true,true){wrapMode=TextureWrapMode.Clamp};
        var samples=new byte[size*size];
        for(int j=0;j<size;j++)
        for(int i=0;i<size;i++)
        {
            float x=(i+.5f)*2/size-1,y=(j+.5f)*2/size-1;
            float billow=PerlinNoise(5.76f+2.47f*x,3.1f+2.84f*y);
            float curl=PerlinNoise(8.2f-6.33f*y,7.1f+6.87f*x);
            float r=Clamp01(1-x*x-y*y);
            samples[i+j*size]=(byte)(255*Clamp01((.19f+billow*.91f+.22f*curl)*r*r));
        }
        texture.SetPixelData(samples,0);texture.Apply(true,true);
        var renderer=p.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=new Material(Resources.Load<Shader>("StoneDust")){mainTexture=texture};
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        p.Play();
        return p;
    }

    // Steam stays aloft briefly. The colder fringe spits flakes with the
    // same gravity as the chips on the rest of the glacier.
    internal void Vent(Transform local,Bounds ice,Vector3 point,Vector3 wave)
    {
        if(!vapour)vapour=MakeSteam();
        float span=Vector3.Scale(ice.size,local.lossyScale).magnitude;
        float scale=Clamp(span*.38f,.32f,1.48f);
        int count=Clamp(CeilToInt(span*7.63f),12,51);
        float push=Min(wave.magnitude*.114f,1.34f);
        var drift=wave.normalized*push;
        for(int j=0;j<count;j++)
        {
            float k=++serial%991;
            float q=.5f+.46f*Sin(k*1.7364f);
            var axis=new Vector3(Cos(k*2.398f),Sin(1.479f*k),Sin(k*2.398f));
            var pos=local.TransformPoint(ice.center+Vector3.Scale(axis,ice.extents)*.92f);
            var from=Vector3.Lerp(pos,point,.12f+.37f*q);
            var outward=axis+Vector3.up*.49f;
            vapour.Emit(new ParticleSystem.EmitParams{
                position=from,velocity=outward*(.73f+q)+drift*.56f+Vector3.up*.59f,
                rotation=137*k,startSize=scale*(.96f+1.31f*q),
                startColor=new Color(.78f,.901f,1,.27f+.21f*q),startLifetime=.69f+.76f*q
            },1);
            float grain=(.029f+.045f*q)*scale;
            dust.Emit(new ParticleSystem.EmitParams{
                position=from,velocity=outward*(1.71f+q)+drift,
                startColor=new Color(.56f,.86f,1f,.81f),startLifetime=.36f+.39f*q,
                rotation=137*k,startSize3D=new Vector3(grain*2.13f,grain,grain)
            },1);
        }
    }
}
