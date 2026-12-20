using UnityEngine;
using static UnityEngine.Mathf;

// The first two enemies share human joint locations. The anatomy under the
// decaying coat is the same skeleton the player meets on the gate road.
internal static partial class CreatureArt
{
    static readonly Color chalk=new(.691f,.592f,.429f,.31f),
        rind=new(.24f,.237f,.166f,.54f), rag=new(.123f,.038f,.028f,.14f),
        burlap=new(.042f,.049f,.06f,.18f), rust=new(.223f,.094f,.034f,.69f),
        cord=new(.294f,.182f,.081f,.22f);
    static Vector4 Knot(Vector3 p,float radius)=>new(p.x,p.y,p.z,radius);

    static Vector3 Penitent(Species kind,Transform root,Material mat,Shape body,Shape face)
    {
        bool husk=kind==Species.Husk;
        bool far=body.Reduced;
        // The cervical vertebrae meet the base of the cranium well behind
        // the jaw. The husk's head sits lower and further forwards.
        Vector3 nape=husk?new(-.017f,1.566f,.091f):new(0,1.63f,.031f);
        Vector3 Spine(float t)=>new(.008f*Sin(8*t),Lerp(.912f,nape.y-.04f,t),
            -.038f-.052f*Sin(PI*t)+.019f*Sin(2*PI*t)+nape.z*Pow(t,5));
        var neck=Spine(1);
        Tendon(body,husk?rind:Dye(chalk,.49f),39,13,1,Knot(Spine(0),.018f),
            Knot(Spine(.31f),.015f),Knot(Spine(.68f),husk?.083f:.015f),
            Knot(Spine(.84f),husk?.069f:.016f),Knot(neck,husk?.058f:.014f),
            Knot(nape+new Vector3(0,.018f,-.041f),husk?.063f:.024f));
        for(int i=0;i<23;i++)
        {
            float t=i/22f;
            var p=Spine(t);
            float r=.034f-.008f*t;
            body.Ball(p,new(r,.018f,r*.8f),Dye(chalk,.64f+.24f*Grain(i)),10);
            body.Spindle(p,p+new Vector3(.004f*Sin(i),-.021f,-1.77f*r),.012f,.004f,chalk);
            if(i%2==0)body.Ball(p+new Vector3(0,.01f,-.019f),new(r*.85f,.013f,r*.76f),Dye(chalk,.62f),9);
            if(!far)body.Spindle(p-Vector3.right*r*1.6f,p+Vector3.right*r*1.6f,.007f,.009f,Dye(chalk,.59f));
        }
        for(int s=-1;s<=1;s+=2)
        {
            // Sacrum, wing of the ilium, ischial loop and hip socket.
            body.Surface(19,14,false,(u,t)=>{
                float a=Lerp(-.6f,1.11f,u);
                return new(s*(.089f+.062f*t)*Cos(a),.907f+t*(.123f+.022f*Cos(4*u)),
                    -.008f-(.087f+.052f*t)*Sin(a));
            },chalk,(u,t)=>.47f+.52f*t+.16f*Cos(11*u));
            Tendon(body,chalk,22,9,.62f,new(.013f*s,.954f,-.083f,.026f),
                new(.089f*s,1.03f,-.095f,.02f),new(.138f*s,1.018f,-.048f,.024f),
                new(.106f*s,.928f,.001f,.045f),new(.057f*s,.865f,-.022f,.021f),
                new(.017f*s,.871f,.06f,.017f),new(0,.909f,.068f,.013f));
            body.Curve(new(.104f*s,.925f,.008f),new(.031f*s,.884f,.089f),new(0,.91f,.071f),
                .025f,.015f,Dye(chalk,.81f));

            // Ten swept ribs. Leave genuine openings between them and a
            // break where the two lowest floating ribs meet the abdomen.
            for(int j=0;j<10;j++)
            {
                var p=Spine(.793f-.041f*j);
                float b=Sin(.51f+j*.242f),y=p.y;
                float w=.091f+.083f*b;
                float rib=.0089f+.0029f*b;
                float sternum=.11f+.009f*b;
                bool broken=j>=8 || s<0 && j==6;
                var tip=broken?new Vector4(w*.77f*s,y-.071f,sternum-.06f,.001f):
                    new Vector4(.009f*s,y-.044f+.007f*j,sternum,rib);
                Tendon(body,Dye(chalk,.69f+.25f*Grain(s*11+j)),27,8,.41f,
                    Knot(p,rib),new(w*.49f*s,y+.007f,p.z-.019f,rib),
                    new(w*.88f*s,y-.013f,-.058f,rib),new(w*s,y-.036f,-.004f,rib),
                    new(w*.86f*s,y-.063f,.052f,rib),broken?tip:new(w*.43f*s,y-.061f,sternum-.003f,rib),tip);
            }
            Tendon(body,chalk,23,10,.56f,new(.012f*s,1.422f,.117f,.013f),new(.078f*s,1.451f,.087f,.016f),
                new(.163f*s,1.465f,.042f,.013f),new(.194f*s,1.45f,.006f,.021f));
            body.Surface(17,13,false,(u,t)=>new(s*Lerp(.049f,.17f,u),1.439f-(.168f-.123f*u)*t,
                -.079f-.053f*Sin(u*PI)+.049f*u+.022f*t),Dye(chalk,.7f),(u,t)=>.73f+.27f*Sin(5*u+4*t));
            body.Ball(new(.191f*s,1.442f,.003f),new(.042f,.034f,.039f),husk?rind:chalk,14);
            body.Curve(new(.193f*s,1.456f,.005f),new(.146f*s,1.409f,-.128f),
                new(.051f*s,1.37f,-.097f),.031f,.009f,chalk,14);
            PenitentLimbs(kind,root,mat,far,s);
        }
        Tendon(body,chalk,17,9,.86f,new(0,1.438f,.116f,.021f),new(0,1.366f,.115f,.019f),
            new(0,1.283f,.116f,.016f),new(0,1.207f,.108f,.007f));
        if(husk)
        {
            // Emaciated belly, half-open shirt, exposed sternum and broken
            // collar. The noose has three independently twisted strands.
            Tendon(body,rind,39,27,1.33f,new(0,.821f,0,.062f),new(0,.93f,0,.137f),
                new(.013f,1.069f,.009f,.126f),new(.02f,1.193f,-.024f,.105f),
                new(0,1.325f,-.022f,.12f),new(0,1.434f,-.013f,.12f),
                Knot(neck,.063f));
            for(int s=-1;s<=1;s+=2)
            {
                body.Ball(new(.128f*s,1.401f,-.018f),new(.103f,.091f,.104f),rind,17);
                body.Ball(new(.077f*s,1.312f,.037f),new(.079f,.112f,.072f),s<0?vein:gristle,19);
                body.Curve(neck,new(.062f*s,1.424f,.071f),new(.152f*s,1.391f,.012f),
                    .014f,.044f,Dye(rind,.64f),17,8);
            }
            for(int j=0;j<22;j++)
            {
                float n=Grain(27*j+1),x=-.119f+.182f*Grain(39*j);
                Vector3 p=new(x,1.41f-.15f*n,.133f-.041f*Abs(x/.131f));
                body.Curve(p,p+new Vector3(.024f*n,-.06f,.029f),
                    new(x*1.21f,1.15f-.14f*n,.134f-.04f*Abs(x/.121f)),.007f+.013f*n,.0005f,
                    j%4==0?rind:j%4==1?sinew:vein,16,5);
            }
            for(int j=0;j<35;j+=far?2:1)
            {
                float a=.42f+j*.153f;
                float tear=.47f+.25f*Grain(j*9)-.16f*Cos(a);
                Vector3 Cotton(float u,float t)
                {
                    float b=a+u*(far?.34f:.195f)+.082f*Sin(8*t+j);
                    float f=.024f*Cos(4*u+j)+.008f*Sin(11*t+9*b);
                    float x=.207f-.034f*t+.05f*Cos(t*Tau)+f;
                    float z=.148f+.045f*t+.027f*Cos(9*t+1.6f)+f;
                    return new(x*Sin(b),1.472f+.05f*Cos(2*b)-tear*t+.057f*Pow(t,6)*Sin(16*u+j),
                        z*Cos(b)-.032f-.072f*t*t);
                }
                body.Surface(6,17,false,Cotton,Dye(j%5==0?soot:burlap,.82f+Grain(j)),(u,t)=>.65f+.26f*Sin(6*u+j)+.17f*Sin(19*t));
                if(j%3==0)body.Seam(t=>Cotton(.12f,t),17,.0036f,Dye(cord,.52f),4);
            }
            for(int j=0;j<3;j++)
            {
                body.Seam(t=>{
                    float a=Tau*t;
                    float r=.082f+.006f*Cos(17*a+j*Tau/3);
                    return neck+new Vector3(r*Sin(a),-.028f-.021f*Cos(a)+.006f*Sin(17*a+j*Tau/3),r*Cos(a));
                },109,.008f,cord,6);
                body.Curve(neck+new Vector3(.077f,-.032f,0),new(.199f,1.571f,-.084f),
                    new(.223f,1.33f-.037f*j,-.2f),.009f,.004f,cord,21,5,.012f);
            }
            body.Ball(neck+new Vector3(.082f,-.018f,0),new(.034f,.044f,.029f),cord,14);
            RottingHead(face);
        }
        else
        {
            // The pauldron is riveted to the backplate on one side only.
            Vector3 Guard(float u,float t)
            {
                float a=Tau*u,b=.12f+1.7f*t;
                return new(-.198f+.104f*Cos(a)*Sin(b),1.439f+.094f*Cos(b)+.019f*Cos(a),
                    .008f+.127f*Sin(a)*Sin(b));
            }
            body.Surface(41,15,true,Guard,ash,(u,t)=>.72f+.21f*Sin(Tau*u*9)+.11f*Sin(12*t),true);
            body.Ball(new(-.198f,1.529f,.007f),new(.022f,.011f,.021f),rust,13);
            body.Seam(t=>Guard(t,.98f),43,.008f,rust);
            for(int j=0;j<12;j++)body.Ball(Guard(j/12f,.89f),Vector3.one*.009f,iron,8);
            for(int j=0;j<2;j++)
                body.Curve(new(-.224f,1.475f,.083f),new(-.13f,1.331f-.05f*j,.216f),
                    new(.158f,1.459f,.059f),.006f,.004f,cord,31,5);
            BareHead(face);
        }
        // Belt, hand forged buckle, narrow scraps of the road livery.
        for(int i=0;i<24;i+=far?2:1)
        {
            float a=i*Tau/24;
            float drop=(husk?.276f:.128f)+Grain(i*19)*(husk?.22f:.17f)+.14f*Cos(a*2+.68f);
            Vector3 Tabard(float u,float t)
            {
                float angle=a+(u-.5f)*(far?.69f:.344f)-.21f*t+.031f*Cos(14*t+11*u);
                float r=.158f+.074f*t+.018f*Cos(5*u+a)+.011f*Sin(14*t+a);
                return new(r*Sin(angle),.989f-t*drop+.032f*Pow(t,5)*Sin(u*17+i),
                    (.8f*r+.065f*t)*Cos(angle)-.083f*t*t);
            }
            body.Surface(6,11,false,Tabard,Dye((i%4==1 || husk)?soot:rag,.48f+1.21f*Grain(i*128)),
                (u,t)=>.74f+.31f*Cos(6*u+i)-.18f*t);
            if(!far && i%3==0)body.Seam(t=>Tabard(.31f,t),12,.0031f,Dye(cord,.64f),4);
        }
        body.Band(soot,36,.025f,(.96f,.183f,.151f,0),(.986f,.192f,.149f,0),(1.012f,.178f,.143f,0));
        body.Seam(t=>new(.046f*Cos(Tau*t),.985f+.029f*Sin(Tau*t),.153f),23,.0085f,iron);
        body.Spindle(new(-.045f,.985f,.157f),new(.024f,.996f,.161f),.007f,.004f,iron);
        return nape;
    }

