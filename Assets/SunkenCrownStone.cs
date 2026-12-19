using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        const float Tau=2*PI;
        static readonly Vector3 R=Vector3.right,U=Vector3.up,F=Vector3.forward;
        static readonly int[] Sides={-1,1};
        static readonly Color Silt=new(.405f,.177f,.082f), Sand=new(.688f,.394f,.18f),
            Clay=new(.556f,.267f,.104f), Lime=new(.817f,.658f,.423f),
            Basalt=new(.128f,.09f,.082f), Blue=new(.104f,.162f,.309f),
            Jade=new(.108f,.449f,.455f), Verdigris=new(.105f,.29f,.297f),
            Bronze=new(.452f,.229f,.064f), Gold=new(.915f,.572f,.156f),
            Aqua=new(1.51f,7.75f,9.83f), Amber=new(5.6f,2.99f,.33f);

        Section Place(Masonry m,string name,Vector3 where,int life,float turn=0,
                      Section under=null,Fabric material=Fabric.Stone)
        {
            var go=m.Build(name,stone);
            go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(where,Quaternion.Euler(0,turn,0));
            return props.buildings.Register(go,life,under,material);
        }

        // Closed wedges make a cut arch expose its stones on every face.
        static void Slab(Masonry m,Color c,Vector3 depth,params Vector3[] path)
        {
            Vector3 centre=Vector3.zero;
            var rear=new Vector3[path.Length];
            for(int i=0;i<path.Length;i++)
            {
                centre+=path[i];
                rear[i]=path[i]-depth*.5f;
                path[i]+=depth*.5f;
            }
            centre/=path.Length;
            float tag=c.r>1?-3:-2;
            m.Polygon(path,centre,c,tag);
            m.Polygon(rear,centre,c,tag);
            for(int i=0;i<path.Length;i++)
            {
                int j=(i+1)%path.Length;
                m.Polygon(new[]{path[i],path[j],rear[j],rear[i]},centre,c,tag);
            }
        }
        static void Drum(Masonry m,Vector3 p,float width,float height,Color c,float taper=1,int count=10)
            =>m.Block(p,new(width,height,width),c,taper,count);
        static Vector3 Wheel(float a)=>R*Cos(a)+U*Sin(a);
        static Vector3 Radial(float a)=>R*Cos(a)+F*Sin(a);
        static void Band(Masonry m,Vector3 p,float r,float w,float d,Color c,int n=16,
                         float start=0,float span=Tau)
        {
            for(int i=0;i<n;i++)
            {
                var a=Wheel(start+span*i/n);
                var b=Wheel(start+span*(i+1)/n);
                Slab(m,c*(.96f+.04f*Cos(i*4.57f)),F*d,p+a*r,p+b*r,p+b*(r+w),p+a*(r+w));
            }
        }
        // Six descending drops and six climbing flames. The same emblem
        // marks the locks, the water clock and the broken royal headdress.
        static void Iris(Masonry m,Vector3 p,float size,Color light,int n=12)
        {
            var front=F*size;
            Band(m,p,.53f*size,.113f*size,.237f*size,Gold,n*2);
            Band(m,p,.342f*size,.117f*size,.168f*size,light,n);
            m.Block(p,new(.067f*size,1.27f*size,.093f*size),Bronze);
            m.Block(p,new(1.27f*size,.044f*size,.079f*size),Bronze);
            for(int i=0;i<n;i++)
            {
                Vector3 a=Wheel(i*Tau/n)*size,b=Vector3.Cross(a,F)*(.95f/n);
                Slab(m,i%2==0?Lime:Jade,front*.23f,p+a*.606f,p+a*.768f+b,
                    p+a*(i%2==0?1.19f:.955f),p+a*.768f-b);
            }
            Slab(m,light,front*.25f,p+U*size*.264f,p+R*size*.149f,p-U*size*.202f,p-R*size*.149f);
        }
        static void Pillar(Masonry m,Vector3 p,float height,float width,bool royal=false)
        {
            float w=width;
            var cap=p+height*U;
            m.Block(p+U*(height*.5f),new(w*1.12f,height,w*1.12f),royal?Blue:Clay,.772f,10);
            m.Block(p+U*.224f*w,new(w*1.54f,w*.53f,w*1.54f),Silt,.949f,8);
            Drum(m,p+U*.527f*w,w*1.263f,w*.145f,royal?Gold:Jade,.974f);
            Drum(m,cap-U*.195f*w,w*.916f,w*.422f,Sand,1.53f);
            Drum(m,cap-U*.451f*w,w*.974f,w*.09f,Jade,.932f);
            m.Block(cap-U*.066f*w,new(w*1.43f,w*.132f,w*1.43f),Lime);
            if(!royal)return;
            for(int j=0;j<10;j++)
            {
                Vector3 outwards=Radial(j*Tau/10)*w;
                var foot=p+outwards*.554f+U*w*.613f;
                var neck=cap+outwards*.453f-U*w*.47f;
                m.Rib(foot,neck,.041f*w,.031f*w,Bronze);
                m.Rib(neck-outwards*.028f-U*w*.577f,neck+outwards*.174f,.012f*w,.101f*w,Gold,6);
            }
        }
        static void Cupola(Masonry m,Vector3 p,float w,Color tile)
        {
            Drum(m,p+U*.071f*w,w,.145f*w,Blue,.911f,12);
            Drum(m,p+U*.141f*w,w*.955f,.045f*w,Gold,.971f,12);
            Drum(m,p+U*.262f*w,w*.894f,.203f*w,tile,.82f,12);
            Drum(m,p+U*.445f*w,w*.735f,.17f*w,tile*.86f,.523f,12);
            Drum(m,p+U*.578f*w,w*.394f,.113f*w,tile,.18f,12);
            for(int j=0;j<12;j++)
            {
                var spoke=w*Radial(j*Tau/12+PI/12);
                var bend=p+U*.353f*w+spoke*.385f;
                var neck=p+U*.526f*w+spoke*.213f;
                m.Rib(p+spoke*.469f+U*.142f*w,bend,w*.016f,w*.012f,Bronze);
                m.Rib(bend,neck,w*.012f,w*.009f,Bronze);
                m.Rib(neck,p+U*.647f*w,w*.009f,w*.014f,Gold);
            }
            Drum(m,p+U*.64f*w,w*.151f,w*.053f,Gold,.658f);
            Drum(m,p+U*.744f*w,w*.055f,w*.18f,Bronze,.196f,6);
            Drum(m,p+U*.856f*w,w*.045f,w*.071f,Amber,.192f,6);
        }

        // A pointed, segmental arch. Its inner edge rises from a vertical
        // jamb to a narrow crown. A second band follows the outside edge.
        static void Bow(Masonry m,Vector3 p,float radius,float rise,float gauge,float depth,
                        bool enamel=false,int steps=7)
        {
            foreach(int side in Sides)
            {
                Vector3 Edge(int i,float thickness)
                {
                    float a=i*PI*.5f/steps;
                    return p+R*(side*(radius+thickness)*Cos(a))
                        +U*((rise+thickness)*Sin(a)*(1-.22f*Cos(a)));
                }
                for(int i=0;i<steps;i++)
                {
                    var inside=Edge(i,0);
                    var above=Edge(i+1,0);
                    var outside=Edge(i,gauge);
                    var top=Edge(i+1,gauge);
                    var tint=enamel?(i%2==0?Jade:Blue):(i%2==0?Lime:Sand);
                    Slab(m,tint,F*depth,inside,above,top,outside);
                    if(!enamel)continue;
                    Slab(m,Gold,F*(depth+.14f),outside,top,Edge(i+1,gauge*1.14f),Edge(i,gauge*1.14f));
                }
            }
            m.Block(p+U*(rise+gauge*.48f),new(gauge*.692f,gauge*1.39f,depth+.256f),enamel?Amber:Silt,1.65f);
        }
    }
}
