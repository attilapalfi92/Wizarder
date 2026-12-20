using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    static partial class Vestment
    {
        static readonly Color Lapis=new(.052f,.122f,.453f,.717f),
            Jade=new(.054f,.432f,.458f,.796f),Gilt=new(.897f,.493f,.107f,.903f),
            Night=new(.021f,.035f,.084f,.652f),Water=new(1.68f,5.92f,6.87f,.8f);

        static void Bill(Shape m)
        {
            // A long hollow upper bill fits over the three closing valves.
            // The narrower lower half leaves a fine black slit in profile.
            var section=new Vector4[]{
                new(.236f,.117f,.38f,.298f),new(.459f,.166f,.346f,.281f),
                new(.656f,.144f,.252f,.194f),new(.818f,.132f,.169f,.136f),
                new(1.068f,.086f,.106f,.094f),new(1.312f,-.042f,.077f,.073f),
                new(1.51f,-.21f,.054f,.051f),new(1.652f,-.396f,.009f,.013f)
            };
            Vector3 Hull(float a,float t)
            {
                var p=Shape.Profile(section,t);
                float lateral=p.z*Sin(a);
                return new(lateral,p.y+p.w*(Cos(a)+.119f*Cos(a*3)),p.x);
            }
            Color Colour(float u,float t)
            {
                float profile=Abs(2*u-1);
                var tone=Color.Lerp(Gilt,Ink,SmoothStep(0,1,(t-.653f)*4.18f));
                if(profile<.432f)tone=Tone(tone,.55f);
                if(t<.264f)tone=Lapis;
                if(Abs(t-.28f)<.036f || Abs(t-.604f)<.017f)tone=WhiteGold;
                return Tone(tone,.894f+.157f*Cos(19*Tau*u+3*t));
            }
            m.Surface(43,61,true,(u,t)=>Hull(u*Tau,t),Gilt,attributes:Colour);
            m.Seam(t=>Hull(0,t*.963f)+U*.005f,53,.012f,WhiteGold,8);
            foreach(int sign in new[]{-1,1})
            {
                m.Seam(t=>Hull(1.561f*sign,t*.924f),43,.012f,Ink,7);
                m.Seam(t=>Hull(.476f*sign,t*.844f),36,.007f,Bronze);
                var eye=Hull(.94f*sign,.338f);
                m.Ball(eye,new(.019f,.023f,.083f),Ink,16,Quaternion.Euler(17,-21*sign,27*sign));
                var root=Hull(1.87f*sign,.303f);
                var throat=Hull(2.71f*sign,.631f);
                m.Curve(root,root-U*.147f+F*.15f,throat,.023f,.011f,Bronze,21);
            }
            m.Seam(u=>Hull(Tau*u,.263f),42,.014f,Gilt,7);
        }

        static void EyeMask(Shape m,int s)
        {
            // The rims are sloped so the glass pupil catches light from
            // the front of the figure and remains legible in profile.
            var center=new Vector3(.274f*s,.287f,.51f);
            var axis=new Vector3(.66f*s,.08f,.75f).normalized;
            var side=new Vector3(axis.z*s,0,-axis.x*s);
            Vector3 Socket(float u,float size=1)
            {
                return center+side*(.154f*size*Cos(u*Tau))+
                    U*(.089f*size*Sin(u*Tau)+.051f*Cos(u*Tau));
            }
            var tilt=Quaternion.LookRotation(axis,U);
            m.Ball(center-axis*.027f,new(.183f,.127f,.08f),Night,26,tilt);
            m.Seam(t=>Socket(t)+axis*.034f,33,.022f,Gilt,8);
            m.Seam(t=>Socket(t,.824f)+axis*.047f,31,.007f,WhiteGold);
            m.Ball(center+axis*.047f,new(.069f,.065f,.046f),Water,23,tilt);
            m.Ball(center+axis*.091f,new(.015f,.048f,.011f),Ink,15,tilt);
            m.Ball(center+axis*.098f+U*.027f,new(.009f,.013f,.01f),Pale,9);
            var wing=Socket(0)+axis*.019f;
            m.Curve(wing,wing+side*.297f+U*.08f,wing+side*.316f+U*.213f,
                .043f,.002f,WhiteGold,18,9);
            m.Curve(Socket(.49f),center+U*.273f,wing+side*.14f+U*.068f,.037f,.013f,Bronze,17);
            for(int j=0;j<3;j++)
            {
                var start=Socket(.7f+.12f*j)+axis*.028f;
                var tip=start-U*(.179f-.047f*j)+side*(.07f+.029f*j);
                m.Curve(start,tip-U*.079f,tip+side*.137f,.021f,.004f,Jade,17);
                m.Gem(tip+side*.11f,.024f,Gilt);
            }
        }

        // Each blue vane is a dished feather, divided lengthwise by a
        // raised spine and edged by a fine metal rim. A second, smaller
        // tier of shoulder feathers stands proud of the main crown.
        static void Feather(Shape m,int sign,int index,bool upper)
        {
            float t=index/(upper?8f:5f);
            float a=Lerp(-.513f,1.041f,t);
            float length=(upper?1.141f:.776f)*(.917f+.231f*Sin(t*PI)+.041f*Sin(index*7));
            float w=(upper?.136f:.09f)*(1-.198f*t);
            var root=new Vector3(.264f*sign,.131f,.064f+(upper?0:.18f));
            var radial=new Vector3(sign*Cos(a),Sin(a),-.271f+.216f*Sin(a));
            var transverse=new Vector3(-sign*Sin(a),Cos(a),.039f);
            Vector3 Vane(float u,float f)
            {
                float notch=1-.124f*Pow(Abs(Sin(52*f+index)),11)*Pow(Abs(u),4);
                float breadth=w*Pow(Max(.0001f,Sin(f*PI)),.53f)*(.581f+.92f*f)*notch;
                var edge=transverse*(u*breadth);
                edge+=U*(length*.164f*f*f)+F*(.047f*(1-u*u)*Sin(f*PI)+.153f*Sin(f*PI));
                return root+radial*f*length+edge;
            }
            var outer=index%3==0?Jade:Lapis;
            Color Inkstone(float u,float f)
            {
                float border=Abs(u-.5f)*2;
                float stripe=f-.184f*border;
                var tint=Color.Lerp(Night,outer,SmoothStep(0,1,f*1.68f));
                if(Abs(stripe-.46f)<.023f || Abs(stripe-.531f)<.017f)tint=Gilt;
                return Tone(tint,.751f+.266f*Sin(PI*u)+.116f*Cos(73*stripe));
            }
            m.Surface(13,28,false,(u,f)=>Vane(2*u-1,f),outer,attributes:Inkstone);
            m.Seam(f=>Vane(0,f)+F*.004f,23,.012f,Gilt,6);
            m.Seam(f=>Vane(1,f),21,.006f,WhiteGold);
            if(upper)
            {
                var boss=Vane(0,.727f)+F*.013f;
                m.Ball(boss,new(.043f,.041f,.024f),Bronze,11);
                m.Gem(boss+F*.013f,.033f,index%2==0?Water:Pale);
                Drop(m,Vane(0,.973f),Vane(0,1)+radial*.12f,.027f,WhiteGold);
            }
        }

        static void Zodiac(Shape m)
        {
            var center=new Vector3(0,.926f,.422f);
            m.Ball(center,new(.413f,.424f,.076f),Night,32);
            foreach(float radius in new[]{.422f,.368f,.257f,.164f})
                m.Seam(t=>center+Dial(t)*radius+F*(.089f-.072f*radius),
                    47,radius>.4f?.032f:.013f,Gilt,8);
            for(int j=0;j<21;j++)
            {
                float u=j/21f;
                var radial=Dial(u);
                var tooth=center+radial*.423f+F*.049f;
                var point=tooth+radial*(j==0?.331f:j%2==0?.144f:.079f);
                Drop(m,tooth-radial*.046f,point,.033f,WhiteGold);
                m.Gem(center+radial*.314f+F*.083f,.033f,j%3==0?Water:Jade);
                m.Curve(center+radial*.13f+F*.111f,center+Dial(u+.07f)*.224f+F*.132f,
                    center+Dial(u+.06f)*.25f+F*.069f,.017f,.003f,Bronze,9);
            }
            m.Ball(center+F*.081f,new(.124f,.124f,.08f),Water,24);
            m.Gem(center+F*.154f,.088f,Night);
            m.Ball(new(0,.489f,.342f),new(.151f,.231f,.116f),Lapis,18);
        }

        static void Oracle(Shape m)
        {
            Bill(m);
            Zodiac(m);
            m.Ball(new(0,.114f,.181f),new(.474f,.399f,.41f),Lapis,32);
            foreach(int sign in new[]{-1,1})
            {
                for(int k=0;k<9;k++)Feather(m,sign,k,true);
                for(int k=0;k<6;k++)Feather(m,sign,k,false);
                EyeMask(m,sign);
                var throat=new Vector3(.336f*sign,.031f,.412f);
                m.Ball(throat,new(.131f,.146f,.123f),Gilt,19);
                m.Gem(throat+F*.103f,.094f,Jade);
                for(int k=0;k<5;k++)
                {
                    float u=k/4f;
                    var at=throat+new Vector3(.087f*sign*(2*u-1),-.078f,-.092f*u);
                    var tip=at+new Vector3(sign*.223f*u,-.339f-.231f*Sin(u*PI),-.204f);
                    var bend=Vector3.Lerp(at,tip,.72f)+F*.123f;
                    m.Curve(at,bend,tip,.021f,.013f,k%2==0?Gilt:Jade,21,6,.041f);
                    Drop(m,tip+U*.033f,tip-U*.137f,.048f,Loose(k%2==0?Jade:Gilt,.041f));
                }
            }
        }
    }
}
