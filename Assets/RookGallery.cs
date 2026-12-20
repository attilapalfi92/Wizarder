using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class Rookery
{
    internal const string Flight="Aviary passage",SideRail="Rook balustrade",Foot="Aviary footing",
        Ramp="Messenger stair",Mews="Cotes of the west wing",Scale="Pigeonhole cabinet";
    internal sealed partial class Works
    {
        // The first pairs of columns disappear into the uphill approach.
        // Space the last pair wide enough to enter from the north below.
        internal void Gallery()
        {
            Bay(48,54);
            Bay(54,60);
            Bay(60,68);
            Bay(75,80);
            Stairs();
            LoftWall(P(56,-42),8,4.7f);
            LoftWall(P(63.9f,-42),7.75f,5.91f);
            for(int i=0;i<4;i++)Case(P(51+i*4.6f,-40.063f,Deck),i);
        }
        Part Footing(float x,float z,float top,float bottom)
        {
            float h=top-bottom;
            var post=new Masonry();
            if(h>1.77f)Pier(post,default,h,.47f);
            else post.Block(U*(h-.4f)*.5f,new(1.184f,h+.4f,1.184f),Basalt,.91f);
            return Place(post,Foot,P(x,z,bottom),4);
        }
        void Bay(float a,float b)
        {
            float x=(a+b)*.5f,length=b-a;
            var section=new Masonry();
            section.Block(U*-.234f,new(length,.465f,5.874f),Stone);
            for(int i=-1;i<=1;i+=2)
            {
                section.Block(U*-.365f+N*(i*2.785f),new(length,.194f,.51f),Smoke);
                section.Block(U*-.264f+N*(i*2.89f),new(length,.106f,.342f),Brass);
                section.Block(U*-.029f+N*(i*2.713f),new(length,.124f,.72f),Chalk);
                section.Block(U*.007f+N*(i*1.821f),new(length,.019f,.084f),Gold);
                section.Block(U*.007f+N*(i*1.657f),new(length,.019f,.019f),Brass);
            }
            var deck=Place(section,Flight,P(x,-38,Deck),4);
            var feet=new Part[4];
            for(int i=0;i<4;i++)
            {
                int side=i<2?-1:1;
                float foot=i%2==0?a+.51f:b-.51f;
                feet[i]=Footing(foot,-38+side*2.606f,Deck-.435f,
                    Min(Deck-.53f,Marches.Height(foot,-38+side*2.606f)));
            }
            props.buildings.CarryBetween(deck,3,feet);
            for(int side=-1;side<=1;side+=2)
            {
                var p=P(x,-38+side*2.72f,Deck);
                if(side==1 && a>=75)Wicket(deck,p);
                else if(side==1 || a>=75)Rail(deck,p,length,0);
            }
        }
        void Rail(Part deck,Vector3 at,float length,float fall)
        {
            var m=new Masonry();
            var half=(length*E-fall*U)*.5f;
            Band(m,-half+.117f*U,half+.117f*U,.214f*U,.392f*N,Chalk);
            Band(m,-half+1.136f*U,half+1.136f*U,.148f*U,.278f*N,Smoke);
            Band(m,-half+1.209f*U,half+1.209f*U,.074f*U,.305f*N,Gold);
            int n=Max(2,RoundToInt(length/1.385f));
            for(int j=0;j<=n;j++)
            {
                var origin=half*((2f*j/n-1)*(1-.259f/length));
                m.Block(origin+U*.634f,new(.254f,1.239f,.253f),Ashlar,.773f,8);
                m.Block(origin+U*1.294f,new(.274f,.121f,.274f),Brass,.86f,8);
                if(j==n)continue;
                var next=half*(2f/n*(1-.259f/length));
                var centre=origin+next*.5f+U*.62f;
                var high=centre+.398f*U;
                var low=centre-.398f*U;
                for(int k=-1;k<=1;k+=2)
                {
                    var wing=centre+k*next*.411f;
                    Rod(m,wing,high,.044f,.048f,Iron,5);
                    Rod(m,wing,low,.044f,.048f,Iron,5);
                }
                Ring(m,centre,E,U,.127f,.178f,.065f,Brass,10);
            }
            Place(m,SideRail,at,2,deck,Mat.Iron);
        }
        void Stairs()
        {
            // The central spine is a continuous worn ramp. The nosing
            // remains on both sides and still catches a glancing shot.
            var m=new Masonry();
            // End before the ten-metre combat circle. Otherwise the last
            // rail reaches into a safe gap in the Postmaster's volley.
            var end=RampRun*E-U*Rise;
            const float step=RampRun/32;
            Band(m,-.244f*U,end-.244f*U,.488f*U,5.661f*N,Smoke);
            for(int s=-1;s<=1;s+=2)
            {
                var line=N*(s*1.53f);
                Band(m,line,end+line,.028f*U,.084f*N,Gold);
                var outside=N*(s*2.3f);
                for(int i=0;i<32;i++)
                {
                    var tread=outside+end*(i/32f);
                    m.Block(tread+.5f*step*E-.105f*U,new(step,.211f,1.276f),i%2==0?Chalk:Ashlar);
                }
            }
            var top=P(80,-38,Deck);
            var ramp=Place(m,Ramp,top,4);
            var mounts=new Part[4];
            for(int i=0;i<4;i++)
            {
                int s=i%2==0?-1:1;
                float x=i<2?85:90;
                mounts[i]=Footing(x,-38+2.608f*s,Deck-(x-80)*Rise/RampRun-.329f,Base);
            }
            props.buildings.CarryBetween(ramp,2,mounts);
            for(int s=-1;s<=1;s+=2)Rail(ramp,top+end*.5f+N*(s*2.75f),RampRun,Rise);
        }

        void LoftWall(Vector3 p,float width,float height)
        {
            var m=new Masonry();
            m.Block(U*((height+Rise-.65f)*.5f),new(width,height+Rise+.65f,.83f),Brick);
            m.Block(U*(Rise-.1f),new(width,.24f,1.062f),Chalk);
            for(int j=-1;j<=1;j+=2)
            {
                var jamb=j*(width*.5f-.343f)*E;
                m.Block(jamb+U*((height+Rise)*.5f),new(.472f,height+Rise+.03f,1.192f),Ashlar);
            }
            int count=FloorToInt(width/.89f);
            for(int i=0;i<count;i++)
            for(int j=0;j<3;j++)
            {
                var hole=E*((i+.5f-count*.5f)*.827f)+U*(Rise+1.93f+j*.823f)+N*.443f;
                m.Block(hole,new(.329f,.477f,.071f),Ink);
                m.Block(hole-U*.303f,new(.459f,.089f,.494f),Chalk);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var sill=(height+Rise)*(U)+N*s*.968f;
                var peak=(height+Rise+1.636f)*U;
                Band(m,sill,peak,.119f*U,width*E,Slate);
                m.Block(sill-.013f*U,new(width,.133f,.203f),Verdigris);
            }
            m.Block((height+Rise+1.647f)*U,new(width,.138f,.163f),Gold);
            Place(m,Mews,p,4);
        }

        void Case(Vector3 at,int seed)
        {
            var m=new Masonry();
            m.Block(.79f*U-.291f*N,new(2.772f,1.58f,.09f),Ink);
            for(int i=0;i<5;i++)
                m.Block(U*(i*.359f+.11f),new(2.968f,.087f,.633f),Elm);
            for(int i=-3;i<=3;i++)
                m.Block(i*.464f*E+.792f*U,new(.062f,1.584f,.631f),Oak);
            m.Block(1.636f*U,new(3.04f,.133f,.734f),Brass,.944f);
            for(int j=0;j<4;j++)
            for(int i=0;i<6;i++)
            {
                int k=i+7*j+seed*3;
                if(k%4==1)continue;
                var p=U*(j*.359f+.276f)+(i-2.5f)*.464f*E;
                if(k%3==0)
                {
                    Rod(m,p-.224f*N,p+.404f*N,.11f,.102f,Paper,8);
                    Rod(m,p+.293f*N,p+.371f*N,.113f,.114f,Wax,8);
                }
                else
                {
                    m.Block(p,new(.388f,.276f,.655f),Oak);
                    m.Block(p+.338f*N,new(.207f,.113f,.022f),Brass);
                    m.Block(p+.356f*N,new(.176f,.084f,.021f),Paper);
                    Rod(m,p+.377f*N-.066f*U,p+.411f*N-.066f*U,.036f,.05f,Iron,6);
                }
            }
            float x=at.x<54?51:at.x<60?57:64;
            var deck=props.buildings.Find(Flight,P(x,-38,Deck));
            Place(m,Scale,at,2,deck,Mat.Wood);
        }
    }
}
