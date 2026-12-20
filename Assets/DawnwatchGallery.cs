using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Dawnwatch
{
    sealed partial class Theatre
    {
        partial void Crossing()
        {
            const float landing=BridgeLanding,bottom=BridgeToe,width=3.76f;
            var bearings=new Section[2];
            for(int i=0;i<2;i++)
            {
                int s=Both[i];
                var basePoint=N(s*8.27f,0,SpanAt);
                var m=new Masonry();
                foreach(int side in Both)
                {
                    var p=basePoint+Z*(1.19f*side);
                    Pillar(m,p,.719f,Upper-.71f,Grey);
                    m.Block(p+Y*(Upper-.89f),new(1.99f,.57f,1.87f),Ivory,.906f);
                }
                m.Block(basePoint+Y*4.74f,new(1.04f,9.41f,2.45f),Slate,.82f);
                var support=bearings[i]=Set(m,Bearing,4);
                var stairs=new Masonry();
                var halo=new LanternGlass();
                float run=(bottom-landing)/28;
                Vector3 At(float j)=>N(s*(bottom-j*run),Rim+j*Rim/28,SpanAt);
                for(int j=0;j<28;j++)
                {
                    var p=At(j+.5f);
                    stairs.Block(p-Y*.188f,new(run+.006f,.556f,width),j%4==0?Ivory:Grey);
                    var nosing=p+Y*.09f+X*(s*.092f);
                    StairRelief.Lip(stairs,nosing-Z*1.468f,nosing+Z*1.468f,
                        Y,j!=27,j%4==0?.143f:.071f);
                }
                foreach(int side in Both)
                {
                    var shift=Z*(side*1.681f);
                    var a=At(0)+shift;
                    var b=At(28)+shift;
                    Bar(stairs,a-Y*.553f,b-Y*.553f,.51f,.57f,Slate);
                    Bar(stairs,a+Y*1.04f,b+Y*1.04f,.178f,.268f,Bronze);
                    for(int j=0;j<=28;j+=4)
                    {
                        var p=At(j)+shift;
                        Round(stairs,p+Y*.577f,.109f,1.26f,Ivory,.72f);
                        Round(stairs,p+Y*1.09f,.159f,.181f,Gold);
                        if(j is 0 or 28)
                        {
                            var face=X*(j==0?s:-s);
                            StairRelief.Add(stairs,p+Y*.69f+face*.111f,face,Y,.806f,j==0);
                            Gem(stairs,halo,p+Y*1.38f,.162f,j==0?Amber:Opal,6);
                        }
                    }
                }
                var step=Set(stairs,"Orchestra steps",5,support,emit:halo);
                gallery[10+4*s].above.Add(step);
            }

            // The rear aisle runs underneath the arch. Even with the span
            // broken there is a second, independent crossing via the rim.
            var bridge=new Masonry();
            var centre=N(0,Upper,SpanAt);
            bridge.Block(centre-Y*.376f,new(2*landing,.752f,width),Ivory);
            var spring=N(0,4.55f,SpanAt);
            Arch(bridge,spring,X,7.79f,4.11f,.76f,3.23f,Slate,21);
            foreach(int s in Both)
            {
                var face=Z*(1.681f*s);
                Arch(bridge,spring+face,X,7.96f,4.28f,.171f,.24f,Gold,21);
                Arch(bridge,spring+face,X,8.23f,4.54f,.187f,.31f,Ivory,21);
                bridge.Block(centre+face+Y*1.04f,new(17.91f,.17f,.249f),Bronze);
                for(int k=-7;k<=7;k++)
                {
                    var p=centre+face+X*(k*1.1125f);
                    Round(bridge,p+Y*.533f,.097f,1.1f,Grey,.81f);
                    Round(bridge,p+Y*.923f,.146f,.174f,Gold,.89f);
                }
            }
            for(int k=-7;k<=7;k++)
            {
                float x=k*.966f;
                float bottomY=4.55f+4.71f*Sqrt(1-x*x/(8.44f*8.44f));
                float height=9.39f-bottomY;
                if(height>.17f)bridge.Block(N(x,bottomY+height*.5f,SpanAt),new(.69f,height+.23f,1.35f),Grey);
            }
            var span=Set(bridge,Bridge,5,bearings[0]);
            bearings[1].above.Add(span);
        }

        partial void Shrine()
        {
            var basement=new Masonry();
            var align=N(0,Rim,75);
            basement.Block(align-Y*(Rim*.5f+.137f),new(6.33f,Rim+.237f,5.04f),Slate);
            basement.Block(align-Y*.213f,new(6.54f,.454f,5.24f),Ivory);
            var stone=Set(basement,"Chime vault",7);
            var chamber=new Masonry();
            var lamps=new LanternGlass();
            var frame=align+Z*2.39f;
            foreach(int side in Both)
            {
                var p=align+X*(2.73f*side);
                chamber.Block(p+Y*1.967f,new(.58f,4.13f,5),Grey);
                chamber.Block(frame+X*(2.186f*side)+Y*1.977f,new(1.25f,4.13f,.44f),Ivory);
                var pier=frame+X*(2.287f*side)+Z*.266f;
                Pillar(chamber,pier,.371f,4,Grey);
                Pinnacle(chamber,pier+Y*4,.356f,2.37f,Slate);
                Gem(chamber,lamps,pier+Y*2.15f+Z*.431f,.234f,Opal,5.1f);
            }
            chamber.Block(align+Y*1.94f-Z*2.37f,new(5.81f,4.11f,.452f),Slate);
            chamber.Block(frame+Y*3.61f,new(3.53f,.96f,.55f),Grey);
            chamber.Block(align+Y*4.19f,new(6.21f,.51f,5.87f),Ivory,.88f);
            for(int j=0;j<4;j++)
                chamber.Block(align+Y*(4.56f+.307f*j),new(5.97f-1.12f*j,.34f,5.36f),Slate,.813f);
            Arch(chamber,frame+Y*3.18f+Z*.335f,X,1.52f,1.26f,.28f,.37f,Bronze,14);
            var eye=frame+Y*3.89f+Z*.489f;
            Arch(chamber,eye,X,.449f,.449f,.108f,.184f,Gold,18,0,Tau);
            Gem(chamber,lamps,eye,.279f,Amber,4.86f);
            var room=Set(chamber,"Hidden carillon",5,stone,emit:lamps);
            var screen=new Masonry();
            screen.Block(frame+Y*1.51f,new(3.14f,3.21f,.146f),Night);
            for(int i=-6;i<=6;i++)
            {
                var p=frame+X*(i*.24f)+Z*.133f;
                var h=2.68f-.112f*Abs(i);
                Round(screen,p+Y*1.55f,.072f,3.17f,Bronze,.86f);
                Round(screen,p+Y*1.55f+Z*.043f,.024f,h,i%3==0?Opal:Gold,.71f,6);
            }
            foreach(float y in new[]{.32f,2.8f})
                screen.Block(frame+Y*y+Z*.184f,new(3.24f,.167f,.213f),Gold);
            var crest=frame+Y*1.45f+Z*.189f;
            Arch(screen,crest,X,.634f,.634f,.116f,.167f,Gold,20,0,Tau);
            for(int i=0;i<8;i++)
                screen.Rib(crest,crest+Dial(i*Tau/8)*.71f,.087f,.035f,Brass,6);
            Set(screen,SecretDoors[0],2,room,Fabric.Iron);
        }
    }
}
