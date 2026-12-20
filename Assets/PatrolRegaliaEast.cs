using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    static partial class Vestment
    {
        static void Flask(Shape m,Vector3 at,int side)
        {
            var neck=at+U*.186f;
            var color=side>0?Jade:Lapis;
            var bottled=new Vector4[]{
                new(-.174f,.079f,.077f,0),new(-.15f,.118f,.117f,0),
                new(-.057f,.148f,.141f,0),new(.071f,.125f,.129f,0),
                new(.134f,.049f,.048f,0),new(.196f,.056f,.055f,0)
            };
            Vector3 Vessel(float u,float t)
            {
                var p=Shape.Profile(bottled,t);
                return at+new Vector3(p.y*Sin(Tau*u),p.x,p.z*Cos(Tau*u));
            }
            m.Surface(23,18,true,Vessel,color,(u,t)=>.74f+.27f*Sin(t*PI)+.14f*Cos(12*Tau*u));
            m.Spindle(neck-U*.009f,neck+U*.053f,.047f,.056f,Leather,10);
            m.Ball(at-U*.165f,new(.092f,.022f,.091f),Hasp,12);
            foreach(float t in new[]{.126f,.366f,.58f,.949f})
                m.Seam(u=>Vessel(u,t),23,.009f,Hasp,5);
            for(int j=0;j<9;j++)
            {
                float a=j/9f;
                m.Seam(t=>Vessel(a+.113f*t,t*.747f+.098f),13,.01f,
                    j%3==0?WhiteGold:Leather);
            }
            m.Curve(neck,neck+new Vector3(-.084f*side,.136f,0),
                neck+new Vector3(-.197f*side,-.037f,0),.021f,.018f,Leather,12);
            m.Gem(at+R*(.151f*side),.034f,Water);
        }

        static void Hound(Shape m)
        {
            foreach(int s in new[]{-1,1})
            {
                // The jaw, ears and quartz spines remain free of the yoke.
                // The cheek plates are sprung from the shoulder collar.
                Vector3 Panel(float u,float t)
                {
                    float w=.215f+.063f*Sin(PI*u)+.064f*u;
                    float f=1.62f*t+.051f*Sin(u*31);
                    return new(s*(Sin(f)*w+.093f*t),.824f+.236f*Cos(f)+.129f*u-.172f*t*t,
                        -.518f+.873f*u-.066f*t);
                }
                Cloth(m,Panel,Lapis,WhiteGold,.042f,7);
                Tassels(m,Panel,12,.042f,Hasp);
                Flask(m,new(.371f*s,.827f,-.146f),s);
                for(int j=0;j<3;j++)
                {
                    var origin=new Vector3(s*(.126f+.041f*j),1.019f-.034f*j,.41f-.076f*j);
                    var edge=new Vector3(s*(.276f+.056f*j),.784f-.059f*j,.573f-.073f*j);
                    var tip=edge+new Vector3(.044f*s,.208f+.023f*j,-.257f);
                    var spine=edge+new Vector3(.041f*s,.126f,-.111f);
                    m.Ribbon(origin,spine,edge,origin,j==1?Gilt:Jade);
                    m.Ribbon(origin,tip,spine,origin,j==1?Bronze:Gilt);
                    m.Curve(edge,spine,tip,.032f,.004f,WhiteGold,13);
                    m.Spindle(origin,edge,.032f,.013f,Hasp);
                    m.Gem(spine,.034f,j==1?Cyan:Lapis);
                }
                foreach(float u in new[]{.161f,.704f})
                {
                    Vector3 Bridle(float t)=>Panel(u,t)+R*(s*.008f)+U*.014f;
                    m.Seam(Bridle,17,.022f,Leather,7);
                    for(int j=0;j<5;j++)m.Ball(Bridle(.136f*j+.128f)+R*(.013f*s),Vector3.one*.014f,Hasp,7);
                }
                m.Curve(new(.211f*s,.992f,.246f),new(.433f*s,.634f,.548f),
                    new(0,.574f,.612f),.063f,.04f,Lapis,17,8);
                m.Curve(new(.264f*s,.957f,.32f),new(.368f*s,.618f,.646f),
                    new(0,.57f,.652f),.02f,.017f,WhiteGold,16);
            }
            var disc=new Vector3(0,.584f,.66f);
            m.Ball(disc,new(.091f,.098f,.029f),Gilt,16);
            m.Seam(t=>disc+Dial(t)*.072f+F*.029f,17,.009f,Bronze);
            m.Gem(disc+F*.033f,.056f,Jade);
            Drop(m,disc-U*.066f,disc-U*.214f,.056f,Loose(Hasp,.029f));
        }

        static void Scarab(Shape m)
        {
            // The sluice keepers riveted lapis wing cases to the living
            // carapace. The scorpion's articulated tail rises between them.
            foreach(int s in new[]{-1,1})
            {
                Vector3 Elytron(float u,float t)
                {
                    float a=u*1.742f;
                    float belly=Sin(t*PI);
                    float width=.241f+.231f*belly+.087f*t;
                    float spread=.04f+.097f*t*t;
                    float ridge=.024f*Cos(5*PI*u);
                    return new(s*(spread+width*Sin(a)+ridge),.718f+
                        (.237f+.32f*belly)*Cos(a)+.066f*t+ridge,.329f-1.408f*t-.082f*Sin(a));
                }
                Color Glaze(float u,float t)
                {
                    float line=Abs(Repeat(u*5+.16f*Sin(3*t)+.5f,1)-.5f);
                    float gouge=Abs(t-.49f+.173f*Sin(PI*u));
                    if(gouge<.013f || line<.024f)return Hasp;
                    return Tone(Color.Lerp(Lapis,Jade,u),.842f+.211f*Cos(10*PI*u)+.087f*Sin(14*t));
                }
                m.Surface(40,30,false,Elytron,Lapis,attributes:Glaze);
                foreach(float edge in new[]{0f,1})
                {
                    m.Seam(t=>Elytron(edge,t),29,.021f,WhiteGold,7);
                    m.Seam(u=>Elytron(u,edge),29,.021f,Hasp,7);
                }
                for(int k=0;k<5;k++)
                {
                    float u=k*.188f+.067f;
                    m.Seam(t=>Elytron(u,t),25,.014f,Hasp);
                    var pin=Elytron(u,.019f);
                    var spur=pin+new Vector3(s*.133f,.103f,.141f-.047f*k);
                    m.Curve(pin,pin+F*.116f,spur,.039f,.002f,WhiteGold,11);
                    m.Gem(Elytron(u,.693f)+U*.014f,.046f,k%2==0?Cyan:Gilt);
                }
                for(int j=0;j<7;j++)
                {
                    float t=.083f+.135f*j;
                    var p=Elytron(.838f,t);
                    var blade=new Vector3(.151f*s,.187f,-.231f);
                    Drop(m,p,p+blade*Sin(PI*t),.052f,Bronze);
                }
            }
            // A glass gauge with a floating needle and graduated brass rim.
            var centre=new Vector3(0,1.143f,.263f);
            m.Ball(centre,new(.241f,.241f,.065f),Night,23);
            m.Seam(t=>centre+Dial(t)*.228f+F*.041f,33,.033f,Gilt,7);
            m.Seam(t=>centre+Dial(t)*.141f+F*.058f,31,.014f,Jade,6);
            for(int k=-8;k<=8;k++)
            {
                var direction=Dial(k*.047f);
                m.Spindle(centre+direction*.172f+F*.06f,centre+direction*.209f+F*.051f,
                    .011f,.007f,k%3==0?Water:WhiteGold,6);
            }
            var pivot=centre+F*.083f;
            Drop(m,pivot-Dial(.114f)*.069f,pivot+Dial(.114f)*.189f,.019f,Water);
            m.Gem(pivot+F*.013f,.059f,Sun);
            m.Curve(centre-U*.143f,centre-U*.227f,centre-U*.352f+F*.022f,
                .089f,.033f,Bronze,11);
        }
    }
}
