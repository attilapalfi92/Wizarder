using UnityEngine;
using static UnityEngine.Mathf;

// Continuous silhouettes for bone, muscle, chitin and cloth. All detail is built
// once per species. The animated parts keep their own local material coordinates.
internal static partial class CreatureArt
{
    const float Tau=2*PI;
    static readonly Color skull=new(.417f,.368f,.279f,.37f), gum=new(.142f,.011f,.009f,.52f),
        hollow=new(.0031f,.0018f,.002f,.107f), blood=new(.236f,.014f,.009f,.64f),
        gristle=new(.17f,.059f,.037f,.54f), soot=new(.036f,.028f,.022f,.23f);
    static float Grain(int k)=>Repeat(Sin(k*34.115f+17.4f)*4567.196f,1);
    static float Gauss(float x)=>Exp(-x*x);
    static Color Dye(Color c,float f)=>new(c.r*f,c.g*f,c.b*f,c.a);

    static void Tendon(Shape shape,Color color,int count,int sides,float texture,params Vector4[] keys)
    {
        var rings=new (Vector3 pos,Vector3 x,Vector3 y)[count+1];
        Vector3 normal=default;
        for(int j=0;j<=count;j++)
        {
            float t=j/(float)count;
            var p=Shape.Profile(keys,t);
            Vector3 tangent=((Vector3)(Shape.Profile(keys,t+.002f)-Shape.Profile(keys,t-.002f))).normalized;
            if(j==0)normal=Vector3.Cross(tangent,Abs(tangent.y)<.9f?Vector3.up:Vector3.right);
            var side=Vector3.Cross(tangent,normal).normalized;
            normal=Vector3.Cross(side,tangent).normalized;
            float r=Max(.0003f,p.w);
            rings[j]=((Vector3)p,normal*r,side*r);
        }
        shape.Surface(sides,count,true,(u,t)=>{
            var p=rings[RoundToInt(t*count)];
            float a=Tau*u;
            float detail=1+texture*(.039f*Sin(a*6+t*5)+.043f*Sin(t*58+a)+.039f*Sin(11*t-4*a));
            return p.pos+(p.x*Cos(a)+p.y*Sin(a))*detail;
        },color,(u,t)=>.77f+.15f*t+texture*(.11f*Cos(u*Tau*5+t*3)+.089f*Sin(58*t+u*Tau)),true);
    }

    // Tapered cross-sections follow the long axis of a snout or rib cage.
    static void Carve(Shape part,Color tint,float fluting,params Vector4[] sections)
    {
        part.Surface(40,46,true,(u,t)=>{
            var p=Shape.Profile(sections,t);
            float a=Tau*u;
            float relief=1+fluting*(.038f*Sin(7*a+5*t)+.024f*Sin(16*a+7*t)+.049f*Cos(40*t+2*a));
            return new(p.y*Cos(a)*relief,p.w+p.z*Sin(a)*relief,p.x);
        },tint,(u,t)=>.77f+.23f*Sin(u*Tau)+fluting*.086f*Cos(40*t+2*u*Tau),true);
    }

