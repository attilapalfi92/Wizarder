using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class Rookery
{
    internal sealed partial class Works
    {
        readonly Breakables props;
        readonly Transform parent;
        readonly Material surface=new(Resources.Load<Shader>("RookStone"));
        readonly KilnLight.Set lamps;
        readonly Material glow=new(Resources.Load<Shader>("LanternGlass"));
        internal Works(Breakables props,Transform parent)
        {
            this.props=props;
            this.parent=parent;
            lamps=new(surface);
        }
        static readonly Vector3 E=Vector3.right,N=Vector3.forward,U=Vector3.up;
        const float Tau=PI*2;
        // The alpha channel is the finish on each face. In particular a
        // fallen roof keeps its scales, grain, flashing and impact marks.
        static readonly Color
            Stone=new(.252f,.256f,.251f,.99f),Ashlar=new(.378f,.345f,.302f,.99f),
            Brick=new(.328f,.133f,.098f,.99f),Chalk=new(.59f,.55f,.469f,.83f),
            Smoke=new(.206f,.207f,.214f,.83f),Basalt=new(.12f,.128f,.152f,.83f),
            Slate=new(.058f,.119f,.132f,.71f),Verdigris=new(.112f,.312f,.269f,.60f),
            Iron=new(.085f,.081f,.087f,.6f),Brass=new(.498f,.276f,.085f,.6f),
            Gold=new(.853f,.536f,.158f,.6f),Oak=new(.253f,.112f,.048f,.47f),
            Elm=new(.386f,.199f,.104f,.47f),Ink=new(.023f,.027f,.043f,.36f),
            Wax=new(.724f,.042f,.028f,.36f),Paper=new(.792f,.657f,.39f,.36f),
            Ruby=new(3.57f,.21f,.059f,.2f),Amber=new(3.14f,1.486f,.36f,.2f),
            Blue=new(.295f,1.368f,2.59f,.2f),Pearl=new(2.91f,2.637f,1.627f,.2f);
        Part Place(Masonry m,string name,Vector3 at,int strength,Part support=null,
            Mat substance=Mat.Stone,float yaw=0)
        {
            var go=m.Build(name,surface);
            go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            return props.buildings.Register(go,strength,support,substance);
        }
        // Closed sections give the fracture solver real edges to cap.
        static void Loft(Masonry m,Color tint,Vector3[] front,Vector3[] back)
        {
            int n=front.Length;
            Vector3 inside=default;
            for(int i=0;i<n;i++)inside+=front[i]+back[i];
            inside*=.5f/n;
            m.Polygon(front,inside,tint,-2);
            m.Polygon(back,inside,tint,-2);
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                m.Polygon(new[]{front[i],front[j],back[j],back[i]},inside,tint,-2);
            }
        }
        static void Solid(Masonry m,Color tint,Vector3 d,params Vector3[] rim)
        {
            var end=new Vector3[rim.Length];
            for(int i=0;i<rim.Length;i++)end[i]=rim[i]+d;
            Loft(m,tint,rim,end);
        }
        static void Rod(Masonry m,Vector3 a,Vector3 b,float r,float tip,Color tint,int sides=8)
        {
            var axis=(b-a).normalized;
            var u=Vector3.Cross(Abs(axis.y)>.96f?N:U,axis).normalized;
            var v=Vector3.Cross(axis,u);
            var front=new Vector3[sides];var back=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float t=(i+.5f)*Tau/sides;
                Vector3 dir=u*Cos(t)+v*Sin(t);
                front[i]=a+dir*r;
                back[i]=b+dir*tip;
            }
            Loft(m,tint,front,back);
        }
        static void Ring(Masonry m,Vector3 p,Vector3 u,Vector3 v,float inner,float outer,float thickness,
            Color tint,int sides=20,float start=0,float span=Tau)
        {
            var d=Vector3.Cross(u,v).normalized*thickness;
            p-=d*.5f;
            Vector3 At(float f)=>u*Cos(f)+v*Sin(f);
            var a=At(start);
            for(int j=1;j<=sides;j++)
            {
                var b=At(start+span*j/sides);
                Solid(m,tint,d,p+a*inner,p+a*outer,p+b*outer,p+b*inner);
                a=b;
            }
        }
        static void Band(Masonry m,Vector3 a,Vector3 b,Vector3 width,Vector3 depth,Color color)
        {
            a-=depth*.5f;b-=depth*.5f;
            width*=.5f;
            Solid(m,color,depth,a-width,a+width,b+width,b-width);
        }
        static void Pier(Masonry m,Vector3 p,float h,float r)
        {
            void Block(float bottom,float top,float a,float b,Color tint,int sides=8)=>
                m.Block(p+(bottom+top)*.5f*U,new(2*a*r,top-bottom,2*a*r),tint,b/a,sides);
            Block(-.31f,.19f,1.51f,1.51f,Basalt,4);
            Block(.19f,.46f,1.4f,1.25f,Smoke);
            Block(.46f,.52f,1.25f,1.23f,Brass);
            Block(.52f,.72f,1.22f,.97f,Chalk);
            Block(.72f,h-.76f,.97f,.86f,Ashlar);
            Block(h-.76f,h-.65f,.97f,.97f,Smoke);
            Block(h-.65f,h-.57f,.92f,.96f,Gold);
            Block(h-.57f,h-.24f,.96f,1.39f,Chalk);
            Block(h-.24f,h,1.45f,1.45f,Smoke,4);
            for(int i=0;i<4;i++)
            {
                var d=E*Cos(i*PI/2)+N*Sin(i*PI/2);
                Rod(m,p+.72f*U+d*r*.94f,p+(h-.76f)*U+d*r*.85f,.162f*r,.132f*r,Chalk,6);
            }
        }

        // Two circular arcs meet at the crown. Offset their common spring
        // centres so each voussoir has parallel joints and a deep reveal.
        static void Pointed(Masonry m,Vector3 p,Vector3 across,float width,float rise,
            float mould,float depth,Color tint,int steps=9)
        {
            float w=width*.5f,r=(rise*rise+w*w)/(2*w),sweep=Atan2(rise,r-w);
            var through=Vector3.Cross(across,U).normalized*depth;
            for(int side=-1;side<=1;side+=2)
            {
                var basePt=p+side*(w-r)*across-.5f*through;
                Vector3 Dir(int i)=>across*(side*Cos(sweep*i/steps))+U*Sin(sweep*i/steps);
                var a=Dir(0);
                for(int i=1;i<=steps;i++)
                {
                    var b=Dir(i);
                    var outer=basePt+b*(r+mould);
                    if(i==steps)outer-=across*(side*mould*Cos(sweep));
                    Solid(m,tint,through,basePt+a*r,basePt+a*(r+mould),outer,basePt+b*r);
                    a=b;
                }
            }
        }
    }
}
