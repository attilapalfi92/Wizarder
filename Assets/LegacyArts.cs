using UnityEngine;
using static UnityEngine.Mathf;
using static HuntingArt.Form;

// Keep geometry and timing common to the rendered warning, the impact
// and its damage test. Sweep the interval even at a low frame rate.
internal partial struct HuntingArt
{
    internal bool Signature=>form is Refrain or Whirlpool or Arpeggio or Glassburst or Growth or Scales or Blackfeather;
    internal Vector3 Across=>Vector3.Cross(Vector3.up,heading);
    internal int Bells=>harder?7:5;
    internal float BellRadius=>harder?1.98f:1.74f;
    internal Vector3 Bell(int i)
    {
        if(i==0)return aim;
        float turn=(i-1)*360f/(Bells-1);
        return aim+Quaternion.AngleAxis(turn,Vector3.up)*heading*(harder?4.13f:3.97f);
    }
    internal float Toll(int i)=>i==0?.245f:Mathf.Lerp(.426f,.766f,(i-1f)/(Bells-2));
    internal int Strings=>harder?9:7;
    internal float Pitch=>harder?2.21f:2.78f;
    internal float StringWidth=>harder?.76f:.655f;
    internal float Pluck(int i)=>Lerp(.204f,.789f,i/(Strings-1f));
    internal Vector3 StringAt(int i)=>aim+Across*((i-Strings/2)*Pitch);
    internal float FloodRadius=>harder?8.96f:7.18f;
    internal float Flood(float t)=>FloodRadius*(1-InverseLerp(.156f,.851f,t));
    internal float GapAngle=>harder?25:38;
    internal Vector3 Breakwater(float t)=>Quaternion.AngleAxis(
        (harder?-96:-69)+InverseLerp(.156f,.851f,t)*(harder?156:112),Vector3.up)*heading;

    bool Caught(float a,float b,Vector3 player)
    {
        if(form==Glassburst)return StruckGlass(a,b,player);
        if(form==Growth)return Pierced(a,b,player);
        if(form==Scales)return Weighed(a,b,player);
        var v=player-aim;v.y=0;
        float x=Vector3.Dot(v,Across),z=Vector3.Dot(v,heading);
        if(form==Refrain)
        {
            for(int i=0;i<Bells;i++)
            {
                float impact=Toll(i);
                if(a>=impact || b<impact)continue;
                var offset=player-Bell(i);
                if(offset.x*offset.x+offset.z*offset.z<=BellRadius*BellRadius)return true;
            }
            return false;
        }
        if(form==Arpeggio)
        {
            if(Abs(z)>9)return false;
            for(int i=0;i<Strings;i++)
                if(a<Pluck(i) && b>=Pluck(i) && Abs(x-(i-Strings/2)*Pitch)<=StringWidth)return true;
            return false;
        }
        if(a>.851f || b<.156f)return false;
        float distance=v.magnitude;
        if(distance<Flood(b)-.42f || distance>Flood(a)+.42f)return false;
        // The break in the wave visibly rotates clockwise. Test the
        // angle when it crosses this radius, not at the end of the step.
        float crossing=Clamp(Lerp(.156f,.851f,1-distance/FloodRadius),a,b);
        return distance<.66f || Vector3.Dot(Breakwater(crossing),v.normalized)<Cos(GapAngle*Deg2Rad);
    }

    internal void Voice(WorldAudio audio,float previous,float phase)
    {
        if(form==Blackfeather)
        {
            if(previous<SweepStart && phase>=SweepStart)
            {
                audio.Play(WorldAudio.Cue.Rustle,launch,.94f,1.22f);
                audio.Play(WorldAudio.Cue.Chitin,launch,.76f,harder?1.32f:1.07f);
            }
            return;
        }
        if(form==Growth)
        {
            for(int i=0;i<Rings;i++)
            {
                if(previous>=Bud(i) || phase<Bud(i))continue;
                audio.Play(WorldAudio.Cue.Crunch,aim,.82f,.97f-.09f*i);
                audio.Play(WorldAudio.Cue.Rustle,aim,.91f,.68f+.17f*i);
            }
            return;
        }
        if(form==Scales)
        {
            if(previous<BeamTime && phase>=BeamTime)audio.Play(WorldAudio.Cue.StoneBlow,aim,.99f,.81f);
            for(int i=0;i<2;i++)
            {
                if(previous>=Fall(i) || phase<Fall(i))continue;
                audio.Play(WorldAudio.Cue.ChoirBell,Pan(i),.82f,.78f-.19f*i);
                audio.Play(WorldAudio.Cue.Sand,Pan(i),.88f,.86f);
            }
            return;
        }
        if(form==Glassburst)
        {
            if(previous<BreakTime && phase>=BreakTime)
            {
                audio.Play(WorldAudio.Cue.Ice,aim,.99f,1.23f);
                audio.Play(WorldAudio.Cue.ChoirBell,aim,.73f,1.39f);
            }
            if(previous<.62f && phase>=.62f)audio.Play(WorldAudio.Cue.Crunch,aim,.53f,1.13f);
            return;
        }
        if(form==Whirlpool)
        {
            if(previous<.156f && phase>=.156f)audio.Play(WorldAudio.Cue.Splash,aim,.93f,.71f);
            if(previous<.79f && phase>=.79f)audio.Play(WorldAudio.Cue.StoneBlow,aim,.78f,.67f);
            return;
        }
        bool thorns=form==Refrain;
        for(int i=0;i<(thorns?Bells:Strings);i++)
        {
            float time=thorns?Toll(i):Pluck(i);
            if(previous>=time || phase<time)continue;
            float pitch=thorns?((i%3) switch {0=>.54f,1=>.67f,_=>.81f}):.65f*Pow(2,i/10f);
            audio.Play(WorldAudio.Cue.ChoirBell,thorns?Bell(i):StringAt(i),thorns?.62f:.43f,pitch);
            if(i==0 || !thorns && i==Strings/2)
                audio.Play(thorns?WorldAudio.Cue.Rustle:WorldAudio.Cue.Ice,aim,.68f,.79f);
        }
    }
}
