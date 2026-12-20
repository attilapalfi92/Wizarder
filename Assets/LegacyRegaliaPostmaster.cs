using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    // The quill belongs to the opposing hand to the cleaver. Its separate
    // socket lets him write with the wrist while the cape follows his ribs.
    internal static void FitQuill(Mob m,Renderer source=null)
    {
        if(!m.quill)
        {
            Transform wrist=null;
            for(int i=0;i<m.joints.Length;i++)
            {
                if(m.parts[i]!="Arm")continue;
                var socket=m.joints[i].Find("Elbow/Wrist");
                if(m.bind[i].x<0)wrist=socket;
                else m.cleaver=socket;
            }
            if(!wrist || !m.cleaver)throw new System.InvalidOperationException("Missing Postmaster wrist");
            if(source)m.quill=Object.Instantiate(source,wrist,false);
            else
            {
                var pen=new Shape();
                Vestment.Pen(pen);
                pen.ShadeFolds();
                m.quill=pen.Mount(wrist,Vector3.zero,m.regalia.sharedMaterial,"The dead letter quill").GetComponent<Renderer>();
            }
            m.quill.gameObject.layer=m.regalia.gameObject.layer;
        }
        m.quill.SetPropertyBlock(null);
        m.quill.enabled=true;
    }

    static partial class Vestment
    {
        static readonly Color Wax=new(.768f,.026f,.013f,.729f);
        // A convex vane with a dark inset edge, a raised central shaft and
        // occasional missing barbs. Anchor both edges to the same sway.
        static void Flight(Shape m,Vector3 root,Vector3 end,Vector3 bend,float width,int i,Color dye)
        {
            Vector3 side=Vector3.Cross(F,end-root).normalized;
            float sway=.034f+.034f*Noise(i+3);
            int slit=5+i%4;
            m.Surface(6,11,false,(u,t)=>{
                float x=2*u-1;
                float r=width*Pow(Max(0,Sin(PI*Pow(t,1.25f))),.58f);
                if(RoundToInt(t*11)==slit && x>.6f)r*=.34f;
                return Vector3.Lerp(root,end,t)+bend*(t*(1-t)*4)
                    +side*(x*r)+F*(r*(.37f-.26f*Abs(x)-.21f*x*x));
            },dye,attributes:(u,t)=>{
                float a=Abs(2*u-1);
                Color vane=Tone(dye,a<.1f?2.77f:a>.89f?.41f:u>.5f?.85f:1.31f);
                if(t>.87f && i%4==0)vane=Tone(WhiteGold,.58f);
                return Loose(vane,sway*t*t);
            });
        }
        static void Postmaster(Shape m)
        {
            Color jet=new(.024f,.047f,.076f,.71f),blue=new(.036f,.116f,.127f,.71f),
                hide=new(.211f,.067f,.029f,.36f);
            // Two overlapping fans. Shorter upper coverts hide the roots,
            // leaving a genuine scalloped outline all the way to the wrist.
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 root=new(.087f*s,1.377f,-.134f);
                Vector3 Joint(float t)=>root+new Vector3(.536f*s*t,.305f*t+.064f*Sin(t*PI),-.138f*t);
                m.Seam(Joint,15,.047f,Ink,9);
                m.Seam(t=>Joint(t)+new Vector3(.009f*s,.031f,.027f),13,.015f,Bronze,7);
                for(int j=0;j<12;j++)
                {
                    float f=j/11f,cut=.048f*Noise(17*j+s);
                    Vector3 tip=new(s*(.352f+.761f*Sin(f*2.009f)+cut),.62f+1.425f*f-cut,
                        -.408f-.176f*f-.092f*Cos(f*PI));
                    Flight(m,Joint(.054f+.88f*f),tip,new(.026f*s,.057f+.049f*f,-.017f),
                        .114f-.043f*f,j,Tone(j%3==1?blue:jet,.68f+.57f*Noise(j+9)));
                }
                for(int j=0;j<10;j++)
                {
                    float f=j/9f;
                    Flight(m,Joint(.91f*f)+.037f*F,
                        new(s*(.303f+.581f*Sin(f*2.08f)),.933f+.784f*f,-.323f-.085f*f),
                        new(.021f*s,.028f,.012f),.078f,j+1,Tone(jet,1+.55f*Noise(j)));
                }
                // Ragged long train down the back.
                for(int j=0;j<5;j++)
                {
                    float d=(j+.27f)/5;
                    Flight(m,root+U*.083f+R*(s*(d-.5f)*.173f),
                        new(.322f*d*s,.302f+.485f*d+.18f*Noise(3*j+s),-.339f-.154f*d),
                        new(.053f*d*s,-.011f,-.021f),.086f,j+1,Tone(jet,.73f+.52f*Noise(j)));
                }
                for(int j=0;j<7;j++)
                {
                    float a=j/6f;
                    Flight(m,new(.086f*s,1.506f,-.006f),
                        new((.112f+.258f*a)*s,1.294f+.244f*a,.131f-.198f*a*a),
                        new(.011f*s,.028f,.014f),.049f,j+1,j%3==0?blue:jet);
                }
                Vector3 brooch=new(.14f*s,1.451f,.106f);
                m.Ball(brooch,new(.041f,.042f,.022f),Bronze,11);
                m.Seam(t=>brooch+F*.015f+Dial(t)*.031f,17,.005f,WhiteGold);
                m.Ball(brooch+F*.022f,new(.019f,.019f,.012f),Wax,10);
                m.Curve(brooch,new(.089f*s,1.374f,.166f),new(0,1.371f,.155f),.005f,.006f,WhiteGold,9);
            }
            // The cowl narrows at the temples but leaves eye sockets and
            // teeth visible through the whole live head animation.
            Vector4[] folds={
                new(1.416f,.212f,.181f,-.017f),new(1.532f,.142f,.165f,-.021f),
                new(1.623f,.121f,.154f,.007f),new(1.717f,.124f,.166f,.02f),
                new(1.787f,.093f,.153f,.022f),new(1.834f,.048f,.082f,-.018f),
                new(1.857f,.002f,.003f,-.087f)};
            Vector3 Cowl(float u,float t)
            {
                var p=Shape.Profile(folds,t);
                float cut=.167f*(1-SmoothStep(0,1,InverseLerp(.47f,.704f,t)));
                float a=Tau*Lerp(cut,1-cut,u);
                float k=1+.045f*Sin(a*8+4*t)+.033f*Cos(a*13-3*t);
                return new(Sin(a)*p.y*k,p.x,p.w+Cos(a)*p.z*k);
            }
            m.Surface(37,25,false,Cowl,jet,(u,t)=>.91f+.18f*Sin(8*u*Tau+3*t));
            for(int n=0;n<2;n++)
            {
                m.Seam(t=>Cowl(n,t*.691f),23,.008f,Bronze);
                m.Seam(t=>Cowl(n==0?.011f:.989f,t*.693f),23,.003f,WhiteGold);
            }
            // A bandolier and flap-closed leather dispatch bag. Three
            // individually sealed rolls poke out of its left side.
            Vector3 Strap(float t)=>new(-.149f+.329f*t,1.468f-.486f*t,.098f+.07f*Sin(PI*t));
            m.Surface(4,15,false,(u,t)=>Strap(t)+new Vector3(.044f,.031f,.003f)*(u-.5f),hide);
            m.Seam(t=>Strap(t)+new Vector3(.017f,.013f,.002f),17,.003f,WhiteGold);
            Vector3 bag=new(.159f,.946f,.078f);
            m.Ball(bag,new(.133f,.138f,.085f),hide,12);
            m.Surface(11,6,false,(u,t)=>bag+new Vector3(.239f*(u-.5f),
                .104f-.129f*t+.03f*Abs(2*u-1),.091f-.034f*Pow(1-t,3)),Tone(hide,1.41f));
            m.Ball(bag+.101f*F,new(.034f,.034f,.011f),Wax,12);
            m.Seam(t=>bag+F*.11f+Dial(t)*.022f,15,.0027f,WhiteGold);
            for(int j=0;j<3;j++)
            {
                Vector3 p=bag+new Vector3((j-1)*.048f,.041f,.012f),
                    dir=new(.04f*(j-1),.166f+.033f*Noise(j),-.021f);
                m.Spindle(p,p+dir,.023f,.021f,Pale,11);
                m.Spindle(p+dir*.693f,p+dir*.776f,.024f,.024f,Wine,11);
                m.Ball(p+dir*.734f+F*.022f,new(.012f,.014f,.007f),Wax,8);
                m.Ball(p+dir,new(.019f,.008f,.018f),Tone(hide,.48f),8);
            }
            Drop(m,new(0,1.375f,.161f),new(0,1.279f,.174f),.026f,WhiteGold);
        }

        internal static void Pen(Shape m)
        {
            Vector3 grip=new(.014f,-.076f,.024f);
            Vector3 Spine(float t)=>grip+F*(.118f+.742f*t)-R*(.043f*t+.178f*t*t)+U*(.039f*t*t);
            m.Spindle(grip-.193f*F,grip+.171f*F,.014f,.018f,Bronze);
            m.Spindle(grip-.065f*F,grip+.076f*F,.02f,.021f,Ink);
            for(int i=-1;i<=1;i+=2)
                m.Spindle(grip+(.082f*i-.011f)*F,grip+(.082f*i+.011f)*F,.024f,.024f,WhiteGold,10);
            m.Spindle(grip-.169f*F,grip-.265f*F,.032f,.002f,WhiteGold);
            m.Ball(grip-.266f*F,new(.014f,.014f,.02f),Wax,8);
            m.Seam(Spine,19,.009f,Bronze);
            // Split the barbs at the ends. The two sides leave a dark
            // spine through the long bright silhouette of the writing hand.
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<16;j++)
            {
                float a=j*.053f;
                m.Surface(3,3,false,(u,t)=>{
                    float v=a+u*.061f,w=.105f*Sin(PI*(.1f+v));
                    return Spine(v+t*(.108f+.022f*Noise(j+s)))+s*t*w*R+t*t*.017f*U;
                },j is 4 or 5 or 13?Wine:Pale,(u,t)=>.72f+.12f*u+.32f*t);
            }
        }
    }
}
