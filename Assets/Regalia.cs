using UnityEngine;
using static UnityEngine.Mathf;

// The meridian pattern on Aurel's vestments repeats the seal in the courtyard.
// All embroidery follows the garment's surface and is skinned with its host.
internal sealed partial class Wizard
{
    static readonly Color ink=new(.019f,.034f,.053f,.15f),
        ocean=new(.029f,.126f,.149f,.16f), lining=new(.182f,.029f,.041f,.17f),
        sun=new(.743f,.448f,.148f,.75f), opal=new(.143f,.841f,1.11f,1);

    static void Meridian(Shape cloth,System.Func<float,float,float,Vector3> at,float thread)
    {
        // The compass, crescent and paths are drawn on the same cloth in
        // panel coordinates. X and Y run from -1 to 1.
        void Arc(float radius,float height,float width,Color color)
            =>cloth.Seam(t=>at(Cos(Tau*t)*radius,Sin(Tau*t)*height,0),40,width,color);
        Arc(.82f,.35f,thread,sun);
        Arc(.71f,.31f,thread*.58f,trim);
        for(int j=0;j<8;j++)
        {
            float a=j*Tau/8;
            float r=j%4==2?1.88f:j%2==0?1.21f:.84f;
            Vector3 Petal(float t,float sign)
            {
                float axis=Lerp(.13f,r,t),breadth=Sin(t*PI)*.098f*sign;
                return at((axis*Cos(a)+breadth*Sin(a))*.77f,
                    (axis*Sin(a)-breadth*Cos(a))*.342f,.001f);
            }
            for(int s=-1;s<=1;s+=2)
                cloth.Seam(t=>Petal(t,s),9,thread*(j%2==0?.89f:.58f),j%2==0?sun:trim);
            cloth.Ball(Petal(1,0),Vector3.one*thread*1.74f,silver,7);
        }
        cloth.Ball(at(0,0,.002f),Vector3.one*thread*4,gold,12);
        cloth.Ball(at(0,0,.007f),Vector3.one*thread*2.85f,opal,11);
        for(int sign=-1;sign<=1;sign+=2)
        {
            cloth.Seam(t=>at(.92f*Sin(t*PI)*(.81f+.19f*t),sign*(.447f+.393f*t),0),17,thread*.64f,gold);
            cloth.Seam(t=>at(-.92f*Sin(t*PI)*(.81f+.19f*t),sign*(.447f+.393f*t),0),17,thread*.64f,gold);
            cloth.Seam(t=>at(0,sign*(.53f+.428f*t),0),12,thread,trim);
        }
    }

