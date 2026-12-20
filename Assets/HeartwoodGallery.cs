using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class HeartwoodBarrow
{
    const string Pier="Ashen ring pier",Deck="First circle walk",Steps="Stair of offerings";
    sealed partial class Builder
    {
        // Votive bands hang below the rim. The little brass terminals give
        // the lower path a rhythm of lights when viewed through the roots.
        static void Votive(Masonry m,Vector3 p,float length,float width,Color shade)
        {
            var finish=p-length*U;
            var centre=finish+U*(width*.31f);
            Rod(m,p-X*width*.58f,p+X*width*.58f,.069f,.069f,DarkGold);
            m.Block((p+centre)*.5f,new(width,length-width*.31f,.081f),shade,.796f);
            Rod(m,centre,finish-U*(width*.21f),width*.366f,.028f,DarkGold,5);
            var disc=finish+U*(width*.71f)+N*.062f;
            Hoop(m,disc,X,U,width*.27f,width*.069f,.06f,Gold,10);
            Rod(m,disc-U*width*.131f,disc+U*width*.131f,.064f,.051f,Honey);
        }

        Part Support(int i)
        {
            var m=new Masonry();
            Menhir(m,-U*.36f,.87f,2.644f,2.763f,Shale,.971f);
            Menhir(m,U*.39f,6.37f,2.047f,2.144f,i%3==0?Limestone:Lichen,.654f);
            Menhir(m,U*6.349f,1.15f,1.391f,1.469f,Shale,1.497f);
            m.Block(U*7.214f,new(2.61f,.394f,3.91f),Lichen,1.16f);
            m.Block(U*.631f,new(2.23f,.187f,2.37f),Limestone);
            // The same two-pronged silhouette repeats at the gate and
            // in the antlers of the stones around the burial ring.
            for(int sign=-1;sign<=1;sign+=2)
            {
                var knee=N*(sign*.831f)+4.279f*U;
                var head=N*(sign*1.971f)+6.861f*U;
                Rod(m,knee,head,.218f,.411f,Shale,7);
                Rod(m,head,U*7.417f+N*(sign*2.101f),.414f,.282f,Lichen,7);
                var eye=U*3.38f+N*(sign*.941f);
                Hoop(m,eye,X,U,.64f,.127f,.239f,DarkGold,14);
                Rod(m,eye-U*.43f,eye+U*.43f,.069f,.076f,Brass);
                Rod(m,head,U*7.288f+X*1.31f+N*(sign*1.961f),.152f,.093f,DarkGold);
                Rod(m,head,U*7.288f-X*1.31f+N*(sign*1.961f),.152f,.093f,DarkGold);
            }
            return Place(m,Pier,Ring(i,0),6,yaw:i*22.5f);
        }

        Part Slab(int i,Part start,Part end)
        {
            var m=new Masonry();
            var lamps=new LanternGlass();
            const float edge=PI/16;
            // Work in a short local frame. Each ring section can be cut,
            // crumbled or carried away independently of its neighbours.
            void Stone(float h,float r,float width,float thick,Color c,int count=2)=>
                Hoop(m,-16*N+U*h,N,X,r,width,thick,c,count,-edge,edge*2);
            Stone(-.413f,18.24f,4.47f,.442f,Shale);
            Stone(-.119f,18.374f,4.748f,.238f,i%5==0?Limestone:Lichen);
            Stone(-.501f,18.259f,.086f,.088f,Brass);
            Stone(-.501f,13.832f,.128f,.088f,Gold);
            Stone(.001f,14.394f,.073f,.011f,Oxide);
            Stone(.001f,17.664f,.073f,.011f,DarkGold);
            // Leave the north and south approaches clear at the stair lips.
            bool open=i==0 || i==7 || i==8 || i==15;
            for(int side=-1;side<=1;side+=2)
            {
                if(side>0 && open)continue;
                float r=16+side*2.177f;
                Vector3 Point(float t)=>(N*Cos(t)+X*Sin(t))*r-N*16;
                Vector3 last=default;
                for(int j=0;j<=4;j++)
                {
                    var p=Point((j-2)*.5f*edge);
                    float height=j==0?1.417f:1.139f;
                    if(j<4)
                    {
                        Rod(m,p-U*.121f,p+U*height,j==0?.207f:.112f,.091f,
                            j==0?Lichen:DarkGold,6);
                        Rod(m,p+U*.921f,p+U*1.106f,.142f,.178f,Brass,7);
                    }
                    var top=p+U*1.026f;
                    if(j>0 && (j!=2 || i%6!=2))
                    {
                        Rod(m,last,top,.075f,.075f,DarkGold);
                        var low=(last+top)*.5f-U*.66f;
                        Rod(m,last,low,.054f,.043f,Brass,5);
                        Rod(m,low,top,.043f,.053f,Brass,5);
                    }
                    last=top;
                }
                if((i+side)%3==0)
                    Flame(m,lamps,Point(-edge)+U*1.631f,.896f,true);
            }
            if(!open && i%2!=0)
                Votive(m,N*2.388f-U*.41f,2.538f,.91f,Oxide);
            var at=Ash+U*Gallery+Rad((i+.5f)*PI/8)*16;
            var slab=Place(m,Deck,at,4,start??end,lights:lamps,yaw:(i+.5f)*22.5f);
            if(start!=null && end!=null)end.above.Add(slab);
            return slab;
        }

        Part TimberSpan(Part first,Part last)
        {
            var m=new Masonry();
            const float half=6.169f;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var q=X*(sign*2.142f);
                m.Block(q-U*.432f,new(.49f,.381f,half*2+.29f),Bark);
                Rod(m,q-N*half+U*.881f,q+N*half+U*.881f,.109f,.112f,DarkGold);
                for(int j=-3;j<=3;j++)
                {
                    var foot=q+N*(half*j/3);
                    Rod(m,foot-U*.412f,foot+U*1.117f,.134f,.153f,Wood);
                    Rod(m,foot+U*.787f,foot+U*1.078f,.168f,.205f,Brass);
                }
            }
            // A whole plank lies beneath the central watch post.
            const int boards=27;
            for(int i=0;i<boards;i++)
            {
                var p=N*((2*i+1)/(float)boards-1)*half;
                m.Block(p-U*.158f,new(4.91f,.316f,2*half/boards-.009f),i%4==0?Pale:Wood);
                for(int sign=-1;sign<=1;sign+=2)
                    m.Block(p+X*(1.71f*sign),new(.117f,.017f,.397f),i%3==0?Gold:DarkGold);
            }
            var bridge=Place(m,Bridge,(Ring(11)+Ring(13))*.5f,4,first,Mat.Wood);
            last.above.Add(bridge);
            return bridge;
        }

        void Flight(int sign,Part head)
        {
            const int count=40;
            float run=.5f,rise=Gallery/count;
            var m=new Masonry();
            var lamps=new LanternGlass();
            Vector3 along=-N*sign;
            Vector3 Tread(int j)=>j*(along*run+U*rise);
            for(int j=0;j<count;j++)
            {
                var p=Tread(j)+along*run*.5f;
                m.Block(p+U*(rise-.473f),new(4.81f,.946f,run+.008f),j%4==0?Limestone:Lichen);
                if(j%5==0 || j==count-1)
                {
                    var q=Tread(j)+along*.113f+U*rise;
                    StairRelief.Lip(m,q-X*2.118f,q+X*2.118f,U,j<count/2);
                }
            }
            // Top landing overlaps the outer rim with a flush joint.
            m.Block(Tread(count)+along*.831f-U*.363f,new(4.812f,.726f,1.667f),Lichen);
            for(int side=-1;side<=1;side+=2)
            {
                var foot=X*(side*2.374f);
                var end=foot+Tread(count);
                Rod(m,foot-U*.493f,end-U*.493f,.479f,.479f,Shale,8);
                for(int i=0;i<=4;i++)
                {
                    var a=foot+Tread(10*i);
                    Menhir(m,a-U*.431f,1.89f,.927f,.913f,Lichen,.828f);
                    if(i==0 || i==4)
                    {
                        var face=i==0?-along:along;
                        StairRelief.Add(m,a+U*.841f+face*.415f,face,U,1.087f,i==0);
                        Flame(m,lamps,a+U*1.67f,.88f,i!=0);
                    }
                    if(i==4)continue;
                    var b=a+Tread(10);
                    Rod(m,a+U*1.071f,b+U*1.071f,.11f,.11f,DarkGold,7);
                    for(int k=1;k<4;k++)
                    {
                        var basePoint=Vector3.Lerp(a,b,k*.25f);
                        Rod(m,basePoint-U*.23f,basePoint+U*1.059f,.059f,.071f,Brass,6);
                    }
                }
            }
            var at=P(-13,0,54-39*sign);
            // A lighter intermediate arch leaves the room beneath
            // accessible from both sides of the flight.
            Menhir(m,along*13-U*.32f,4.891f,2.231f,2.51f,Shale,.691f);
            m.Block(along*13+U*4.329f,new(3.82f,.346f,2.716f),Lichen);
            Place(m,Steps,at,6,head,lights:lamps);
        }

        internal Part GalleryWalk()
        {
            var supports=new Part[16];
            for(int i=0;i<16;i++)if(i!=1 && i!=6 && i!=12)supports[i]=Support(i);
            for(int i=0;i<16;i++)if(i!=11 && i!=12)
                Slab(i,supports[i],supports[(i+1)%16]);
            Flight(1,supports[0]);Flight(-1,supports[8]);
            return TimberSpan(supports[11],supports[13]);
        }
    }
}
