using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    static partial class Vestment
    {
        static readonly Color Basalt=new(.037f,.051f,.084f,.694f),Rime=new(.187f,.443f,.567f,1.24f),
            RockGlass=new(.071f,.122f,.244f,1.22f),Nickel=new(.349f,.43f,.494f,.812f),
            Aurora=new(1.817f,4.973f,6.432f,.77f);

        // Offset the tip and break the sides into planes so the reflected
        // light on a shard changes as the animal dips its shoulders.
        static void Crystal(Shape m,Vector3 basePoint,Vector3 d,float width,int seed)
        {
            var side=Vector3.Cross(d,Abs(d.z)<.8f*d.magnitude?F:R).normalized;
            var normal=Vector3.Cross(d,side).normalized;
            var end=basePoint+d;
            Vector3 Corner(int j)
            {
                int k=j%5;
                float a=Tau*k/5;
                var radial=side*Sin(a)+normal*Cos(a);
                return basePoint+radial*width*(.73f+.46f*Noise(seed+k))+d*(.16f+.29f*Noise(k*91+seed));
            }
            for(int j=0;j<5;j++)
            {
                var a=Corner(j);var b=Corner(j+1);
                m.Ribbon(basePoint,a,b,basePoint,Tone(RockGlass,.54f+.11f*j));
                m.Ribbon(a,b,end,end,Tone(j%3==1?Rime:RockGlass,.89f+.36f*Noise(j+seed)));
                if(j%2==0)m.Spindle(a,end,width*.059f,.001f,j==2?Cyan:Nickel,4);
            }
        }

        static void ScaleMail(Shape m)
        {
            // Profile in body coordinates, outside the tufted shoulder.
            // Each overlapping plate leaves the lower leg and neck free.
            var profile=new Vector4[]{
                new(-.827f,.93f,.157f,.244f),new(-.672f,.937f,.332f,.352f),
                new(-.407f,.955f,.403f,.411f),new(-.152f,.949f,.423f,.441f),
                new(.127f,.983f,.448f,.499f),new(.321f,1.018f,.429f,.51f),
                new(.483f,1.086f,.308f,.417f)
            };
            for(int j=0;j<8;j++)
            {
                Vector3 Lamella(float u,float t)
                {
                    float a=(u-.5f)*3.889f;
                    var b=Shape.Profile(profile,(j+.907f*t)/7.91f);
                    float rib=.039f*t+.013f*Cos(a*7)+.046f*Pow(Cos(4*a),6);
                    float rear=.092f*Abs(Sin(a))-.051f*Cos(5*a)-.072f*(1-t);
                    return new((b.z+rib)*Sin(a),b.y+(b.w+rib)*Cos(a),b.x+rear);
                }
                Color Plate(float u,float t)
                {
                    float a=(u-.5f)*3.889f;
                    var enamel=Color.Lerp(Basalt,RockGlass,.086f+.327f*Abs(Sin(4*a)));
                    if(t<.137f)enamel=j%3==1?Nickel:Bronze;
                    return Tone(enamel,.69f+.25f*Cos(a*11)+.29f*Cos(a*4));
                }
                m.Surface(69,11,false,Lamella,Basalt,attributes:Plate);
                m.Seam(u=>Lamella(u,0),57,.016f,j==6?WhiteGold:Nickel,7);
                m.Seam(u=>Lamella(u,1),57,.012f,Basalt);
                for(int edge=0;edge<=1;edge++)
                {
                    m.Seam(t=>Lamella(edge,t),11,.014f,Bronze);
                    m.Gem(Lamella(edge,.43f),.039f,j%3==0?Cyan:Rime);
                    float s=edge==0?-1:1;
                    for(int k=0;k<3;k++)
                    {
                        float a=.087f+.162f*k;
                        Vector3 Vein(float t)
                        {
                            float u=.5f+s*(a+.022f*Sin(9*t+j+k)+.009f*Cos(23*t+j));
                            return Lamella(u,t)+new Vector3(s*a,.511f-a,0)*.024f;
                        }
                        m.Seam(Vein,13,k==1?.007f:.004f,k==1?Aurora:Rime,5);
                        var p=Vein(.57f);
                        var q=Lamella(.5f+s*(a+.055f),.88f);
                        m.Curve(p,(p+q)*.5f-F*.039f,q,.004f,.001f,Cyan,7,4);
                    }
                }
                var stem=Lamella(.5f,.391f);
                Crystal(m,stem-U*.073f,new(.012f*Sin(j),.193f+.09f*Sin(j*.86f),-.184f),
                    .069f,j*41);
            }
        }

        static void String(Shape m,Vector3 heel,Vector3 pin,float radius,int index)
        {
            var axis=(pin-heel).normalized;
            var side=Vector3.Cross(axis,F).normalized;
            var normal=Vector3.Cross(axis,side);
            var tint=index%3==0?Cyan:index%3==1?Pale:Aurora;
            // Ease both ends to exactly zero displacement at their pins.
            m.Surface(5,18,true,(u,t)=>Vector3.Lerp(heel,pin,t)+
                (side*Cos(Tau*u)+normal*Sin(Tau*u))*radius,tint,
                attributes:(u,t)=>Loose(tint,.006f*Sin(t*PI)*Sin(t*PI)));
            m.Ball(pin,Vector3.one*.027f,WhiteGold,9);
            m.Ball(heel,Vector3.one*.026f,Nickel,8);
            m.Spindle(heel-axis*.041f,heel+axis*.049f,.016f,.018f,Bronze,8);
            m.Spindle(pin-axis*.041f,pin+axis*.061f,.017f,.019f,Bronze,8);
            if(index%3==0)m.Gem(Vector3.Lerp(heel,pin,.284f+.61f*Noise(index)),.029f,Aurora);
        }

        static void Lyre(Shape m,int s)
        {
            // Span the ribs with a flying soundboard. The top bends away
            // from the curled horns and the lowest string returns to the hip.
            Vector3 Top(float t)=>new(s*(.363f+.984f*t+.043f*Sin(PI*t)),
                1.493f+.736f*Sin(t*PI*.537f)-.161f*Sin(t*Tau),.083f-.666f*t);
            Vector3 Low(float t)=>new(s*(.361f+.681f*t+.028f*Sin(PI*t)),
                1.086f+.186f*t-.143f*Sin(t*PI),.19f-.654f*t);
            m.Seam(Top,37,.078f,Basalt,11);
            m.Seam(t=>Top(t)+U*.073f,31,.032f,Nickel,7);
            m.Seam(t=>Top(t)-U*.052f+F*.044f,31,.017f,Bronze,7);
            m.Seam(t=>Top(t)+R*.072f*s,31,.012f,Cyan);
            m.Seam(Low,33,.096f,Basalt,10);
            m.Seam(t=>Low(t)+R*.091f*s,29,.023f,Nickel,8);
            m.Seam(t=>Low(t)+R*.087f*s-U*.048f,29,.009f,Aurora);
            m.Curve(Low(0),Low(0)-R*(.083f*s)+U*.156f,Top(0),.137f,.092f,RockGlass,19,12);
            m.Curve(Low(1),Low(1)+new Vector3(.317f*s,.171f,-.246f),Top(1),.119f,.064f,Nickel,24,9);
            m.Curve(Low(.943f),new Vector3(.712f*s,1.114f,-.621f),new(.19f*s,.893f,-.612f),
                .112f,.151f,Basalt,15,9);
            for(int k=0;k<13;k++)
            {
                float t=(k+1)/14f;
                String(m,Low(t)+U*.076f,Top(t)-U*.06f,k%3==0?.009f:.005f,k);
                if(k%3!=1)
                {
                    var p=Top(t)+U*.009f;
                    var tip=new Vector3(.073f*s,.15f+.193f*Noise(k+s),-.137f-.154f*t);
                    Crystal(m,p,tip,.061f+.029f*Noise(k*37),k*18+s);
                }
            }
            // A ragged ice sail against the end bow stops short of the
            // luminous strings, preserving their silhouette from the front.
            for(int k=0;k<5;k++)
            {
                float t=k/5f;
                var start=Vector3.Lerp(Low(1),Top(1),.087f+t*.85f);
                var tail=start+new Vector3(.119f*s,.119f+.19f*t,-.596f-.301f*Noise(3*k+s));
                var bend=Vector3.Lerp(start,tail,.56f)+U*(.119f-.16f*t);
                var q=Vector3.Lerp(Low(1),Top(1),.248f+t*.865f);
                m.Ribbon(start,bend,tail,q,Tone(RockGlass,.751f+.31f*k));
                m.Curve(start,bend,tail,.041f,.002f,Rime,13,7);
                m.Spindle(q,tail,.022f,.003f,Nickel);
                m.Spindle(start,q,.026f,.019f,Bronze);
            }
            Crystal(m,Low(1),new(.261f*s,-.18f,-.271f),.131f,s*21);
            Crystal(m,Top(1),new(.207f*s,.156f,-.337f),.091f,s*37);
        }

        static void Harp(Shape m)
        {
            ScaleMail(m);
            foreach(int sign in new[]{-1,1})
            {
                Lyre(m,sign);
                var start=new Vector3(.388f*sign,1.146f,.223f);
                var sternum=new Vector3(0,.776f,.569f);
                m.Curve(start,new(.452f*sign,.812f,.557f),sternum,.094f,.074f,RockGlass,21,11);
                m.Curve(start,new(.483f*sign,.878f,.632f),sternum+F*.079f,.024f,.013f,Nickel,21);
                for(int j=0;j<5;j++)
                {
                    var p=Vector3.Lerp(start,sternum,j/5f);
                    p+=F*(.096f+.062f*Sin(j*PI*.25f));
                    Crystal(m,p,new(.153f*sign,-.183f,-.076f),.076f,j*11+sign);
                }
            }
            var clasp=new Vector3(0,.844f,.59f);
            m.Ball(clasp,new(.124f,.149f,.071f),Bronze,16);
            m.Gem(clasp+F*.071f,.103f,Cyan);
        }
    }
}
