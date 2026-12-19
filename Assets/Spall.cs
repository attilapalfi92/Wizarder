using UnityEngine;
using static UnityEngine.Mathf;
using Surface=SpellLoad.Material;

// Loose chips show that even a weak hit is wearing the block down. One
// emitter for every surface. Larger pieces use the actual cut mesh.
internal sealed class Spall
{
    readonly ParticleSystem dust;
    float sounded=-1;
    int serial,lastFrame,bursts;
    internal Spall()
    {
        dust=new GameObject("Chips and splinters").AddComponent<ParticleSystem>();
        dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=dust.main;
        main.maxParticles=236;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.gravityModifier=1.12f;
        main.startSize3D=true;
        var emission=dust.emission;emission.enabled=false;
        var shape=dust.shape;shape.enabled=false;
        var spin=dust.rotationOverLifetime;
        spin.enabled=true;
        spin.z=9;
        var fade=dust.colorOverLifetime;
        fade.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.gray,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.62f),new GradientAlphaKey(0,1)});
        fade.color=gradient;
        var brush=new Texture2D(16,16,TextureFormat.R8,true,true){wrapMode=TextureWrapMode.Clamp};
        var pixels=new byte[256];
        for(int i=0;i<256;i++)
        {
            float x=(i%16-7.5f)/8,y=(i/16-7.5f)/8;
            float edge=Max(Abs(y+x*.38f),Max(x-y*.12f,-x+y*.49f));
            pixels[i]=(byte)(255*Clamp01((.92f-edge-.09f*Sin(i*5.8f))*8));
        }
        brush.SetPixelData(pixels,0);brush.Apply(true,true);
        var renderer=dust.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=new Material(Resources.Load<Shader>("StoneDust")){mainTexture=brush};
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        dust.Play();
    }

    internal void Emit(Vector3 point,Vector3 forward,Surface surface,float energy,WorldAudio audio)
    {
        if(lastFrame!=Time.frameCount){lastFrame=Time.frameCount;bursts=0;}
        if(bursts++>=10)return;
        bool iron=surface==Surface.Iron;
        Color colour=surface switch {
            Surface.Leaves=>new(.21f,.28f,.06f), Surface.Glass=>new(.61f,.73f,.8f),
            Surface.Wood=>new(.36f,.205f,.081f), Surface.Iron=>new(2.15f,.75f,.13f),
            Surface.Rock=>new(.22f,.21f,.186f), _=>new(.31f,.275f,.24f)
        };
        float amount=Clamp(Sqrt(energy*.01f),.31f,1.64f);
        float length=surface is Surface.Wood or Surface.Leaves?2.42f:iron?3:1.26f;
        int n=3+RoundToInt(11*amount);
        for(int i=0;i<n;i++)
        {
            float k=++serial%991;
            float q=.67f+.32f*Sin(k*1.37f);
            var dir=new Vector3(Cos(k*2.4f),.58f+.57f*Sin(k*4.47f),Sin(k*2.4f));
            float width=(iron?.017f:.038f)*q;
            var tint=colour*(q*1.27f);tint.a=.94f;
            dust.Emit(new ParticleSystem.EmitParams{
                position=point-forward*.05f+dir*.077f,
                velocity=(dir-forward*.75f)*((1.43f+1.27f*q)*amount),
                startColor=tint,startLifetime=(iron?.28f:.53f)+q*.163f,
                rotation=k*137,startSize3D=new Vector3(width*length,width,width)
            },1);
        }
        if(audio==null || Time.time-sounded<.085f)return;
        sounded=Time.time;
        var cue=surface switch {
            Surface.Wood=>WorldAudio.Cue.Crunch, Surface.Leaves=>WorldAudio.Cue.Rustle,
            Surface.Iron=>WorldAudio.Cue.StaffTap, Surface.Glass=>WorldAudio.Cue.Ice,
            _=>WorldAudio.Cue.StepSlate
        };
        audio.Play(cue,point,.25f*amount,Clamp(1.36f-.38f*amount,.68f,1.34f));
    }
    internal void Clear()
    {
        dust.Clear();sounded=-1;
    }
}
