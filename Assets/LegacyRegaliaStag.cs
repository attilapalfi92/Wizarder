using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    static partial class Vestment
    {
        // A cross section of a living tree held in the forks of the rack.
        // Nine uneven annual bands, with a lightning scar of pale sap.
        static void Stag(Shape m)
        {
            Color verdigris=new(.054f,.26f,.211f,.72f), bark=new(.113f,.048f,.021f,.51f),
                sap=new(1.2f,5.1f,3.6f,.67f);
            Vector3 heart=new(0,1.029f,-.316f);
            Vector3 Ring(int i,float t)
            {
                float a=t*Tau,warp=1+.046f*Cos(a*5-.14f*i)+.022f*Sin(a*11);
                var d=Dial(t);
                return heart+(d+U*(.044f*Sin(a*2)))*((.086f+.044f*i)*warp)
                    +F*(.016f*Sin(a*3)+.042f-.006f*i)+R*(.02f*Sin(.85f*i));
            }
            for(int i=0;i<9;i++)
            {
                float r=i==8?.024f:i%3==0?.015f:.008f;
                m.Seam(t=>Ring(i,t),64,r,i%3==0?WhiteGold:i%3==1?Bronze:verdigris,6);
                if(i%3==2)m.Seam(t=>Ring(i,t)+F*r,64,.0038f,Tone(sap,.69f),4);
            }
            m.Ball(heart+F*.049f,new(.057f,.082f,.038f),Ink,13);
            Drop(m,heart+U*.059f+F*.078f,heart-U*.059f+F*.078f,.026f,Cyan);
            for(int j=0;j<9;j++)
            {
                var inner=Ring(0,j/9f);
                var outer=Ring(8,j/9f);
                var axis=(outer-inner).normalized;
                m.Curve(inner-F*.015f,Vector3.Lerp(inner,outer,.43f)-F*.048f,outer,
                    .009f,.017f,Bronze,9);
                m.Ball(outer,Vector3.one*.031f,WhiteGold,7);
                Drop(m,outer,outer+axis*(j==0?.205f:.084f),.025f,j==0?sap:Pale);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                var right=R*sign;
                var root=right*.197f+U*.269f-F*.042f;
                var fork=right*.64f+U*.594f-F*.296f;
                var hook=right*1.107f+U*.983f-F*.459f;
                var end=right*1.283f+U*1.448f-F*.279f;
                m.Curve(root,right*.433f+U*.476f-F*.161f,fork,.079f,.067f,verdigris,16,10);
                m.Curve(fork,right*.99f+U*.604f-F*.514f,hook,.071f,.044f,bark,16,10);
                m.Curve(hook,right*1.196f+U*1.25f-F*.522f,end,.048f,.002f,WhiteGold,13,8);
                var join=Ring(8,.5f-.127f*sign);
                m.Curve(fork,right*.484f+U*.547f-F*.263f,join,.047f,.026f,Bronze,12,8);
                m.Curve(root,right*.071f+U*.36f-F*.116f,join,.033f,.008f,WhiteGold,11);
                for(int i=0;i<5;i++)
                {
                    float u=i/5f;
                    var p=Vector3.Lerp(fork,hook,u)-U*(.092f*Sin(u*PI));
                    float h=.236f+.39f*Noise(i*7+sign);
                    var tip=p+right*(.136f+.084f*i)+U*h+F*(.27f-.126f*Noise(i+3*sign));
                    m.Curve(p,p+right*.361f+U*.043f-F*.064f,tip,.044f,.001f,i%2==0?Pale:Bronze,11,8);
                    m.Ball(p,new(.056f,.061f,.067f),WhiteGold,8);
                    var endBead=p-U*(.118f+.29f*Noise(i*17+8*sign))+F*.116f;
                    m.Curve(p,p+F*.077f-U*.096f,endBead,.007f,.004f,Bronze,9);
                    Drop(m,endBead,endBead-U*.123f,.029f,i==1 || i==4?sap:WhiteGold);
                    m.Ball(endBead,Vector3.one*.023f,Ink,6);
                }
                for(int i=0;i<12;i++)
                {
                    var p=Vector3.Lerp(fork,root,i/12f)+F*.056f;
                    var tip=p+right*(.143f+.083f*Noise(9*i+sign))-U*(.14f+.113f*Noise(i))+F*.112f;
                    Drop(m,p,tip,.047f,i%3==0?WhiteGold:verdigris);
                }
                // A chased cheek plate follows the long muzzle.
                Vector3 Brow(float t)=>right*(.192f-.142f*t)
                    +U*(.125f-.236f*t+.043f*Sin(PI*t))+F*(.088f+.391f*t);
                m.Surface(8,19,false,(u,t)=>Brow(t)+right*(.025f*Sin(PI*u))
                    -U*((u-.44f)*(.079f+.019f*Cos(PI*t))),verdigris);
                m.Seam(t=>Brow(t)+U*.036f,23,.012f,WhiteGold);
                m.Seam(t=>Brow(t)-U*.038f,23,.011f,Bronze);
                for(int i=0;i<8;i++)
                    m.Ball(Brow((i+.5f)/8)+right*.024f+F*.011f,Vector3.one*.011f,i%2==0?sap:Bronze,6);
            }
            m.Curve(new(0,.21f,.006f),new(.089f,.426f,-.063f),Ring(8,.5f),.052f,.014f,WhiteGold,12);
        }
    }
}
