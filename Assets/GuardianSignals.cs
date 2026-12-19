using UnityEngine;
using static UnityEngine.Mathf;
using static HuntingArt;

// The distant replies of five guardians. Each mark lives in the same
// terrain frame and follows the same clock as HuntingArt.Contains.
internal sealed partial class HuntSignals
{
    static readonly Color spray=new(.061f,.82f,.79f),amber=new(1,.45f,.076f),
        salt=new(.38f,.28f,1),iris=new(1,.063f,.024f),snow=new(.64f,.84f,1.06f);

    void Channel(HuntingArt art,float t,Color tint)
    {
        if(t>=art.SweepEnd)return;
        var d=art.heading;
        var w=Vector3.Cross(up,d)*art.LaneWidth;
        float front=art.Front(t);
        var a=art.at+d*front;
        var b=art.at+d*art.reach;
        Rail(a-w,b-w,.123f,tint,true);
        Rail(a+w,b+w,.123f,tint,true);
        Rail(b-w,b+w,.053f,tint*.64f);
        for(float k=art.reach-1;k>front+.71f;k-=3.1f)
        {
            var point=art.at+d*k;
            var back=point-d*.57f;
            Rail(back-w*.46f,point,.092f,tint*.86f);
            Rail(back+w*.46f,point,.092f,tint*.86f);
            // Give the sides a physical silhouette where snow or grass
            // would wash out the light on the ground.
            for(int side=-1;side<=1;side+=2)
            {
                var edge=Land(point+w*side);
                if(art.form==Form.Snowslide)
                    ice.Shard(edge-up*.13f,edge+up*.35f+d*.23f,.083f,side*k,.72f);
                fire.Glow(edge+up*.09f,.37f,tint*.68f);
            }
        }
    }

    // The intake draws water towards both orange vanes. A corkscrew
    // of spray travels down the marked channel, breaking across its lip.
    void Surge(HuntingArt art,float t,float glow,Hunt.Mob m)
    {
        Channel(art,t,spray*glow);
        var d=art.heading;
        var side=Vector3.Cross(up,d);
        float width=art.LaneWidth;
        if(t<art.SweepStart)
        {
            var mouth=m.head.TransformPoint(0,-.18f,.73f);
            for(int i=0;i<13;i++)
            {
                var dir=Ray(i*137.51f);
                float u=Repeat(Time.time*1.38f+.173f*i,1);
                var a=Land(art.at+dir*(1.27f+Grain(i)));
                var p=Vector3.Lerp(a,mouth,u)+up*(.54f*Sin(PI*u));
                fire.Line(p,p+(mouth-p)*.12f,.063f,spray*glow,.14f);
                fire.Glow(p,.31f,spray*(.44f*glow));
            }
            fire.Glow(mouth,.48f+glow*.22f,spray*glow);
            return;
        }
        float front=art.Front(t);
        float fade=1-SmoothStep(0,1,InverseLerp(art.SweepEnd,1,t));
        float depth=Min(5.9f,front);
        for(int j=0;j<4;j++)
        {
            Vector3 previous=default;
            for(int k=0;k<=24;k++)
            {
                float u=k/24f;
                float at=front-depth*(1-u);
                float angle=at*1.67f-t*44+j*PI*.5f+.27f*Sin(3*at+5*j);
                var p=Land(art.at+d*at)+side*(width*(.43f+.22f*u)*Cos(angle))+up*(.57f+.46f*Sin(angle));
                if(front<5.9f)p=Vector3.Lerp(art.launch,p,Clamp01(at*.51f));
                if(k>0)fire.Line(previous,p,.172f,spray*(u*fade*.64f));
                previous=p;
            }
        }
        for(int k=0;k<=28;k++)
        {
            float x=k/14f-1;
            var at=Land(art.at+d*(front-.37f*x*x-.32f*Grain(k))+side*(x*width));
            float h=.21f+.48f*Grain(31*k)+.74f*(1-x*x)+.13f*Sin(9*x+22*t);
            var top=at+up*(h*fade)+d*(.13f+.47f*Grain(29*k))+side*(.13f*Cos(11*k+t*17)+x*.15f);
            fire.Line(at,top,.21f,spray*(.39f*fade),.27f);
            fire.Glow(top,.73f,spray*(.49f*fade),1,true);
            fire.Glow(at+up*(.43f*h),.56f,spray*(.22f*fade));
            var p=top+(up+side*x)*(.27f+.22f*Sin(k*7+t*33));
            fire.Line(p,p-d*(.18f+.47f*Grain(k)),.055f,snow*fade,.08f);
            fire.Glow(p,.14f,snow*(.73f*fade));
        }
    }

