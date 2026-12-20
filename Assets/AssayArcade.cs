using UnityEngine;
using static UnityEngine.Mathf;

// The casing, lamps and tracery are all one piece of breakable architecture.
// Local -Z always faces the court. All four walls share the same bay profile.
internal static class AssayArcade
{
    static readonly Color Slate=new(.104f,.142f,.171f);
    static readonly Color Ashlar=new(.311f,.319f,.301f);
    static readonly Color Ivory=new(.633f,.559f,.414f);
    static readonly Color Bronze=new(.817f,.453f,.136f,.73f);
    static readonly Color Lapis=new(.032f,.093f,.197f,.5f);

    internal static Masonry Make(float width,int i,bool end,bool north)
    {
        var m=new Masonry();
        var glass=north?new Color(1.183f,4.791f,5.18f,.2f):new Color(6.831f,3.381f,.834f,.2f);
        float x=-width*.5f;
        bool tower=end && i==6;
        bool tall=i%3==0;
        // The wall is solid up to parapet height only. Leave open sky
        // above the springer so silhouettes are clear from across the yard.
        m.Block(new(0,1,0),new(width,2.4f,1.23f),Slate,.948f);
        m.Block(new(0,.16f,0),new(width,.32f,1.374f),Ashlar,.927f);
        m.Block(new(0,2.139f,0),new(width,.176f,1.338f),Ashlar,1.047f);
        m.Block(new(0,2.275f,0),new(width,.112f,1.373f),Ivory,.94f);
        m.Block(new(0,2.346f,0),new(width,.045f,1.296f),Bronze);
        m.Block(new(0,.479f,-.596f),new(width,.055f,.058f),Bronze);
        m.Block(new(x,3.183f,0),new(1.34f,6.49f,1.443f),Ashlar,.657f,8);
        m.Block(new(x,1.218f,0),new(1.43f,2.481f,1.556f),Slate,.922f,8);
        m.Block(new(x,2.429f,0),new(1.479f,.177f,1.574f),Bronze,.924f,8);
        m.Block(new(x,5.258f,0),new(1.02f,.282f,1.176f),Ivory,1.149f,8);
        m.Block(new(x,6.379f,0),new(1.239f,.298f,1.364f),Slate,.911f,8);
        m.Block(new(x,6.62f,0),new(1.199f,.194f,1.304f),Bronze,.871f,8);
        m.Block(new(x,3.821f,-.548f),new(.334f,1.822f,.319f),Slate,.918f,6);
        m.Block(new(x,3.941f,-.694f),new(.138f,1.183f,.141f),glass,.78f,6);
        foreach(int s in new[]{-1,1})
        {
            Vector3 Arc(float t)=>new(s*(width*.5f-.359f)*(1-t*t),2.345f+t*(5.781f-1.633f*t),0);
            var offset=new Vector3(0,-.076f,-.236f);
            for(int k=0;k<8;k++)
            {
                var a=Arc(k*.125f);var b=Arc((k+1)*.125f);
                m.Rib(a,b,.271f,.271f,k%4==3?Ivory:Ashlar,6);
                m.Rib(a+offset,b+offset,.05f,.05f,Bronze,4);
            }
            m.Rib(new(s*.35f,6.303f,0),new(s*(-x),5.261f,0),.098f,.159f,Slate,5);
        }
        m.Block(new(0,6.476f,0),new(.448f,.673f,.723f),Ivory,1.236f);
        m.Block(new(0,6.897f,0),new(.438f,.497f,.486f),Bronze,.048f,6);
        if(tower)
        {
            for(int k=0;k<3;k++)
            {
                float sign=k-1;
                m.Rib(new(x,6.608f,0),new(x+sign*1.671f,10.961f,0),.34f,.121f,Ivory,7);
                m.Rib(new(x+sign*1.671f,10.946f,0),new(x+sign*1.671f,12.432f,0),.182f,.042f,Bronze,6);
            }
            m.Block(new(x,8.774f,0),new(1.131f,4.243f,1.12f),Slate,.661f,8);
            m.Block(new(x,11.082f,0),new(1.452f,.672f,1.471f),Bronze,.654f,8);
            Armillary(m,new(x,14.385f,0),glass);
        }
        else
        {
            float height=tall?2.961f:1.766f;
            m.Block(new(x,6.693f+height*.5f,0),new(1.133f,height,1.177f),Slate,.062f,8);
            m.Rib(new(x,6.494f+height,0),new(x,7.139f+height,0),.151f,.047f,Bronze,6);
            if(tall)m.Block(new(x,7.186f+height,0),new(.245f,.344f,.245f),glass,.618f,6);
        }
        if(i%3!=1)Pennon(m,north);
        else
        {
            Vector3 centre=new(0,5.333f,0);
            Ring(m,centre,Quaternion.identity,.916f,.061f,16,Bronze);
            for(int k=0;k<8;k++)
            {
                float a=k*PI/4;
                m.Rib(centre,centre+new Vector3(Cos(a),Sin(a),0)*.915f,.104f,.02f,Ivory);
            }
            m.Block(centre,new(.324f,.372f,.352f),glass,.74f,6);
        }
        return m;
    }

