using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

// The six shrines use the same enamel and cut stone as Orra. The upper
// instrument is light, but each course of its support can be broken away.
internal sealed partial class Marches
{
    sealed partial class Waymarks
    {
        const float Tau=2*PI;
        static readonly Vector3 Up=Vector3.up;
        static readonly Color Bronze=new(.073f,.062f,.039f),Slate=new(.139f,.167f,.19f),
            Chalk=new(.58f,.56f,.52f),Gilt=new(.68f,.411f,.116f),
            Ice=new(1.34f,3.72f,5.55f),Sun=new(5.65f,2.08f,.32f),
            Verdigris=new(.127f,.222f,.216f);
        readonly Material facade,glass;
        readonly Structures walls;

        internal Waymarks(Material stone,Structures walls,Material glass)
        {
            this.glass=glass;
            this.walls=walls;
            facade=new Material(stone);
            facade.SetFloat("_Shrine",1);
        }
        static Vector3 Arm(float angle)=>new(Cos(angle),0,Sin(angle));
        static Vector3 Arc(float angle)=>new(Cos(angle),Sin(angle),0);

        Section Place(Masonry masonry,string name,Vector3 at,Quaternion rot,int strength,
            Section below=null,LanternGlass candles=null,Material finish=null)
        {
            var go=masonry.Build(name,finish?finish:facade);
            go.transform.SetPositionAndRotation(at,rot);
            candles?.Attach(glass,go.transform);
            return walls.Register(go,strength,below);
        }

        static void Band(Masonry m,Vector3 at,float diameter,float h,Color c,float taper=1,int sides=8)
        {
            m.Block(at,new(diameter,h,diameter),c,taper,sides);
        }

        // Dressed wedge stones give the arch a deep visible soffit. Separate
        // joints survive a blow even when a segment has been sheared away.
        static void Arch(Masonry m,Vector3 centre,float radius,float thickness,float depth,
            Color tint,int count,float from=0,float to=PI)
        {
            float step=(to-from)/count;
            var half=Vector3.forward*(depth*.5f);
            for(int i=0;i<count;i++)
            {
                var u=Arc(from+step*(i+.007f));
                var v=Arc(from+step*(i+.993f));
                float outer=radius+thickness*(i%5==0?1.16f:1);
                Vector3 a=centre+u*radius,b=centre+u*outer,c=centre+v*outer,d=centre+v*radius;
                Vector3 mid=(a+b+c+d)*.25f;
                Color block=tint*(i%5==0?1.3f:1-.066f*(i%4));
                m.Polygon(new[]{a+half,b+half,c+half,d+half},mid,block,-2);
                m.Polygon(new[]{a-half,b-half,c-half,d-half},mid,block,-2);
                void Wall(Vector3 x,Vector3 y)=>m.Polygon(new[]{x-half,x+half,y+half,y-half},mid,block*.78f,-2);
                Wall(a,b);Wall(b,c);Wall(c,d);Wall(d,a);
            }
        }
        static void Hoop(Masonry m,Vector3 centre,float radius,float width,Color c,int steps=32)
        {
            for(int j=0;j<steps;j++)
                m.Rib(centre+Arc(j*Tau/steps)*radius,centre+Arc((j+1)*Tau/steps)*radius,width,width,c);
        }

        static void Column(Masonry m,float h,float w,Color ashlar,Color light)
        {
            Band(m,Up*(h*.5f-1.5f),w,h+3,ashlar,.75f);
            for(int j=0;j<4;j++)
            {
                Band(m,Up*(j*.296f+.05f),w*(1.44f-j*.11f),.32f,ashlar*1.17f,.95f);
                Band(m,Up*(h-.28f*j),w*(1.16f-j*.1f),.28f,ashlar*1.19f,1.05f);
            }
            for(int j=0;j<8;j++)
            {
                var dir=Arm(j*PI/4);
                float yaw=-45*j;
                float y0=h*.29f,y1=h*.81f;
                var sill=Up*y0+dir*(.473f*w);
                var cap=Up*y1+dir*(.421f*w);
                m.Block((sill+cap)*.5f,new(.14f*w,y1-y0,.192f*w),Slate,1,4,yaw);
                m.Block((sill+cap)*.5f+dir*.045f*w,new(.087f*w,y1-y0,.094f*w),light,.77f,4,yaw);
                m.Block(cap+Up*.18f,new(.16f*w,.76f,.23f*w),Bronze,.037f,4,yaw);
                var strut=Arm(j*PI/4+PI/8);
                m.Rib(Up*.56f+strut*w*.62f,Up*(h-.38f)+strut*w*.426f,w*.122f,w*.056f,ashlar*1.25f);
            }
            Band(m,Up*(h*.36f),w*1.074f,.206f,Bronze,.99f);
            Band(m,Up*(h*.71f),w*.99f,.139f,Bronze,.99f);
        }

