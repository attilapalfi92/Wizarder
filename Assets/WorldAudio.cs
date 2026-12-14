using UnityEngine;

// Small positional voice pool. Footsteps follow the animated stance phase.
internal sealed class WorldAudio
{
    internal enum Cue { StepSlate,StepGrass,StaffTap,WingAir,StoneBlow,ChoirBell,Throat,Lament,Chitin }
    readonly AudioClip[] clips=new AudioClip[9];
    readonly AudioSource[] sources=new AudioSource[12];
    int cursor,foot=-1;
    internal WorldAudio()
    {
        var parent=new GameObject("Marches acoustics");
        for(int j=0;j<clips.Length;j++)clips[j]=Resources.Load<AudioClip>("Audio/"+(Cue)j);
        for(int j=0;j<sources.Length;j++)
        {
            var v=sources[j]=new GameObject("Voice").AddComponent<AudioSource>();
            v.transform.SetParent(parent.transform);
            v.spatialBlend=1;v.playOnAwake=false;
            v.dopplerLevel=0;v.minDistance=5;v.maxDistance=44;
            v.rolloffMode=AudioRolloffMode.Linear;
        }
    }
    internal void Play(Cue cue,Vector3 at,float gain,float pitch=1)
    {
        var clip=clips[(int)cue];
        if(!clip)return;
        var voice=sources[cursor++%sources.Length];
        voice.Stop();voice.transform.position=at;
        voice.clip=clip;voice.volume=gain;voice.pitch=pitch;
        voice.Play();
    }
    internal void Step(int stance,Vector3 position,bool sprint)
    {
        if(stance==foot)return;
        foot=stance;
        if(foot<0)return;
        Play(position.z< -14 && position.z> -250?Cue.StepGrass:Cue.StepSlate,position,
            sprint?.36f:.24f,foot==0?.95f:1.04f);
        if(foot==0 && !sprint)Play(Cue.StaffTap,position,.11f);
    }
    internal void Reset()
    {
        foot=-1;
        foreach(var v in sources)if(v)v.Stop();
    }
}
