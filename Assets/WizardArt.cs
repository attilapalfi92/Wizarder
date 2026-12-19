using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class WizardArt
{
    const float Tau=PI*2;
    public const float Core=.98f, Heel=.98f;

    public static Transform Staff(Transform wrist,Material wood)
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
        return staff.Mount(wrist,Vector3.down*Wizard.Palm,wood,"Heartwood staff");
    }
}
