using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

internal static partial class Dawnwatch
{
    sealed partial class Theatre
    {
        const float Wall=34.08f;
        readonly Section[] gallery=new Section[21];
        static void Wedge(Masonry m,float a,float b,float inner,float outer,float low,float high,Color c)
        {
            Extrude(m,c,Y*(high-low),Arc(a,inner,low),Arc(a,outer,low),
                Arc(b,outer,low),Arc(b,inner,low));
        }
        static void Band(Masonry m,float angle,float inner,float outer,float low,float high,Color c)
        {
            Wedge(m,angle-6,angle,inner,outer,low,high,c);
            Wedge(m,angle,angle+6,inner,outer,low,high,c);
        }
        static Vector3 Out(float angle)=>new(Sin(angle*Deg2Rad),0,-Cos(angle*Deg2Rad));

        partial void Bowl()
        {
            ArenaInlay.Lay(props,parent,Boss,true);
            // Seven deep seats alternate with five narrower flights.
            // Each flight has four treads to one seating tier; both meet
            // the outer walkway on the same radius, at the same height.
            for(int k=-10;k<=10;k++)
            {
                float angle=12*k;
                bool stair=Abs(k) is 0 or 5 or 9;
                var tiers=new Masonry();
                int n=stair?28:7;
                for(int j=0;j<n;j++)
                {
                    float r=Lerp(Inner,Outer,j/(float)n),next=Lerp(Inner,Outer,(j+1f)/n);
                    float top=Rim*(j+1)/n;
                    var colour=stair?(j%4==3?Pearl:Grey):(j%2==0?Grey:Ivory);
                    Band(tiers,angle,r,next,-.11f,top,colour);
                    if(!stair)
                    {
                        Band(tiers,angle,r-.04f,r+.02f,top-.143f,top-.019f,j%3==0?Brass:Slate);
                        for(int s=-1;s<=1;s++)
                        {
                            float a=angle+s*4;
                            var p=Arc(a,r-.05f,top-.34f);
                            tiers.Block(p,new(.19f,.17f,.084f),s==0?Gold:Bronze,.73f,4,-a);
                        }
                    }
                    else
                    {
                        // Snow makes the seven deep seating tiers and the
                        // twenty-eight walkable treads the same colour.
                        // Carry a dark-edged brass line up each usable flight.
                        float at=r+.157f;
                        StairRelief.Lip(tiers,Arc(angle-4.914f,at,top),Arc(angle+4.914f,at,top),
                            Y,j!=n-1,j%4==0?.159f:.081f);
                        if(j==0 || j==n-1)
                        {
                            foreach(int side in Both)
                            {
                                var toe=Arc(angle+side*4.768f,(r+next)*.5f,top);
                                var face=Out(angle)*(j==0?-1:1);
                                Round(tiers,toe+Y*.549f,.153f,1.19f,Slate,.862f,8);
                                Round(tiers,toe+Y*.094f,.211f,.223f,Ivory,.82f,8);
                                Round(tiers,toe+Y*1.191f,.193f,.259f,Bronze,.364f,8);
                                StairRelief.Add(tiers,toe+Y*.746f+face*.146f,face,Y,.937f,j==0);
                            }
                        }
                        else if(j%4==3)
                            foreach(int side in Both)
                            {
                                float a=angle+5.42f*side;
                                Wedge(tiers,a-.411f,a+.411f,r+.066f,next-.063f,top-.024f,top+.012f,Brass);
                            }
                    }
                }
                var seating=Set(tiers,stair?"Harp aisle":"Theatre benches",7);

                var baseCourse=new Masonry();
                Band(baseCourse,angle,Outer,Wall-.28f,-.16f,Rim-.612f,Slate);
                Band(baseCourse,angle,Outer,Wall,-.18f,.41f,Ivory);
                var radial=Out(angle);
                var along=Vector3.Cross(radial,Y);
                var niche=Arc(angle,Wall-.272f,1.85f);
                Arch(baseCourse,niche,along,1.82f,1.97f,.29f,.49f,Grey,12);
                foreach(int side in Both)
                {
                    var post=niche+along*(side*1.964f);
                    Pillar(baseCourse,post-Y*1.47f,.214f,1.49f,Grey);
                    baseCourse.Block(niche+along*(side*2.87f)+Y*.351f,
                        new(.57f,4.39f,.73f),Grey,.761f,4,-angle);
                }
                Band(baseCourse,angle,Wall-.41f,Wall-.07f,Rim-.98f,Rim-.88f,Bronze);
                var footing=Set(baseCourse,"Dawn arcade",7);

                var walk=new Masonry();
                Band(walk,angle,Outer,Wall,Rim-.65f,Rim,Ivory);
                foreach(float line in new[]{29.16f,32.35f})
                    Band(walk,angle,line,line+.12f,Rim-.017f,Rim+.014f,Brass);
                var upper=Set(walk,"Upper passage",6,footing);
                gallery[k+10]=upper;
                if(Abs(k) is not (0 or 2 or 8))Portico(k,angle,upper);
                if(Abs(k)==10)Entrance(k/10,seating,footing);
            }
        }

