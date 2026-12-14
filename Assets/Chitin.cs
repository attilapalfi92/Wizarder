using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    static readonly Color shell=new(.049f,.042f,.036f,.69f), chaff=new(.154f,.117f,.078f,.33f);

    static void ArthropodLeg(Shape leg,int side,int index,Vector3 knee,Vector3 bend,Vector3 end,bool scourge)
    {
        // Overlapping plates stop short of each joint. A pale membrane shows
        // between the edges of the cuticle, particularly at the bent knee.
        var enamel=scourge?new Color(.079f,.073f,.055f,.7f):shell;
        int seed=131*index+27*side;
        Vector3 outer=new(side,0,0);
        void Segment(Vector3 from,Vector3 to,float r,float tip,int plates)
        {
            var axis=(to-from).normalized;
            var a=Vector3.Cross(Vector3.forward,axis).normalized;
            if(a.x*side<0)a=-a;
            var b=Vector3.Cross(axis,a);
            if(leg.Reduced)return;
            for(int i=0;i<plates;i++)
            {
                float n=Grain(seed+i);
                float t0=(i+.027f)/plates;
                float t1=(i+1.06f)/plates;
                leg.Surface(10,6,true,(u,v)=>{
                    float angle=Tau*u;
                    float t=Lerp(t0,t1,v)+v*v*(.071f*Cos(angle)+.024f*Cos(angle*3))/plates;
                    float w=Lerp(r,tip,t)*(.77f+.39f*Sin(v*2.5f)+.054f*Sin(angle*5+n)+.102f*Cos(angle*3));
                    return Vector3.LerpUnclamped(from,to,t)+(a*Cos(angle)+b*Sin(angle))*w;
                },Dye(enamel,.72f+.61f*n),(u,v)=>.39f+.57f*v+.29f*Gauss((v-.87f)*12)+.13f*Cos(u*Tau*5),true);
                var p=Vector3.Lerp(from,to,t1-.047f)+a*Lerp(r,tip,t1)*.89f;
                leg.Curve(p,p+a*.028f+axis*.083f,p+a*(.031f+.047f*n)+axis*(.084f+.053f*n),
                    .017f,.001f,Dye(chaff,.47f+n*.53f),5,5);
            }
            for(int k=0;k<41;k++)
            {
                float t=.11f+.85f*Grain(k*5+seed);
                float n=Grain(11*k+seed);
                float angle=(k*2.4f);
                Vector3 dir=a*Cos(angle)+b*Sin(angle);
                Vector3 at=Vector3.Lerp(from,to,t)+dir*Lerp(r,tip,t)*.86f;
                var d=dir*(.023f+.076f*n)+axis*(.025f+.072f*n);
                leg.Strand(at,d,dir*.016f,axis*.005f,Vector3.Cross(axis,dir)*(.0017f+.0029f*n),k%5==0?chaff:soot,3);
            }
        }
        Segment(Vector3.zero,knee,.101f,.065f,2);
        Segment(knee,bend,.079f,.042f,3);
        Segment(bend,end,.047f,.007f,2);
        leg.Ball(knee,new(.079f,.085f,.071f),Dye(gristle,.52f),14);
        for(int h=-1;h<=1;h++)
        {
            float n=Grain(seed+h);
            var a=knee+new Vector3(0,.039f,.044f*h);
            leg.Curve(a,a+new Vector3(side*.068f,.047f,.036f*h),
                 a+new Vector3(side*(.068f+.079f*n),.073f+.076f*n,.11f*h),.029f,.001f,h==0?chaff:claw,8,5);
        }
        leg.Curve(end+Vector3.up*.079f,end-outer*.014f,end-outer*.066f+Vector3.up*.014f,.018f,.0007f,claw);
    }

    static void Spinner(Shape face,Shape body,bool scourge)
    {
        for(int s=-1;s<=1;s+=2)
        {
            // Hard black ocelli, each nested in a differently sized ring.
            for(int j=0;j<6;j++)
            {
                float x=.046f+.058f*(j%3),y=.019f+.059f*(j/3);
                float r=(j==0?.039f:.021f)*(.77f+.39f*Grain(j*s));
                float z=.237f-.35f*x-.357f*y;
                Vector3 p=new(s*x,y,z);
                var q=Quaternion.Euler(-19-23*j/3,33*s,0);
                face.Ball(p,new(1.36f*r,1.19f*r,1.15f*r),Dye(gristle,.46f),11,q);
                face.Ball(p+q*Vector3.forward*(r*.59f),Vector3.one*r,pitch,12);
                face.Ball(p+q*Vector3.forward*(r*1.508f),Vector3.one*(r*.16f),Dye(nacre,.47f),6);
            }
            for(int i=0;i<142;i+=face.Reduced?4:1)
            {
                float f=Grain(31*i),t=Grain(i*9+s);
                var p=new Vector3(s*(.073f+f*.16f),.093f+.073f*Sin(17*i),.129f-.057f*f);
                Lock(face,p,new(s*(.032f+.09f*f),.112f*t-.035f,-.189f*t),
                    new Vector3(.031f*s,.017f,0),.005f+.007f*t,Dye(soot,.59f+1.43f*t),i+77*s);
            }
            for(int j=0;j<214;j+=body.Reduced?4:1)
            {
                float t=Grain(j*13+s),n=Grain(j+s*19);
                float z=.329f-1.33f*t;
                float h=.291f+Max(0,-z)*.147f;
                var p=new Vector3(s*(h-.058f*n),.541f+.289f*n,z);
                Lock(body,p,new(s*(.109f+.161f*n),.164f*n-.076f,-.236f*t-.091f),
                    new Vector3(.054f*s,.04f,0),.011f,Dye(shell,.41f+1.18f*t),117*j+s);
            }
            if(scourge)continue;
            for(int i=0;i<46;i+=body.Reduced?3:1)
            {
                float t=Grain(132*i+s), n=Grain(i+41*s);
                var p=new Vector3((.161f+.103f*t)*s,1.13f+.342f*n,-.341f);
                var end=new Vector3((.291f+.104f*n)*s,.715f+.224f*t,.012f-.513f*n);
                body.Curve(p,p+new Vector3(.186f*s,.049f,.211f*t),end,.006f+.009f*n,.0009f,
                    i%6==0?gristle:Dye(soot,.54f+n),10,4,.021f);
            }
        }
    }
}
