using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

internal static partial class KiteStair
{
    sealed partial class Perch
    {
        const float HalfBay=2.31f;
        const float Capital=4-HalfBay;

        // A springer belongs to the abutment it rises from. Cutting the
        // walking slab frees its middle without spawning a dynamic convex
        // shell already buried several metres inside the adjoining piers.
        static void Arch(Masonry m,float origin,float a,float b,int steps,int sign)
        {
            var axis=X*origin+Z*(3.576f*sign);
            Vector3 Chain(int i)
            {
                float x=Lerp(a,b,(float)i/steps);
                float r=Abs(x)/3.79f;
                return axis+x*X-Y*(.877f+r*r*.158f+Pow(r,4)*.39f+4.073f*Pow(r,10));
            }
            var front=new Vector3[4];
            var left=new Vector3[4];var right=new Vector3[4];
            for(int j=0;j<steps;j++)
            {
                front[0]=Chain(j);
                front[1]=Chain(j+1);
                front[2]=new(front[1].x,-.544f,axis.z);
                front[3]=new(front[0].x,-.544f,axis.z);
                for(int k=0;k<4;k++)
                {
                    left[k]=front[k]-Z*.487f;
                    right[k]=front[k]+Z*.487f;
                }
                Solid(m,left,right,j%4==1?Stone:Chalk);
                var step=Z*(sign*.469f);
                Bar(m,front[0]+step,front[1]+step,.149f,.138f,Slate);
            }
        }

        Section Pier(int i)
        {
            var at=Point(-198+i*8);
            // The outside corners of the splayed shoe can be well below
            // its centre on the steep rock beyond the landing.
            float depth=3.76f;
            for(int x=-1;x<=1;x++)
            for(int z=-1;z<=1;z++)
                depth=Max(depth,Depth(at+X*(x*1.631f)+Z*(z*4.324f))+.48f);
            var block=new Masonry();
            block.Block(-Y*(depth+.495f)*.5f,new(2.36f,depth-.495f,6.79f),Stone,.76f);
            block.Block(-Y*(depth-.61f),new(3.322f,1.333f,8.672f),Slate,.863f);
            block.Block(-Y*(depth-1.595f),new(2.968f,.747f,7.966f),Chalk,.846f);
            block.Block(-Y*1.145f,new(2.19f,1.27f,6.21f),Chalk,1.391f);
            block.Block(-Y*.721f,new(3.311f,.313f,8.479f),Slate);
            block.Block(-Y*.512f,new(3.34f,.147f,8.433f),Brass);
            float left=i==0?-.015f:-Capital;
            float right=i==6?0:Capital;
            Paving(block,left,right,false);
            foreach(int sign in Both)
            {
                var outwards=Z*sign;
                var foot=outwards*3.61f-Y*depth;
                var shoulder=outwards*2.96f-Y*1.21f;
                Bar(block,foot,shoulder,1.889f,1.588f,Chalk,.635f,6);
                Bar(block,shoulder-Y*1.196f,shoulder+outwards*1.21f+Y*.73f,
                    .747f,.85f,Stone,1.26f);
                if(depth>5)
                {
                    var tip=foot+outwards*.82f+Y*1.35f;
                    var knee=shoulder+outwards*.52f-Y*1.446f;
                    Bar(block,tip,knee,.706f,.627f,Slate,.566f,6);
                    Bar(block,knee+outwards*.326f,knee-Y*Min(3.784f,(depth-2.9f)*.58f)+outwards*.552f,
                        .292f,.237f,Bronze,.072f);
                    var disc=knee+outwards*.447f;
                    Halo(block,disc,.281f,.086f,Gold,n:10);
                    for(int q=0;q<3;q++)
                    {
                        var spine=disc+outwards*.155f-Y*(.56f+.69f*q);
                        if(spine.y<2-depth)break;
                        foreach(int side in Both)
                            Bar(block,spine+X*(side*.288f),spine-Y*.419f+outwards*.076f,.114f,.162f,Brass);
                    }
                }
                int courses=FloorToInt((depth-2.76f)/3.24f);
                for(int k=1;k<=courses;k++)
                {
                    var collar=Vector3.Lerp(shoulder,foot,k/(courses+.48f));
                    block.Block(collar,new(2.08f,.248f,1.82f),k%2==0?Slate:Stone,.93f,8);
                }
                if(i>0)Arch(block,-4,HalfBay,3.79f,6,sign);
                if(i<6)Arch(block,4,-3.79f,-HalfBay,6,sign);
                var atRail=outwards*3.553f;
                if(i==0)
                    Rail(block,atRail,.823f,right,false);
                else
                    Rail(block,atRail,left,right,false);
                if(i is 0 or 6)continue;
                // Keep the diagonal of the square neck inside the
                // octagonal caps, even against a snow-bright background.
                block.Block(atRail+Y*.519f,new(.592f,1.078f,.636f),Chalk,.826f);
                Round(block,atRail+Y*1.121f,.758f,.142f,Patina,.931f);
                Round(block,atRail+Y*1.262f,.745f,.167f,Brass,.668f);
                if(sign==1 && (i==2 || i==3))
                {
                    var pin=atRail+Y*1.626f;
                    Round(block,pin,.359f,.615f,Cold,.856f);
                    Round(block,pin+Y*.342f,.473f,.187f,Bronze,.418f);
                    Round(block,pin+Y*.546f,.184f,.378f,Gold,.088f);
                }
            }
            return Set(block,Root,at,6);
        }

