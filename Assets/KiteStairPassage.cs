using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal static partial class KiteStair
{
    sealed partial class Perch
    {
        partial void Stair()
        {
            // The square landing turns through ninety degrees. The strip
            // of pale granite ends flush with the uppermost tread.
            var m=new Masonry();
            var at=Point(-146);
            float h=Depth(at);
            m.Block(Z-Y*(h+.29f)*.5f,new(7.29f,h-.29f,5.37f),Stone,1.046f);
            m.Block(Z-Y*.176f,new(8.012f,.352f,6.016f),Slate);
            m.Block(Z-Y*.046f,new(7.678f,.114f,5.636f),Chalk);
            m.Block(Z*3.75f+Y*.38f,new(8.073f,.81f,.391f),Stone,.81f);
            m.Block(Z*3.75f+Y*.81f,new(8.073f,.129f,.461f),Bronze,.91f);
            m.Block(X*3.68f+Z+Y*.38f,new(.397f,.81f,5.688f),Stone,.83f);
            Jewel(m,Z*.585f+Y*.011f,X*1.603f,Z*1.872f);
            Stitch(m,-X*3.737f+Z*3.06f+Y*.011f,X*3.612f+Z*3.06f+Y*.011f,.18f,.016f,Onyx);
            foreach(int d in Both)
            {
                var p=X*(2.276f*d)-Z*1.836f;
                m.Block(p+Y*.72f,new(.726f,1.49f,.726f),Slate);
                Round(m,p+Y*1.533f,.996f,.24f,Brass,.678f);
                StairRelief.Add(m,p+Z*.363f+Y*.966f,Z,Y,.72f,false);
                StairRelief.Add(m,p-X*.363f+Y*.966f,-X,Y,.72f,false);
                Feather(m,p+Y*1.604f,p+Y*3.046f+X*(d*.419f),.526f,Z,Bronze,Gold);
            }
            EastFace(Set(m,Seat,at,4),at);

            const int count=11;
            const float tread=4f/count,rise=2f/count;
            for(int f=0;f<4;f++)
            {
                var stairs=new Masonry();
                for(int j=0;j<count;j++)
                {
                    var p=-Z*((j+.5f)*tread)-Y*((j+1)*rise);
                    stairs.Block(p-Y*.173f,new(4.76f,.346f,tread+.003f),
                        (f*count+j)%5==0?Stone:Chalk);
                    var edge=p-Z*(tread*.35f);
                    StairRelief.Lip(stairs,edge-X*1.814f,edge+X*1.814f,Y,j%4!=0,.085f);
                }
                var run=-Z*4-Y*2;
                foreach(int d in Both)
                {
                    var p=X*(d*2.212f);
                    Bar(stairs,p-Y*.768f,p+run-Y*.768f,.428f,1.471f,Stone);
                    Bar(stairs,p+Y*.966f,p+run+Y*.966f,.172f,.194f,Bronze);
                    for(int i=0;i<4;i++)
                    {
                        var basePoint=p+run*((i+.5f)*.25f);
                        Round(stairs,basePoint+Y*.398f,.184f,1.208f,Slate,.757f,6);
                        Round(stairs,basePoint+Y*.764f,.233f,.087f,Gold);
                    }
                    if(f!=3)continue;
                    var post=p+run;
                    stairs.Block(post+Y*.699f,new(.849f,1.673f,.849f),Stone);
                    stairs.Block(post+Y*1.532f,new(.938f,.212f,.938f),Brass,.716f);
                    StairRelief.Add(stairs,post+Y*.839f-Z*.425f,-Z,Y,.81f,true);
                    StairRelief.Add(stairs,post+Y*.839f+X*.425f,X,Y,.81f,true);
                }
                // The ends meet the cut rock separately. A spell through
                // a flight opens a local gap without erasing the whole stair.
                Set(stairs,Flight,Point(-146,-f*2,-2-4*f),3);
            }
        }

        // Two joined folds and a split hem. Build the cloth as continuous
        // strips so the sky cannot show between ripples seen from below.
        static Masonry Pennant(int sign)
        {
            var banner=new Masonry();
            Vector3 P(float v,float w)
            {
                float drift=Sin(v*1.813f+.39f*w*sign)+.422f*Sin(v*3.714f+.28f*w);
                float lean=.026f*v*v+.162f*drift*Min(v,1);
                return new(lean,-v,w+.074f*Sin(v*2.31f)*sign);
            }
            Vector3[] Ring(float v,float a,float b)
            {
                var near=P(v,a);
                var far=P(v,b);
                var n=X*.026f;
                return new[]{near-n,near+n,far+n,far-n};
            }
            foreach(int d in Both)
            {
                var prior=Ring(0,0,d*.894f);
                for(int j=0;j<15;j++)
                {
                    float t=j/15f,u=(j+1)/15f;
                    float Tail(float p)=>3.24f*Min(1,p/.8f)+(1.076f+sign*d*.146f)*Max(0,p-.8f)*5;
                    float Slot(float p)=>.76f*Max(0,p-.8f)*5;
                    var next=Ring(Tail(u),d*Slot(u),d*(.894f-.077f*Slot(u)));
                    Solid(banner,prior,next,d==sign?Red:new Color(.241f,.044f,.032f));
                    prior=next;
                    float Edge(float p)=>d*(.781f-.018f*Slot(p));
                    Bar(banner,P(Tail(t),Edge(t)),P(Tail(u),Edge(u)),.062f,.084f,Brass,face:X);
                }
                for(int k=0;k<3;k++)
                {
                    float v=1.625f+k*.46f;
                    var root=P(v,0)-X*.068f;
                    var tip=P(v-.472f,d*(.643f-.065f*k))-X*.06f;
                    var bend=P(v-.132f,d*.34f)-X*.057f;
                    Bar(banner,root,bend,.143f,.113f,k==0?Gold:Brass,face:X);
                    Bar(banner,bend,tip,.143f,.113f,k==0?Gold:Brass,.156f,face:X);
                }
                Bar(banner,P(3.211f,0),P(3.211f,d*.794f),.097f,.137f,Bronze,face:X);
                Bar(banner,P(.171f,0),P(.171f,d*.794f),.087f,.114f,Brass,face:X);
            }
            var seal=P(.864f,0)-X*.041f;
            Bar(banner,seal+X*.076f,seal-X*.069f,.686f,.842f,Bronze,.934f);
            Bar(banner,seal-X*.047f,seal-X*.134f,.529f,.594f,Onyx,.933f);
            Bar(banner,seal-X*.113f,seal-X*.209f,.259f,.378f,Gold,.153f);
            return banner;
        }

        partial void Gate()
        {
            var m=new Masonry();
            var lights=new LanternGlass();
            var at=Point(-198);
            foreach(int sign in Both)
            {
                var p=Z*(3.534f*sign);
                Round(m,p+Y*.553f,1.44f,1.254f,Slate,.866f);
                Round(m,p+Y*1.149f,1.297f,.165f,Gold);
                Round(m,p+Y*3.483f,.981f,4.619f,Chalk,.682f);
                Round(m,p+Y*1.416f,1.125f,.228f,Bronze,.884f);
                Round(m,p+Y*4.766f,.951f,.188f,Bronze);
                Round(m,p+Y*4.944f,1.042f,.154f,Brass);
                foreach(int side in Both)
                {
                    var flute=p+Z*(.348f*side)-X*.312f;
                    Bar(m,flute+Y*1.449f,flute+Y*4.81f-Z*(.077f*side)+X*.061f,
                        .112f,.124f,Bronze,.794f);
                }
                StairRelief.Add(m,p+Y*2.098f-X*.467f,-X,Y,.831f,true);
                Round(m,p+Y*5.59f,.992f,.234f,Patina,1.142f);
                Round(m,p+Y*6.24f,.756f,1.13f,Bronze,.157f);
                Bar(m,p+Y*3.317f,p*.39f+Y*5.204f,.357f,.625f,Slate);
                var eye=p+Y*3.516f-X*.944f;
                Bar(m,p+Y*4.337f,eye+Y*.54f,.14f,.14f,Bronze);
                Lantern(m,eye,Sun,1.05f);
                lights.Add(eye-X*.306f,1.41f,new(1.37f,.606f,.138f),LanternGlass.Kind.Halo);
                for(int f=0;f<4;f++)
                    Feather(m,p+Y*5.449f-Z*(sign*.195f),
                        p+Y*(6.16f+f*.668f)+Z*(sign*(3.09f-f*.63f)),.873f,
                        -X,f%2==0?Bronze:Patina,Brass);
                m.Block(p+Y*5.584f+Z*(sign*1.688f),new(.168f,.168f,3.826f),Bronze);
            }
            m.Block(Y*5.42f,new(.885f,.545f,7.481f),Stone);
            m.Block(Y*5.803f,new(1.07f,.254f,8.188f),Brass);
            GateCrest(m);
            for(int j=-3;j<=3;j++)
                Feather(m,new(0,5.435f,j*.861f),new(0,4.18f+.25f*Abs(j),j*.874f),
                    .541f,-X,Patina,Gold);
            var head=Set(m,Lintel,at,4,piers[0],lamps:lights);
            foreach(int sign in Both)
            {
                var banner=Pennant(sign);
                var cloth=Set(banner,Pennon,at+Y*5.567f+Z*(sign*5.876f),1,head,Fabric.Wood);
                cloth.kgPerMetre=.94f;
            }
        }
    }
}
