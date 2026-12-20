using UnityEngine;
using static UnityEngine.Mathf;
using Course=Structures.Section;
using Substance=SpellLoad.Material;

internal static partial class Cistern
{
    sealed partial class Works
    {
        readonly Material skin=new(Resources.Load<Shader>("EastreachStone"));
        readonly Material glow=new(Resources.Load<Shader>("LanternGlass"));
        static readonly Vector3 U=Vector3.up,E=Vector3.right,S=Vector3.back;
        static readonly Color
            Limestone=new(.694f,.496f,.294f),Ivory=new(.824f,.672f,.443f),Pink=new(.532f,.234f,.137f),
            Umber=new(.298f,.147f,.072f),Sienna=new(.431f,.159f,.076f),Pitch=new(.118f,.082f,.071f),
            Ink=new(.103f,.118f,.169f),Glaze=new(.104f,.423f,.398f),Cobalt=new(.104f,.159f,.318f),
            Gold=new(.779f,.423f,.113f),Bronze=new(.387f,.201f,.082f),Patina=new(.111f,.289f,.228f),
            Copper=new(.57f,.213f,.068f),Teak=new(.257f,.124f,.047f),Pine=new(.491f,.23f,.083f),
            Amber=new(3.83f,1.544f,.244f),Ice=new(1.685f,5.541f,5.077f),Ruby=new(5.19f,.273f,.113f);
        const float Tau=PI*2;
        static Vector3 V(float x,float y,float s)=>new(x,y,-s);

        Course Place(Masonry m,string name,Vector3 point,int capacity,Course support=null,
            Substance substance=Substance.Stone,LanternGlass lamps=null)
        {
            var go=m.Build(name,skin);
            go.transform.SetParent(parent,false);
            go.transform.position=point;
            lamps?.Attach(glow,go.transform,11);
            return props.buildings.Register(go,capacity,support,substance);
        }
        // Extrude closed wedge-shaped stones. The same cut faces serve
        // ascending ramps, arch voussoirs and the glazed meter dials.
        static void Solid(Masonry m,Color tint,Vector3 depth,params Vector3[] rim)
        {
            int n=rim.Length;
            var other=new Vector3[n];
            Vector3 centre=default;
            for(int i=0;i<n;i++){other[i]=rim[i]+depth;centre+=rim[i];}
            centre=centre/n+depth*.5f;
            float tag=tint.r>1?-3:-2;
            m.Polygon(rim,centre,tint,tag);m.Polygon(other,centre,tint,tag);
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                m.Polygon(new[]{rim[i],rim[j],other[j],other[i]},centre,tint,tag);
            }
        }
        static void Rim(Masonry m,Vector3 at,Vector3 across,Vector3 up,float r,float w,float thickness,
            Color tint,int n=24,float arc=Tau,float start=0)
        {
            var normal=Vector3.Cross(across,up).normalized*thickness;
            var centre=at-normal*.5f;
            Vector3 Radial(int i)=>Cos(start+arc*i/n)*across+Sin(start+arc*i/n)*up;
            for(int i=0;i<n;i++)
            {
                var a=Radial(i);var b=Radial(i+1);
                Solid(m,tint*(1-.028f*(i%4)),normal,centre+a*r,centre+b*r,centre+b*(r+w),centre+a*(r+w));
            }
        }
        static void Drum(Masonry m,Vector3 foot,float height,float radius,Color tint,float taper=1,int sides=12)=>
            m.Block(foot+U*(height*.5f),new(radius*2,height,radius*2),tint,taper,sides);
        static void Inlay(Masonry m,Vector3 a,Vector3 b,float half,float depth,Color tint)
        {
            var q=Vector3.Cross(b-a,U).normalized*half;
            Solid(m,tint,-U*depth,a-q,a+q,b+q,b-q);
        }

        // Smooth walkable tops with narrow glazed edges. The stone
        // extends below the grade so both ends meet the existing cut.
        static void Path(Masonry m,Vector3 a,Vector3 b,float width,float depth,Color tint)
        {
            var left=Vector3.Cross(b-a,U).normalized;
            Inlay(m,a,b,width*.5f,depth,tint);
            for(int i=-1;i<=1;i+=2)
            {
                var rope=left*((width*.5f-.29f)*i)+U*.008f;
                Inlay(m,a+rope,b+rope,.11f,.065f,Glaze);
                rope-=left*(.158f*i);
                Inlay(m,a+rope,b+rope,.026f,.071f,Gold);
            }
            int n=Max(1,RoundToInt(Vector3.Distance(a,b)/2.28f));
            for(int i=0;i<n;i++)
            {
                var centre=Vector3.Lerp(a,b,(i+.5f)/n)+.012f*U;
                var delta=left*(width*.5f-.47f);
                Inlay(m,centre+delta,centre-delta,.038f,.048f,i%4==0?Cobalt:Ivory);
            }
        }
        Course Road(string name,Vector3 a,Vector3 b,float width,float burial=.51f,Course support=null)
        {
            var m=new Masonry();
            Path(m,.043f*U,b-a+.043f*U,width,burial,Limestone);
            return Place(m,name,a,5,support);
        }
        static void Baluster(Masonry m,Vector3 a,Vector3 b,float height)
        {
            int n=Max(1,RoundToInt(Vector3.Distance(a,b)/1.78f));
            m.Rib(a+U*height,b+U*height,.067f,.067f,Bronze,7);
            m.Rib(a+U*height*.47f,b+U*height*.47f,.038f,.038f,Gold);
            for(int i=0;i<=n;i++)
            {
                var foot=Vector3.Lerp(a,b,(float)i/n);
                m.Rib(foot,foot+U*(height+.07f),.089f,.051f,Patina,7);
                Drum(m,foot+U*height,.123f,.136f,Gold,.44f,7);
            }
        }
        static void Lamp(Masonry m,LanternGlass lamps,Vector3 foot,float r,Color light)
        {
            Drum(m,foot-r*.87f*U,.38f*r,.84f*r,Bronze,1.24f,8);
            Drum(m,foot-.56f*r*U,1.48f*r,.84f*r,light,.816f,8);
            Drum(m,foot+.89f*r*U,.88f*r,1.01f*r,Gold,.18f,8);
            for(int i=0;i<6;i++)
            {
                var rim=(E*Cos(i*PI/3)+S*Sin(i*PI/3))*r;
                m.Rib(foot+rim*.91f-r*.61f*U,foot+rim*.784f+r*.93f*U,.078f*r,.06f*r,Bronze);
            }
            lamps?.Add(foot,r*3.2f,light);
        }
    }
}
