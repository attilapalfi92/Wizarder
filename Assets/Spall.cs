using UnityEngine;
using static UnityEngine.Mathf;
using Surface=SpellLoad.Material;

// Loose chips show that even a weak hit is wearing the block down. One
// emitter for every surface. Larger pieces use the actual cut mesh.
internal sealed partial class Spall
{
    readonly ParticleSystem dust;
    FallenLeaves leaves;
    float sounded=-1;
    int serial,lastFrame,bursts,boughs;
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
        if(lastFrame!=Time.frameCount){lastFrame=Time.frameCount;bursts=boughs=0;}
        if(bursts++>=10)return;
        bool iron=surface==Surface.Iron;
        Color colour=surface switch {
            Surface.Leaves=>new(.21f,.28f,.06f), Surface.Glass=>new(.61f,.73f,.8f),
            Surface.Wood=>new(.36f,.205f,.081f), Surface.Iron=>new(2.15f,.75f,.13f),
            Surface.Ice=>new(.376f,.753f,.976f),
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
            Surface.Iron=>WorldAudio.Cue.StaffTap, Surface.Glass or Surface.Ice=>WorldAudio.Cue.Ice,
            _=>WorldAudio.Cue.StepSlate
        };
        audio.Play(cue,point,.25f*amount,Clamp(1.36f-.38f*amount,.68f,1.34f));
    }
    // Local splinters signal an off-axis hit, away from the failing
    // trunk. Tumble the leaves independently of the heavier splinters.
    internal void Twigs(Vector3 point,Vector3 forward,bool leafy,float energy)
    {
        if(boughs++>=3)return;
        float force=Clamp(Sqrt(energy*.013f),.52f,1.42f);
        int count=5+RoundToInt(6*force);
        for(int i=0;i<count;i++)
        {
            float a=++serial%997;
            float q=.64f+.35f*Sin(a*1.83f);
            bool leaf=leafy && i%3!=0;
            var spread=new Vector3(Cos(a*2.4f),.48f+Sin(a*4.89f),Sin(a*2.4f));
            var color=leaf?new Color(.36f,.425f,.112f):new Color(.269f,.141f,.077f);
            color*=q+.32f;color.a=.97f;
            float width=leaf?.086f*q:.017f+.022f*q;
            var speed=(spread+forward*.54f)*((1.72f+2.23f*q)*force);
            if(leaf)
            {
                (leaves??=new FallenLeaves()).Emit(point+spread*.084f,speed,width,color,1.51f+q,a);
                continue;
            }
            dust.Emit(new ParticleSystem.EmitParams{
                position=point+spread*.084f,
                velocity=speed,
                startColor=color,startLifetime=.54f+.42f*q,rotation=a*137,
                startSize3D=new Vector3(.153f+.29f*q,width,width)
            },1);
        }
    }
    internal void Clear()
    {
        dust.Clear();vapour?.Clear();leaves?.Clear();sounded=-1;bursts=boughs=0;
    }

    // A spray keeps some sideways speed when it parts from a turning
    // limb. Hot leaves rise briefly then curl into dark falling flecks.
    internal void Shed(Vector3 point,Vector3 velocity,float size,bool burning)
    {
        float speed=Sqrt(size);
        for(int i=0;i<11;i++)
        {
            float seed=++serial%997;
            float q=.63f+.36f*Sin(seed*1.62f);
            var side=new Vector3(Cos(seed*2.4f),.45f+Sin(seed*4.82f),Sin(seed*2.4f));
            float width=(.064f+.082f*q)*Min(size,1.49f);
            var motion=velocity*(.12f+.23f*q)+side*((1.1f+q*2.67f)*speed)+
                Vector3.up*(burning?2.11f*speed:0);
            var tint=burning?new Color(q,0,1,1):
                new Color(.58f+q*.42f,.119f+q*.48f,.026f+.03f*q,1);
            (leaves??=new FallenLeaves()).Emit(point+side*(1.27f*size*q),motion,
                width,tint,(1.27f+q*1.26f)*speed,seed);
        }
    }
}