        void Entrance(int side,Section tiers,Section footing)
        {
            // The ends of the banks face the arriving player. Brass steps
            // carry a sequence of little lamps up to a carved westwork.
            var radial=Out(side*126);
            var front=Vector3.Cross(radial,Y)*side;
            Vector3 At(float r,float h)=>Arc(side*126,r,h)+front*.29f;
            var bank=new Masonry();
            var lamps=new LanternGlass();
            for(int i=0;i<7;i++)
            {
                var p=At(16.47f+i*(Outer-Inner)/7,0);
                float rise=.72f*(i+1);
                var basePoint=p-Y*.079f;
                Extrude(bank,i%2==0?Grey:Slate,Y*(rise+.082f),
                    basePoint-radial*.881f-front*.323f,basePoint+radial*.881f-front*.323f,
                    basePoint+radial*.881f+front*.323f,basePoint-radial*.881f+front*.323f);
                // A horizontal lintel follows the exposed edge of the row.
                var sill=p+Y*rise;
                Extrude(bank,Ivory,Y*.23f,sill-radial*.88f-front*.424f,sill+radial*.88f-front*.424f,
                    sill+radial*.88f+front*.424f,sill-radial*.88f+front*.424f);
                if(i%2!=0)continue;
                Pillar(bank,sill+Y*.17f,.356f,1.78f,Grey);
                Round(bank,sill+Y*2.08f,.37f,.33f,Bronze,1.31f);
                Gem(bank,lamps,sill+Y*2.641f,.343f,Amber,6.98f);
            }
            Set(bank,"Step torches",5,tiers,emit:lamps);
            var portal=new Masonry();
            var halo=new LanternGlass();
            foreach(int j in Both)
            {
                var toe=At(31.02f+j*2.38f,0);
                Pillar(portal,toe,.543f,5.2f,Ivory);
                Pinnacle(portal,toe+Y*5.13f,.51f,4.61f,Night);
            }
            var centre=At(31.02f,2.1f);
            Arch(portal,centre,radial,2.02f,2.42f,.443f,.77f,Grey);
            Arch(portal,centre+front*.39f,radial,2.22f,2.62f,.104f,.17f,Bronze);
            var medallion=centre+Y*.51f+front*.206f;
            Arch(portal,medallion,radial,1.29f,1.29f,.227f,.27f,Gold,24,0,Tau);
            for(int j=0;j<12;j++)
            {
                float theta=Tau*j/12;
                var d=radial*Cos(theta)+Y*Sin(theta);
                portal.Rib(medallion+d*.309f,medallion+d*1.31f,.093f,.047f,j%3==0?Ivory:Bronze);
            }
            Gem(portal,halo,medallion,.474f,Opal,7.18f);
            Set(portal,"Choir shield",5,footing,emit:halo);
        }

        void Portico(int k,float angle,Section floor)
        {
            var m=new Masonry();
            var halo=new LanternGlass();
            float radius=33.36f,height=Abs(k)==10?6.77f:4.76f;
            var a=Arc(angle-5.05f,radius,Rim);
            var b=Arc(angle+5.05f,radius,Rim);
            var centre=(a+b)*.5f+Y*height;
            var axis=(b-a).normalized;
            var inside=-Out(angle);
            float r=(b-a).magnitude*.5f-.21f;
            foreach(var p in new[]{a,b})
            {
                Pillar(m,p,.378f,height,Grey);
                var pin=p+Y*height;
                Round(m,pin,.581f,.28f,Ivory);
                Pinnacle(m,pin+Y*.113f,.376f,3.46f,Slate);
                if(Abs(k)==10 || Abs(k)%3==0)
                    Gem(m,halo,pin+Y*3.61f,.243f,Amber,7);
            }
            Arch(m,centre,axis,r,2.36f,.49f,.84f,Ivory,13);
            Arch(m,centre+inside*.445f,axis,r+.07f,2.41f,.081f,.107f,Gold,13);
            var crown=centre+Y*2.702f;
            Round(m,crown,.399f,.48f,Bronze,.91f);
            if(k%2==0)Pinnacle(m,crown+Y*.19f,.297f,2.18f,Night);
            else
            {
                var drop=centre+Y*1.27f;
                m.Rib(drop,crown,.037f,.033f,Gold);
                Gem(m,halo,drop,.248f,Opal,6.5f);
            }
            Set(m,"Morning loggia",4,floor,emit:halo);
        }
    }
}