    static void Pennon(Masonry m,bool north)
    {
        var fabric=north?Lapis:new Color(.331f,.072f,.056f,.5f);
        m.Rib(new(-1.073f,5.825f,0),new(1.073f,5.825f,0),.063f,.063f,Bronze);
        m.Rib(new(0,5.822f,0),new(0,6.346f,0),.061f,.062f,Bronze);
        // Folds overlap the brass binding. The rear is a second face
        // so a severed banner still reads correctly on the ground.
        var front=new[]{new Vector3(-.871f,5.823f,-.033f),new(.871f,5.823f,-.033f),
            new(.871f,3.781f,-.033f),new(0,3.018f,-.033f),new(-.871f,3.781f,-.033f)};
        m.Polygon(front,new(0,4,0),fabric,-2);
        for(int j=0;j<front.Length;j++)
        {
            var a=front[j];var b=front[(j+1)%front.Length];
            m.Rib(a,b,j==0?.036f:.032f,.036f,Bronze,4);
        }
        for(int j=0;j<front.Length;j++)front[j]+=Vector3.forward*.066f;
        m.Polygon(front,new(0,4,0),fabric,-2);
        var at=new Vector3(0,4.548f,-.054f);
        for(int i=0;i<8;i++)
        {
            float a=i*PI*.25f;
            var d=new Vector3(Cos(a),Sin(a),0);
            var v=new Vector3(-d.y,d.x,0);
            var p=at+d*(i%2==1?.469f:i%4==2?.849f:.636f);
            m.Polygon(new[]{at,at+d*.189f+v*.091f,p,at+d*.189f-v*.091f},at+Vector3.forward,Bronze,-2);
        }
    }

    static void Armillary(Masonry m,Vector3 at,Color glass)
    {
        var y=Vector3.up;
        Ring(m,at,Quaternion.identity,3.121f,.134f,36,Bronze);
        Ring(m,at,Quaternion.Euler(0,68,-23),2.94f,.096f,36,Ivory);
        Ring(m,at,Quaternion.Euler(64,0,23),2.798f,.112f,36,Bronze);
        m.Rib(at-y*3.119f,at+y*3.341f,.143f,.086f,Bronze,8);
        m.Rib(at+y*3,at+y*4.974f,.373f,.017f,Bronze,8);
        m.Block(at-y*.798f,new(.076f,1.586f,.076f),glass,19.2f,8);
        m.Block(at+y*.805f,new(1.459f,1.64f,1.459f),glass,.037f,8);
        for(int i=0;i<24;i++)
        {
            float theta=2*PI*i/24;
            Vector3 d=new(Cos(theta),Sin(theta),0);
            m.Rib(at+d*3,at+d*(i%3==0?3.727f:3.367f),i%3==0?.157f:.069f,.012f,Bronze,5);
        }
    }
    static void Ring(Masonry m,Vector3 at,Quaternion q,float r,float width,int count,Color c)
    {
        Vector3 P(int i)
        {
            float a=2*PI*i/count;
            return at+q*new Vector3(Cos(a),Sin(a),0)*r;
        }
        for(int i=0;i<count;i++)m.Rib(P(i),P(i+1),width,width,c,6);
    }
}
