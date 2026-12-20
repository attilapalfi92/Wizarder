using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    static partial class Vestment
    {
        static readonly Color CopperOxide=new(.019f,.184f,.121f,.79f),
            Viridian=new(.038f,.415f,.286f,.947f),GlassFire=new(2.14f,6.39f,2.86f,.86f),
            HotTip=new(5.1f,.91f,.175f,.71f);
        // Each gather hangs from a fluted cap. The light is down at the
        // last drop. Fine stained ribs meet below the stem of each bulb.
        static void Ampoule(Shape m,Vector3 baseAt,Vector3 axis,float length,float width,int seed)
        {
            Vector3 d=axis.normalized,r=Vector3.Cross(F,d).normalized;
            Vector3 b=Vector3.Cross(d,r).normalized;
            Vector3 Ring(float u)=>Cos(Tau*u)*r+Sin(Tau*u)*b;
            float Rad(float t)=>width*(.18f+.84f*Sin(PI*t)*Sqrt(t*1.81f));
            Vector3 Vessel(float u,float t)=>baseAt+d*(length*t)+Ring(u)*(Rad(t)*(.96f+.052f*Cos(u*Tau*6)));
            var lamp=seed%3==1?HotTip:GlassFire;
            var glass=seed%3==1?Bronze:Viridian;
            m.Surface(19,12,true,Vessel,glass,attributes:(u,t)=>
                Color.Lerp(Tone(glass,.53f+.52f*Abs(Cos(4*Tau*u+seed))),lamp,Pow(Sin(PI*t),5)*.32f));
            m.Spindle(baseAt-d*.009f,baseAt+d*.152f*length,width*.33f,width*.31f,WhiteGold,9);
            for(int k=0;k<5;k++)
                m.Seam(t=>Vessel(k/5f+t*.176f,t)+Ring(k/5f+t*.176f)*.001f,14,width*.063f,GoldenRib(k),5);
            m.Seam(t=>Vessel(t,.67f),22,width*.058f,WhiteGold);
            m.Ball(baseAt+d*length,Vector3.one*(.24f*width),lamp,8);
        }
        static Color GoldenRib(int i)=>i%2==0?WhiteGold:Bronze;

        static void Glassblower(Shape m)
        {
            // Hammered mask and the bevel around two round smoked lenses.
            // Head-space zero is at the neck inside the existing cowl.
            Vector3 Mask(float u,float t)
            {
                float x=2*u-1;
                float w=.122f+.048f*Sin(PI*t);
                return new(x*w,-.198f+.417f*t+.033f*x*x*Cos(PI*t),
                    .237f-.103f*x*x+.043f*Sin(t*PI)+.007f*Cos(x*PI*5)*Sin(t*PI));
            }
            m.Surface(32,25,false,Mask,CopperOxide,attributes:(u,t)=>
                Tone(t<.083f || t>.92f?Bronze:CopperOxide,.73f+.24f*Sin(u*59)+.14f*Cos(24*t)));
            m.Seam(u=>Mask(u,1),27,.012f,WhiteGold);
            m.Seam(u=>Mask(u,0),27,.009f,Bronze);
            m.Seam(t=>Mask(.5f,t),29,.009f,WhiteGold);
            var mouth=new Vector3(0,-.08f,.262f);
            foreach(int s in new[]{-1,1})
            {
                m.Seam(t=>Mask(s>0?1:0,t),28,.011f,WhiteGold);
                var lens=new Vector3(s*.074f,.073f,.257f);
                var q=Quaternion.Euler(0,s*26,0);
                Vector3 Disc(float t)=>q*Dial(t);
                m.Ball(lens,new(.074f,.071f,.028f),Ink,24,q);
                m.Ball(lens+q*F*.019f,new(.056f,.054f,.027f),Viridian,22,q);
                m.Ball(lens+q*F*.043f,new(.026f,.019f,.008f),GlassFire,16,q);
                foreach(float radius in new[]{.069f,.053f})
                    m.Seam(t=>lens+Disc(t)*radius+q*F*.024f,32,.006f,WhiteGold,6);
                for(int j=0;j<10;j++)
                    m.Ball(lens+Disc(j*.1f)*.068f+q*F*.029f,Vector3.one*.008f,Bronze,7);
                var at=new Vector3(s*.22f,.017f,.019f);
                m.Curve(mouth+R*(.044f*s),new(.223f*s,-.192f,.355f),at,.022f,.037f,Bronze,24,9);
                m.Curve(mouth+R*(.047f*s),new(.229f*s,-.258f,.238f),at,.011f,.021f,Viridian,24,8);
                // Pipe collars and riveted pressure drums at the temples.
                m.Spindle(at-R*(s*.061f),at+R*(s*.056f),.105f,.114f,Ink,24);
                for(int j=0;j<6;j++)
                {
                    var centre=at+R*(s*(.009f*j+.013f));
                    m.Seam(u=>centre+(U*Sin(Tau*u)+F*Cos(Tau*u))*.105f,23,.0053f,
                        j%2==0?WhiteGold:CopperOxide);
                }
                m.Ball(at+R*(s*.063f),new(.029f,.055f,.055f),HotTip,15);
                // A loop below each ear carries three salvaged lamp beads.
                for(int j=0;j<3;j++)
                {
                    var p=at+new Vector3(s*(.048f+.043f*j),-.201f-.044f*j,.035f-.097f*j);
                    m.Curve(at,at+new Vector3(s*.148f,-.06f,-.14f*j),p,.009f,.006f,WhiteGold,12);
                    Ampoule(m,p,-U+R*(.047f*s),.118f+.045f*j,.038f+j*.007f,j);
                }
            }
            // Mouthpiece, spun pipe and the orange throat of the nozzle.
            var tip=new Vector3(0,-.08f,.69f);
            m.Spindle(mouth-F*.062f,mouth+F*.058f,.079f,.044f,CopperOxide,24);
            m.Spindle(mouth,tip,.031f,.022f,Ink,18);
            for(int j=0;j<13;j++)
            {
                float t=j/12f;
                var point=Vector3.Lerp(mouth,tip,t);
                float radius=.028f+.039f*Exp(-t*7)+.016f*Pow(t,6);
                m.Seam(u=>point+Dial(u)*radius,22,.007f,j%2==0?WhiteGold:Bronze);
            }
            for(int j=0;j<4;j++)
                m.Seam(t=>Vector3.Lerp(mouth,tip,t)+Dial(t*1.4f+.25f*j)*.027f,56,.004f,Viridian);
            m.Spindle(tip-F*.052f,tip,.025f,.041f,Bronze,21);
            m.Ball(tip,new(.034f,.034f,.009f),HotTip,18);
            // Five swept fins on either side of a single tall flame.
            // Their flasks echo the five paths made by unbroken glass.
            var hub=new Vector3(0,.02f,-.109f);
            for(int s=0;s<2;s++)
                m.Seam(t=>hub+Dial(t)*(.317f+.016f*s)+F*(.044f*s),72,.014f,s==0?Bronze:WhiteGold,7);
            Vector3 Dir(float a)=>new(Sin(a),Cos(a),0);
            for(int j=-5;j<=5;j++)
            {
                float a=.273f*j;
                Vector3 d=Dir(a),ankle=hub+d*.321f;
                float size=.257f-.019f*Abs(j)+(j%2==0?.106f:0);
                var end=ankle+d*size+U*.051f-F*(size*.27f);
                m.Spindle(hub+d*.116f,ankle,.047f,.029f,CopperOxide,9);
                m.Ball(ankle,new(.052f,.057f,.041f),Bronze,13);
                m.Ball(ankle+F*.043f,Vector3.one*.026f,j%2==0?GlassFire:HotTip,9);
                if(j%2==0)Ampoule(m,ankle,end-ankle,size,.064f,j+6);
                else m.Spindle(ankle,end,.035f,.009f,Viridian,8);
                foreach(int s in new[]{-1,1})
                {
                    Vector3 bend=hub+Dir(a+.216f*s)*(.39f+.49f*size)-F*.058f;
                    m.Curve(ankle,bend,end,.014f,.003f,WhiteGold,16,7);
                }
                m.Ball(end,Vector3.one*.019f,WhiteGold,8);
            }
        }
    }
}