    static void BareHead(Shape face)
    {
        // Hollow out the eye sockets, narrow the temples and leave a high
        // irregular ridge over each orbit. The jaw is a separate open loop.
        var vault=new Vector4[]{
            new(-.057f,.029f,.02f,.053f),new(-.043f,.043f,.041f,.046f),
            new(-.018f,.063f,.073f,.004f),new(.008f,.078f,.09f,-.007f),
            new(.041f,.083f,.107f,-.012f),new(.079f,.084f,.097f,-.013f),
            new(.113f,.069f,.077f,-.016f),new(.136f,.04f,.044f,-.021f),new(.144f,.001f,.001f,-.017f)
        };
        face.Surface(82,52,true,(u,t)=>{
            var p=Shape.Profile(vault,t);
            float a=Tau*u,x=Sin(a)*p.y,y=p.x;
            float d=Gauss((Abs(x)-.038f)/.027f)*Gauss((y-.015f)/.022f);
            float nose=Gauss(x/.012f)*Gauss((y+.023f)/.019f);
            float wave=.0015f*Sin(y*163+13*a)+.002f*Cos(y*41-7*a);
            return new(x,y,p.w+p.z*Cos(a)+wave-Clamp01(4*Cos(a))*(.047f*d+.036f*nose));
        },chalk,(u,t)=>.65f+.32f*t+.113f*Sin(37*u),true);
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 Socket(float t,float width,float deep)
            {
                float a=Tau*t;
                float b=Cos(a),h=Sin(a);
                return new((.036f+Sign(b)*Pow(Abs(b),.77f)*.028f*width)*s,
                    .013f+Sign(h)*Pow(Abs(h),.77f)*.022f*width+.0081f*b+.0019f*Sin(3*a),
                    .083f-.019f*b+.005f*h-deep);
            }
            face.Surface(29,9,true,(u,t)=>Socket(u,t,.019f*(1-t)+.003f),hollow);
            face.Seam(t=>Socket(t,1.08f,.004f),27,.0059f,Dye(chalk,.61f),6);
            face.Ball(Socket(0,0,.012f),new(.0053f,.0061f,.004f),new(3.64f,.69f,.11f,.8f),10);
            face.Ball(new(.006f*s,-.022f,.079f),new(.006f,.017f,.0031f),hollow,15,Quaternion.Euler(0,0,-16*s));
            face.Curve(new(.003f*s,.038f,.092f),new(.042f*s,.064f,.083f),
                new(.077f*s,.024f,.036f),.013f,.009f,Dye(chalk,.89f),16);
            Tendon(face,chalk,16,9,.54f,new(.048f*s,-.018f,.074f,.009f),new(.077f*s,-.017f,.048f,.015f),
                new(.083f*s,-.007f,.018f,.009f),new(.071f*s,.007f,-.029f,.012f));
            Tendon(face,chalk,21,9,.89f,new(.056f*s,-.006f,-.006f,.009f),new(.058f*s,-.059f,.01f,.014f),
                new(.042f*s,-.088f,.037f,.011f),new(.025f*s,-.099f,.059f,.014f),
                new(.001f*s,-.096f,.069f,.016f));
            face.Curve(new(.05f*s,-.013f,.066f),new(.039f*s,-.029f,.062f),
                new(.031f*s,-.051f,.082f),.016f,.009f,chalk,12);
            Teeth(face,s,false);
        }
        // A fine fracture in the parietal plate and a dark temporal seam.
        for(int i=0;i<15 && !face.Reduced;i++)
        {
            float u=i/15f;
            var p=new Vector3(.061f-.068f*u,.092f+.049f*u,.052f-.073f*u);
            face.Curve(p,p+new Vector3(-.004f,.003f,.002f),p+new Vector3(-.006f,.003f,-.006f),.001f,.0006f,soot,3,3);
        }
    }

    static void Teeth(Shape face,int s,bool rotting)
    {
        for(int j=0;j<7;j++)
        {
            if(s<0 && j==3 || rotting && s>0 && (j==1 || j==4))continue;
            float a=(j+.57f)*.222f;
            float x=s*.032f*Sin(a),z=.045f+.04f*Cos(a);
            float l=Grain(j*13+s)*.004f;
            var tint=Dye(chalk,.67f+.38f*Grain(j*5));
            face.Ball(new(x,-.052f-l,z),new(.0046f,.0093f,.006f),tint,9,Quaternion.Euler(5,-s*13*j,4*j));
            face.Ball(new(x,-.078f+l,z-.012f),new(.0039f,.0095f,.0057f),tint,9,Quaternion.Euler(-20,-s*13*j,0));
        }
    }

    static void RottingHead(Shape face)
    {
        Effigy(face,new(0,0,.004f),.119f,Quaternion.Euler(0,-4,3),rind,true);
        face.Ball(new(0,.036f,-.041f),new(.085f,.101f,.081f),rind,31);
        face.Ball(new(0,-.087f,.078f),new(.039f,.034f,.006f),hollow,17);
        face.Seam(t=>new(.039f*Cos(Tau*t)+.003f*Sin(31*t),-.088f+.038f*Sin(Tau*t),.077f+.004f*Sin(23*t)),
            42,.005f,Dye(gristle,.68f),6);
        for(int s=-1;s<=1;s+=2)
        {
            float x=.035f*s;
            face.Ball(new(x,.012f,.074f),new(.022f,.014f,.011f),Dye(vein,.46f),17);
            face.Ball(new(x,.012f,.079f),new(.0125f,.009f,.011f),s<0?Dye(nacre,.72f):hollow,15);
            face.Ball(new(x,.012f,.090f),new(.003f,.004f,.002f),s<0?hollow:new(2.82f,.43f,.079f,.47f),9);
            face.Curve(new(.009f*s,.017f,.081f),new(.048f*s,.043f,.09f),
                new(.072f*s,.014f,.039f),.009f,.004f,Dye(rind,.71f),17);
            face.Ball(new(s*.08f,-.002f,-.016f),new(.019f,.031f,.016f),rind,12);
            for(int j=0;j<7;j++)
            {
                float k=Grain(j*13+s);
                face.Curve(new(.041f*s,-.011f-j*.007f,.071f),new(s*(.063f+.009f*k),-.038f-j*.008f,.072f),
                    new(.039f*s,-.125f+.026f*k,.05f),.004f+.002f*k,.001f,s>0?gristle:rind,14,5);
            }
            for(int j=0;j<5;j++)
            {
                float xTooth=(.0045f+j*.0072f)*s,z=.087f-.002f*j;
                if(!(j==2 && s>0))face.Ball(new(xTooth,-.056f,.086f-.0006f*j*j),
                    new(.0042f,.009f,.006f),Dye(chalk,.68f),9);
                if(j==1 || j==4)continue;
                face.Ball(new(xTooth,-.114f,z),new(.0042f,.009f,.008f),Dye(chalk,.57f),9);
            }
            for(int j=0;j<76;j+=face.Reduced?5:1)
            {
                float a=.96f+Grain(14*j+s)*2.44f;
                float t=Grain(31*j+s);
                var p=new Vector3(.074f*s*Sin(a),.065f+.073f*t,.091f*Cos(a)-.023f);
                Lock(face,p,new(.023f*s*Sin(a),-.11f-.143f*Grain(j*s+13),-.053f),
                    new(.012f*s,.032f,.028f*Cos(a)),.008f,Dye(soot,.81f+Grain(22*j)),j+s*17);
            }
        }
    }

    static void PenitentLimbs(Species kind,Transform root,Material mat,bool far,int s)
    {
        bool husk=kind==Species.Husk;
        var leg=new Shape(far);
        Vector3 knee=new(.008f*s,-.411f,.127f),ankle=new(.019f*s,-.839f,-.011f);
        // Femoral neck, patella and a separate fibula give the shins daylight.
        Tendon(leg,chalk,25,11,.79f,new(-.023f*s,.018f,-.009f,.027f),new(.032f*s,-.029f,.008f,.039f),
            new(.024f*s,-.128f,.048f,.019f),new(.007f*s,-.334f,.113f,.024f),Knot(knee,.04f));
        Tendon(leg,chalk,25,11,.56f,Knot(knee,.034f),Knot(knee+new Vector3(.004f*s,-.046f,-.016f),.037f),
            new(.008f*s,-.614f,.053f,.019f),new(.023f*s,-.77f,.001f,.015f),Knot(ankle,.027f));
        leg.Curve(knee+new Vector3(.026f*s,-.037f,-.032f),new(.06f*s,-.607f,.012f),
            ankle+new Vector3(.02f*s,0,0),.011f,.009f,chalk,14);
        leg.Ball(knee+Vector3.forward*.031f,new(.029f,.033f,.018f),Dye(chalk,.9f),15);
        if(husk)
        {
            Tendon(leg,rind,30,15,1.56f,new(0,.036f,0,.068f),new(.014f*s,-.093f,.028f,.091f),
                new(.016f*s,-.29f,.092f,.064f),Knot(knee,.052f),
                new(.014f*s,-.521f,.051f,s<0?.068f:.039f),new(.019f*s,-.649f,.011f,.041f),
                Knot(ankle,.032f));
            leg.Curve(knee+new Vector3(.037f*s,-.019f,.041f),new(.047f*s,-.546f,.092f),
                ankle+new Vector3(.022f*s,.021f,.012f),.015f,.005f,sinew,17);
            Tendon(leg,burlap,22,15,1.24f,new(0,.012f,0,.08f),new(0,-.091f,.019f,.119f),
                new(.016f*s,-.202f,.053f,.114f),new(.018f*s,-.33f,.095f,.093f));
            for(int j=0;j<15;j++)
            {
                float a=Tau*j/15;
                Vector3 p=new(.015f*s+.086f*Sin(a),-.286f,.083f+.089f*Cos(a));
                leg.Curve(p,p+new Vector3(.017f*Sin(a),-.11f,.051f),
                    p+new Vector3(.024f*Sin(a),-.077f-.132f*Grain(j+2),.061f),.017f,.001f,burlap,9);
            }
        }
        int heel=leg.VertexCount;
        var toe=husk?rind:chalk;
        leg.Ball(ankle+new Vector3(0,-.039f,-.009f),new(.038f,.043f,.058f),toe,15);
        for(int i=0;i<5;i++)
        {
            float x=(i-2)*.02f*s;
            var end=ankle+new Vector3(x,-.067f,.145f-i*.006f);
            leg.Curve(ankle+new Vector3(0,-.015f,.015f),ankle+new Vector3(x,-.014f,.081f),end,
                husk?.024f:.012f,husk?.019f:.009f,toe,9,6);
            leg.Curve(end,end+new Vector3(.002f*s,.008f,.032f),end+new Vector3(.004f*s,-.012f,.047f),
                husk?.013f:.01f,.006f,toe,6,6);
        }
        BeastRig.Mount(leg,root,new(.103f*s,.925f,.006f),mat,"Leg",kind,knee,ankle,heel);

        var arm=new Shape(far);
        Vector3 elbow=new(.028f*s,-.308f,-.057f),wrist=new(.052f*s,-.568f,.034f);
        Tendon(arm,chalk,21,10,.64f,new(0,.019f,0,.03f),new(.009f*s,-.026f,-.006f,.035f),
            new(.021f*s,-.082f,-.016f,.016f),new(.013f*s,-.236f,-.045f,.014f),
            Knot(elbow,.024f));
        arm.Ball(elbow,new(.031f,.027f,.025f),Dye(chalk,.79f),14);
        for(int j=-1;j<=1;j+=2)
        {
            var off=new Vector3(.013f*s,0,.013f*j);
            arm.Curve(elbow+off,Vector3.Lerp(elbow,wrist,.54f)+off*1.57f,
                wrist+new Vector3(s*j*.012f,0,.013f*j),.0135f,.011f,Dye(chalk,.9f),14);
        }
        if(husk)
        {
            Tendon(arm,rind,29,15,1,new(0,.061f,.006f,.016f),new(.01f*s,-.012f,-.018f,.082f),
                new(.021f*s,-.146f,-.028f,.053f),Knot(elbow,.038f),
                new(.041f*s,-.393f,-.035f,.047f),Knot(wrist,.026f));
            for(int j=0;j<9;j++)
            {
                float a=j*.51f;
                var p=elbow+new Vector3(s*.046f*Sin(a),-.046f,.035f*Cos(a));
                arm.Curve(p,p+new Vector3(.021f*s,-.071f,.022f),wrist+new Vector3(.02f*s,0,0),
                    .006f,.002f,j%4==0?vein:gristle,14);
            }
            if(s<0)Tendon(arm,burlap,17,15,1.51f,new(0,.071f,.006f,.011f),
                new(.012f*s,.037f,-.018f,.096f),new(.016f*s,-.086f,-.019f,.098f),new(.023f*s,-.23f,-.025f,.074f));
        }
        else
        {
            arm.Spindle(Vector3.Lerp(elbow,wrist,.55f),Vector3.Lerp(elbow,wrist,.82f),.035f,.034f,soot,12);
            for(int j=0;j<5;j++)
            {
                var p=Vector3.Lerp(elbow,wrist,.58f+.053f*j);
                arm.Seam(t=>p+new Vector3(.036f*Cos(Tau*t),.009f*Sin(Tau*t),.034f*Sin(Tau*t)),
                    13,.006f,j==0?iron:soot);
            }
        }
        int hand=arm.VertexCount;
        bool grip=s>0 && !husk;
        var palm=wrist+new Vector3(.005f*s,-.058f,.024f);
        if(husk)
        {
            arm.Ball(wrist,new(.025f,.031f,.029f),Dye(rind,.73f),14);
            arm.Ball(palm,new(.024f,.058f,.047f),rind,14);
        }
        else arm.Ball(wrist,new(.019f,.023f,.031f),chalk,13);
        for(int i=0;i<5;i++)
        {
            float f=i-2;
            var knuckle=palm+new Vector3(.005f*s,i==4?.018f:-.018f,.023f*f);
            var tip=palm+new Vector3(-s*(grip?.034f:.017f),grip?-.006f:-.123f+.019f*Abs(f),.033f*f+.023f);
            if(i==4)tip=palm+new Vector3(-.042f*s,-.039f,.03f);
            arm.Curve(wrist,wrist+new Vector3(.009f*s,-.031f,.018f*f),knuckle,
                husk?.014f:.0079f,.009f,toe,8);
            arm.Ball(knuckle,Vector3.one*(husk?.013f:.009f),toe,8);
            var hinge=knuckle+new Vector3(-.012f*s,grip?-.018f:-.049f,.008f);
            arm.Curve(knuckle,hinge,tip,.009f,.005f,toe,10,6);
            if(husk)arm.Curve(tip,tip+Vector3.down*.025f,tip+new Vector3(-.018f*s,-.03f,-.006f),
                .006f,.0001f,claw);
        }
        if(grip)Cleaver(arm,palm+new Vector3(-.019f,-.01f,0));
        else if(!husk)
        {
            // A cut length of prayer cord hangs from the empty wrist.
            Vector3 Loop(float t)=>wrist+new Vector3(-.04f*s*Cos(Tau*t),-.324f*Sin(PI*t),.049f*Cos(Tau*t));
            arm.Seam(Loop,28,.003f,cord,4);
            for(int i=0;i<12;i++)arm.Ball(Loop(i/12f),Vector3.one*.009f,iron,8);
        }
        BeastRig.Mount(arm,root,new(.198f*s,1.443f-(husk&&s>0?.049f:0),.001f),mat,
            "Arm",kind,elbow,wrist,hand);
    }

    // Share the chipped cutting edge with the glint in the counterstroke.
    static Vector3 CleaverFace(float u,float t)
    {
        float nick=.018f*Gauss((t-.59f)*63)+.014f*Gauss((t-.77f)*49)+.006f*Sin(91*t);
        float w=Lerp(.043f,.098f,t)*SmoothStep(0,1,(1-t)*4);
        return new Vector3(.009f*Sin(PI*u),.091f*t*t+w*(u*2-1)+nick*(1-u),.111f+.684f*t);
    }
    internal static Vector3 CleaverEdge(float t)=>new Vector3(-.014f,-.068f,.024f)+CleaverFace(0,t);

    static void Cleaver(Shape m,Vector3 at)
    {
        var bevel=new Color(.417f,.447f,.431f,.79f);
        var steel=new Color(.171f,.184f,.196f,.73f);
        m.Spindle(at-Vector3.forward*.136f,at+Vector3.forward*.137f,.017f,.021f,soot,12);
        m.Ball(at-Vector3.forward*.133f,new(.032f,.036f,.045f),iron,13);
        m.Curve(at+new Vector3(0,-.126f,.123f),at+new Vector3(0,0,.063f),
            at+new Vector3(0,.116f,.137f),.016f,.013f,rust,16,8);
        for(int i=0;i<10;i++)
        {
            float z=-.101f+i*.021f;
            m.Seam(t=>at+new Vector3(.019f*Sin(Tau*t),.019f*Cos(Tau*t),z+.008f*t),11,.0041f,cord,4);
        }
        // A long weighted belly, chipped bevel and raised central ridge.
        Vector3 Blade(float u,float t)=>at+CleaverFace(u,t);
        for(int s=-1;s<=1;s+=2)
        {
            m.Surface(8,53,false,(u,t)=>Vector3.Scale(Blade(u,t)-at,new(s,1,1))+at,
                steel,null,s>0,(u,t)=>u<.1f?bevel:Color.Lerp(steel,rust,Clamp01(.35f+Sin(t*16+u*4)*Cos(t*47-u*13))));
            m.Seam(t=>Blade(.82f,t)+Vector3.right*.004f*s,32,.0021f,rust,4);
        }
    }
}
