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
    int probe;
    bool covered;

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
        probe=0;covered=false;
        foreach(var bed in beds){bed.volume=0;bed.Stop();}
    }
    static float Blend(float lo,float hi,float value)=>SmoothStep(0,1,InverseLerp(lo,hi,value));

    // Each channel fades over the actual approach to the next biome. A
    // dry high plateau and the glacial slopes opposite it share elevation
    // but have different wind, cover and shoreline.
    internal static Vector4 Beds(Vector3 at)
    {
        float x=at.x,z=at.z,d=-z;
        float east=Blend(312,426,x)*(1-Blend(1320,1458,d));
        float west=Blend(312,417,-x);
        float fen=Blend(107,169,-x)*(1-Blend(267,330,-x))*
            Blend(17,83,d)*(1-Blend(181,251,d));
        float pool=east*Blend(1.731f,.84f,Eastreach.ShoreDistance(x,z));
        float lake=Blend(1.51f,1.01f,FarSouth.Lake(x,z));
        float shore=Max(fen,Max(pool,lake));
        float basin=Blend(227,311,d)*(1-Blend(368,448,d))*
            (1-Blend(68,153,x))*(1-west);
        float sand=Max(basin,east)*(1-.81f*shore);
        float wood=west*(1-Blend(502,804,d));
        float fir=Blend(37,128,x)*(1-Blend(206,336,d))*(1-east);
        float orchard=west*Blend(1320,1433,d)*(1-Blend(1557,1701,d));
        float trees=Max(Max(fir,wood),Max(orchard,.59f*pool));
        float summit=Blend(-17,12,at.y-WorldAudio.SnowLevel(x,z));
        float mountain=Blend(335,544,d)*(.48f+.52f*summit)*(1-east);
        float air=(.033f+.091f*mountain)*(1-.78f*shore)*(1-.78f*sand)*(1-.41f*trees);
        return new(air,.071f*trees,.133f*shore,.092f*sand);
    }

    void LateUpdate()
    {
        if(heard<0)return;
        bool live=heard==Time.frameCount && Time.timeScale>0;
        float outside=live?InverseLerp(-9,-28,listener.z):0;
        if(live && Time.frameCount>=probe)
        {
            probe=Time.frameCount+13;
            // The ice roof reaches higher than an ordinary ceiling.
            float span=BlueFault.Inside(listener.x,listener.z)?31:14;
            covered=Physics.Raycast(listener+Vector3.up*1.683f,Vector3.up,span,1<<11,
                QueryTriggerInteraction.Ignore);
        }
        var level=live?Beds(listener):Vector4.zero;
        for(int i=0;i<4;i++)Mix(i,level[i]*(covered?.329f:1));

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
