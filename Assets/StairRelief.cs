using UnityEngine;
using static UnityEngine.Mathf;

// Cut the sign and its raised ornament into the same breakable mesh as the
// post, wall or tread. No separate marker remains when the support falls.
internal static class StairRelief
{
    const float Metal=-4.267f;
    static readonly Color Brass=new(.915f,.572f,.156f),Verdigris=new(.108f,.624f,.683f),
        Bronze=new(.452f,.229f,.064f),Slate=new(.058f,.064f,.087f),Jade=new(.096f,.292f,.309f);
    static void Raise(Masonry m,Vector3 normal,Color tint,float foot,float top,params Vector3[] outline)
    {
        var low=new Vector3[outline.Length];
        var centre=Vector3.zero;
        for(int i=0;i<outline.Length;i++)
        {
            low[i]=outline[i]+normal*foot;
            outline[i]+=normal*top;
            centre+=low[i]+outline[i];
        }
        centre*=.5f/outline.Length;
        m.Polygon(low,centre,tint,Metal);
        m.Polygon(outline,centre,tint,Metal);
        for(int i=0;i<low.Length;i++)
        {
            int j=(i+1)%low.Length;
            m.Polygon(new[]{low[i],low[j],outline[j],outline[i]},centre,tint,Metal);
        }
    }

    // The centre is flush with the host surface. Face points towards the
    // approaching player. The shield is .78 x height across. A floor inlay
    // projects less than 15 mm above the tread, even on the tallest flight.
    internal static void Add(Masonry m,Vector3 centre,Vector3 face,Vector3 up,float height,bool climb)
    {
        var n=face.normalized;
        var across=Vector3.Cross(n,up).normalized;
        var vertical=Vector3.Cross(across,n);
        float thick=Abs(n.y)>.7f?Min(.014f,height*.075f):height*.075f;
        float dir=climb?1:-1;
        var gilding=climb?Brass:Verdigris;
        Vector3 At(float x,float y)=>centre+height*(x*across+y*vertical);
        void Shield(float scale,float start,float end,Color c)
        {
            Vector3 P(float x,float y)=>At(x*scale,y*scale);
            Raise(m,n,c,start*thick,end*thick,P(0,-.5f),P(.39f,-.235f),P(.39f,.315f),
                P(0,.5f),P(-.39f,.315f),P(-.39f,-.235f));
        }
        void Stroke(float ax,float ay,float bx,float by,float w,Color c)
        {
            var a=At(ax,ay*dir);
            var b=At(bx,by*dir);
            var t=Vector3.Cross(n,b-a).normalized*(height*w*.5f);
            Raise(m,n,c,.525f*thick,thick,a-t,b-t,b+t,a+t);
        }
        Shield(1,-.77f,.16f,climb?Bronze:Jade);
        Shield(.951f,.135f,.418f,gilding);
        Shield(.846f,.386f,.58f,Slate);
        // Same three receding treads and chevron as the floor-plan icon.
        for(int i=0;i<3;i++)
        {
            float half=.149f+i*.049f,y=.051f-i*.121f;
            Stroke(-half,y,half,y,.063f,gilding);
        }
        var bright=climb?new Color(.996f,.743f,.223f):new Color(.223f,.903f,.934f);
        Stroke(-.184f,.145f,.009f,.284f,.059f,bright);
        Stroke(.184f,.145f,-.009f,.284f,.059f,bright);
    }

    // Endpoints lie on a tread. A dark outer strip remains visible against
    // snow, and a thin line of enamel stays readable in deep shadow.
    internal static void Lip(Masonry m,Vector3 a,Vector3 b,Vector3 normal,bool climb,float width=.136f)
    {
        var n=normal.normalized;
        var edge=Vector3.Cross(n,b-a).normalized*(width*.5f);
        Raise(m,n,Slate,-.021f,.004f,a-edge,b-edge,b+edge,a+edge);
        edge*=.49f;
        Raise(m,n,climb?Brass:Verdigris,.001f,.011f,a-edge,b-edge,b+edge,a+edge);
    }
}
