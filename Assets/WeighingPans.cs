using UnityEngine;
using static UnityEngine.Mathf;

// The plumb line strikes before the scales. A dodge along the beam
// may land inside a pan. Backing across it leaves a safe central aisle.
internal partial struct HuntingArt
{
    internal const float BeamTime=.214f;
    internal float ReachArm=>harder?9.41f:8.3f;
    internal float BeamWidth=>harder?1.192f:.968f;
    internal float PanRadius=>harder?4.19f:3.45f;
    internal Vector3 Pan(int i)=>aim+Across*((i*2-1)*(ReachArm-PanRadius));
    internal float Fall(int i)=>i==0?(harder?.415f:.493f):.764f;
    bool Weighed(float a,float b,Vector3 p)
    {
        Vector3 v=p-aim;v.y=0;
        if(a<BeamTime && b>=BeamTime && Abs(Vector3.Dot(v,Across))<=ReachArm &&
            Abs(Vector3.Dot(v,heading))<=BeamWidth)return true;
        for(int i=0;i<2;i++)
        {
            var off=p-Pan(i);off.y=0;
            if(a<Fall(i) && b>=Fall(i) && off.sqrMagnitude<=PanRadius*PanRadius)return true;
        }
        return false;
    }
}

internal sealed partial class HuntSignals
{
    static readonly Color citrine=new(1.2f,.59f,.134f),lapis=new(.063f,.72f,1.19f);
    void Balance(HuntingArt art,float t,float power,float charge)
    {
        var p=Land(art.aim);
        var d=art.heading;
        var across=art.Across;
        float time=t-HuntingArt.BeamTime;
        float fade=1-SmoothStep(0,1,InverseLerp(.03f,.16f,time));
        float flash=Exp(-Abs(time)*19);
        float height=4.81f*(1-Pow(Clamp01(t/HuntingArt.BeamTime),2));
        if(fade>.003f)
        {
            float span=art.ReachArm;
            Vector3 side=across*span,offset=d*art.BeamWidth;
            var ink=Color.Lerp(citrine,flare,flash)*(fade*(.76f*power+flash));
            Rail(p-side-offset,p+side-offset,.101f,ink);
            Rail(p-side+offset,p+side+offset,.101f,ink);
            Rail(p-side-offset,p-side+offset,.086f,ink);
            Rail(p+side-offset,p+side+offset,.086f,ink);
            // The long beam hangs vertically above its exact strike line.
            for(int j=-18;j<=18;j++)
            {
                var a=Land(p+side*(j/18f));
                var b=a+up*(height+.031f);
                float size=j%3==0?.76f:.31f;
                fire.Line(a-offset*size,a+offset*size,.05f,ink*.83f);
                fire.Line(b,b+up*(size*.46f),.073f,ink*.9f);
                if(j<18)
                {
                    var next=Land(p+side*((j+1)/18f))+up*(height+.031f);
                    fire.Line(b,next,.161f,ink);
                }
                if(time>0 && j%2==0)
                    fire.Glow(a+up*(time*5),.91f,ink*flash);
            }
            fire.Glow(p+up*height,1.21f,ink);
        }
        for(int i=0;i<2;i++)
        {
            float age=t-art.Fall(i);
            if(age>=.223f)continue;
            var centre=Land(art.Pan(i));
            var c=i==0?lapis:citrine;
            float hit=Exp(-Abs(age)*24);
            float life=1-SmoothStep(0,1,InverseLerp(.063f,.223f,age));
            float drop=InverseLerp(-.287f,0,age);
            float h=(1-drop*drop)*(i==0?4.46f:5.71f);
            float radius=art.PanRadius;
            Color glow=Color.Lerp(c,flare,hit)*((power*(.38f+drop*.49f)+hit)*life);
            Arc(centre,d,180,radius,glow,.12f,54);
            Arc(centre,d,180,radius*(.89f-.76f*drop),glow,.071f,36,true);
            Light(centre,radius,glow*(.17f+hit));
            var baseAt=centre+up*(h-.48f+.44f*life);
            var low=baseAt+up*.131f;
            var fulcrum=low+up*(2.53f+1.79f*charge);
            int segments=36;
            for(int j=0;j<segments;j++)
            {
                var a=Turn(d,j*10);
                var b=Turn(d,(j+1)*10);
                float size=radius*Lerp(.83f,.96f,drop)*life;
                var x=low+a*size+up*.39f;
                var y=low+b*size+up*.39f;
                fire.Line(x,y,.086f,glow*1.06f);
                if(j%12==0)
                {
                    fire.Line(x,fulcrum,.052f,glow*.89f);
                    fire.Glow(x,.43f,glow);
                }
                if(j%3==0)fire.Line(centre+a*radius,centre+a*(radius-.43f),.052f,glow,.43f);
                if(drop<=.042f)continue;
                // Shallow, hollow hammered bowls. Leave a sight line
                // through the centre while they descend on either side.
                float w=SmoothStep(.94f,.52f,drop);
                Vector3 left=baseAt+a*(size*w),right=baseAt+b*(size*w);
                var body=new Color(.341f,.133f,.043f,.61f);
                thorn.Patch(left,right,x,y,body,0,1,0,1,1.13f);
                thorn.Patch(x,y,x+up*.134f,y+up*.134f,new(.72f,.465f,.16f,.92f),0,1,0,1,1.43f);
                if(age>0 && j%2==0)
                {
                    float v=age/.23f;
                    float n=Grain(j+7*i);
                    var dust=centre+a*(radius+v*.81f)+up*(v*(4+3*n)-4.15f*v*v);
                    fire.Glow(dust,.49f,glow*.89f,1.14f,true);
                }
            }
        }
    }
}
