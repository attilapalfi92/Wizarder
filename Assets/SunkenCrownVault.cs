using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Kind=LanternGlass.Kind;

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        readonly Material light=new(Resources.Load<Shader>("LanternGlass"));
        void Glow(Section anchor,Vector3 offset,float size,Color tint,Kind type=Kind.Halo)
        {
            var lamps=new LanternGlass();
            lamps.Add(offset,size,tint,type);
            lamps.Attach(light,anchor.obj.transform);
        }

        // A broken run of glazed barrel vaults shades the west side of
        // the crossing. Turn the opposite way for a more open firing line.
        void Hall(Section floor,int side,int bay,float z,float length)
        {
            if(side>0 && bay is not (1 or 3 or 6))return;
            if(side<0 && bay is not (1 or 3 or 4 or 5 or 6))return;
            var foot=P(62*side,8,z);
            bool gap=side>0 && bay==3 || side<0 && bay==6;
            var m=new Masonry();
            const float spring=4.336f;
            float inset=length*.5f-(bay is 4 or 5?2.54f:1.137f);
            foreach(int end in Sides)
            {
                var at=F*(inset*end);
                foreach(int edge in Sides)
                    Pillar(m,at+R*(4.479f*edge),spring,1.073f,true);
                Bow(m,at+U*spring,4.122f,2.617f,.583f,.92f,true);
                var beam=R*(4.748f*end)+U*spring;
                m.Block(beam,new(1.09f,.473f,length),Sand);
                m.Block(beam+U*.312f,new(1.23f,.179f,length),Jade);
                m.Block(beam-U*.337f,new(.934f,.241f,length),Gold);
                // The fringe still hangs from the old shade screens.
                int drops=FloorToInt(length/1.052f);
                for(int i=0;i<drops;i++)
                {
                    if(gap && end>0 && i%5<=1)continue;
                    float a=length*((i+.5f)/drops-.5f);
                    float h=.47f+.123f*Cos(i*.816f)+.072f*Sin(3*z+i*1.711f);
                    var pin=beam+F*a-U*.429f;
                    Slab(m,i%3==0?Verdigris:Blue,R*.345f,pin-F*.475f,
                        pin+F*.475f,pin-U*(i%3==0?h*1.716f:h));
                }
            }
            var support=Place(m,"Chamber of rain",foot,7,under:floor);
            if(bay is 1 or 3 or 6)Banner(support,P(side*55.896f,12.431f,z),-side*90,side<0);
            var roof=new Masonry();
            const int courses=16;
            Vector3 Arc(int i,float d=0)
            {
                float a=i*PI/courses;
                return R*(Cos(a)*(5.079f+d))+U*(spring+.192f+Sin(a)*(3.327f+d));
            }
            for(int i=0;i<courses;i++)
            {
                if(gap && i>=2 && i<7)continue;
                float depth=gap && (i==1 || i==7 || i==8)?length*.71f:length;
                Slab(roof,i%4==0?Verdigris:Jade,F*depth,
                    Arc(i),Arc(i+1),Arc(i+1,.358f),Arc(i,.358f));
                Slab(roof,Blue,F*depth,Arc(i,-.149f),Arc(i+1,-.149f),Arc(i+1),Arc(i));
                if(i%2==0)continue;
                roof.Rib(Arc(i,.359f)-F*depth*.5f,Arc(i,.359f)+F*depth*.5f,.108f,.108f,Gold);
            }
            roof.Block(U*8.257f,new(.893f,.421f,length),Bronze,.643f);
            for(int i=-1;i<=1;i++)
            {
                var spot=F*(i*inset)+U*8.469f;
                Drum(roof,spot+U*.35f,.691f,.86f,Jade,.121f,8);
            }
            var shell=Place(roof,"Glazed rain vault",foot,5,under:support);
            if(gap)return;
            var chain=new Masonry();
            chain.Block(U*6.14f,new(.103f,3.12f,.103f),Bronze);
            Drum(chain,U*4.631f,.479f,.693f,Amber,.781f,8);
            Drum(chain,U*5.113f,.753f,.282f,Gold,.294f,8);
            Drum(chain,U*4.206f,.632f,.182f,Bronze,.677f,8);
            Drum(chain,U*4.003f,.146f,.238f,Aqua,.617f,6);
            for(int j=0;j<8;j++)
            {
                var spoke=Radial(j*Tau/8);
                chain.Rib(spoke*.293f+U*4.253f,spoke*.347f+U*5.007f,.03f,.027f,Bronze,4);
            }
            var glass=Place(chain,"Hour lamp",foot,2,under:shell,material:SpellLoad.Material.Glass);
            Glow(glass,U*4.631f,2.883f,Amber*.55f,Kind.Lens);
        }
    }
}
