using UnityEngine;
using static UnityEngine.Mathf;

// Maintain quiet, overlapping locations behind the positional encounter cues.
// The game stops submitting positions in the book, in the Archive and on death.
// Fade those transitions in real time, even when the simulation is paused.
internal sealed class LandscapeAudio : MonoBehaviour
{
    readonly AudioSource[] beds=new AudioSource[4];
    Vector3 listener;
    int heard=-1;

    void Awake()
    {
        string[] names={"Cirque","Boughs","Pond","Scour"};
        for(int i=0;i<names.Length;i++)
        {
            var a=beds[i]=gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;
            a.clip=Resources.Load<AudioClip>("Audio/"+names[i]);
            a.spatialBlend=0;
            a.loop=true;
            a.volume=0;
            a.priority=211;
        }
    }

    internal void Hear(Vector3 at)
    {
        listener=at;
        heard=Time.frameCount;
    }
    internal void Clear()
    {
        heard=-1;
        foreach(var bed in beds){bed.volume=0;bed.Stop();}
    }
    void LateUpdate()
    {
        if(heard<0)return;
        float x=listener.x,z=listener.z;
        bool live=heard==Time.frameCount && Time.timeScale>0;
        float outside=live?InverseLerp(-9,-28,z):0;
        float mountain=Max(InverseLerp(-364,-467,z),InverseLerp(91,156,x)*InverseLerp(-224,-343,z));
        float marsh=InverseLerp(-92,-167,x)*InverseLerp(-248,-177,z);
        float sand=InverseLerp(-238,-291,z)*(1-mountain);
        float trees=InverseLerp(29,135,x)*InverseLerp(-312,-201,z);
        float air=.033f+.091f*mountain;
        Mix(0,air*(1-.82f*marsh)*(1-.85f*sand));
        Mix(1,.071f*trees);
        Mix(2,.133f*marsh);
        Mix(3,.092f*sand);

        void Mix(int index,float target)
        {
            var bed=beds[index];
            if(!bed.clip)return;
            float actual=MoveTowards(bed.volume,target*outside,Time.unscaledDeltaTime*(live?.047f:.39f));
            if(actual==0)
            {
                if(bed.isPlaying)bed.Stop();
                bed.volume=0;
                return;
            }
            if(!bed.isPlaying)
            {
                bed.time=Repeat(Time.time,bed.clip.length);
                bed.Play();
            }
            bed.volume=actual;
        }
    }
}