    static void Train(Shape cloth)
    {
        // Fan the two coat tails behind the knees. The inner folds open
        // independently over each heel at full extension.
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 Folded(float u,float t,float layer)
            {
                float a=1.46f*u, flare=t*t;
                float f=Sin(PI*t), w=Sin(11*u+2*t)*.008f+.004f*Cos(21*u-3*t);
                float r=.143f+.072f*t+.024f*flare+layer+w*(.3f+.7f*f);
                float x=r*1.06f*Sin(a)+.037f*flare-.009f*(1-t);
                float y=.009f-t*(.599f-.257f*u*u+.057f*Sin(PI*u*1.59f));
                return new(s*x,y,-r*Cos(a)-.086f*t-.037f*f);
            }
            cloth.Surface(48,51,false,(u,t)=>Folded(u,t,0),ink,
                (u,t)=>.94f+.145f*Sin(11*u+2*t)+.11f*Cos(23*u-t),s<0);
            cloth.Surface(11,44,false,(u,t)=>Folded(.861f+.139f*u,t,.002f),lining,
                (u,t)=>.74f+.19f*Cos(7*u),s<0);
            cloth.Surface(16,44,false,(u,t)=>Folded(.019f+.393f*u,t,.003f),ocean,
                (u,t)=>.76f+.19f*Sin(8*u+3*t),s<0);
            foreach(float u in new[]{.019f,.061f,.41f,.444f,.84f,.98f})
                cloth.Seam(t=>Folded(u,t,.005f),36,.0029f,u>.9f || u<.04f?sun:trim);
            for(int j=0;j<2;j++)
                cloth.Seam(u=>Folded(u,.986f-.022f*j,.005f),41,j==0?.004f:.002f,gold);
            for(int j=0;j<10;j++)
            {
                float a=.045f+.088f*j;
                cloth.Seam(u=>Folded(a+.088f*u,.963f-.045f*Sin(PI*u),.005f),9,.002f,sun);
            }
            Meridian(cloth,(x,y,d)=>Folded(.232f+.177f*x,.685f-.207f*y,.007f+d),.0022f);
        }
    }

    static void Gorget(Shape coat)
    {
        // Reserve a cloth material index for the folds directly beneath
        // the jaw. The turntable lights these with a wider penumbra.
        var scarf=ocean;
        scarf.a=.21f;
        // Three graduated folds of dyed silk roll around the neck, with
        // a higher silhouette at the back and a low V over the sternum.
        Vector3 Wrap(float u,float t,float extra)
        {
            float a=u*Tau,front=Cos(a),slope=Sin(PI*t);
            float high=.535f-.056f*front-.009f*Cos(2*a);
            float low=.376f-.077f*Pow(Abs(front),3)-.014f*front;
            // A little ease across the sternum keeps the braid outside
            // the lining and the gold yoke beneath the last fold.
            float ease=.015f*Max(0,front)*(1-Smooth((t-.2f)/.46f));
            ease+=.012f*Smooth((t-.67f)/.2f)*front*front;
            float r=.098f+.082f*t+.023f*slope+.007f*Sin(6*PI*t-.72f*Sin(a*3))+extra+ease;
            return new(Sin(a)*r,Lerp(high,low,t)+.009f*Sin(a*3+t),front*r*(.98f-.117f*t));
        }
        coat.Surface(96,48,true,(u,t)=>Wrap(u,t,0),ocean,
            (u,t)=>.69f+.24f*Sin(6*PI*t-.72f*Sin(u*Tau*3))+.127f*Cos(u*54+2*t));
        // Turn the same cloth all the way from the braid to the neck.
        // A bias-cut fold dips beneath the rim, climbs over the rolled
        // seam and falls back down behind the skin. Its crest follows
        // the base of the throat and rises higher across the nape.
        float Crest(float a,float t)=>t-.532f-.027f*Sin(2*a-.36f)-.019f*Sin(5*a);
        Vector3 Lining(float u,float t)
        {
            var edge=Wrap(u,0,0);
            float a=u*Tau,front=Cos(a);
            float crest=Crest(a,t);
            float turn=Smooth(InverseLerp(.035f,.275f,crest));
            float along=Smooth(InverseLerp(.02f,.59f,t));
            float height=.518f-.03f*front+.0029f*Sin(2*a)+.0017f*Sin(3*a-.38f);
            float r=.065f+.0028f*front+.003f*Sin(a*3-.48f)+.0018f*Cos(a*5);
            float fall=.030f*turn+.013f*Smooth(InverseLerp(.24f,.47f,crest));
            var roll=new Vector3(Sin(a)*r,height-fall,Cos(a)*r+.005f);
            float shallow=.54f+.46f*front;
            var p=Vector3.LerpUnclamped(edge,roll,t/.55f);
            p.y=Lerp(edge.y,roll.y,along)+.0079f*Bell(crest*11f)
               -.0084f*Bell((crest+.226f)*8)*(.83f+.17f*front)
               +.0026f*Sin(t*24f+1.39f*Sin(a*2+.74f)+a)*Sin(PI*t)
               +.0048f*Sin(Min(1,t*4.69f)*PI)*(1-.5f*shallow);
            return p;
        }
        coat.Surface(96,48,true,Lining,scarf,(u,t)=>{
            float d=Crest(u*Tau,t);
            float fold=.21f*Bell(d*13)-.22f*Bell((d+.226f)*11);
            float grain=.056f*Sin(t*27+u*Tau*3)+.046f*Cos(u*Tau*11-2*t);
            return (.71f+fold+grain)*(1-.66f*Smooth(InverseLerp(.015f,.194f,d)));
        },true);
        // Offset along the surface normal. At a nearly level
        // pleat a radial shift runs through the cloth and hides the thread.
        Vector3 Cord(float u,float t,float radius)
        {
            var across=Wrap(u+.001f,t,0)-Wrap(u-.001f,t,0);
            var fall=Wrap(u,t+.002f,0)-Wrap(u,t-.002f,0);
            var normal=Vector3.Cross(fall.normalized,across.normalized).normalized;
            return Wrap(u,t,0)+normal*radius*.79f;
        }
        foreach(float t in new[]{.032f,.092f,.771f,.927f,.985f})
        {
            float width=t>.98f?.004f:.002f;
            coat.Seam(u=>Cord(u,t,width),96,width,t>.9f?sun:trim,7);
        }
        var clasp=Wrap(0,.94f,.017f);
        coat.Ball(clasp,new(.031f,.039f,.012f),gold,17);
        coat.Ball(clasp+Vector3.forward*.011f,new(.025f,.032f,.01f),plate,15);
        coat.Ball(clasp+Vector3.forward*.017f,new(.013f,.018f,.011f),opal,11);
    }

    static void Diadem(Transform head,Material finish)
    {
        // A narrow chased band disappears under the waves at the temples.
        var m=new Shape();
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 Band(float t,float h=0)=>new(s*(.076f*Sin(1.58f*t)-.009f*Smooth((t-.78f)/.22f)),
                .163f+.022f*Sin(t*2.67f)+h,.085f*Cos(1.57f*t)+.004f);
            m.Seam(t=>Band(t),32,.0034f,trim,8);
            m.Seam(t=>Band(t,.008f*Sin(t*PI)),32,.0016f,sun);
            for(int j=0;j<6;j++)
            {
                float t=.089f*j;
                m.Seam(u=>Band(t+.089f*u,.005f*Sin(PI*u)),10,.0011f,sun);
            }
            m.Curve(Band(.021f),new(.023f*s,.174f,.086f),new(.026f*s,.2f,.078f),
                .0035f,.0002f,gold,11);
            m.Curve(Band(.011f),new(.019f*s,.16f,.09f),new(.024f*s,.172f,.087f),
                .0021f,.0001f,sun,9);
        }
        m.Ball(new(0,.165f,.09f),new(.009f,.012f,.003f),gold,16);
        m.Ball(new(0,.165f,.092f),new(.0062f,.009f,.004f),jewel,12);
        m.Ball(new(0,.166f,.095f),new(.0028f,.0046f,.002f),opal,11);
        m.Mount(head,Vector3.zero,finish,"Meridian diadem");
    }
}
