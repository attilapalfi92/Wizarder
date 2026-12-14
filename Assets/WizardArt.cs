using UnityEngine;
using static UnityEngine.Mathf;

// Local head coordinates are metres above the neck joint. Each curved lock has
// its own transported cross section, so the highlights can follow the curl.
internal static class WizardArt
{
    const float Tau=PI*2;
    public const float Core=.98f, Heel=.98f;
    public static Mesh Hair(bool portrait)
    {
        var hair=new Shape();
        int id=0;
        void Lock(float width,float depth,params Vector3[] points)
        {
            float seed=++id*2.39996f;
            var rows=new Vector4[points.Length];
            for(int i=0;i<rows.Length;i++) rows[i]=points[i];
            int steps=(portrait?3:2)*(rows.Length-1);
            Vector3 At(float t)=>Shape.Profile(rows,t);
            var rings=new (Vector3 p,Vector3 x,Vector3 y,Vector3 axis)[steps+1];
            var side=Vector3.right;
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                var p=At(t);
                var axis=(At(t+.005f)-At(t-.005f)).normalized;
                if(j==0 && Abs(axis.x)>.84f)side=Vector3.forward;
                var up=Vector3.Cross(axis,side).normalized;
                side=Vector3.Cross(up,axis);
                float tail=1-Pow(t,2.51f);
                float r=(.006f+tail)*(.67f+.33f*SmoothStep(0,1,t*6));
                var twist=Quaternion.AngleAxis(22*Sin(seed+t*6)+24*t,axis);
                rings[j]=(p,twist*side*(width*r),twist*up*(depth*r),axis);
            }
            Vector3 Strand(float u,float t,float lift)
            {
                var ring=rings[RoundToInt(t*steps)];
                float a=Tau*u+.24f*Sin(8*t+seed);
                return ring.p+(ring.x*Cos(a)+ring.y*Sin(a))*(lift+.055f*Sin(4*a+seed+t*3));
            }
            Color Fiber(float u,float t)
            {
                var axis=rings[RoundToInt(t*steps)].axis;
                return new Color(u+id,axis.x,axis.y,axis.z);
            }
            hair.Surface(portrait?12:8,steps,false,(u,t)=>Strand(u,t,1),Color.white,flip:true,attributes:Fiber);
            // Broken silhouettes at the temples, along the jaw and at the ends.
            for(int i=0;i<(portrait?2:1);i++)
            {
                float a=seed+i*.34f;
                hair.Surface(3,steps,false,(u,t)=>{
                    var r=rings[RoundToInt(t*steps)];
                    return Strand(a+.053f*Sin(5*t+seed),t,1.05f+.22f*Sin(t*9+a))+
                        (r.x*Cos(Tau*u)+r.y*Sin(Tau*u))*.048f;
                },Color.white,flip:true,attributes:Fiber);
            }
        }
        // Three laced locks meet at the nape. Every strand follows the
        // same motion field as the loose hair beneath it.
        for(int j=0;j<3;j++)
        {
            var knots=new Vector3[25];
            for(int i=0;i<knots.Length;i++)
            {
                float t=i/24f, phase=t*Tau*4+j*Tau/3;
                float back=.133f+.071f*SmoothStep(0,1,t*1.95f)-.009f*t;
                knots[i]=new(.018f*Sin(phase)*(1-.44f*t),.097f-.423f*t,-back-.008f*Cos(2*phase));
            }
            Lock(.011f,.009f,knots);
        }
        // Fine, uneven locks break up the hairline and the edge of the beard.
        for(int s=-1;s<=1;s+=2)
        for(int j=0;j<18;j++)
        {
            float f=j/17f,n=Sin(j*123.45f+s),d=Cos(j*14.5f);
            Vector3 P(float x,float y,float z)=>new(s*x*.001f,y*.001f,z*.001f);
            Lock(.0034f,.0031f,P(9+53*f,36+49*f,83-31*f),P(8+57*f,16+34*f,96-31*f),
                P(8+51*f+4*n,-29+19*f,117-33*f),P(8+37*f+7*d,-93+22*f,148-32*f+12*n),
                P(7+36*f+4*n,-152+67*f,161-31*f+13*d),P(2+25*f+6*n,-215+107*f+18*d,162-12*f));
            Lock(.003f,.003f,P(11+44*f,199,67-15*f),P(32+26*f,212-17*f,92-14*f),
                P(74+5*n,179-12*f,71-12*f),P(69+8*d,131-13*f,58-11*f),
                P(76+8*n,68-49*f,57-14*f),P(74+14*d,23-84*f,74-21*f));
        }
        // Swept waves from the part, fanning out past the collar.
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 P(float x,float y,float z)=>new(s*x*.001f,y*.001f,z*.001f);
            for(int j=0;j<11;j++)
            {
                float t=j/10f,n=Sin(j*7+s),d=Cos(j*4-s),back=Sin(t*PI);
                Lock(.023f,.017f,
                    P(5*s,182+57*back+18*t,66-151*t),
                    P(10*s+3*n,200+52*back+10*t,84-178*t),
                    P(38,223+35*back-15*t,80-178*t),
                    P(72,193+28*back-14*t,62-186*t),
                    P(82+4*n,122+7*d,36-150*t),
                    P(78+6*d,49,26-146*t+7*n),
                    P(89+7*n,-21,15-152*t),
                    P(101+7*d,-79,-16-137*t),
                    P(112-48*t+12*n,-129-55*t+23*d,-55-126*t),
                    P(116-64*t+15*d,-165-91*t+32*n,-78-109*t));
            }
            for(int j=0;j<7;j++)
            {
                float t=j/6f,n=Sin(17*j+s),d=Cos(23*j-s);
                Lock(.023f,.017f,P(6+44*t,236-12*t,-54),P(8+49*t,189,-123+16*t),
                    P(5+64*t,98,-127+16*t),P(4+56*t,20,-129+11*d),
                    P(11+64*t,-65,-171+10*n),P(7+55*t,-127,-188+9*d),
                    P(1+78*t,-207+24*n,-176+10*n),P(10+66*t,-309+75*t+31*d,-192+16*n));
            }
            for(int j=0;j<3;j++)
                Lock(.009f,.008f,P(11,188,66),P(49,209-j*6,92),P(79,148-j*8,71-j*9),
                    P(74+j*4,80,47-j*10),P(81+j*5,28,51-j*10),P(76+j*6,-37-j*15,74-j*12),
                    P(90+j*9,-104-j*17,61-j*17));
            // Sideburns and a continuous fan of tapered locks under the chin.
            for(int j=0;j<13;j++)
            {
                float t=j/12f,n=Sin(j*39+s),d=Cos(j*28-s);
                Lock(.011f,.012f,
                    P(4+64*t,41+64*t*t,78-54*t*t),
                    P(4+59*t,24+49*t*t,87-57*t*t),
                    P(7+52*t,-7+31*t*t,91-46*t*t),
                    P(4+47*t+3*d,-50+24*t,109-26*t*t+9*n),
                    P(6+37*t+3*n,-99+27*t,133-19*t*t+13*d),
                    P(2+29*t+5*d,-149+43*t,144+14*n),
                    P(3+22*t+6*n,-218+97*t+12*d,158+9*d));
            }
            for(int j=0;j<5;j++)
            {
                float t=j*.25f;
                Lock(.0055f,.006f,P(1,76-t*8,88),P(13,76-t*9,96-t*3),P(27,67-t*9,86),
                    P(36+t*4,49,78-t*5),P(41+t*6,14,85-t*8),P(38+t*3,-14-t*19,92-t*13));
            }
        }
        Lock(.012f,.006f,new(0,.046f,.08f),new(0,.024f,.085f),new(.003f,-.015f,.097f),new(-.006f,-.081f,.124f));
        return hair.Bake("Raven hair and beard");
    }

    public static Transform Staff(Transform glove,Material wood)
    {
        var staff=new Shape();
        // Fluted heartwood, then roots which grow out of the grain and split
        // around a suspended pale stone. Local Z runs from the grip to the tip.
        Vector3 Axis(float z)=>new(.007f*Sin(17*z)*z,.012f*Sin(24*z)*z,z);
        // Iron ferrule and a long, slightly fluted lower shaft.
        staff.Surface(24,72,true,(u,t)=>{
            float z=Lerp(-Heel,-.082f,t);
            float a=Tau*u+3*t+.16f*Sin(6*t);
            float r=(.016f+.002f*t+.0015f*Sin(14*t))*(1+.052f*Cos(7*a-t*9));
            return Axis(z)+new Vector3(Cos(a),Sin(a),0)*r;
        },new(.143f,.068f,.028f,.35f),(u,t)=>.87f+.18f*Cos(7*Tau*u+t*3)+.21f*Sin(13*Tau*u-t*6),true);
        staff.Spindle(Axis(-Heel),Axis(-Heel+.105f),.015f,.021f,new(.089f,.067f,.052f,.69f),16);
        staff.Ball(Axis(-Heel),new(.015f,.009f,.014f),new(.21f,.163f,.095f,.66f));
        foreach(float h in new[]{.024f,.087f,.102f,.80f,.812f})
            staff.Seam(t=>Axis(h-Heel)+new Vector3(Cos(Tau*t),Sin(Tau*t),0)*.019f,
                24,.0024f,new(.58f,.37f,.132f,.7f));
        float Radius(float z)=>.015f+.003f*Cos(13*z)+.008f*SmoothStep(0,1,(z-.65f)*6);
        staff.Surface(32,62,true,(u,t)=>{
            float z=Lerp(-.137f,.92f,t),a=u*Tau+4*t+.35f*Sin(7*t);
            float r=Radius(z)*(1+.09f*Sin(7*a-23*t)+.04f*Cos(13*a-50*t));
            r*=SmoothStep(0,1,t*84)*(1-SmoothStep(0,1,(t-.95f)*20));
            return Axis(z)+new Vector3(Cos(a),Sin(a),0)*r;
        },new(.195f,.094f,.042f,.35f),(u,t)=>.81f+.23f*Sin(44*u+5*t)+.18f*Cos(119*u-9*t),true);
        staff.Ball(Axis(Core),new(.037f,.037f,.082f),new(.89f,.88f,.58f,1),28);
        for(int j=0;j<5;j++)
        {
            float phase=j*Tau/5;
            Vector3 Branch(float u,float t)
            {
                float a=phase+t*5.9f+.35f*Sin(12*t+phase);
                float z=.59f+.475f*t+t*t*(.058f*Cos(phase*2)+.03f);
                float radius=Radius(z)-.009f+.027f*SmoothStep(0,1,(z-.84f)*10)
                    -.033f*SmoothStep(0,1,(z-1f)*12)+.005f*Sin(t*18+phase);
                float b=u*Tau+t*4;
                float r=(.006f+.006f*SmoothStep(0,1,t*3))*(1-Pow(t,6))*(1+.14f*Sin(5*b-13*t));
                return Axis(z)+new Vector3(Cos(a),Sin(a),0)*radius+new Vector3(Cos(b),Sin(b),0)*r;
            }
            staff.Surface(14,43,true,Branch,new(.23f,.123f,.058f,.36f),
                (u,t)=>.82f+.26f*Sin(5*u*Tau+7*t)+.2f*Cos(13*u*Tau+19*t+phase),true);
            staff.Seam(t=>Branch(.31f,t*.91f),48,.0011f,new(.42f,.24f,.103f,.4f));
            staff.Seam(t=>Branch(.72f,t*.87f),48,.0014f,new(.068f,.029f,.013f,.32f));
        }
        for(int j=0;j<5;j++)
        {
            float z=j<2?-.105f+j*.011f:.071f+.009f*j;
            staff.Seam(t=>Axis(z)+new Vector3(Cos(Tau*t),Sin(Tau*t),0)*(Radius(z)+.001f),
                30,j%2==0?.0025f:.0015f,new(.51f,.31f,.094f,.69f));
        }
        return staff.Mount(glove,new(0,-.345f,0),wood,"Heartwood staff");
    }
}
