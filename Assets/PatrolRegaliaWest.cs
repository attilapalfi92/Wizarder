using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    static partial class Vestment
    {
        static void Pannier(Shape m,int sign)
        {
            // A rounded hide case and a rolled winter cloak. Two straps
            // run over the roll and close in buckles on the outside face.
            var p=new Vector3(.481f*sign,1.041f,-.202f);
            var outside=R*sign;
            Vector3 Pack(float u,float t)
            {
                float x=Cos(Tau*u),z=Sin(Tau*u);
                float bulge=.95f+.121f*Sin(PI*t);
                return p+new Vector3(Sign(x)*Pow(Abs(x),.447f)*.119f*bulge,
                    .372f*t-.186f,Sign(z)*Pow(Abs(z),.447f)*.261f*bulge);
            }
            m.Surface(32,12,true,Pack,Leather,(u,t)=>.697f+.31f*Sin(t*PI)+.084f*Sin(Tau*u*11));
            m.Ball(p-U*.182f,new(.151f,.033f,.311f),Leather,17);
            m.Ball(p+U*.18f,new(.146f,.046f,.31f),Leather,19);
            foreach(float y in new[]{.019f,.931f})
                m.Seam(t=>Pack(t,y),32,.013f,Hasp);
            var roll=p+U*.294f;
            m.Spindle(roll-F*.312f,roll+F*.293f,.108f,.114f,Hemlock,17);
            m.Ball(roll+F*.298f,new(.108f,.112f,.026f),Moss,18);
            m.Ball(roll-F*.309f,new(.107f,.105f,.026f),Moss,18);
            m.Seam(t=>roll+F*.324f+Dial(t*3.77f)*(.094f*t),43,.008f,Hemlock);
            foreach(float z in new[]{-.178f,.178f})
            {
                var buckle=p+outside*.127f+F*z;
                m.Seam(t=>roll+Dial(t)*.117f+F*z,23,.021f,Leather,6);
                m.Curve(buckle-U*.184f-outside*.012f,buckle+outside*.022f,
                    buckle+U*.291f-outside*.011f,.021f,.024f,Leather,13,7);
                m.Seam(t=>buckle+U*.078f+new Vector3(.023f*sign,.042f*Cos(Tau*t),.039f*Sin(Tau*t)),
                    13,.009f,Hasp,5);
                m.Spindle(buckle+outside*.023f+U*.036f,buckle+outside*.032f+U*.085f,.008f,.005f,Bronze);
                m.Ball(buckle-U*.113f+outside*.018f,Vector3.one*.017f,Hasp,9);
            }
        }

        static void Courser(Shape m)
        {
            foreach(int sign in new[]{-1,1})
            {
                Vector3 Saddle(float u,float t)
                {
                    float a=t*1.976f;
                    float z=-.821f+u*1.27f;
                    float w=.291f+.171f*Sin(PI*u)+.057f*u+.021f*Sin(53*u);
                    float hem=(.171f+.079f*Cos(37*u)+.041f*Sin(17*u))*t*t;
                    float rise=.346f+.168f*u-.089f*Pow(u,7)-.053f*Pow(1-u,7);
                    return new(sign*(Sin(a)*w+.116f*t),
                        .967f+rise*Cos(a)-hem,z-.117f*t);
                }
                Cloth(m,Saddle,Hemlock,Twill,.053f,9,57,34);
                Tassels(m,Saddle,19,.053f,Moss);
                Pannier(m,sign);
                foreach(float u in new[]{.181f,.713f})
                {
                    m.Seam(t=>Saddle(u,.609f*t)+R*(.014f*sign)+U*.029f,19,.026f,Leather,7);
                    m.Gem(Saddle(u,.452f)+R*(.021f*sign)+U*.033f,.029f,Hasp);
                }
                // A bridle of overlapping oak leaves below the antlers.
                var root=new Vector3(.387f*sign,1.274f,.278f);
                var breast=new Vector3(0,.687f,.682f);
                Vector3 Garland(float t)=>Vector3.Lerp(root,breast,t)+
                    new Vector3(.184f*sign,0,.179f)*Sin(t*PI);
                m.Seam(Garland,23,.066f,Leather,8);
                for(int j=0;j<9;j++)
                {
                    float t=(j+.1f)/9;
                    var stem=Garland(t)+F*.031f;
                    var length=new Vector3(-.031f*sign,-.169f,.098f);
                    var axis=new Vector3(.077f*sign,.004f,-.019f);
                    Vector3 Leaf(float u,float f)
                    {
                        float w=Sin(PI*f)*(.873f-.16f*Cos(f*5*PI));
                        return stem+f*length+axis*((u*2-1)*w)+F*(.047f*Sin(PI*u)*w);
                    }
                    m.Surface(7,13,false,Leaf,j%3==1?Moss:Hemlock);
                    m.Seam(k=>Leaf(.5f,k),11,.006f,Twill);
                }
            }
            var coin=new Vector3(0,.697f,.764f);
            m.Ball(coin,new(.13f,.151f,.034f),Leather,15);
            m.Seam(t=>coin+Dial(t)*.116f+F*.031f,27,.014f,Hasp);
            m.Gem(coin+F*.054f,.072f,Twill);
        }

        static void Penitent(Shape m)
        {
            // The hood is open in front of the moving face. Broad scallops
            // sit above the shoulders, where the four arms separate.
            Vector3 Mantle(float u,float t)
            {
                float a=Lerp(.531f,Tau-.531f,u);
                float w=.217f+.309f*Sin(t*PI*.67f)+.019f*Sin(12*a);
                float h=1.932f-.581f*t-.077f*Cos(9*a)*t*t;
                return new(Sin(a)*w,h+.16f*t*Sin(a)*Sin(a),Cos(a)*(.27f+.089f*t)+.091f);
            }
            Cloth(m,Mantle,Pale,Bronze,.022f,14,76,23);
            Tassels(m,Mantle,28,.022f,Leather);
            foreach(float edge in new[]{0f,1})
                m.Seam(t=>Mantle(edge,t),23,.018f,Hasp,7);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 Fold(float u,float t)
                {
                    float delta=Pow(t,4)*(.087f*Sin(18*u)+.077f*Cos(9*u));
                    return new(side*(.411f+.041f*Sin(Tau*t)+.061f*u+.11f*t),
                        1.559f-1.122f*t+delta,.207f-.363f*u-.31f*t*t+.037f*Sin(15*u+3*t));
                }
                Cloth(m,Fold,Twill,Wine,.093f,6,29,26);
                Tassels(m,Fold,11,.093f,Wine);
                var boss=new Vector3(.419f*side,1.585f,.154f);
                m.Ball(boss,new(.132f,.118f,.062f),Bronze,17);
                m.Seam(t=>boss+Dial(t)*.098f+F*.061f,19,.013f,WhiteGold);
                m.Gem(boss+F*.058f,.083f,Wine);
            }
            // Three chains suspend the perforated incense bowl in front
            // of the prayer hands. Its fire sways with the perforations.
            const float sway=.041f;
            var pot=new Vector3(0,.951f,.627f);
            for(int k=-1;k<=1;k++)
            {
                // Take the middle chain from the folded palms. The side
                // chains hang from eyelets on the two bound mantle edges.
                Vector3 shoulder=k==0?new(0,1.411f,.395f):Mantle(k<0?1:0,.71f)+F*.014f;
                m.Seam(u=>shoulder+Dial(u)*.024f,13,.007f,Hasp);
                var rim=pot+new Vector3(.116f*k,.036f,.086f*(1-Abs(k)));
                var arc=Vector3.Lerp(shoulder,rim,.5f)+F*.132f;
                m.Curve(shoulder,arc,rim,.009f,.007f,Bronze,16,6,sway);
                for(int j=1;j<9;j++)
                {
                    float t=j*.107f;
                    var link=Vector3.Lerp(Vector3.Lerp(shoulder,arc,t),Vector3.Lerp(arc,rim,t),t);
                    m.Ball(link,Vector3.one*.014f,Loose(Hasp,sway*t*t),7);
                }
            }
            m.Ball(pot-U*.03f,new(.121f,.078f,.121f),Loose(Sun,sway),15);
            m.Ball(pot-U*.084f,new(.13f,.089f,.13f),Loose(Bronze,sway),17);
            for(int j=0;j<12;j++)
            {
                var d=Wheel(j/12f);
                m.Curve(pot+d*.114f-U*.094f,pot+d*.187f+U*.021f,
                    pot+U*.103f,.016f,.013f,Loose(Bronze,sway),10,6);
            }
            m.Seam(u=>pot+Wheel(u)*.148f,23,.018f,Loose(WhiteGold,sway));
            Drop(m,pot-U*.132f,pot-U*.309f,.051f,Loose(Hasp,sway));
        }
    }
}
