using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class KiteStair
{
    sealed partial class Perch
    {
        static readonly Color Enamel=new(.114f,.313f,.374f),Onyx=new(.123f,.17f,.211f),
            Silver=new(.408f,.544f,.667f),Turquoise=new(.172f,.676f,.686f);

        // Each plate has a solid edge. The underside stays visible after
        // a cut. Different tops use separate levels to avoid depth shimmer.
        static void Plate(Masonry m,float level,Color tint,params Vector3[] points)
        {
            var low=new Vector3[points.Length];
            for(int i=0;i<points.Length;i++)
            {
                low[i]=points[i]-Y*.032f;
                points[i]+=Y*level;
            }
            Solid(m,low,points,tint);
        }

        static void Stitch(Masonry m,Vector3 a,Vector3 b,float width,float level,Color tint)
        {
            var offset=Vector3.Cross(Y,(b-a).normalized)*(width*.5f);
            Plate(m,level,tint,a-offset,b-offset,b+offset,a+offset);
        }

        static void Jewel(Masonry m,Vector3 p,Vector3 u,Vector3 v)
        {
            Plate(m,.009f,Onyx,p+u,p+v,p-u,p-v);
            Plate(m,.016f,Gold,p+u*.916f,p+v*.912f,p-u*.916f,p-v*.912f);
            Plate(m,.023f,Enamel,p+u*.758f,p+v*.746f,p-u*.758f,p-v*.746f);
            Plate(m,.03f,Brass,p+u*.252f,p+v*.552f,p-u*.252f,p-v*.552f);
        }

        static void Paving(Masonry m,float a,float b,bool bay)
        {
            float w=b-a;
            var mid=X*((b+a)*.5f);
            m.Block(mid-Y*.339f,new(w,.678f,7.748f),Slate);
            foreach(int side in Both)
            {
                var rim=Z*side;
                m.Block(mid+rim*3.915f-Y*.281f,new(w,.347f,.594f),Chalk,.942f);
                m.Block(mid+rim*4.056f-Y*.459f,new(w,.086f,.441f),Bronze);
                m.Block(mid+rim*3.06f-Y*.092f,new(w,.206f,.304f),Onyx);
                m.Block(mid+rim*3.06f-Y*.023f,new(w,.081f,.113f),Brass);
                m.Block(mid+rim*1.953f-Y*.042f,new(w,.115f,.065f),Bronze);
                if(!bay)continue;
                for(int k=0;k<4;k++)
                {
                    var tip=mid+rim*(2.886f-.418f*k);
                    float reach=1.982f-.294f*k;
                    foreach(int d in Both)
                    {
                        var axis=X*d;
                        var outer=tip+axis*reach-rim*.737f;
                        var inner=tip+axis*.166f-rim*.224f;
                        Plate(m,.012f,k==0?Copper:Onyx,tip,outer,inner);
                        Stitch(m,tip+axis*.085f-rim*.125f,outer-axis*.253f,.057f,.021f,k%2==0?Gold:Silver);
                    }
                }
            }
            if(bay)
            {
                Jewel(m,mid,X*.548f,Z*1.397f);
                foreach(int d in Both)
                {
                    var e=X*d;
                    var p=mid+e*.747f;
                    Stitch(m,p,p+e*1.528f,.104f,.012f,Patina);
                    for(int i=0;i<3;i++)
                    {
                        var q=p+e*(.222f+i*.448f);
                        Plate(m,.022f,Bronze,q-e*.191f,q+Z*.173f,q+e*.224f,q-Z*.173f);
                    }
                }
            }
            else if(w>3)
            {
                foreach(int d in Both)
                {
                    var p=mid+Z*(2.421f*d);
                    Jewel(m,p,X*.913f,Z*.397f);
                    Stitch(m,mid+X*(d*1.542f)-Z*1.967f,mid+X*(d*1.542f)+Z*1.967f,.094f,.011f,Copper);
                }
            }
        }
    }
}
