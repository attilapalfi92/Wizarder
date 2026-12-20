using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;

// The tongue and bronze shell have independent pivots. They can be
// targeted mid-swing in the pass or on the smaller working model.
internal sealed class SnowbellChime : MonoBehaviour
{
    internal Part shell,tongue;
    readonly Rigidbody[] body=new Rigidbody[2];
    Vector3 axis;
    Quaternion rest;
    float scale,phase,amplitude,pitch,refractory;
    WorldAudio sound;
    bool model,unscaled;
    internal int Notes{get;private set;}
    internal float Angle{get;private set;}
    internal bool Intact=>!shell.Broken && !tongue.Broken &&
        shell.obj.activeInHierarchy && tongue.obj.activeInHierarchy;

    internal static SnowbellChime Mount(Part dome,Part hammer,bool model=false)
    {
        Rigidbody Swing(Part piece)
        {
            piece.obj.SetActive(false);
            var b=piece.obj.AddComponent<Rigidbody>();
            b.isKinematic=true;
            b.useGravity=false;
            piece.obj.SetActive(true);
            return b;
        }
        var bell=dome.obj.AddComponent<SnowbellChime>();
        bell.enabled=false;
        bell.shell=dome;
        bell.tongue=hammer;
        bell.rest=dome.obj.transform.rotation;
        bell.scale=dome.obj.transform.lossyScale.x;
        bell.axis=dome.obj.transform.position;
        bell.model=model;
        bell.body[0]=Swing(dome);
        bell.body[1]=Swing(hammer);
        return bell;
    }
    internal static SnowbellChime Copy(Dictionary<Part,Part> map)
    {
        if(map==null)return null;
        Part dome=null,hammer=null;
        foreach(var copy in map.Values)
        {
            if(copy.obj.name==HighPass.Bell)dome=copy;
            if(copy.obj.name==HighPass.Clapper)hammer=copy;
        }
        return dome!=null && hammer!=null?Mount(dome,hammer,true):null;
    }
    void Note(float weight)
    {
        Notes++;
        var source=axis+Vector3.up*scale;
        sound.Play(WorldAudio.Cue.ChoirBell,source,weight,pitch);
        sound.Play(WorldAudio.Cue.ChoirBell,source,.31f*weight,pitch*1.498f);
    }
    internal bool Toll(WorldAudio audio,float strength,bool resting)
    {
        if(audio==null || !Intact || !resting && Time.unscaledTime<refractory)return false;
        sound=audio;
        unscaled=resting;
        pitch=model?1.63f:.756f;
        amplitude=Clamp(.14f+.14f*strength,.14f,.313f);
        refractory=Time.unscaledTime+.31f;
        phase=0;
        enabled=true;
        Note(Clamp(.54f*strength,.29f,.88f));
        return true;
    }
    internal void Hit(Part struck,WorldAudio audio,SpellLoad load)
    {
        if(struck==shell || struck==tongue)Toll(audio,load.Push,false);
    }
    void Pose(int i,float pivot,float tilt)
    {
        Vector3 d=Vector3.up*(pivot*scale);
        Quaternion q=rest*Quaternion.AngleAxis(tilt*Rad2Deg,Vector3.right);
        if(!body[i].gameObject.activeInHierarchy)
        {
            body[i].transform.SetPositionAndRotation(axis+d-q*d,q);
            return;
        }
        body[i].rotation=q;
        body[i].position=axis+d-q*d;
    }
    internal void Still()
    {
        enabled=false;
        Angle=refractory=0;
        Pose(0,1.866f,0);
        Pose(1,1.471f,0);
    }
    void Update()
    {
        if(!Intact){Still();return;}
        float before=phase;
        phase+=(unscaled?Time.unscaledDeltaTime:Time.deltaTime)*Sqrt(9.81f/(scale*1.18f));
        float swing=amplitude*Exp(-.341f*phase);
        if(swing<.002f){Still();return;}
        Angle=Sin(phase)*swing;
        float relative=Clamp(-Sin(phase*1.41f)*swing*1.43f,-.308f,.308f);
        Pose(0,1.866f,Angle);
        Pose(1,1.471f,Angle+relative);
        // Only a firm stroke carries the clapper to the opposite lip.
        if(before<PI && phase>=PI && amplitude>.238f)Note(.26f);
    }
}