        Section Span(int i)
        {
            var at=Point(-194+i*8);
            var m=new Masonry();
            Paving(m,-HalfBay,HalfBay,true);
            foreach(int side in Both)
            {
                Arch(m,0,-HalfBay,HalfBay,8,side);
                var rim=Z*(side*4.11f);
                m.Block(rim-Y*.548f,new(.617f,.864f,.311f),Brass,.755f);
                m.Block(rim+Z*(side*.137f)-Y*.531f,new(.357f,.554f,.142f),Blue,.731f);
                m.Block(rim+Z*(side*.243f)-Y*.526f,new(.161f,.342f,.122f),Gold,.816f);
            }
            var span=Set(m,Deck,at,3,piers[i]);
            piers[i+1].above.Add(span);
            return span;
        }

        static void Rail(Masonry m,Vector3 rim,float a,float b,bool gallery)
        {
            float w=b-a;
            var c=rim+X*((b+a)*.5f);
            m.Block(c+Y*.146f,new(w,.292f,.419f),Slate,.981f);
            m.Block(c+Y*.872f,new(w,.107f,.262f),Bronze);
            m.Block(c+Y*.948f,new(w,.086f,.31f),Chalk,.74f);
            int n=Max(1,RoundToInt(w/.811f));
            for(int j=0;j<n;j++)
            {
                var foot=rim+X*(a+w*(j+.5f)/n)+Y*.226f;
                float sign=j<n*.5f?1:-1;
                Bar(m,foot-X*(sign*.296f),foot+X*(sign*.296f)+Y*.677f,.141f,.183f,Brass,.45f);
                Bar(m,foot+X*(sign*.283f),foot+X*(sign*.279f)+Y*.676f,.091f,.132f,Patina);
            }
            if(!gallery)return;
            foreach(int side in Both)
            {
                var p=c+X*(side*(w*.5f-.236f));
                m.Block(p+Y*.527f,new(.31f,1.088f,.43f),Chalk,.76f);
                Round(m,p+Y*1.128f,.426f,.124f,Bronze,.826f);
            }
        }

        void Balcony(int i,int face)
        {
            var m=new Masonry();
            Rail(m,Vector3.zero,-HalfBay,HalfBay,true);
            var rail=Set(m,Trim,Point(-194+i*8,0,face*3.553f),2,spans[i]);
            // Thin bronze lattice and limestone coping, mostly open air.
            rail.kgPerMetre=176;
        }

        partial void Gallery()
        {
            for(int i=0;i<piers.Length;i++)piers[i]=Pier(i);
            for(int i=0;i<spans.Length;i++)
            {
                spans[i]=Span(i);
                Balcony(i,1);Balcony(i,-1);
            }
        }
    }
}