    static void Carrion(Shape face,Shape body,bool boar,Color hide)
    {
        Carve(body,hide,1,new(-.89f,.02f,.02f,.831f),new(-.676f,.309f,.316f,.847f),
            new(-.38f,.324f,.351f,.851f),new(-.13f,boar?.39f:.23f,boar?.397f:.221f,.956f),
            new(.203f,boar?.455f:.333f,.472f,.942f),new(.431f,boar?.422f:.317f,.481f,.945f),
            new(.64f,.211f,.238f,boar?.78f:1.09f),new(.78f,.052f,.044f,1.1f));
        // The two species carry different skulls, not just different head ornaments.
        if(!boar)
        {
            Carve(face,skull,.68f,new(-.254f,.051f,.054f,.025f),new(-.133f,.211f,.201f,.031f),
                new(.044f,.196f,.221f,.016f),new(.159f,.142f,.172f,-.002f),new(.217f,.106f,.131f,-.03f),
                new(.379f,.091f,.091f,-.071f),new(.537f,.081f,.067f,-.111f),new(.611f,.011f,.018f,-.135f));
            Tendon(face,Dye(skull,.7f),17,9,1,new(-.079f,-.277f,.46f,.017f),
                new(-.043f,-.309f,.519f,.026f),new(.017f,-.317f,.529f,.024f),
                new(.057f,-.298f,.489f,.019f),new(.081f,-.277f,.459f,.01f));
            for(int i=-3;i<=3;i++)
            {
                var p=new Vector3(.012f*i,-.302f+.003f*Abs(i),.533f-.005f*Abs(i));
                face.Curve(p,p+new Vector3(.003f*i,.021f,.022f),
                    p+new Vector3(.003f*i,.026f+Grain(i+13)*.056f,.039f),.008f,.001f,Dye(bone,.76f),6,5);
            }
            Carve(face,hollow,.6f,new(.11f,.12f,.06f,-.14f),new(.281f,.09f,.076f,-.191f),
                new(.433f,.037f,.019f,-.226f),new(.472f,.002f,.002f,-.24f));
        }
        else
        {
            Carve(face,hide,1.11f,new(-.279f,.127f,.179f,.055f),new(-.092f,.331f,.331f,.079f),
                new(.049f,.305f,.354f,.013f),new(.167f,.216f,.204f,-.009f),new(.366f,.143f,.126f,-.086f),
                new(.492f,.157f,.118f,-.074f),new(.539f,.016f,.032f,-.074f));

        }
        foreach(int s in new[]{-1,1})
        {
            float x=boar?.19f:.147f;
            float z=boar?.175f:.134f;
            Orbit(face,s,x,z,boar);
            if(!boar)
            {
                // Open nasal fissures and a thin, broken bridge.
                face.Ball(new(.039f*s,-.105f,.548f),new(.026f,.042f,.066f),hollow,13,Quaternion.Euler(31,14*s,14*s));
                Tendon(face,Dye(skull,.73f),17,8,1.1f,new(.016f*s,-.013f,.433f,.026f),
                    new(.011f*s,-.063f,.539f,.019f),new(.026f*s,-.119f,.61f,.012f),new(.042f*s,-.15f,.595f,.001f));
                for(int j=0;j<4;j++)
                {
                    float t=j*.016f;
                    face.Curve(new(s*(.112f-t),.113f,.095f),new(s*(.088f-t),-.028f,.394f),
                       new(s*(.064f-t),-.056f,.502f),.012f,.002f,j==2?gristle:Dye(skull,.54f+.09f*j),12,6);
                }
                Tendon(face,gristle,18,9,1.4f,new(.134f*s,-.11f,.162f,.04f),
                    new(.111f*s,-.198f,.22f,.05f),new(.056f*s,-.252f,.376f,.038f),
                    new(.017f*s,-.278f,.509f,.009f));
            }
            Tendon(face,boar?hide:skull,19,10,1,
                new(.057f*s,.064f,.185f,.011f),new(x*s,.097f,z+.018f,.029f),
                new((x+.067f)*s,.078f,z-.055f,.029f),new(.179f*s,.09f,-.073f,.008f));
            Tendon(face,boar?gristle:skull,16,9,1,
                new(x*s,.096f,.024f,.058f),new((x+.079f)*s,-.047f,.138f,.026f),
                new(.136f*s,-.104f,.246f,.03f),new(.073f*s,-.14f,.52f,.015f));
            Tendon(face,boar?hide:skull,19,10,1,
                new(.154f*s,-.048f,.08f,.047f),new(.138f*s,-.203f,.206f,.038f),
                new(.079f*s,-.292f,.458f,.025f),new(.021f*s,-.316f,.535f,.013f));
            face.Curve(new(.14f*s,-.082f,.171f),new(.092f*s,-.22f,.253f),new(.092f*s,-.226f,.364f),.031f,.016f,gum);
            for(int j=0;j<13;j++)
            {
                float f=(j+.45f*Grain(j*s+24))/13f,dist=.211f+.326f*f;
                float length=.027f+Grain(718*j+s)*.066f;
                float width=.118f-.053f*f;
                float y=-.103f-.062f*f;
                face.Curve(new(s*width,y,dist),new(s*(width+.01f),y-.037f,dist+.011f),
                    new((width-.004f)*s,y-length*(j%5==0?1.47f:1f),dist-.011f),.015f,.001f,Dye(bone,.74f+.26f*Grain(j)),5,5);
                face.Spindle(new(s*width,y-.132f,dist),new(s*width,y-.134f+length*.9f,dist+.016f),.012f,.001f,bone,6);
            }
            for(int j=0;j<5;j++)
                face.Curve(new(.099f*s,-.115f,.203f+j*.019f),new(.126f*s,-.166f,.223f+j*.017f),
                    new(.11f*s,-.249f,.258f+j*.018f),.007f,.004f,blood);
            if(boar)
            {
                Tendon(face,skull,32,14,.8f,new(.128f*s,-.188f,.29f,.081f),new(.283f*s,-.194f,.453f,.07f),
                    new(.403f*s,-.108f,.472f,.052f),new(.459f*s,.132f,.351f,.025f),new(.384f*s,.333f,.213f,.001f));
                face.Curve(new(.207f*s,-.175f,.256f),new(.392f*s,-.09f,.414f),new(.353f*s,.079f,.291f),.048f,.003f,bone);
                face.Curve(new(.177f*s,.119f,.034f),new(.364f*s,.345f,.093f),new(.433f*s,.339f,-.136f),.092f,.01f,hide,10);
            }
            else
            {
                var rack=new Vector4[]{new(.113f*s,.119f,.008f,.075f),new(.221f*s,.307f,-.076f,.066f),
                    new(.46f*s,.504f,-.141f,.045f),new(.68f*s,.651f,-.328f,.035f),new(.753f*s,.891f,-.497f,.022f),
                    new((s==1?.702f:.82f)*s,s==1?1.21f:1.034f,-.567f,.002f)};
                HartRack(face,rack,s);
                Tendon(face,Dye(skull,.74f),49,14,1.6f,rack);
                for(int j=0;j<5;j++)
                {
                    var b=Shape.Profile(rack,.178f+j*.126f);
                    float r=.34f*Grain(s*63+j*5);
                    Tendon(face,skull,19,8,.85f,b,new(b.x+s*.091f,b.y+.069f,b.z+.065f,.029f),
                        new(b.x+s*(r-.05f),b.y+.21f,b.z+.181f,.016f),new(b.x+s*(r-.103f),b.y+.227f+r,b.z+.127f,.001f));
                }
                for(int j=0;j<7;j++)
                {
                    float f=j*.087f;
                    body.Curve(new(s*.203f,1.243f-f*.38f,.422f-f),new(.469f*s,.918f,.479f-f),
                       new((.172f+.085f*f)*s,.612f+f*.37f,.437f-f),.033f,.014f,j<4?skull:gristle,13,7);
                }
            }
        }
        Pelt(body,face,boar);
    }
}
