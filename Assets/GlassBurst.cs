using UnityEngine;
using static UnityEngine.Mathf;

// The first dungeon teaches the difference between leaving a marked
// point and finding a gap between lanes. Only the hot leading edge hits.
internal partial struct HuntingArt
{
    internal const float BreakTime=.337f,GlassEnd=.87f;
    internal int Spokes=>harder?7:5;
    internal float PoolRadius=>harder?1.85f:1.55f;
    internal float CrackWidth=>harder?.51f:.41f;
    internal float GlassRadius=>harder?8.6f:7.3f;
    internal Vector3 Spoke(int i)=>Quaternion.AngleAxis(i*360f/Spokes,Vector3.up)*heading;
    internal float Melt(float t)=>Lerp(PoolRadius-.17f,GlassRadius,InverseLerp(BreakTime,GlassEnd,t));
    bool StruckGlass(float a,float b,Vector3 player)
    {
        if(b<BreakTime || a>=GlassEnd)return false;
        var v=player-aim;v.y=0;
        if(a<BreakTime && v.sqrMagnitude<=PoolRadius*PoolRadius)return true;
        float start=Melt(a)-.23f,end=Melt(b)+.23f;
        for(int i=0;i<Spokes;i++)
        {
            var d=Spoke(i);
            float along=Vector3.Dot(v,d);
            if(along>=start && along<=end && Abs(v.z*d.x-v.x*d.z)<=CrackWidth)return true;
        }
        return false;
    }
}

internal sealed partial class HuntSignals
{
    static readonly Color Celadon=new(.138f,1.22f,.73f);
    // A narrow neck forms against the pipe while the orb inflates.
    // After release the whole bubble turns nose-down into the floor.
    void Bubble(Vector3 centre,Vector3 pipe,float r,float charge,float flight)
    {
        const int bands=17,columns=32;
        float neck=1-SmoothStep(0,1,InverseLerp(.03f,.32f,flight));
        float wobble=.019f*Sin(charge*17+flight*13);
        Vector3 Point(float u,float v)
        {
            float theta=2*PI*u,phi=PI*v;
            var n=new Vector3(Sin(theta)*Sin(phi),Cos(phi),Cos(theta)*Sin(phi));
            float dot=Vector3.Dot(n,pipe);
            float pinch=neck*SmoothStep(0,1,InverseLerp(-.67f,-1,dot));
            // Keep the neck on the animated blowpipe, whichever way the
            // guardian faces. Surface tension rounds the released bubble.
            var offset=n-(n-dot*pipe)*(.58f*pinch);
            offset.y*=1+.161f*flight;
            return centre+offset*(r*(1+(.011f+wobble)*Cos(theta*7+phi*2)*Sin(phi)));
        }
        var heat=new Color(charge,flight,0,.8f);
        for(int y=0;y<bands;y++)
        {
            float v=y/(float)bands,b=(y+1f)/bands;
            Vector3 a=Point(0,v),c=Point(0,b);
            for(int x=0;x<columns;x++)
            {
                float u=x/(float)columns,h=(x+1f)/columns;
                Vector3 e=Point(h,v),f=Point(h,b);
                glass.Patch(a,e,c,f,heat,u,h,v,b,-1);
                a=e;c=f;
            }
        }
        fire.Glow(centre,r*3.36f,Celadon*(.23f+.27f*charge));
    }

    void Glassburst(Hunt.Mob mob,float t,float power,float charge)
    {
        var art=mob.art;
        Vector3 centre=Land(art.aim);
        float fade=1-SmoothStep(0,1,InverseLerp(.86f,1,t));
        float impact=t-HuntingArt.BreakTime;
        float phase=Clamp01(t/HuntingArt.BreakTime);
        float edge=art.Melt(t);
        if(impact<0)
        {
            Vector3 pipe=mob.head.TransformPoint(0,-.08f,.69f);
            float r=Lerp(.053f,.364f,charge);
            var start=t<=0?pipe+mob.head.forward*(.96f*r):art.launch;
            var ball=Vector3.Lerp(start,centre+up*.32f,phase)+up*(1.91f*4*phase*(1-phase));
            Bubble(ball,mob.head.forward,r*(1+.37f*phase),charge,phase);
            if(phase>.04f)
            {
                float behind=phase-.04f;
                var line=Vector3.Lerp(start,centre+up*.32f,behind)+up*(1.91f*4*behind*(1-behind));
                fire.Line(ball,line,.23f,flare*.72f,.13f);
            }
        }
        float heat=Exp(-Abs(impact)*16);
        var core=Color.Lerp(Celadon,flare,heat)*((.54f*power+heat)*fade);
        if(impact<=.22f)
        {
            Arc(centre,art.heading,180,art.PoolRadius,core,.123f,48);
            Arc(centre,art.heading,180,art.PoolRadius*Max(.05f,1-phase),core,.069f,32,true);
            Light(centre,art.PoolRadius*1.22f,core*(.25f+.73f*heat));
        }
        if(impact>0 && impact<.42f)
        {
            float v=impact/.42f;
            for(int i=0;i<23;i++)
            {
                float strength=.59f+.61f*Grain(i*13+42);
                var axis=Ray(i*137.51f);
                Vector3 pt=centre+axis*(v*3.9f*strength)+up*(.23f+v*(4.8f*strength-5.6f*v));
                var tip=pt+(axis*.21f+up*(.24f-.63f*v))*strength;
                glass.Shard(pt,tip,.106f*(1-v),i*3.4f+v*7,1-v);
            }
        }
        for(int i=0;i<art.Spokes;i++)
        {
            var ray=art.Spoke(i);
            var side=Vector3.Cross(up,ray);
            var last=Land(centre+ray*art.PoolRadius);
            for(int j=1;j<=11;j++)
            {
                float reach=Lerp(art.PoolRadius,art.GlassRadius,j/11f);
                float travel=edge-reach;
                float noise=Grain(i*23+j);
                var point=Land(centre+ray*reach);
                float flash=impact>=0?Exp(-travel*travel*4.5f):0;
                var color=Color.Lerp(Celadon,sun,flash)*((.58f*power+flash*1.6f)*fade);
                if(travel<.26f)
                {
                    Vector3 across=side*art.CrackWidth;
                    fire.Line(last+across,point+across,.046f,color);
                    fire.Line(last-across,point-across,.046f,color);
                    if(j%2==1)fire.Line(point-side*.13f,point+ray*.22f,.055f,color,.2f);
                }
                if(impact>=0 && travel>-.21f && travel<2.7f)
                {
                    float lift=(1-SmoothStep(0,1,InverseLerp(.19f,2.7f,travel)))*fade;
                    float length=lift*(.53f+1.21f*noise);
                    Vector3 top=point+(up+ray*.44f+side*((noise-.5f)*.34f))*length;
                    glass.Shard(point-up*.14f,top,.257f*lift,reach+i,flash);
                    if(flash>.17f)fire.Glow(top,.72f,flare*flash);
                }
                last=point;
            }
            if(impact>=0 && t<HuntingArt.GlassEnd)
            {
                var lead=Land(centre+ray*edge);
                fire.Glow(lead,1.49f,Celadon*fade);
                fire.Line(lead-side*art.CrackWidth,lead+side*art.CrackWidth,.13f,flare*fade);
            }
        }
    }
}
