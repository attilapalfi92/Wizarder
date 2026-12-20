using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;

internal static partial class HeartwoodBarrow
{
    const string ChamberWall="Mortuary niches",Cap="Mortuary capstone",AshUrn="Ash urn",
        Pillar="Long hall pillar",Crossing="Light well",Hill="Grass barrow";
    sealed partial class Builder
    {
        // Three bands identify the dead. The dead face one another across
        // the passage. Each urn rests on a particular ledge and falls with it.
        void Urn(Vector3 position,Part support,float yaw,int index)
        {
            var m=new Masonry();var lights=new LanternGlass();
            void Bowl(float y,float height,float bottom,float top,Color c)=>
                m.Block(U*(y+height*.5f),new(2*bottom,height,2*bottom),c,top/bottom,10);
            Bowl(0,.153f,.313f,.33f,DarkGold);
            Bowl(.13f,.273f,.219f,.424f,Oxide);
            Bowl(.396f,.387f,.424f,.491f,Shale);
            Bowl(.762f,.29f,.491f,.236f,Oxide);
            Bowl(1.043f,.181f,.233f,.264f,Brass);
            for(int j=0;j<3;j++)Bowl(.507f+.143f*j,.044f,.467f+.032f*j,.469f+.032f*j,
                j==index%3?Brass:DarkGold);
            for(int sign=-1;sign<=1;sign+=2)
                Hoop(m,X*(sign*.431f)+U*.876f,X,U,.237f,.044f,.119f,DarkGold,12);
            if(index%3==0)Flame(m,lights,U*1.31f,.55f,true);
            else
            {
                Bowl(1.18f,.124f,.279f,.183f,Limestone);
                Bowl(1.292f,.12f,.109f,.057f,Gold);
            }
            Place(m,AshUrn,position,1,support,lights:lights,yaw:yaw);
        }
        Part Niche(float x,int side,int index)
        {
            var m=new Masonry();var lights=new LanternGlass();
            var at=P(x,0,42+side*4.661f);
            var n=N*side;
            m.Block(-n*.928f+U*2.844f,new(5.91f,6.137f,1.819f),Shale);
            Menhir(m,-U*.394f,1.424f,5.917f,2.464f,Lichen,.938f,bevel:.041f);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var p=X*(2.46f*sign);
                Menhir(m,p+U*.81f,4.076f,1.093f,2.182f,Shale,.844f);
                m.Block(p+U*1.471f,new(1.142f,.096f,2.27f),Brass);
                m.Block(p+U*4.127f,new(1.141f,.174f,2.27f),DarkGold);
                Rod(m,p+n*.87f+U*4.113f,p+n*2.021f+U*5.811f,.277f,.58f,Limestone,7);
            }
            Hoop(m,n*.319f+U*2.903f,X,U,2.266f,.38f,1.361f,Limestone,14,0,PI);
            Hoop(m,n*.984f+U*2.903f,X,U,2.282f,.131f,.13f,Brass,14,0,PI);
            var seal=n*.411f+U*3.117f;
            Hoop(m,seal,X,U,.973f,.207f,.919f,DarkGold,17);
            Hoop(m,seal+n*.467f,X,U,.689f,.069f,.14f,Brass,15);
            for(int j=0;j<3;j++)
            {
                var stem=seal+n*.211f+X*((j-1)*.34f);
                Rod(m,stem-U*.818f,stem+U*.821f,.038f,.036f,DarkGold);
                Rod(m,stem-U*.303f,stem+U*.314f,.063f,.094f,j==index%3?Wisp:Brass);
            }
            m.Block(U*5.283f,new(6,1.19f,2.577f),Lichen);
            var ledge=n*.514f+U*.977f;
            m.Block(ledge,new(4.612f,.182f,1.624f),Limestone);
            m.Block(ledge+n*.78f,new(4.413f,.103f,.119f),Brass);
            for(int j=0;j<3;j++)
                lights.Add(ledge+n*1.85f+X*Sin(j*4.42f+side)+U*(1.35f+j*1.166f),
                    .134f,Wisp*.75f,LanternGlass.Kind.Moth);
            float yaw=side==1?0:180;
            var wall=Place(m,ChamberWall,at,5,lights:lights);
            for(int j=-1;j<=1;j++)
                Urn(at+ledge+U*.091f+X*(j*1.24f),wall,yaw,index*2+j+1);
            return wall;
        }
        void Bay(int bay)
        {
            float x=16.3f+bay*5.934f;
            var north=Niche(x,-1,bay);
            var south=Niche(x,1,bay+1);
            var m=new Masonry();
            // Broken skylights cast a patchwork of shade on the bier road.
            for(int side=-1;side<=1;side+=2)
            {
                var p=U*5.92f+N*(side*4.14f);
                m.Block(p,new(6.02f,.832f,4.327f),Shale);
                m.Block(p+U*.446f,new(5.933f,.373f,4.323f),Moss,.983f);
                if(bay!=2)
                {
                    var end=X*(side*2.17f);
                    m.Block(U*5.932f+end,new(1.65f,.814f,5.917f),Lichen);
                    m.Block(U*6.431f+end,new(1.734f,.22f,5.971f),Moss,.96f);
                }
                var beam=U*5.827f+X*(2.553f*side);
                Rod(m,beam+N*4.718f,beam-N*4.718f,.487f,.473f,Wood,8);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var q=beam+N*(sign*2.193f);
                    Rod(m,q,q+N*(sign*.244f),.524f,.566f,DarkGold,8);
                    Votive(m,q-U*.321f,1.412f,.56f,Oxide);
                }
            }
            var top=Place(m,Cap,P(x,0,42),5,north);
            south.above.Add(top);
        }

        Part Column(float x,float s,int index)
        {
            var m=new Masonry();
            var lamps=new LanternGlass();
            Menhir(m,-U*.417f,1.128f,2.791f,2.756f,Shale,.881f);
            Rod(m,U*.638f,U*6.239f,1.148f,.761f,Lichen,9);
            for(int j=0;j<6;j++)
            {
                float a=Tau*j/6;
                Rod(m,U*.67f+Rad(a)*1.055f,U*6.15f+Rad(a)*.72f,.111f,.089f,
                    j%2==0?Limestone:Shale,6);
            }
            Rod(m,U*5.311f,U*5.614f,.948f,1.143f,Brass,9);
            m.Block(U*6.122f,new(2.617f,.624f,2.672f),Shale,1.08f);
            m.Block(U*6.473f,new(3.216f,.196f,3.19f),Moss);
            float sign=x<41?1:-1;
            var bowl=X*(sign*1.477f)+U*2.35f;
            Rod(m,bowl-X*sign,bowl,.211f,.273f,Oxide);
            Flame(m,lamps,bowl+U*.23f,1.16f,index%2==0);
            return Place(m,Pillar,P(x,0,s),5,lights:lamps);
        }
        void CrossingBeam(int index)
        {
            float s=36.87f+index*5.683f;
            var left=Column(36.221f,s,index);
            var right=Column(46.032f,s,index);
            var m=new Masonry();var lamps=new LanternGlass();
            var crown=U*6.937f;
            m.Block(crown,new(12.43f,.961f,2.94f),Shale,.956f);
            m.Block(crown+U*.572f,new(12.291f,.283f,2.826f),Grass,.941f);
            for(int side=-1;side<=1;side+=2)
            {
                var p=X*(side*4.766f);
                Rod(m,p+U*5.861f,p*.54f+U*6.83f,.347f,.43f,Limestone);
                var ring=p*.571f+U*5.732f;
                Rod(m,ring+U*.539f,ring+U*.86f,.123f,.162f,DarkGold);
                Hoop(m,ring,X,U,.713f,.146f,.364f,Brass,13);
            }
            var centre=U*6.352f;
            Rod(m,centre,centre-U*1.622f,.059f,.057f,Cord,7);
            Hoop(m,centre-U*1.347f,X,U,.894f,.121f,.583f,DarkGold,14);
            var gem=centre-U*1.341f;
            Rod(m,gem-U*.481f,gem,.029f,.32f,Wisp);
            Rod(m,gem,gem+U*.471f,.32f,.032f,Wisp);
            lamps.Add(gem,2.423f,Wisp*.84f,LanternGlass.Kind.Halo);
            var beam=Place(m,Crossing,P(41.126f,0,s),4,left,lights:lamps);
            right.above.Add(beam);
        }

        // Faceted burial mounds. Buried lower courses stop the turf
        // floating over a spell crater and make solid banks for cover.
        void Bank(float x,float s,float length,float depth,float height,float yaw)
        {
            var m=new Masonry();
            for(int i=0;i<4;i++)
            {
                float k=1-i*.164f;
                float y=height*(i*.229f+.1f);
                var drift=X*(Sin(i*1.79f)*.47f)+N*(i*.16f);
                m.Block(drift+U*(y-height*.057f),new(length*k,height*.29f,depth*k),
                    i%2==0?Shale:Lichen,.903f,9);
                m.Block(drift+U*(y+.076f*height),new(length*k*.93f,height*.089f,depth*k*.944f),
                    i%2==0?Grass:Moss,.966f,9);
            }
            var cap=U*(height*.892f)+N*.43f;
            m.Block(cap,new(.468f*length,.197f*height,.399f*depth),Moss,.54f,9);
            for(int j=-1;j<=1;j++)
            {
                var rock=cap+X*(j*length*.117f);
                Menhir(m,rock,.974f+.703f*Cos(3.2f*j),1.138f,1.566f,Lichen,.68f,.146f*j,j*15);
            }
            Place(m,Hill,P(x,0,s),7,yaw:yaw);
        }

        internal void Mortuary()
        {
            for(int i=0;i<3;i++)Bay(i);
            // Leave the central bay completely open at the junction.
            CrossingBeam(0);CrossingBeam(2);
            for(int i=2;i<6;i++)Causeway(Routes[5][i],Routes[5][i+1],72+i);
            // A continuous break in either bank gives a flanking path.
            Bank(19,32,11.64f,8.7f,3.28f,-12);
            Bank(27.2f,33.2f,8.037f,7.942f,3.106f,12);
            Bank(25.6f,51.08f,12.98f,6.013f,3.237f,8);
            Bank(12.97f,50.04f,9.86f,6.173f,2.881f,0);
            Bank(-33,22,21.5f,10.1f,4.23f,62);
            Bank(-42,41,19.33f,10.4f,5.871f,104);
            Bank(-40,66,22.764f,11.735f,5.43f,63);
            Bank(-33.33f,86,14.33f,10.67f,3.18f,88);
            Bank(-25.71f,101,16,11.341f,3.994f,17);
            Bank(37.81f,10,17.343f,10.511f,4.89f,17);
            Bank(45.5f,69,13.239f,7.439f,3.739f,86);
            Bank(4.041f,106,12.887f,7.517f,3.719f,4);
        }
    }
}
