using UnityEngine;

// Small positional voice pool. Footsteps follow the animated stance phase.
internal sealed class WorldAudio
{
    internal enum Cue
    {
        StepSlate,StepGrass,StaffTap,WingAir,StoneBlow,ChoirBell,Throat,Lament,Chitin,
        Splash,Crunch,Rustle,Ice,Sand,
        Scald,Whiteout,Undertow,Firestorm,RedStar,RedStarBurst,Upheaval,UpheavalLand,Concord
    }
    readonly AudioClip[] clips=new AudioClip[(int)Cue.Concord+1];
    readonly AudioSource[] sources=new AudioSource[12];
    // Busy volleys should never displace a telegraph or a footfall.
    readonly AudioSource[] reactions=new AudioSource[8];
    readonly Vector4[] waves=new Vector4[5];
    readonly LandscapeAudio air;
    readonly Trackways prints;
    int wave,stepCount;
    int cursor,chord,foot=-1;
    internal WorldAudio()
    {
        var parent=new GameObject("Marches acoustics");
        air=parent.AddComponent<LandscapeAudio>();
        prints=new Trackways(parent.transform);
        for(int j=0;j<clips.Length;j++)clips[j]=Resources.Load<AudioClip>("Audio/"+(Cue)j);
        void Pool(AudioSource[] pool,float distance)
        {
            for(int j=0;j<pool.Length;j++)
            {
                var v=pool[j]=new GameObject("Voice").AddComponent<AudioSource>();
                v.transform.SetParent(parent.transform);
                v.spatialBlend=1;v.playOnAwake=false;
                v.dopplerLevel=0;v.minDistance=5;v.maxDistance=distance;
                v.rolloffMode=AudioRolloffMode.Linear;
            }
        }
        Pool(sources,44);
        Pool(reactions,76);
    }
    internal void Play(Cue cue,Vector3 at,float gain,float pitch=1)
    {
        if(cue==Cue.Splash)
        {
            waves[wave++%waves.Length]=new(at.x,at.z,Time.time,gain*.84f);
            Shader.SetGlobalVectorArray("_ReedStep",waves);
        }
        else if(cue is Cue.StoneBlow or Cue.StepGrass or Cue.Ice or Cue.Scald or Cue.RedStarBurst or Cue.UpheavalLand)
        {
            // A spell or a blow on the bed of a pool pushes water aside.
            // A single strike may also cause a reaction at the same point.
            float depth=Marches.WaterDepth(at.x,at.z);
            if(depth>.04f && Mathf.Abs(at.y-Marches.Height(at.x,at.z)-depth)<.74f)
            {
                var previous=waves[(wave+waves.Length-1)%waves.Length];
                float x=at.x-previous.x,z=at.z-previous.y;
                if(wave==0 || Time.time-previous.z>.11f || x*x+z*z>.47f)
                    Play(Cue.Splash,at,gain*(cue==Cue.StepGrass?.85f:.61f),.82f);
                if(cue==Cue.StepGrass)return;
            }
        }
        var clip=clips[(int)cue];
        if(!clip)return;
        var voice=cue>=Cue.Scald?reactions[chord++%reactions.Length]:sources[cursor++%sources.Length];
        voice.Stop();voice.transform.position=at;
        voice.clip=clip;voice.volume=gain;voice.pitch=pitch;
        voice.Play();
    }
    internal static Cue Ground(Vector3 position)
    {
        float x=position.x,z=position.z;
        if(z>Marches.North || z>-14 && Mathf.Abs(x)<12)return Cue.StepSlate;
        // Use the surface actually under the foot. A deck above a lake
        // stays dry, and the sound changes after that span collapses.
        if(Physics.Raycast(position+Vector3.up*.414f,Vector3.down,out var floor,.767f,1<<11,
            QueryTriggerInteraction.Ignore) && floor.normal.y>.48f)return Cue.StepSlate;
        float depth=Marches.WaterDepth(x,z);
        if(depth>.025f && position.y<Marches.Height(x,z)+depth+.26f)return Cue.Splash;
        if(x>336 && z>=-1352)return Cue.Sand;
        if((z<-410 || x< -336) && position.y>SnowLevel(x,z))return Cue.Crunch;
        if(!Marches.InCourtlands(x,z))
        {
            if(x< -336 && (z>=-776 || z< -1352 && z> -1640))return Cue.Rustle;
            if(FarSouth.Lake(x,z)<1.21f)return Cue.Sand;
            return Cue.StepGrass;
        }
        if(x>116 && z>-225)return Cue.Rustle;
        if(z>-250 || x>116 || z<-422)return Cue.StepGrass;
        return Mathf.Abs(x)<3?Cue.StepSlate:Cue.Sand;
    }
    // Match the changing snowline used by Snowpack in Marches.hlsl.
    internal static float SnowLevel(float x,float z)
    {
        float outer=Mathf.Max(Mathf.InverseLerp(312,426,Mathf.Abs(x)),Mathf.InverseLerp(694,838,-z));
        return 38+Mathf.SmoothStep(0,1,outer)*(52+9*Mathf.Sin(x*.021f+z*.007f));
    }
    internal void Step(int stance,Vector3 position,bool sprint,Transform shoe=null)
    {
        air.Hear(position);
        if(stance==foot)return;
        foot=stance;
        if(foot<0)return;
        if(shoe)position=shoe.TransformPoint(0,-.101f,.058f);
        Cue surface=Ground(position);
        if(shoe && (surface==Cue.Crunch || surface==Cue.Sand &&
            (Mathf.Abs(position.x)>29 || !Marches.InCourtlands(position.x,position.z))))
            prints.Stamp(position,shoe.forward,surface==Cue.Crunch,stance==1);
        float pitch=(foot==0?.95f:1.04f)+.046f*Mathf.Sin(stepCount++*2.364f);
        Play(surface,position,sprint?.36f:.24f,pitch);
        if(foot==0 && !sprint && surface is Cue.StepSlate or Cue.StepGrass)Play(Cue.StaffTap,position,.11f);
    }
    internal void Reset()
    {
        air.Clear();
        prints.Clear();
        foot=-1;stepCount=wave=0;
        System.Array.Clear(waves,0,waves.Length);
        Shader.SetGlobalVectorArray("_ReedStep",waves);
        foreach(var v in sources)if(v)v.Stop();
        foreach(var v in reactions)if(v)v.Stop();
    }
}
