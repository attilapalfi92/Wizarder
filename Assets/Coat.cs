using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    // A lock is a curved, tapered blade with a dark root. Split it into
    // wisps at combat distance. Roots and tips move with the host joint.
    static void Lock(Shape part,Vector3 p,Vector3 flow,Vector3 bow,float width,Color colour,int seed)
    {
        Vector3 axis=flow.normalized;
        var a=Vector3.Cross(axis,Abs(axis.y)<.9f?Vector3.up:Vector3.forward).normalized;
        var b=Vector3.Cross(axis,a);
        float yaw=Tau*Grain(seed+33);
        Vector3 edge=Cos(yaw)*a+Sin(yaw)*b;
        float kink=Grain(319+seed)-.5f;
        for(int i=0;i<(part.Reduced?1:3);i++)
        {
            float side=i==0?0:i==1?1:-1;
            var to=flow*(i==0?1:.77f+.46f*Grain(seed+i))+edge*(side*width*2.47f);
            float r=width*(part.Reduced?1.46f:i==0?.8f:.28f);
            var offset=edge*(width*side*.53f);
            var ridge=bow+offset+Vector3.Cross(axis,edge)*width*side;
            var strand=Dye(colour,i==0?.81f:1.36f);
            var lean=(edge+side*.49f*Vector3.Cross(axis,edge))*r;
            int steps=part.Reduced?1:i==0?5:3;
            part.Strand(p+offset,to,ridge,edge*(kink*width*1.64f),lean,strand,steps);
        }
    }

    static void Pelt(Shape body,Shape face,bool boar)
    {
        var under=new Color(.049f,.041f,.036f,.15f);
        var salt=new Color(.237f,.204f,.158f,.17f);
        var hide=boar?new Color(.106f,.084f,.071f,.2f):new Color(.153f,.12f,.09f,.17f);
        // The dorsal ridge sweeps back, the skirts hang off the rib cage.
        for(int i=0;i<940;i+=body.Reduced?3:1)
        {
            float z=-.76f+1.34f*Grain(11*i);
            float a=2.4f*i, x=Cos(a), y=Sin(a), h=Grain(i+216);
            float bulk=Gauss((z-.29f)*2.7f);
            float hip=Gauss((z+.49f)*3.2f);
            float radius=.135f+bulk*(boar?.29f:.164f)+hip*.167f;
            var p=new Vector3(radius*x,.878f+.078f*bulk+y*(.134f+.297f*bulk+.167f*hip),z);
            float crest=Pow(Max(0,y),6);
            var fall=new Vector3(x*(.048f+.095f*h),-.15f+.09f*y+.22f*crest,-.108f-.239f*h);
            fall.y-=.159f*h*(1-crest);
            var arch=new Vector3(x*.037f,.04f+crest*.065f,0);
            Lock(body,p,fall,arch,.009f+.018f*h,Dye(i%9==0?salt:hide,.54f+.78f*h),i+114);
        }
        for(int s=-1;s<=1;s+=2)
        {
            // The short crest breaks up the transition between the two
            // shoulder humps. Longer hackles sweep away from the torn snout.
            if(boar)
            {
                for(int i=0;i<97;i+=face.Reduced?4:1)
                {
                    float n=Grain(s*17+i),t=Grain(13*i);
                    var p=new Vector3(s*.194f*n,.28f+.071f*t-.13f*n*n,.102f-.257f*t);
                    Lock(face,p,new(.061f*s,.121f+.127f*n,-.256f-.143f*t),
                        new(s*.028f,.069f,.041f),.012f,Dye(i%4==0?salt:hide,.45f+.49f*t),74*i+s);
                }
                for(int i=0;i<49;i+=face.Reduced?3:1)
                {
                    float n=Grain(i+s*23),t=Grain(11*i+s);
                    Vector3 at=new(s*(.087f+.069f*n),-.118f+.196f*t,.469f-.037f*n);
                    face.Curve(at,at+new Vector3(s*.064f,.046f,.043f),at+new Vector3(s*(.048f+.169f*n),-.057f-.122f*n,-.075f*t),
                        .0046f,.0004f,i%3==0?chaff:soot,6,3);
                }
            }
            for(int j=0;j<193;j+=face.Reduced?3:1)
            {
                float n=Grain(j*71+s),b=Grain(j+53),w=Grain(13*j+s);
                float cheek=(boar?.244f:.174f)*(.68f+.46f*w);
                var p=new Vector3(s*cheek,.23f-.334f*b,.121f-.23f*n);
                var far=new Vector3(s*(.094f+.15f*n),.191f-.406f*b-.233f*w,-.172f-.303f*n);
                Lock(face,p,far,new(s*.07f,.029f+.05f*n,.015f),.007f+.01f*n,
                    Dye(j%7==0?salt:j%4==0?under:hide,.47f+.77f*w),j*17+s);
            }
            for(int i=0;i<126;i+=face.Reduced?4:1)
            {
                float n=Grain(i+98*s),k=Grain(171*i+s);
                var p=new Vector3(s*(.084f+.086f*n),-.142f-.037f*n,.117f-.251f*k);
                var d=new Vector3(s*(.058f+.16f*k),-.18f-.374f*n,-.087f-.17f*k);
                Lock(face,p,d,new(s*.084f,.015f,.054f*Sin(13*i)),.006f+.009f*n,
                    Dye(i%5==0?under:salt,.21f+.48f*k),711+i*s);
            }
        }
    }

    static void Fetlock(Shape leg,int s,float bend,Color hide)
    {
        for(int i=0;i<84;i+=leg.Reduced?4:1)
        {
            float a=2.4f*i, t=Grain(47*i);
            float z=t*bend;
            float rad=.176f-.119f*t;
            Vector3 p=new(rad*Cos(a),-.021f-.484f*t,z+rad*Sin(a));
            Lock(leg,p,new(.035f*Cos(a),-.14f-.136f*Grain(i+s),-.082f+.042f*Sin(a)),
                 new(.027f*Cos(a),0,.023f*Sin(a)),.008f+.009f*(1-t),Dye(hide,.56f+Grain(18*i+s)),i*s);
        }
        Tendon(leg,claw,12,8,1,new(0,-.44f,bend,.038f),new(.031f*s,-.54f,bend-.034f,.057f),
            new(.01f*s,-.69f,-.042f,.016f),new(.02f*s,-.752f,-.074f,.001f));
    }

    static void Orbit(Shape m,int s,float x,float z,bool boar)
    {
        var pivot=new Vector3(s*x,.034f,z);
        var q=Quaternion.Euler(8,s*39,s*13);
        Vector3 P(float a,float b,float c)=>pivot+q*new Vector3(s*a,b,c);
        m.Ball(pivot,new(.077f,.049f,.043f),Dye(vein,.27f),17,q);
        m.Ball(P(0,.003f,.022f),new(.037f,.032f,.026f),pitch,15,q);
        m.Ball(P(-.007f,-.004f,.042f),new(.014f,.012f,.008f),
            boar?new(.24f,.134f,.055f,.84f):new(.185f,.164f,.131f,.88f),12,q);
        m.Ball(P(-.008f,-.003f,.049f),new(.008f,.009f,.003f),pitch,9,q);
        var lid=boar?new Color(.069f,.034f,.027f,.54f):gristle;
        for(int i=0;i<4;i++)
        {
            float d=.014f*i;
            m.Curve(P(-.074f-d,.003f,.01f),P(-.009f,.036f+d,.079f-.71f*d),P(.093f,.023f+d,-.009f),
                .011f,.005f,Dye(lid,.62f+i*.22f),11);
            m.Curve(P(-.069f,-.004f,.018f),P(.004f,-.045f-d,.061f-d*.48f),P(.074f,.012f,-.008f),
                .009f,.007f,i<2?vein:lid,10);
        }
        for(int j=0;j<8;j++)
        {
            float f=j/7f;
            var p=P(f*.09f-.032f,-.026f,.032f);
            m.Curve(p,p+new Vector3(.067f*s,-.069f-f*.081f,.048f),
                new(s*(.103f+.041f*f),-.162f-.145f*f,.247f-.079f*f),.007f,.001f,j%3==0?gum:vein,8,4);
        }
    }
}
