using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class LanternKilns
{
    sealed partial class Works
    {
        readonly Breakables props;
        readonly Transform parent;
        readonly Material surface=new(Resources.Load<Shader>("KilnStone"));
        readonly Material glow=new(Resources.Load<Shader>("LanternGlass"));
        readonly KilnLight.Set fires;
        internal Works(Breakables props,Transform parent)
        {
            this.props=props;
            this.parent=parent;
            fires=new(surface);
        }
        static readonly Vector3 N=Vector3.forward,U=Vector3.up,W=Vector3.left;
        static Vector3 L(float n,float h,float w)=>new(-w,h,n);
        const float Tau=2*PI;
        // Alpha selects the finish. Sharing a single opaque pass leaves a
        // divided piece of broken brick, copper and glass looking intact.
        static readonly Color
            Red=new(.365f,.112f,.059f),Clay=new(.491f,.192f,.097f),
            Scorch=new(.182f,.078f,.061f),Buff=new(.569f,.322f,.174f),
            Basalt=new(.113f,.104f,.094f,.8f),Slate=new(.146f,.168f,.165f,.8f),
            Chalk=new(.324f,.284f,.225f,.8f),Rust=new(.297f,.114f,.042f,.6f),
            Copper=new(.103f,.302f,.251f,.6f),Brass=new(.845f,.429f,.119f,.6f),
            Iron=new(.069f,.059f,.048f,.6f),Gilt=new(.536f,.249f,.073f,.6f),
            Amber=new(2.34f,.806f,.113f,.2f),Turquoise=new(.099f,1.938f,1.522f,.2f),
            Ruby=new(3.1f,.242f,.043f,.2f),Indigo=new(.377f,.514f,1.459f,.2f),
            Flame=new(5.6f,1.834f,.218f,.08f);
        static Vector3 Rad(float angle)=>N*Cos(angle)+W*Sin(angle);

        Part Place(Masonry m,string name,Vector3 at,int strength,Part support=null,
                   Mat substance=Mat.Stone,LanternGlass lights=null)
        {
            var go=m.Build(name,surface);
            go.transform.SetParent(parent,false);
            go.transform.position=at;
            lights?.Attach(glow,go.transform,11);
            return props.buildings.Register(go,strength,support,substance);
        }
        static void Box(Masonry m,Vector3 at,float n,float h,float w,Color c,float taper=1)=>
            m.Block(at,new(w,h,n),c,taper);
        static void Drum(Masonry m,float y,float high,float foot,float lip,Color c,int sides=16,
            float yaw=0)=>Drum(m,y*U,high,foot,lip,c,sides,yaw);
        static void Drum(Masonry m,Vector3 foot,float high,float r,float lip,Color c,int sides=16,float yaw=0)=>
            m.Block(foot+U*(high*.5f),new(r*2,high,r*2),c,lip/r,sides,yaw);

        static void Loft(Masonry m,Vector3[] near,Vector3[] far,Color c)
        {
            Vector3 centre=default;
            int count=near.Length;
            for(int i=0;i<count;i++)centre+=near[i]+far[i];
            centre*=.5f/count;
            m.Polygon(near,centre,c,-2);
            m.Polygon(far,centre,c,-2);
            for(int i=0;i<count;i++)
            {
                int j=(i+1)%count;
                m.Polygon(new[]{near[i],near[j],far[j],far[i]},centre,c,-2);
            }
        }
        // The axis needn't be vertical. Seal the ends so a cut along a
        // bracket, pipe or wheel spoke yields a solid cross-section.
        static void Rod(Masonry m,Vector3 a,Vector3 b,float r,float end,Color tint,int sides=6)
        {
            Vector3 axis=(b-a).normalized;
            Vector3 right=Vector3.Cross(Abs(axis.y)>.96f?N:U,axis).normalized;
            Vector3 up=Vector3.Cross(right,axis);
            Vector3[] near=new Vector3[sides],far=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float angle=(i+.5f)*Tau/sides;
                var radial=right*Cos(angle)+up*Sin(angle);
                near[i]=a+radial*r;
                far[i]=b+radial*end;
            }
            Loft(m,near,far,tint);
        }
        static void Rim(Masonry m,Vector3 at,Vector3 along,Vector3 up,float ir,float outer,
            float depth,Color tint,int sides=18,float start=0,float span=Tau)
        {
            Vector3 normal=Vector3.Cross(along,up).normalized*(.5f*depth);
            Vector3 Ray(int i)
            {
                float a=start+span*i/sides;
                return along*Cos(a)+up*Sin(a);
            }
            for(int i=0;i<sides;i++)
            {
                var a=Ray(i);var b=Ray(i+1);
                var p=at+normal;var q=at-normal;
                Loft(m,new[]{p+a*ir,p+b*ir,p+b*outer,p+a*outer},
                    new[]{q+a*ir,q+b*ir,q+b*outer,q+a*outer},tint);
            }
        }
        static void Ring(Masonry m,Vector3 pos,float r,float w,float height,Color c,int sides=16)=>
            Rim(m,pos,N,W,r-w,r,height,c,sides);

        // Small hexagonal pierced lantern with a spun copper hood, a
        // coloured glass inner flask and six openings between the straps.
        static void Lantern(Masonry m,LanternGlass lights,Vector3 p,float size,Color tint)
        {
            Vector3 At(float h)=>p+U*(size*h);
            void Cup(float y,float top,float radius,float lip,Color c,int count=8)=>
                Drum(m,At(y),size*(top-y),radius*size,lip*size,c,count);
            Cup(-.89f,-.61f,.049f,.167f,Brass);
            Cup(-.68f,-.41f,.087f,.331f,Copper);
            Cup(-.48f,-.39f,.369f,.384f,Gilt);
            Cup(-.403f,.24f,.191f,.304f,tint);
            Cup(.229f,.413f,.31f,.174f,tint);
            Cup(.382f,.466f,.45f,.412f,Brass);
            Cup(.447f,.724f,.427f,.139f,Copper);
            Cup(.692f,.798f,.147f,.088f,Gilt);
            for(int i=0;i<6;i++)
            {
                var a=Rad(i*PI/3)*size;var b=Rad((i+1)*PI/3)*size;
                var low=At(-.43f)+a*.341f;var high=At(.41f)+a*.428f;
                Rod(m,low,high,size*.037f,size*.043f,Gilt,4);
                var mid=At(.105f)+(a+b)*.227f;
                Rod(m,high,mid,size*.031f,size*.031f,Brass,4);
                Rod(m,mid,At(.41f)+b*.428f,size*.031f,size*.031f,Brass,4);
            }
            lights.Add(p,size*2.14f,tint*.74f,LanternGlass.Kind.Halo);
        }
    }
}
