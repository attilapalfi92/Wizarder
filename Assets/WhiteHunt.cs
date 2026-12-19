using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    static readonly Color wool=new(.418f,.456f,.46f,.22f),
        slate=new(.049f,.049f,.059f,.32f), glass=new(.021f,.039f,.051f,1.42f),
        quartz=new(.159f,.337f,.42f,1.33f), tawny=new(.254f,.131f,.047f,.18f);

    // Flat faces, chipped shoulders and an off-axis point. The extra
    // resin channel carries a polished sky reflection along the facets.
    static void Splinter(Shape m,Vector3 p,Vector3 d,float w,Color tint,int seed)
    {
        var axis=d.normalized;
        var right=Vector3.Cross(axis,Abs(axis.y)>.93f?Vector3.forward:Vector3.up).normalized;
        var front=Vector3.Cross(axis,right);
        float phase=Tau*Grain(seed);
        Vector3 Ring(int j,bool tip)
        {
            float a=phase+Tau*j/5;
            float r=w*(tip?.63f:.95f)*(.81f+.32f*Grain(17*(j%5)+seed));
            return p+(r*Cos(a))*right+(r*.73f*Sin(a))*front+
                d*(tip?.61f+.16f*Sin(3*a):-.061f);
        }
        for(int i=0;i<5;i++)
        {
            var a=Ring(i,true);
            var b=Ring(i+1,true);
            m.Ribbon(Ring(i,false),Ring(i+1,false),b,a,Dye(tint,.64f+.91f*Grain(i+seed)));
            var point=p+d+right*w*.184f;
            m.Ribbon(a,b,point,point,Dye(tint,1.16f+.51f*Grain(i*9+seed)));
        }
    }

    static Vector3 HighlandsBeast(Species kind,Transform root,Material mat,Shape body,Shape face,
        System.Action<Shape,Vector3,string> mount)
    {
        bool ram=kind==Species.Ram,far=body.Reduced;
        var hair=ram?wool:tawny;
        var hide=ram?Dye(wool,.62f):Dye(tawny,.58f);
        var head=ram?new Vector3(0,1.279f,.647f):new Vector3(0,.951f,.594f);
        var sections=ram?new Vector4[]{
            new(-.866f,.019f,.014f,.966f),new(-.683f,.233f,.257f,.911f),
            new(-.452f,.307f,.333f,.907f),new(-.127f,.289f,.329f,.941f),
            new(.178f,.348f,.391f,.974f),new(.378f,.298f,.416f,1.008f),
            new(.472f,.21f,.312f,1.091f),new(.618f,.142f,.171f,1.251f),new(.704f,.041f,.038f,1.301f)
        }:new Vector4[]{
            new(-.729f,.039f,.069f,.753f),new(-.579f,.174f,.186f,.703f),
            new(-.367f,.213f,.217f,.692f),new(-.163f,.147f,.186f,.754f),
            new(.105f,.207f,.287f,.731f),new(.291f,.219f,.288f,.776f),
            new(.394f,.156f,.237f,.838f),new(.531f,.136f,.181f,.914f),new(.702f,.041f,.047f,.956f)
        };
        Carve(body,hide,.41f,sections);
        // The lighter lower coat on the ibex hangs straight down, whereas
        // the short tawny hackles on the desert runner blow towards its hips.
        for(int i=0;i<(ram?1190:697);i+=far?4:1)
        {
            float a=i*2.4f,f=Grain(3*i+4),h=Grain(81*i+17);
            var ring=Shape.Profile(sections,f);
            var p=new Vector3(ring.y*Cos(a),ring.w+ring.z*Sin(a),ring.x);
            var to=ram?new Vector3(.105f*Cos(a),-.141f-.191f*h,-.086f):
                new Vector3(.067f*Cos(a),-.056f+.086f*Sin(a),-.184f*h-.082f);
            var bow=new Vector3(.032f*Cos(a),.043f*Sin(a)+.034f,0);
            var tint=i%9==0?slate:hair;
            Lock(body,p,to,bow,(ram?.027f:.016f)*(.51f+.67f*h),Dye(tint,.7f+.61f*h),31*i+8);
        }
        for(int s=-1;s<=1;s+=2)
        {
            HighlandLeg(root,mat,kind,s,true,far,hide,hair);
            HighlandLeg(root,mat,kind,s,false,far,hide,hair);
            if(ram)
            {
                body.Curve(new(.127f*s,1.315f,.598f),new(.328f*s,.899f,.556f),new(0,.712f,.609f),
                    .037f,.027f,soot,27);
                body.Curve(new(.127f*s,1.305f,.617f),new(.331f*s,.877f,.572f),new(0,.716f,.626f),
                    .006f,.006f,iron,27);
                for(int j=0;j<11;j++)
                {
                    float n=Grain(j*7+s);
                    var p=new Vector3(.16f*s,1.235f-.109f*n,.439f-.293f*j/11);
                    Splinter(body,p,new(s*(.147f+.109f*n),.15f-.07f*n,-.173f),.041f,quartz,31*j+s);
                }
            }
            else
            {
                for(int i=0;i<16;i++)
                {
                    float t=.096f+i*.047f;
                    var p=Shape.Profile(sections,t);
                    float n=Grain(s+i*37);
                    var basePt=new Vector3(p.y*.51f*s,p.w+.68f*p.z,p.x);
                    var blade=new Vector3(s*(.08f+.135f*n),(.151f+.23f*n)*(.35f+.92f*t),-.147f-.192f*n);
                    Splinter(body,basePt,blade,.057f+.026f*n,glass,i*71+s);
                    if(i%4==0)body.Curve(basePt,basePt+.37f*blade+Vector3.right*s*.046f,basePt+blade*.77f,
                        .006f,.0004f,new(3.01f,.482f,.043f,.74f),12,4);
                }
            }
        }
        Vector4[] bridge;
        if(ram)
        {
            bridge=new Vector4[]{new(-.242f,.057f,.047f,.031f),
                new(-.112f,.147f,.198f,.031f),new(.052f,.174f,.209f,.012f),
                new(.184f,.129f,.147f,-.048f),new(.309f,.108f,.128f,-.109f),
                new(.419f,.073f,.062f,-.154f),new(.449f,.033f,.011f,-.173f)};
            Carve(face,Dye(slate,1.53f),.41f,bridge);
            Carve(face,Dye(wool,.39f),.37f,new(.139f,.089f,.068f,-.117f),new(.241f,.101f,.069f,-.184f),
                new(.338f,.081f,.042f,-.236f),new(.417f,.064f,.027f,-.264f),new(.454f,.02f,.009f,-.248f));
            // The cleft runs from the nose down to the lower lip. The
            // muzzle and jaw stay separate in a front-facing charge.
            face.Curve(new(0,-.117f,.437f),new(0,-.171f,.509f),new(0,-.238f,.473f),.009f,.002f,hollow,11,5);
            var bell=new Shape(far);
            bell.Surface(33,22,true,(u,t)=>{
                float r=.032f+.071f*t*t+.01f*Cos(3*Tau*t);
                return new(Cos(Tau*u)*r,-.167f*t,Sin(Tau*u)*r);
            },iron,(u,t)=>.79f+.19f*Cos(11*Tau*u));
            bell.Ball(new(0,-.169f,0),new(.108f,.01f,.108f),soot,19);
            bell.Ball(new(0,-.182f,0),new(.017f,.028f,.018f),iron,11);
            mount(bell,new(0,.731f,.623f),"Chime");
            for(int s=-1;s<=1;s+=2)
            {
                FrostHorn(face,s);
                var spot=new Vector3(.038f*s,-.176f,.419f);
                face.Ball(spot,new(.058f,.059f,.064f),Dye(slate,1.51f),19,Quaternion.Euler(8,21*s,9*s));
                face.Ball(spot+new Vector3(-.009f*s,-.023f,.026f),new(.041f,.039f,.039f),Dye(wool,.47f),17);
                var nostril=spot+new Vector3(.019f*s,.024f,.056f);
                var slant=Quaternion.Euler(1,23*s,31*s);
                face.Ball(nostril,new(.031f,.014f,.008f),hollow,15,slant);
                face.Curve(nostril+slant*new Vector3(-.033f*s,0,.002f),nostril+new Vector3(.012f*s,.039f,0),
                    nostril+slant*new Vector3(.038f*s,-.006f,-.009f),.008f,.003f,slate,12);
                face.Curve(new(0,-.239f,.466f),new(.129f*s,-.258f,.457f),new(.105f*s,-.167f,.213f),
                    .009f,.011f,hollow,19);
                // The ears hang just below the turn of the horns.
                Vector3 Ear(float u,float t)
                {
                    float f=Sin(PI*t);
                    return new(s*(.105f+.252f*t),.027f-.102f*t+(u-.5f)*.126f*f,
                        .014f-.119f*t+.107f*f*(1-Sin(PI*u)));
                }
                face.Surface(19,14,false,Ear,slate,(u,t)=>.67f+.47f*Sin(PI*t)*Sin(PI*u));
                for(int j=0;j<2;j++)face.Seam(t=>Ear(j,t),19,.012f,Dye(wool,.77f),6);
                for(int j=0;j<(far?6:24);j++)
                {
                    var tuft=Ear(Grain(j),Grain(57*j));
                    Lock(face,tuft,new(.07f*s,-.056f,.018f),Vector3.right*.011f*s,.007f,wool,51*j+s);
                }
                for(int j=0;j<114;j+=far?4:1)
                {
                    float t=Grain(j*3),n=Grain(21*j+s);
                    var p=new Vector3(.089f*s*n,-.189f+.02f*n,.327f-.197f*t);
                    Lock(face,p,new(.053f*s,-.197f-.168f*n,.044f*Sin(j*5)),
                        new(.011f*s,-.039f,-.018f),.013f,Dye(wool,.58f+.55f*n),j+25*s);
                }
                for(int i=0;i<13;i++)
                {
                    float t=Grain(31*i+s);
                    var p=new Vector3(.069f*s*Grain(i),-.19f,.31f-.182f*t);
                    Splinter(face,p,new(.031f*s,-.206f-.211f*t,-.03f),.018f,quartz,317*i+s);
                }
            }
        }
        else
        {
            bridge=new Vector4[]{new(-.187f,.026f,.062f,0),new(-.083f,.141f,.161f,.008f),
                new(.053f,.152f,.147f,.021f),new(.143f,.104f,.089f,-.002f),
                new(.293f,.073f,.055f,-.054f),new(.381f,.054f,.043f,-.066f),new(.407f,.023f,.014f,-.064f)};
            Carve(face,tawny,.33f,bridge);
            Carve(face,soot,.5f,new(-.011f,.091f,.049f,-.096f),new(.162f,.087f,.031f,-.162f),
                new(.293f,.062f,.023f,-.181f),new(.349f,.051f,.023f,-.186f),new(.379f,.029f,.017f,-.179f));
            Carve(face,gristle,.42f,new(.074f,.068f,.013f,-.135f),new(.199f,.051f,.023f,-.145f),
                new(.309f,.038f,.011f,-.156f),new(.363f,.018f,.009f,-.169f));
            face.Ball(new(0,-.041f,.388f),new(.06f,.037f,.039f),Dye(slate,.23f),19);
            for(int s=-1;s<=1;s+=2)
            {
                face.Ball(new(.034f*s,-.038f,.42f),new(.019f,.012f,.009f),hollow,15,Quaternion.Euler(5,26*s,22*s));
                Tendon(face,Dye(tawny,1.09f),32,11,1.79f,new(0,-.081f,.402f,.01f),
                    new(.039f*s,-.078f,.375f,.024f),new(.062f*s,-.062f,.316f,.026f),
                    new(.076f*s,-.063f,.253f,.018f),new(.097f*s,-.041f,.184f,.005f));
                face.Curve(new(.092f*s,-.057f,.153f),new(.063f*s,-.117f,.279f),new(.021f*s,-.104f,.388f),
                    .019f,.011f,gristle,17);
                face.Curve(new(.079f*s,-.151f,.157f),new(.082f*s,-.163f,.299f),new(.022f*s,-.169f,.369f),
                    .016f,.008f,gristle,17);
                for(int j=0;j<10;j++)
                {
                    float t=j/9f,x=s*(.093f-.041f*t),z=.146f+.215f*t;
                    var p=new Vector3(x,-.064f-.037f*t,z);
                    bool canine=j==8;
                    float length=canine?.087f:j==2?.056f:.023f+.019f*Grain(17*j+s);
                    face.Curve(p,p+new Vector3(.009f*s,-length*.57f,.013f),p+new Vector3(-.011f*s,-length,-.016f),
                        canine?.016f:.01f,.0007f,canine?glass:Dye(chalk,.78f),9,7);
                    face.Spindle(new(.91f*x,-.167f,z),new(x,(j==9?-.114f:-.14f)+.007f*Sin(j),z+.011f),
                        .008f,.0002f,chalk);
                }
                for(int j=0;j<13;j++)
                {
                    var start=new Vector3((.052f+.018f*Grain(34*j))*s,-.059f-.021f*Grain(11*j),.343f-.086f*Grain(j));
                    face.Ball(start,Vector3.one*.005f,slate,7);
                    if(!far)face.Curve(start,start+new Vector3(.085f*s,.018f*Sin(j),.017f),
                        start+new Vector3((.089f+.057f*Grain(16*j))*s,.053f*Sin(j)-.041f,-.07f),.0017f,.0001f,
                        Dye(chalk,.58f),7,4);
                }
                // Hollow ears with a folded black rim and fine guard hairs.
                Vector3 Ear(float u,float t)
                {
                    float w=.112f*(1-t*t);
                    return new(s*(.093f+.137f*t+w*(2*u-1)),.086f+.313f*t,
                        -.047f+.059f*(1-Sin(PI*u))-.114f*t+.049f*Cos(PI*t));
                }
                face.Surface(21,15,false,Ear,slate,(u,t)=>.48f+.38f*Sin(13*u+t)+.58f*t);
                for(int j=0;j<2;j++)face.Seam(t=>Ear(j,t),17,.013f,soot,7);
                for(int j=0;j<28;j+=far?4:1)
                {
                    float u=Grain(13*j),t=Grain(j*18+s);
                    Lock(face,Ear(u,t),new(.011f*s,.081f,-.051f),
                        Vector3.right*.013f*s,.005f,hair,j*s);
                }
                Splinter(face,new(.106f*s,-.021f,.075f),new(.183f*s,-.048f,-.117f),.043f,glass,5*s);
                Splinter(face,new(.09f*s,.081f,.117f),new(.131f*s,.19f,-.168f),.052f,glass,12*s);
            }
            var plume=new Shape(far);
            Vector3 Tail(float t)=>new(.069f*Sin(5*t),-.591f*t+.15f*Sin(5*t),-.91f*t);
            Tendon(plume,hide,31,12,.52f,Knot(Tail(0),.051f),Knot(Tail(.22f),.081f),
                Knot(Tail(.52f),.096f),Knot(Tail(.81f),.056f),Knot(Tail(1),.012f));
            for(int i=0;i<148;i+=far?5:1)
            {
                float t=Grain(37*i),a=i*2.4f;
                var side=new Vector3(Sin(a),Cos(a),0);
                Lock(plume,Tail(t)+side*.06f,side*.078f+new Vector3(0,-.109f,-.195f),
                    side*.051f,.019f,t>.61f?slate:Dye(tawny,1.36f),i*19);
            }
            mount(plume,new(0,.779f,-.624f),"Brush");
        }
        for(int s=-1;s<=1;s+=2)
        {
            float x=ram?.132f:.109f;
            float z=ram?.124f:.095f;
            var p=new Vector3(x*s,.041f,z);
            var q=Quaternion.Euler(0,s*27,s*13);
            face.Ball(p,new(.064f,.035f,.032f),slate,19,q);
            face.Ball(p+q*Vector3.forward*.017f,new(.031f,.021f,.024f),pitch,17,q);
            face.Ball(p+q*Vector3.forward*.037f,new(.019f,.012f,.009f),
                ram?new(1.64f,2.97f,3.39f,.91f):new(3.98f,.471f,.019f,.79f),15,q);
            face.Ball(p+q*Vector3.forward*.045f,ram?new(.014f,.004f,.003f):new(.004f,.011f,.003f),pitch,11,q);
            face.Ball(p+q*new Vector3(-.008f,.005f,.046f),Vector3.one*.0038f,wool,7);
            face.Curve(p+new Vector3(-.056f*s,.023f,.032f),p+new Vector3(0,.059f,.065f),
                p+new Vector3(.064f*s,.021f,-.023f),.019f,.011f,ram?Dye(wool,.81f):slate,18);
            face.Curve(p+q*new Vector3(-.046f*s,.003f,.031f),p+q*new Vector3(-.017f*s,-.049f,.044f),
                p+q*new Vector3(.051f*s,.01f,.019f),.011f,.006f,Dye(hair,.53f),14);
            for(int j=0;j<(far?54:386);j++)
            {
                float a=PI*(Grain(j*97+s)-.36f);
                float t=.17f+Grain(j*31+s)*.62f;
                var row=Shape.Profile(bridge,t);
                var tuft=new Vector3(s*Cos(a)*row.y,row.w+Sin(a)*row.z,row.x);
                if((tuft-p).sqrMagnitude<.0046f)continue;
                bool pale=ram?Abs(tuft.x)<.027f+.013f*Cos(t*17):Sin(a)<-.21f;
                var tint=pale?wool:ram?slate:tawny;
                var to=new Vector3(s*Cos(a)*.019f,Sin(a)*.019f+.038f*Sin(PI*t),-.049f);
                Lock(face,tuft,to,new(.006f*s,.008f*Cos(j),0),.0051f,Dye(tint,.64f+.56f*Grain(j)),19*j+s);
            }
            for(int j=0;j<126;j+=far?4:1)
            {
                float f=Grain(11*j+s),n=Grain(37*j+s*7);
                var at=new Vector3((x+n*.033f)*s,.145f-.219f*f,.064f-.149f*n);
                Lock(face,at,new((.059f+.079f*f)*s,.029f-.167f*f,-.166f),
                    new(.034f*s,.027f,.009f),.008f+.009f*n,Dye(hair,.67f+.58f*n),j*17+s);
            }
        }
        return head;
    }

    static void HighlandLeg(Transform root,Material mat,Species kind,int s,bool front,bool far,Color hide,Color hair)
    {
        bool ram=kind==Species.Ram;
        Vector3 socket=new(s*(ram?.219f:.143f),ram?.873f:.729f,front?(ram?.36f:.31f):ram?-.446f:-.43f);
        Vector3 knee=new(s*.021f,-socket.y*.54f,front?-.139f:.141f);
        Vector3 heel=new(.013f*s,-socket.y+(ram?.111f:.084f),front?.023f:-.048f);
        var leg=new Shape(far);
        var hock=Vector3.Lerp(knee,heel,.48f)+new Vector3(0,0,front?.052f:-.108f);
        Tendon(leg,hide,33,15,.56f,new(0,.169f,.02f,.018f),new(0,.034f,0,ram?.167f:.123f),
            Knot(knee*.38f,ram?.143f:front?.079f:.106f),Knot(knee*.88f,.066f),
            Knot(knee,.073f),Knot(hock,.044f),Knot(Vector3.Lerp(hock,heel,.73f),.028f),Knot(heel,.052f));
        leg.Curve(knee+new Vector3(.046f*s,.011f,0),hock+new Vector3(.039f*s,.064f,-.051f),
            heel,.017f,.006f,Dye(chalk,.41f),18);
        for(int i=0;i<84;i+=far?4:1)
        {
            float t=Grain(i+5),a=2.4f*i;
            float r=Lerp(ram?.143f:.101f,.058f,t);
            var p=knee*t+new Vector3(r*Sin(a),.029f,r*Cos(a));
            Lock(leg,p,new(.031f*Sin(a),-.141f-.073f*Grain(19*i),-.066f),
                new(.022f*Sin(a),0,.025f*Cos(a)),.014f*Lerp(1,.31f,t),Dye(hair,.72f+.61f*t),17*i+s);
        }
        int ankle=leg.VertexCount;
        if(ram)
        {
            leg.Ball(heel+new Vector3(0,-.021f,.022f),new(.068f,.059f,.083f),slate,17);
            for(int j=-1;j<=1;j+=2)
                Tendon(leg,slate,14,11,.36f,Knot(heel,.029f),Knot(heel+new Vector3(.031f*j,-.041f,.042f),.044f),
                    Knot(heel+new Vector3(.041f*j,-.072f,.092f),.041f),
                    Knot(heel+new Vector3(.052f*j,-.1f,.152f),.005f));
        }
        else
        {
            leg.Ball(heel+new Vector3(0,-.033f,.047f),new(.081f,.046f,.093f),hide,19);
            for(int j=0;j<4;j++)
            {
                var p=heel+new Vector3((j-1.5f)*.044f,-.05f,.116f-.016f*Abs(1.5f-j));
                leg.Ball(p,new(.024f,.031f,.049f),slate,13);
                Splinter(leg,p,new(0,-.023f,.081f),.017f,glass,j+s);
            }
        }
        BeastRig.Mount(leg,root,socket,mat,"Leg",kind,knee,heel,ankle);
    }

    static void FrostHorn(Shape face,int side)
    {
        Vector3 Arc(float t)
        {
            float a=t*5.64f-.63f;
            float radius=.371f-.172f*t;
            float root=SmoothStep(0,1,t*6);
            return new(side*(.127f+.161f*root+.211f*t),Lerp(.146f,.093f+radius*Cos(a),root),
                Lerp(-.022f,-.036f-radius*Sin(a),root));
        }
        Vector3 Rib(float t,float a)
        {
            var axis=(Arc(Min(1,t+.002f))-Arc(Max(0,t-.002f))).normalized;
            var u=Vector3.Cross(axis,Vector3.right).normalized;
            var v=Vector3.Cross(axis,u);
            float w=(.121f-.076f*t)*(.97f+.064f*Cos(t*141)+.023f*Cos(5*a))*SmoothStep(0,1,(1-t)*6);
            return Arc(t)+w*(u*Cos(a)+v*Sin(a));
        }
        face.Surface(25,97,true,(u,t)=>Rib(t,Tau*u),slate,null,true,
            (u,t)=>Dye(Color.Lerp(slate,wool,t*.83f),.91f+.28f*Cos(141*t)+.117f*Sin(9*Tau*u+t)));
        for(int j=1;j<20;j++)
        {
            float t=j*.0445f;
            face.Seam(u=>Rib(t,Tau*u),21,.004f,j%3==0?quartz:slate,5);
            if(j%3==0)
            {
                var p=Arc(t);
                var dir=(Rib(t,1.38f)-p).normalized;
                Splinter(face,p,dir*(.123f+.129f*Grain(19*j+side)),.027f,quartz,j*12+side);
            }
        }
    }
}
