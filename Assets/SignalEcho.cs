using UnityEngine;
using static UnityEngine.Mathf;

// The hanging lantern and the glass above it answer a cast in the vault.
// Listen after the spell lights have moved. Keeping this component on the
// roof ties both the echo and its light to the chamber's physical supports.
[DefaultExecutionOrder(50)]
internal sealed class SignalEcho : MonoBehaviour
{
    static readonly int[] sources={
        Shader.PropertyToID("_OrraCast"),Shader.PropertyToID("_TempestCast"),
        Shader.PropertyToID("_AbyssCast"),Shader.PropertyToID("_StellarCast"),
        Shader.PropertyToID("_Element"),Shader.PropertyToID("_Ember")
    };
    static readonly int[] colours={
        Shader.PropertyToID("_OrraTint"),Shader.PropertyToID("_TempestTint"),
        Shader.PropertyToID("_AbyssTint"),Shader.PropertyToID("_StellarTint"),
        Shader.PropertyToID("_Hue")
    };
    Transform eye;
    AudioSource sound;
    Vector3 origin,tint;
    int channel,steady;
    Vector4 remembered;
    float strength,delay;
    internal float Strength=>strength;
    internal bool AtBell(Vector3 local)=>(local-Vector3.up*7.32f).sqrMagnitude<.1f;

    internal void Mount(Transform viewer,bool east)
    {
        eye=viewer;
        origin=transform.position;
        channel=Shader.PropertyToID(east?"_EastChime":"_WestChime");
        steady=Shader.PropertyToID(east?"_EastLamp":"_WestLamp");
        Shader.SetGlobalVector(east?"_EastStation":"_WestStation",origin);
        var bell=new GameObject("Vault bell").transform;
        bell.SetParent(transform,false);
        bell.localPosition=Vector3.up*6.57f;
        sound=bell.gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        sound.loop=false;
        sound.spatialBlend=1;
        sound.priority=184;
        sound.dopplerLevel=0;
        sound.rolloffMode=AudioRolloffMode.Linear;
        sound.minDistance=8;
        sound.maxDistance=43;
        sound.volume=.154f;
        sound.clip=Resources.Load<AudioClip>("Audio/ChoirBell");
        sound.pitch=east?1.61f:1.27f;
        Clear();
    }
    void OnEnable(){if(sound)Shader.SetGlobalVector(steady,remembered);}
    void OnDisable()
    {
        if(!sound)return;
        Clear();
        Shader.SetGlobalVector(steady,Vector4.zero);
    }
    internal void Attune(int school)
    {
        remembered=school switch {
            Studies.Water=>new(.065f,.59f,1,1),Studies.Fire=>new(1,.154f,.028f,1),
            Studies.Wind=>new(.11f,1,.53f,1),Studies.Gravity=>new(.57f,.19f,1,1),
            _=>Vector4.zero
        };
        if(isActiveAndEnabled)Shader.SetGlobalVector(steady,remembered);
    }
    internal void Clear()
    {
        strength=delay=0;
        sound.Stop();
        Shader.SetGlobalVector(channel,Vector4.zero);
    }
    void LateUpdate()
    {
        if(!eye || (eye.position-origin).sqrMagnitude>124*124)
        {
            if(strength>0 || delay>0)Clear();
            return;
        }
        if(Time.timeScale==0)return;
        float best=.16f;
        int source=-1;
        for(int i=0;i<sources.Length;i++)
        {
            var lamp=Shader.GetGlobalVector(sources[i]);
            if(lamp.w<=best)continue;
            float x=lamp.x-origin.x,z=lamp.z-origin.z;
            float power=lamp.w*Clamp01(1-(x*x+z*z)/136);
            if(power>best){best=power;source=i;}
        }
        float dt=Time.deltaTime;
        delay=Max(0,delay-dt);
        if(source>=0)
        {
            Vector3 hue=source<colours.Length?(Vector3)Shader.GetGlobalVector(colours[source]):new(1,.123f,.018f);
            hue/=Max(.1f,Max(hue.x,Max(hue.y,hue.z)));
            if(delay==0 && strength<.61f)
            {
                if(sound.clip)sound.Play();
                delay=3.58f;
            }
            tint=strength==0?hue:Vector3.Lerp(tint,hue,1-Exp(-dt*17));
            strength=Max(strength,Clamp01(.29f+best*.33f));
        }
        else if(strength>0)strength=Max(0,strength-.253f*dt);
        else return;
        Shader.SetGlobalVector(channel,new Vector4(tint.x,tint.y,tint.z,strength));
    }
}