    // The outer eye is the damage boundary. The inner lids close against
    // one another while a line of sight joins the living pupil to its mark.
    void Eye(HuntingArt art,float t,float glow,Hunt.Mob m)
    {
        var d=art.heading;
        var side=Vector3.Cross(up,d);
        var center=Land(art.aim);
        float blink=SmoothStep(0,1,t/art.ContactTime);
        float burst=InverseLerp(art.ContactTime,1,t);
        float fade=1-SmoothStep(0,1,burst);
        float width=art.EyeWidth,depth=art.EyeDepth;
        float energy=glow*fade;
        var focus=m.head.TransformPoint(0,.018f,.794f);
        fire.Line(focus,center,.053f+.21f*blink,iris*(energy*(.23f+.76f*blink)));
        fire.Glow(focus,.71f,iris*energy);
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 previous=Land(center-side*width),lid=previous;
            for(int j=1;j<=28;j++)
            {
                float angle=PI*j/28;
                var across=center-side*(width*Cos(angle));
                var bulge=d*(s*depth*Sin(angle));
                var p=Land(across+bulge);
                var q=Land(across+bulge*((.73f-.58f*blink)*Sin(angle)));
                fire.Line(previous,p,.114f,iris*energy);
                fire.Line(lid,q,.074f,amber*(.79f*energy));
                if(j%3==1)
                {
                    var lash=p+(p-center).normalized*.27f+up*.17f;
                    fire.Line(p,lash,.069f,iris*energy,.08f);
                }
                previous=p;lid=q;
            }
        }
        float pupil=.65f-.45f*blink+1.32f*burst;
        Arc(center,d,180,pupil,amber*energy,.119f,28);
        Light(center,1.53f,iris*(energy*.86f));
        if(burst<=0)return;
        for(int i=0;i<21;i++)
        {
            var dir=Ray(i*137.51f);
            var p=Land(center+dir*pupil);
            var q=p+dir*(.62f*burst)+up*(Sin(PI*burst)*(.91f+1.48f*Grain(i)));
            fire.Line(p,q,.083f,iris*fade,.16f);
            fire.Glow(q,.27f,amber*fade);
        }
    }

    // Unlike the Augur's local outgoing tide, this one starts outside
    // the player. The arrowheads and the curl both point towards the shell.
    void Undertide(HuntingArt art,float t,float glow)
    {
        float radius=art.Front(t);
        float fade=1-SmoothStep(0,1,InverseLerp(art.SweepEnd,1,t));
        float wave=SmoothStep(0,1,InverseLerp(.13f,art.SweepStart,t));
        int steps=Max(48,CeilToInt(radius*6));
        Arc(art.at,art.heading,180,radius,salt*(glow*fade),.21f,steps);
        Arc(art.at,art.heading,180,radius+.36f,amber*(.64f*glow*fade),.106f,steps,true);
        if(t<art.SweepStart)
        {
            for(int i=0;i<28;i++)
            {
                var d=Turn(art.heading,360f*i/28);
                var side=Vector3.Cross(up,d);
                // The lip starts behind the shoulder camera. Carry the
                // inward arrows across the ground ahead of the player.
                int rows=i<3 || i>25?5:2;
                for(int j=0;j<rows;j++)
                {
                    var tip=art.at+d*(radius-1.21f-2.27f*j);
                    var end=tip+d*.69f;
                    Rail(end+side*.42f,tip,.091f,salt*glow);
                    Rail(end-side*.42f,tip,.091f,salt*glow);
                }
            }
        }
        if(wave<=0)return;
        for(int i=0;i<96;i++)
        {
            var d=Ray(3.75f*i);
            var p=Land(art.at+d*radius);
            float h=wave*(.43f+.37f*Sin(t*16+i*.39f)+Grain(i*7)*.78f);
            var top=p+up*h-d*(h*.53f)+Vector3.Cross(up,d)*(.27f*Sin(i+t*18));
            fire.Line(p,top,.18f,salt*fade,.11f);
            fire.Glow(top,.43f,amber*(.49f*fade));
            fire.Line(top,top+d*.45f+up*.17f,.056f,amber*(.63f*fade),.1f);
        }
    }

    // The White Crown sets ice along the approach. The hanging centre
    // point falls as the smaller crystals break up out of the snow.
    void Crownfall(HuntingArt art,float t,float glow)
    {
        float before=Clamp01(t/art.ContactTime);
        float burst=InverseLerp(art.ContactTime,1,t);
        float fade=1-SmoothStep(0,1,burst);
        float radius=art.Radius;
        for(int i=0;i<art.Targets;i++)
        {
            var center=Land(art.Target(i));
            Arc(center,art.heading,180,radius,rime*(glow*fade),.14f,36);
            Light(center,radius,rime*(.61f*glow*fade));
            if(burst<=0)
            {
                var point=center+up*(2.13f*(1-before*before)+.036f);
                ice.Shard(point+up*1.02f,point,.134f,3*i,.6f);
                fire.Glow(point,.55f,rime*(.46f*glow));
                fire.Line(center,point,.053f,snow*(.46f*glow));
            }
            for(int j=0;j<9;j++)
            {
                var d=Ray(40*j);
                var a=Land(center+d*radius);
                var b=Land(center+d*(radius*.58f));
                fire.Line(a,b,.058f,snow*(glow*fade));
                if(burst<=0)continue;
                float rise=SmoothStep(0,1,burst*4)*fade;
                var tip=b+((.74f+Grain(i*23+j)*1.57f)*up+d*.42f)*rise;
                ice.Shard(b-up*.146f,tip,.21f*rise,j,fade);
                fire.Glow(tip,.33f,rime*(.55f*fade));
            }
        }
    }

    // Old Avalanche sends a broad bank down the slope. The curved horns
    // roll over with it, leaving powdered snow in the wake.
    void Snowslide(HuntingArt art,float t,float glow)
    {
        Channel(art,t,rime*glow);
        if(t<art.SweepStart)return;
        var d=art.heading;
        var side=Vector3.Cross(up,d);
        float radius=art.LaneWidth,front=art.Front(t);
        float fade=1-SmoothStep(0,1,InverseLerp(art.SweepEnd,1,t));
        var basePoint=art.at+d*front;
        for(int i=0;i<49;i++)
        {
            float u=i/24f-1;
            var at=Land(basePoint+side*(radius*u)+d*(.21f-.27f*Grain(i*7)-.29f*u*u));
            float curl=Sin(4.3f*front+i*.57f);
            float h=fade*(.29f+.74f*(1-u*u)+.79f*Grain(i)+.14f*curl);
            var tip=at+up*h+d*(curl*.39f)+side*(.21f*u+.34f*Sin(i*11+t*23));
            ice.Shard(at-up*.26f-d*.17f,tip,.32f*fade,i*31,.67f*fade);
            var veil=tip-d*(.51f+Grain(31*i))*.82f;
            fire.Glow(veil,1.31f,snow*(.23f*fade),1,true);
            fire.Line(tip,tip-d*.84f+up*.28f,.059f,snow*(.72f*fade),.17f);
            float f=Repeat(.15f*i+t*3,1);
            float depth=Min(front,3.7f*f);
            var trail=Land(basePoint+side*(radius*u)-d*depth);
            var chip=trail+up*(.34f+1.41f*Sin(PI*f));
            var axis=d*.31f+up*.12f+side*(.21f*curl);
            ice.Shard(chip-axis,chip+axis,.16f*fade,11*i,fade);
        }
    }
}
