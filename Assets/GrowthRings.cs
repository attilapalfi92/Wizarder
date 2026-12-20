using UnityEngine;
using static UnityEngine.Mathf;

// A sequence of growth rings. The edge of a shoot is the contact
// boundary. A whole band stays open between consecutive rows of roots.
internal partial struct HuntingArt
{
    internal int Rings=>harder?4:3;
    internal float Bud(int i)=>Lerp(.226f,.787f,i/(Rings-1f));
    internal float Bark(int i)=>i*(harder?3.27f:3.82f);
    internal float Outer(int i)=>i==0?(harder?1.51f:1.37f):Bark(i)+(harder?.839f:.722f);
    internal float Inner(int i)=>i==0?0:2*Bark(i)-Outer(i);
    bool Pierced(float a,float b,Vector3 p)
    {
        float x=p.x-aim.x,z=p.z-aim.z,r2=x*x+z*z;
        for(int i=0;i<Rings;i++)
            if(a<Bud(i) && b>=Bud(i) && r2>=Inner(i)*Inner(i) && r2<=Outer(i)*Outer(i))return true;
        return false;
    }
}

internal sealed partial class HuntSignals
{
    static readonly Color seed=new(.22f,1.039f,.681f);
    void RaiseAsh(HuntingArt art,float t,float power,float charge)
    {
        Vector3 root=Land(art.aim);
        float wave=t-art.Bud(0);
        if(wave<=0)
        {
            float reach=art.Outer(0);
            float height=(.18f+charge*.76f)*(1-SmoothStep(0,1,InverseLerp(-.04f,0,wave)));
            for(int i=0;i<9;i++)
            {
                var ray=Turn(art.heading,i*40);
                var leaf=root+ray*(reach*.61f);
                var tip=leaf+up*height+ray*(height*.26f);
                fire.Line(leaf,tip,.063f,seed*power,.21f);
                fire.Glow(tip,.187f,seed*.79f);
            }
            Arc(root,art.heading,180,reach*Clamp01(-wave/art.Bud(0)),seed*power,.071f,48,true);
        }
        for(int i=0;i<art.Rings;i++)
        {
            float age=t-art.Bud(i),rate=InverseLerp(-.231f,0,age);
            if(age>.211f)continue;
            float bright=Exp(-Abs(age)*26);
            float rise=SmoothStep(0,1,InverseLerp(-.04f,.042f,age));
            float fade=1-SmoothStep(0,1,InverseLerp(.061f,.207f,age));
            var ink=Color.Lerp(seed,flare,bright)*((.36f+.52f*rate+bright)*power*fade);
            float outer=art.Outer(i),inner=art.Inner(i);
            int marks=i==0?13:15*i+11;
            if(i==0)Light(root,outer,ink*(.3f+bright));
            else Arc(root,art.heading,180,inner,ink,.068f,marks*2);
            Arc(root,art.heading,180,outer,ink,.089f,marks*2);
            for(int j=0;j<marks;j++)
            {
                float noise=Grain(j+241*i);
                var ray=Turn(art.heading,(j+.17f*i)*360f/marks);
                var axis=Vector3.Cross(ray,up);
                var where=Land(root+ray*Lerp(inner,outer,.18f+noise*.55f));
                if(age<.041f)
                {
                    // A chevron inside the roots marks the dangerous side.
                    var end=Land(root+ray*(outer-.06f));
                    var stem=Land(root+ray*(outer-.43f));
                    fire.Line(stem+axis*.115f,end,.055f,ink,.58f);
                    fire.Line(stem-axis*.115f,end,.055f,ink,.58f);
                }
                if(rise<.003f || fade<.003f)continue;
                float height=(1.24f+1.78f*noise)*rise*fade;
                var start=where-up*.153f;
                Thorn(start,ray,height,.159f+.173f*noise,360*noise,j%3==0);
                Vector3 petiole=start+up*(height*.66f);
                float turn=age*(6+noise*13)+2*PI*noise;
                var s=Turn(ray,turn*Rad2Deg);
                var tip=petiole+(s*.63f+up*(.35f+noise*.22f))*rise;
                fire.Line(petiole,tip,.094f,seed*(bright+fade)*.56f,.13f);
                fire.Glow(tip,.27f,seed*fade);
                if(j%2==0)
                {
                    var mote=where+ray*(age*3)+up*(.3f+Max(0,age)*9);
                    fire.Glow(mote,.09f,flare*fade);
                }
            }
        }
    }
}
