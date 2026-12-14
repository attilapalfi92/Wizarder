using UnityEngine;

// A single bounded emitter and three positional voices for a whole cascade.
internal sealed class MasonryImpact
{
    readonly ParticleSystem dust;
    readonly AudioSource[] voices=new AudioSource[3];
    int next;
    float last=-10;
    internal bool Ready=>voices[0].clip && dust.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.isSupported;

    internal MasonryImpact()
    {
        var root=new GameObject("Masonry impacts");
        var clip=Resources.Load<AudioClip>("Audio/TowerCollapse");
        for(int i=0;i<voices.Length;i++)
        {
            var voice=voices[i]=new GameObject("Stone fall").AddComponent<AudioSource>();
            voice.transform.SetParent(root.transform);
            voice.playOnAwake=false;
            voice.clip=clip;
            voice.spatialBlend=1;
            voice.dopplerLevel=0;
            voice.minDistance=14;
            voice.maxDistance=85;
        }
        dust=root.AddComponent<ParticleSystem>();
        dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=dust.main;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=144;
        main.gravityModifier=.055f;
        var emission=dust.emission;
        emission.enabled=false;
        var shape=dust.shape;
        shape.enabled=false;
        var size=dust.sizeOverLifetime;
        size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.22f,1,1));
        var fade=dust.colorOverLifetime;
        fade.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.gray,1)},
            new[]{new GradientAlphaKey(.72f,0),new GradientAlphaKey(.53f,.33f),new GradientAlphaKey(0,1)});
        fade.color=gradient;
        var render=dust.GetComponent<ParticleSystemRenderer>();
        render.sharedMaterial=new Material(Resources.Load<Shader>("StoneDust")){mainTexture=Mask()};
        render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        dust.Play();
    }

    static Texture2D Mask()
    {
        // Bake the billowing edges once. Each pixel needs one texture fetch.
        var tex=new Texture2D(64,64,TextureFormat.R8,true,true){wrapMode=TextureWrapMode.Clamp};
        var pixels=new byte[64*64];
        for(int i=0;i<pixels.Length;i++)
        {
            float x=(i%64+.5f)/32-1,y=(i/64+.5f)/32-1;
            float cloud=Mathf.PerlinNoise(7+x*3,3+y*3)*.65f+Mathf.PerlinNoise(12+x*9,6+y*9)*.35f;
            float weight=Mathf.Clamp01(1-x*x-y*y);
            pixels[i]=(byte)(255*Mathf.Clamp01((cloud*1.7f-.15f)*weight*weight));
        }
        tex.SetPixelData(pixels,0);
        tex.Apply(true,true);
        return tex;
    }

    internal void Burst(Vector3 at,Vector3 motion,float kg)
    {
        float strength=Mathf.Clamp01(Mathf.Sqrt(kg/110000));
        if(Time.time-last>.31f)
        {
            var voice=voices[next++%voices.Length];
            voice.transform.position=at;
            voice.pitch=1.11f-strength*.32f;
            voice.volume=.28f+.39f*strength;
            voice.Play();
            last=Time.time;
        }
        var saved=Random.state;
        for(int i=0;i<20+24*strength;i++)
        {
            var side=Random.insideUnitSphere;
            float tint=Random.Range(.16f,.31f);
            dust.Emit(new ParticleSystem.EmitParams{
                position=at+side*1.7f,
                velocity=side*Random.Range(1.1f,3.1f)+Vector3.up*.65f+Vector3.ClampMagnitude(motion*.24f,2.2f),
                rotation=Random.value*360,
                startColor=new Color(tint,tint*.91f,tint*.80f,.58f),
                startLifetime=Random.Range(1.05f,2.4f),
                startSize=Random.Range(2.3f,4.2f)*(1+strength*.52f)
            },1);
        }
        Random.state=saved;
    }

    // Offline physics checks advance several seconds in one rendered frame.
    internal void Simulate(float elapsed)=>dust.Simulate(elapsed,false,false,false);

    internal void Reset()
    {
        last=-10;
        dust.Clear();
        foreach(var voice in voices)voice.Stop();
    }
}
