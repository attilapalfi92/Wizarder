using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    // The cowl and hair move with the head. The shredded stole and train drape
    // from the shoulders so the silhouette survives a turn or a recoil.
    static Vector3 Mourner(Shape body,Shape face,System.Action<Shape,Vector3,string> limb)
    {
        var linen=new Color(.069f,.056f,.054f,.15f);
        var hem=new Color(.193f,.117f,.053f,.45f);
        var pallid=new Color(.243f,.166f,.126f,.32f);
        var neck=new Vector3(0,1.824f,.177f);
        Vector4[] robe={new(.018f,.378f,.356f,-.291f),new(.314f,.332f,.305f,-.233f),
            new(.8f,.204f,.229f,-.061f),new(1.12f,.157f,.162f,-.018f),new(1.418f,.239f,.198f,.023f),
            new(1.58f,.313f,.169f,.07f),new(1.679f,.182f,.158f,.108f),new(1.761f,.083f,.121f,.148f)};
        Vector3 Drapery(float a,float t,float d)
        {
            var p=Shape.Profile(robe,t);
            float u=a+.154f*Sin(t*4+a*2)+.16f*t;
            float b=Cos(19*u)+.38f*Sin(33*u+t*4)+.24f*Sin(51*u-t);
            d+=b*(.008f+.017f*(1-t));
            p.x+=(.139f*Sin(21*a)+.085f*Cos(37*a))*Pow(1-t,6);
            return new((p.y+d)*Sin(a),p.x,(p.z+d)*Cos(a)+p.w);
        }
        body.Surface(126,51,true,(u,t)=>Drapery(Tau*u,t,0),linen,
            (u,t)=>.56f+.23f*Sin(19*u*Tau+t)+.158f*Cos(33*u*Tau-t*7),true);
        for(int i=0;i<51;i++)
        {
            float a=Tau*i/51,reach=.64f+Grain(77*i)*.51f;
            var p=Drapery(a,.51f,.021f);
            var end=new Vector3(.47f*Sin(a),.253f+.18f*Sin(43*i),.472f*Cos(a)-.247f);
            body.Surface(4,18,false,(u,t)=>{
                float w=(u-.5f)*(.17f-.115f*t);
                var v=Vector3.Lerp(p,end,t*reach);
                v.x+=w*Cos(a)+.073f*Sin(t*4+a);
                v.z+=-w*Sin(a)-.147f*Sin(t*2+a)*t;
                v.y+=.084f*t*t*Sin(i*80+u*4);
                return v;
            },i%8==0?hem:coal,(u,t)=>.46f+.5f*u+.39f*Sin(11*u+5*t));
        }
        // A mouth held open behind the cloth with individual broken teeth.
        face.Ball(new(0,.028f,0),new(.139f,.188f,.133f),hollow,22);
        face.Ball(new(0,-.088f,.127f),new(.065f,.119f,.036f),hollow,17);
        face.Ball(new(0,.061f,.072f),new(.113f,.112f,.076f),pallid,22);
        for(int i=0;i<12;i++)
        {
            float x=(i-5.5f)*.0087f;
            face.Spindle(new(x,-.026f,.168f),new(x*.93f,-.044f-Grain(i)*.028f,.169f),.0063f,.0014f,bone);
            face.Spindle(new(x,-.171f,.16f),new(x*.9f,-.161f+Grain(i*33)*.045f,.168f),.006f,.002f,skull);
        }
        for(int s=-1;s<=1;s+=2)
        {
            face.Ball(new(.052f*s,.055f,.137f),new(.053f,.035f,.021f),hollow,14,Quaternion.Euler(0,15*s,14*s));
            face.Ball(new(.054f*s,.047f,.156f),new(.008f,.004f,.007f),frost,9);
            face.Curve(new(0,.014f,.156f),new(.043f*s,.034f,.147f),new(.134f*s,.049f,.059f),.023f,.026f,pallid);
            face.Curve(new(.103f*s,.011f,.096f),new(.047f*s,-.246f,.164f),new(0,-.184f,.154f),.028f,.017f,pallid,16);
            for(int j=0;j<7;j++)
                face.Curve(new(s*(.044f+.004f*j),-.007f,.153f),new(s*.06f,-.081f,.183f),
                    new(s*(.038f+.003f*j),-.181f,.143f),.003f,.0016f,j%3==0?blood:gristle,9);
        }
        Vector4[] veil={new(-.487f,.292f,.281f,-.094f),new(-.274f,.283f,.305f,-.092f),
            new(-.062f,.211f,.244f,-.027f),new(.101f,.202f,.232f,-.005f),new(.219f,.164f,.177f,-.01f),
            new(.282f,.083f,.147f,-.042f),new(.313f,.003f,.003f,-.098f)};
        Vector3 Cowl(float u,float t)
        {
            var p=Shape.Profile(veil,t);
            float gap=(.53f-.23f*t)*(1-SmoothStep(0,1,(t-.51f)*6));
            float a=Lerp(gap,Tau-gap,u);
            float wr=.013f*Sin(13*a+4*t)+.008f*Sin(27*a-8*t);
            return new((p.y+wr)*Sin(a),p.x-.04f*Cos(a)*Sin(t*PI),p.w+(p.z+wr)*Cos(a));
        }
        face.Surface(95,45,false,Cowl,coal,(u,t)=>.88f+.35f*Sin(13*u*Tau+3*t),true);
        for(int s=-1;s<=1;s+=2)
        {
            face.Seam(t=>Cowl(s==1?0:1,t*.65f),37,.007f,hem);
            for(int i=0;i<31;i++)
            {
                float n=Grain(13*i+s);
                face.Curve(Cowl(s>0?.01f:.99f,.61f),new((.103f+.107f*n)*s,.017f,.244f),
                    new((.14f+.096f*n)*s,-.622f+.313f*Grain(i),.164f*n),.009f,.0005f,soot,13,4);
            }
            for(int j=0;j<4;j++)
                body.Curve(new(.271f*s,1.589f,.087f),new(.189f*s,1.25f-.093f*j,.336f),
                    new(0,1.287f-.053f*j,.243f),.013f,.005f,j==0?hem:iron,19);
            var arm=new Shape();
            Tendon(arm,linen,27,16,1.2f,new(0,.108f,0,.033f),new(0,-.004f,0,.146f),
                new(.064f*s,-.202f,-.052f,.088f),new(.097f*s,-.416f,-.088f,.071f),
                new(.148f*s,-.566f,.064f,.083f),new(.187f*s,-.73f,.173f,.039f));
            for(int j=0;j<17;j++)
            {
                float a=j*Tau/17;
                arm.Curve(new(.059f*s+.069f*Sin(a),-.1f,.07f*Cos(a)),new(.211f*s,-.342f,-.214f*Sin(a)),
                    new(s*(.263f+.138f*Cos(a)),-.761f-.249f*Grain(j*8),-.359f*Grain(j+41)),.042f,.001f,j%7==0?hem:coal,11);
            }
            arm.Ball(new(.192f*s,-.793f,.218f),new(.056f,.104f,.078f),pallid,13);
            for(int j=-2;j<=2;j++)
            {
                float z=.223f+j*.033f;
                Tendon(arm,pallid,13,7,.64f,new(.198f*s,-.791f,z,.021f),new((.204f+j*.011f)*s,-.902f,z+.044f,.016f),
                    new(.166f*s,-1.031f+.019f*Abs(j),z*1.57f,.011f),new(.112f*s,-1.083f+.018f*j,z*1.63f,.003f));
                arm.Curve(new(.165f*s,-1.017f+.018f*Abs(j),z*1.57f),new(.123f*s,-1.115f,z*1.68f),
                    new(.027f*s,-1.201f+.026f*j,z*1.72f),.011f,.0006f,claw,10);
            }
            limb(arm,new(s*.302f,1.56f,.06f),"Arm");
        }
        return neck;
    }

    static Vector3 Keeper(Shape body,Shape face,System.Action<Shape,Vector3,string> limb)
    {
        var shale=new Color(.136f,.142f,.129f,.284f);
        var ore=new Color(.064f,.046f,.029f,.51f);
        var fire=new Color(3.93f,.318f,.029f,.03f);
        int seed=145;
        // Uneven fracture faces on interlocking slate, with chipped lips on the edges.
        void Slab(Shape shape,Vector3 center,Vector3 size,float roll,Color tint)
        {
            var q=Quaternion.Euler(-7+28*Grain(++seed),-17+31*Grain(++seed),roll);
            int n=seed*7;
            shape.Surface(14,9,true,(u,t)=>{
                float a=Tau*u;
                float r=Min(1,Min(t,1-t)*6.2f);
                float jitter=.85f+.18f*Grain(n+RoundToInt(u*14)*71+RoundToInt(t*9));
                var p=new Vector3((float)System.Math.Tanh(1.91f*Cos(a))*r,2*t-1,(float)System.Math.Tanh(1.91f*Sin(a))*r);
                p.x+=.157f*t;
                p.y+=.143f*Cos(a*2)*r;
                return center+q*Vector3.Scale(size,p*jitter);
            },tint,(u,t)=>.5f+.48f*t+.25f*Grain(n+RoundToInt(u*14)));
        }
        Vector3 neck=new(0,1.718f,.389f);
        Tendon(body,soot,24,21,1,new(0,.591f,0,.216f),new(0,.883f,0,.34f),
            new(0,1.122f,0,.279f),new(0,1.559f,-.036f,.455f),new(0,1.841f,-.066f,.275f));
        for(int j=0;j<18;j++)
        {
            float a=Tau*j/18;
            float r=.236f+.118f*Grain(++seed);
            float h=.269f+.282f*Grain(++seed);
            Slab(body,new(r*Cos(a),1.688f+.121f*Sin(a),-.1f+r*Sin(a)),new(.135f,h,.123f),-27*Cos(a),shale);
        }
        Slab(face,new(0,-.04f,0),new(.216f,.196f,.17f),10,soot);
        Slab(face,new(0,.134f,.078f),new(.279f,.136f,.191f),-14,shale);
        Slab(face,new(0,-.198f,.103f),new(.122f,.134f,.115f),14,shale);
        for(int s=-1;s<=1;s+=2)
        {
            Slab(face,new(.147f*s,-.119f,.157f),new(.073f,.139f,.092f),-18*s,shale);
            Slab(face,new(.117f*s,.061f,.174f),new(.151f,.064f,.12f),17*s,shale);
            face.Curve(new(.026f*s,-.021f,.263f),new(.088f*s,.001f,.28f),new(.167f*s,.028f,.26f),.015f,.001f,fire);
            for(int i=0;i<5;i++)
            {
                face.Spindle(new(.022f*i*s,-.225f,.228f),new(.025f*i*s,-.123f+.041f*Grain(++seed),.266f),.015f,.003f,ore,5);
                Slab(body,new((.187f+i*.035f)*s,.817f+.194f*i,.028f),new(.221f,.146f,.321f),s*(i*9-11),i%3==0?ore:shale);
                Slab(body,new((.132f+i*.027f)*s,.902f+.154f*i,.29f),new(.153f,.108f,.163f),s*29,shale);
            }
            var arm=new Shape();
            Tendon(arm,soot,24,12,1,new(0,.174f,0,.201f),new(.12f*s,-.011f,0,.252f),
                new(.252f*s,-.452f,-.088f,.122f),new(.233f*s,-.794f,.168f,.207f),new(.272f*s,-1.019f,.26f,.083f));
            for(int i=0;i<7;i++)
            {
                float t=i/6f;
                float r=.138f+.116f*Cos(PI*t*1.79f)*Cos(PI*t*1.79f);
                var p=new Vector3(s*(.116f+.136f*t),.069f-.965f*t,.419f*t*t-.131f*t);
                Slab(arm,p,new(r,.179f,r*1.23f),s*31*(t-.3f),shale);
                Slab(arm,p+new Vector3(s*r*.66f,.072f,r*.52f),new(.091f,.202f,.143f),-s*41,Grain(++seed)>.48f?ore:shale);
                if(i<3)Slab(arm,p+new Vector3(.16f*s,.18f,-.047f),new(.167f,.283f,.213f),-s*37,shale);
            }
            for(int i=0;i<4;i++)
            {
                float a=(i-1.5f)*.108f;
                Tendon(arm,ore,13,6,1.55f,new(.284f*s,-.856f,.248f+a,.086f),
                    new(.316f*s,-1.068f,.267f+a,.073f),new(.253f*s,-1.234f,.273f+a,.044f),
                    new(.139f*s,-1.319f+.083f*Grain(++seed),.312f+a,.002f));
            }
            limb(arm,new(.466f*s,1.536f,-.04f),"Arm");
            var leg=new Shape();
            for(int j=0;j<4;j++)
                Slab(leg,new(.042f*s*j,-j*.219f,j==2?.126f:.048f),new(.224f,.213f,.207f),s*(17-j*6),shale);
            Slab(leg,new(.147f*s,-.812f,.148f),new(.283f,.147f,.398f),3,shale);
            limb(leg,new(.213f*s,.931f,0),"Leg");
            for(int j=0;j<6;j++)
            {
                var a=new Vector3((.222f+.051f*j)*s,1.36f+.041f*j,.332f);
                body.Curve(a,a+new Vector3(.043f*s,.026f,.053f),a+new Vector3(.084f*s,.011f,-.021f),.006f,.001f,fire);
            }
            // Rusted chains pulled tight across the breast.
            for(int i=0;i<23;i++)
            {
                float t=i/22f;
                var p=new Vector3(s*(.531f-t*.77f),1.746f-t*.68f,.243f+Sin(t*PI)*.23f);
                var q=Quaternion.Euler(i%2==1?62:0,-s*(t-.5f)*77,41*s);
                body.Seam(u=>p+q*new Vector3(.046f*Cos(Tau*u),.029f*Sin(Tau*u),0),11,.009f,iron);
            }
        }
        return neck;
    }
}