        // Stone steps disappear into the uphill side of the pass. On the
        // exposed slope, eight buttresses follow the scree down to bedrock.
        static void Footings(Masonry m,Vector3 at,float width,Color wall)
        {
            float low=0;
            for(int i=0;i<8;i++)
            {
                var dir=Arm(i*PI/4);
                var toe=dir*(width*1.06f);
                var p=at+toe;
                float level=Height(p.x,p.z)-at.y;
                low=Min(low,level);
                if(level>1.18f)continue;
                float edge=Min(.92f,level+.46f);
                var seat=toe+Up*edge;
                var crown=dir*(width*.452f)+Up*(i%2==0?4.37f:3.46f);
                m.Block(seat-Up*1.08f,new(1.54f,2.36f,1.31f),Slate,.86f,4,-45*i);
                m.Block(seat+Up*.17f,new(1.47f,.33f,1.29f),wall,.91f,4,-45*i);
                m.Rib(seat,crown,.67f,.22f,wall*.76f,6);
                m.Rib(seat+dir*.56f,crown+dir*.22f,.12f,.08f,Verdigris,6);
            }
            float depth=Max(2.1f,1.3f-low);
            Band(m,Up*(-.5f*depth),width*1.62f,depth,Slate,.87f);
            Band(m,-Up*.49f,width*1.48f,.31f,wall*.72f,.92f);
        }

        Section Beacon(Vector3 at,Quaternion tilt,float h,float width,float roof,
            Color wall,Color glaze,Color light,string name,bool final=false,bool mountain=false)
        {
            var foot=new Masonry();
            if(mountain)Footings(foot,at,width,wall);
            Column(foot,h,width,wall,light);
            var lower=Place(foot,name,at,tilt,7);
            var top=new Masonry();
            var candles=new LanternGlass();
            float neck=width*1.13f;
            at+=tilt*(Up*h);
            Band(top,Up*.31f,width*1.21f,.54f,wall,.83f);
            for(int i=0;i<8;i++)
            {
                var arm=Arm(i*PI/4+PI/8);
                var p=arm*(width*.46f);
                top.Rib(p+Up*.38f,p+Up*neck,.087f*width,.053f*width,wall,6);
                top.Rib(p+Up*(neck*.62f),p+Up*(neck*1.86f),.102f*width,.006f,Bronze,6);
                top.Rib(p+Up*(neck*.62f),Up*(neck*.95f),.084f*width,.024f,glaze);
                Band(top,p+Up*(neck*1.26f),.16f*width,.27f*width,Gilt,.24f,5);
            }
            var focus=Up*(neck*.54f);
            Band(top,focus,.371f*width,neck*.82f,light,.54f);
            Band(top,Up*neck,width*1.27f,.42f,wall);
            Band(top,Up*(neck+roof*.5f),width*1.22f,roof,glaze,.026f);
            for(int i=0;i<6;i++)
            {
                float f=i*.156f;
                Band(top,Up*(neck+roof*f),width*(1.31f-1.24f*f),.14f,i%2==0?Bronze:glaze,.94f);
            }
            var tip=Up*(neck+roof);
            top.Rib(tip-Up*.48f,tip+Up*2.46f,.118f,.008f,Bronze);
            Band(top,tip+Up*.42f,.472f,.68f,Gilt,.21f,6);
            candles.Add(focus,width*1.76f,light*.38f,LanternGlass.Kind.Halo);
            candles.Add(tip+Up*1.21f,2.28f,final?Color.white:light*.54f,
                final?LanternGlass.Kind.Lens:LanternGlass.Kind.Flame);
            Place(top,name+" lantern",at,tilt,4,lower,candles);
            return lower;
        }

        internal void Summit()
        {
            var site=At(-12,-648);
            Orrery.Build(site+18.9f*Up,glass,walls);
            for(int side=-1;side<=1;side+=2)
            {
                for(int end=-1;end<=1;end+=2)
                {
                    var p=At(-12+16*side,-648+end*9);
                    bool near=end>0;
                    float h=(near?10.7f:18.92f)+site.y-p.y;
                    h=Max(6.8f,h);
                    var anchor=Beacon(p,Quaternion.identity,h,near?2.68f:3.58f,near?4.9f:8.32f,
                        Chalk*.62f,Verdigris,Sun,"Meridian pier",true);
                    // Forked sight-lines point inward without roofing over
                    // the walkway or touching the moving rings.
                    var bracket=new Masonry();
                    var axis=new Vector3(-side,0,-end*.48f).normalized;
                    var cross=Vector3.Cross(Up,axis);
                    var fin=Up*(h+.36f)+axis*5.3f;
                    for(int k=-1;k<=1;k+=2)
                    {
                        var knee=axis*3.36f+cross*k*.49f+Up*(h-1.48f);
                        bracket.Rib(Up*(h*.51f)+cross*.84f*k,knee,.43f,.34f,Slate);
                        bracket.Rib(knee,fin,.36f,.18f,Bronze);
                        bracket.Rib(Up*h,fin,.22f,.12f,Gilt);
                    }
                    Band(bracket,fin,.46f,1.38f,Sun,.039f);
                    var lights=new LanternGlass();
                    lights.Add(fin,3.23f,Color.white,LanternGlass.Kind.Lens);
                    Place(bracket,"Sighting fork",p,Quaternion.identity,3,anchor,lights);
                }
                var pylon=At(-12+side*19,-648);
                var vane=new Masonry();
                Column(vane,5.47f,1.76f,Slate,Sun);
                Band(vane,Up*6.31f,1.2f,1.92f,Gilt,.046f,6);
                Place(vane,"Polar dial",pylon,Quaternion.identity,4);
            }
            Beacon(At(76,-550),Quaternion.identity,11.3f,2.74f,8.27f,Chalk*.53f,Slate,Ice,"East sentinel",mountain:true);
            Beacon(At(-79,-510),Quaternion.identity,14.6f,3.11f,7.11f,Chalk*.52f,Slate,Ice,"West sentinel",mountain:true);
        }
    }
}
