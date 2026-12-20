using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    static partial class Vestment
    {
        // The Weigher carries a working survey balance across his back.
        // A barrel of copper weights opposes a bowl of luminous water.
        // The scale, graduations and lengths match the pierced lock.
        static void Weigher(Shape m)
        {
            Color glazed=new(.023f,.356f,.329f,.828f),salt=new(.761f,.635f,.421f,.394f),
                scarlet=new(.591f,.067f,.017f,.58f),water=new(.598f,3.441f,3.17f,.746f),
                spark=new(5.231f,.488f,.079f,.875f),ash=new(.071f,.042f,.033f,.733f);
            // Carry the stout yoke on two converging leather stays.
            var pivot=new Vector3(0,3.317f,-.347f);
            var shoulder=new Vector3(0,2.046f,-.127f);
            m.Spindle(shoulder,pivot+U*.361f,.108f,.054f,Bronze,12);
            for(int k=0;k<3;k++)
                m.Seam(t=>pivot+F*(.043f*k)+Dial(t)*(.177f+.043f*k),31,.022f,k==1?glazed:WhiteGold,7);
            m.Ball(pivot+F*.09f,new(.129f,.129f,.078f),spark,16);
            Drop(m,pivot+U*.689f,pivot+U*.155f,.116f,WhiteGold);
            foreach(int side in new[]{-1,1})
            {
                var direction=R*side;
                var tilt=direction-U*(.117f*side);
                var tip=pivot+tilt*1.579f;
                var support=shoulder+direction*.328f;
                m.Spindle(support,pivot,.073f,.038f,glazed,8);
                m.Spindle(pivot,tip,.101f,.054f,scarlet,9);
                m.Seam(t=>Vector3.Lerp(pivot,tip,t)+.078f*U+.013f*F,18,.019f,WhiteGold);
                m.Curve(pivot+U*.191f,pivot+direction*.746f+U*.283f,tip,.023f,.013f,WhiteGold,24,7);
                for(int j=0;j<12;j++)
                {
                    float f=.183f+.069f*j;
                    var at=pivot+tilt*(f*1.579f)+F*(.093f-.036f*f);
                    m.Spindle(at+U*.05f,at-U*(j%3==0?.099f:.038f),.013f,.008f,WhiteGold,4);
                }
                m.Seam(t=>tip+Dial(t)*.118f,21,.026f,WhiteGold);
                m.Gem(tip+F*.024f,.061f,side<0?water:spark);
                // Chains project forward of the moving orrery vanes.
                var suspension=tip+F*.643f;
                m.Spindle(tip,suspension,.041f,.025f,Bronze,9);
                m.Ball(suspension,Vector3.one*.067f,WhiteGold,10);
                var pan=suspension-U*1.852f;
                for(int j=0;j<3;j++)
                {
                    var end=pan+Wheel(j/3f)*.349f;
                    m.Spindle(suspension,end,.011f,.008f,WhiteGold,5);
                    for(int k=0;k<6;k++)
                        m.Ball(Vector3.Lerp(suspension,end,k*.158f+.113f),Vector3.one*.021f,Bronze,7);
                }
                Vector3 Vessel(float u,float t)=>pan+Wheel(u)*(.084f+.272f*Sqrt(t))+
                    U*(.221f*(t-1)+.017f*Cos(u*Tau*12)*t*(1-t));
                m.Surface(48,11,true,Vessel,glazed,attributes:(u,t)=>
                    Tone(t>.88f || t<.21f?WhiteGold:glazed,.837f+.179f*Cos(u*12*Tau)));
                m.Seam(t=>Vessel(t,1),44,.027f,Bronze);
                m.Seam(t=>Vessel(t,.771f),36,.012f,WhiteGold);
                Drop(m,pan-U*.147f,pan-U*.446f,.057f,side<0?water:spark);
                if(side<0)
                {
                    m.Ball(pan-U*.024f,new(.344f,.063f,.344f),water,24);
                    for(int j=0;j<4;j++)
                    {
                        var stream=pan+Wheel(.117f*j+.112f)*.342f;
                        m.Curve(stream,stream+F*.142f,stream-.351f*U+.166f*F,.015f,.003f,water,13,5);
                    }
                }
                else
                {
                    for(int j=0;j<7;j++)
                    {
                        var baseAt=pan+Wheel(j/6f)*(j==6?0:.183f)-U*.116f;
                        float h=j==6?.442f:.214f+.143f*Noise(j);
                        m.Spindle(baseAt,baseAt+U*h,.089f,.054f,j%2==0?Bronze:WhiteGold,7);
                        m.Gem(baseAt+U*h,.048f,spark);
                    }
                }
                // Woven panels carry the angular numbers of the survey.
                Vector3 Robe(float u,float t)
                {
                    float fold=.041f*Sin(11*u+3*t)+.037f*Sin(4*t);
                    float x=.038f+u*(.269f+.077f*t)+.07f*t;
                    float y=1.832f-t*(1.51f+.139f*Cos(u*PI*2)+.062f*side);
                    float z=.381f-.286f*t*t+fold-.13f*u*u;
                    return new(side*x,y,z);
                }
                m.Surface(25,37,false,Robe,salt,flip:side>0,attributes:(u,t)=>
                    Loose(Tone(t>.857f || u>.89f?glazed:salt,.81f+.174f*Cos(u*22+5*t)),.108f*t*t));
                Braid(m,Robe,.11f,.158f,scarlet,.108f);
                Braid(m,Robe,.785f,.858f,Bronze,.108f);
                for(int j=0;j<7;j++)
                {
                    int k=j;
                    m.Surface(8,1,false,(u,v)=>Robe(.209f+u*(k%3==0?.53f:.32f),.143f+.098f*k+.022f*v)+F*.012f,
                        ash,attributes:(u,v)=>Loose(ash,.108f*Pow(.143f+.098f*k+.022f*v,2)));
                }
                for(int j=0;j<4;j++)
                {
                    var at=new Vector3(.368f*side,2.053f,.039f);
                    var outboard=at+direction*(.178f+.071f*j)+U*(.25f-.094f*j)+F*.026f;
                    m.Spindle(at-U*(j*.049f),outboard,.131f,.081f,j%2==0?glazed:WhiteGold,8);
                    Drop(m,outboard,outboard+direction*.176f+U*.18f,.054f,side<0?water:spark);
                }
            }
        }
    }
}
