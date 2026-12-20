using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class LanternKilns
{
    sealed partial class Works
    {
        internal void Sluices()
        {
            Walkways();
            Stack(10,10.9f,16,.9f,Turquoise);
            Stack(-9,13,21,1.03f,Amber);
            Stack(17.6f,23.3f,22,.92f,Amber);
            Stack(-16.7f,32.4f,13,.91f,Turquoise);
            Stack(10.1f,37,19,.99f,Indigo);
            Stack(17.5f,52,25,1.06f,Turquoise);
            Stack(-9.1f,46.9f,16,.84f,Amber);

            // Brick baffles split the two winding wings from each other
            // and from the flights of stairs. The central pair of openings
            // is the only intact ground-level connection between them.
            for(int side=-1;side<=1;side+=2)
            {
                var entrance=Arch(P(5.78f*side,0,30),2.28f,1.99f,"Cooling culvert",true);
                var pipe=new Masonry();
                var haze=new LanternGlass();
                var p=N*(side*.87f)+U*3.34f;
                Rod(pipe,N*side*.42f+U*4.6f,p+U*.72f,.094f,.063f,Iron);
                Lantern(pipe,haze,p,.921f,Turquoise);
                var lamp=Place(pipe,"Culvert light",entrance.obj.transform.position,1,entrance,Mat.Glass,haze);
                fires.Add(lamp,p,-1.74f);
                foreach(float s in new[]{12.58f,22.083f,37.94f,47.42f})
                    Baffle(P(5.78f*side,0,s),9.56f,true,3.56f+(s<18 || s>41?0:1.21f));

                // Dovetailed delivery tunnels at the foot of each stair.
                var branch=Arch(P(side*10.56f,0,5),1.97f,2.31f,"Cooling culvert",true);
                var marker=new Masonry();
                var sparks=new LanternGlass();
                var at=N*(-.719f*side)+U*3.34f;
                Rod(marker,N*(-.33f*side)+U*4.58f,at+U*.691f,.108f,.078f,Gilt);
                Lantern(marker,sparks,at,.836f,side>0?Turquoise:Amber);
                Place(marker,"Culvert light",branch.obj.transform.position,1,branch,Mat.Glass,sparks);
            }
            Passage(17,10.8f,2.51f,1.98f,22);
            Passage(10,23.3f,2.32f,2.48f,21);
            Passage(18,37.1f,2.49f,2.88f,0);
            Passage(10,50.3f,2.41f,2.41f,21);
            Passage(-16,12.7f,2.44f,2.41f,-21.64f);
            Passage(-9,34.6f,2.06f,2.28f,-21.14f);
            Passage(-16,47,2.17f,2.67f,0);
            Shutter();
            Baffle(P(-8.32f,0,20),6.11f,false,4.41f);
            Baffle(P(-22.11f,0,20),3.49f,false,5.13f);

            Wheel(P(21.9f,0,37.08f));
            Wheel(P(-20.85f,0,47));
            Bench(P(21.72f,0,13.62f),180);
            Bench(P(13.75f,0,24.41f),180);
            Bench(P(13.87f,0,39.68f),0);
            Bench(P(-20.75f,0,14.54f),0);
            Bench(P(-13.16f,0,31.2f),0);
            Bench(P(-20.58f,0,58.9f),0);
        }

        void Walkways()
        {
            Pave(-3.26f,3.26f,-2,3.2f);
            Pave(-18,18.8f,3.2f,6.8f);
            Pave(-3,3,6.8f,8);
            Pave(15.2f,18.8f,6.8f,15.2f);
            Pave(8.2f,18.8f,15.2f,18.8f);
            Pave(8.2f,11.8f,18.8f,28.2f);
            Pave(-10.8f,19.8f,28.2f,31.8f);
            Pave(16.2f,19.8f,31.8f,42.2f);
            Pave(8.2f,19.8f,42.2f,45.8f);
            Pave(8.2f,11.8f,45.8f,52.2f);
            Pave(-3,11.8f,52.2f,55.8f);
            Pave(-17.8f,-14.2f,6.8f,23.2f);
            Pave(-17.8f,-7.2f,23.2f,26.8f);
            Pave(-10.8f,-7.2f,26.8f,28.2f);
            Pave(-10.8f,-7.2f,31.8f,38.2f);
            Pave(-17.8f,-7.2f,38.2f,41.8f);
            Pave(-17.8f,-14.2f,41.8f,51.2f);
            Pave(-17.8f,-7.2f,51.2f,54.8f);
            Pave(-10.8f,-7.2f,54.8f,62);
            Pave(13.22f,22.94f,61.12f,68.88f);
        }
        void Pave(float left,float right,float from,float to)
        {
            float width=right-left,depth=to-from;
            bool turn=depth<width;
            int count=CeilToInt(Max(width,depth)/7.6f);
            var x=turn?N:W;
            var y=turn?W:N;
            float len=Max(width,depth)/count;
            float breadth=Min(width,depth);
            for(int i=0;i<count;i++)
            {
                var p=P((left+right)*.5f,0,(from+to)*.5f)+x*(len*(i+.5f-count*.5f));
                var m=new Masonry();
                void Tile(Vector3 at,float a,float b,float c,Color tint)
                {
                    if(turn)Box(m,at,a,b,c,tint);else Box(m,at,c,b,a,tint);
                }
                Tile(-.406f*U,len,.84f,breadth,Slate);
                foreach(int side in new[]{-1,1})
                {
                    var curb=y*side*(breadth*.5f-.174f);
                    Tile(curb-.112f*U,len-.009f,.291f,.316f,Chalk);
                    Tile(curb-y*side*.247f,len-.013f,.051f,.062f,Gilt);
                    for(int j=-1;j<=1;j+=2)
                        Tile(curb+x*(j*(len*.5f-.29f))-.096f*U,.238f,.272f,.29f,Copper);
                }
                Place(m,"Kiln towpath",p,3);
            }
        }

        void Baffle(Vector3 at,float length,bool turn,float top)
        {
            var m=new Masonry();
            Box(m,((top-1.52f)*.5f)*U,length,top+1.52f,.74f,Red);
            Box(m,-.35f*U,length,2.31f,1.07f,Scorch);
            Box(m,.813f*U,length,.23f,1.14f,Slate);
            Box(m,U*(top-.31f),length,.446f,.88f,Scorch);
            Box(m,U*top,length+.038f,.294f,1.15f,Chalk);
            Box(m,U*(top+.183f),length+.079f,.129f,1.21f,Copper);
            for(int side=-1;side<=1;side+=2)
            {
                var p=N*side*(length*.5f-.36f);
                Box(m,p+U*(top-1.23f)*.5f,.59f,top+1.32f,.997f,Clay);
                Box(m,p+U*(top+.23f),.67f,.24f,1.32f,Basalt);
            }
            // A low row of raised bond courses catches the waterline.
            int count=Max(1,FloorToInt(length/.86f));
            for(int i=0;i<count;i++)
                Box(m,L((i+.5f-count*.5f)*length/count,top-.625f,0),.421f,.341f,.957f,Buff);
            var body=Place(m,"Cooling baffle",at,3);
            if(turn)body.obj.transform.rotation=Quaternion.Euler(0,-90,0);
        }
        void Passage(float n,float s,float gap,float spring,float end)
        {
            var vault=Arch(P(n,0,s),gap,spring,"Lehr arch");
            if(end!=0)Baffle(P(end,0,s),2*(24.03f-Abs(end)),false,3.21f);
            var sign=new Masonry();
            var haze=new LanternGlass();
            var top=U*(spring+gap);
            var rod=top-.94f*W+.23f*U;
            Rod(sign,rod,top-.19f*W+.31f*U,.086f,.098f,Copper);
            var centre=rod-U*.654f;
            Lantern(sign,haze,centre,.89f,n>0?Amber:Turquoise);
            Place(sign,"Lehr signal",vault.obj.transform.position,1,vault,Mat.Glass,haze);
        }

        // Broad paddles dip into the flooded race. A severed axle brings
        // down the broken wheel, independently of the adjacent kiln wall.
        void Wheel(Vector3 at)
        {
            var stand=new Masonry();
            var hub=U*2.72f;
            for(int side=-1;side<=1;side+=2)
            {
                var p=N*(1.38f*side);
                Box(stand,p+.64f*U,.48f,4.31f,2.28f,Scorch,.44f);
                Box(stand,p+U*2.64f,.66f,.343f,1.43f,Slate);
                Rod(stand,p-U*.56f+W*1.91f,p+U*2.69f,.212f,.136f,Rust,5);
                Rod(stand,p-U*.56f-W*1.91f,p+U*2.69f,.212f,.136f,Rust,5);
            }
            var basePart=Place(stand,"Sluice cradle",at,3);
            var beam=new Masonry();
            Rod(beam,-N*1.93f,N*1.93f,.268f,.267f,Iron,10);
            for(int side=-1;side<=1;side+=2)
                Rod(beam,N*(side*1.53f),N*(side*1.86f),.497f,.192f,Brass,12);
            var axle=Place(beam,"Sluice axle",at+hub,1,basePart,Mat.Iron);
            var wheel=new Masonry();
            for(int side=-1;side<=1;side+=2)
            {
                var face=N*(.876f*side);
                Rim(wheel,face,W,U,2.51f,2.76f,.181f,Copper,20);
                Rim(wheel,face,W,U,1.88f,1.96f,.124f,Gilt,20);
                Rim(wheel,face,W,U,.282f,.623f,.29f,Rust,10);
                for(int i=0;i<10;i++)
                {
                    var d=W*Cos(i*PI/5)+U*Sin(i*PI/5);
                    Rod(wheel,face+d*.52f,face+d*2.83f,.128f,.097f,Gilt,4);
                }
            }
            for(int i=0;i<20;i++)
            {
                if(i is 5 or 6 or 11)continue;
                float a=i*PI/10;
                var d=W*Cos(a)+U*Sin(a);
                var edge=(W*Sin(a)-U*Cos(a))*.088f;
                Vector3[] Paddle(int sign)
                {
                    var p=N*(sign*.928f);
                    return new[]{p+d*2.288f-edge,p+d*3.174f-edge,p+d*3.174f+edge,p+d*2.288f+edge};
                }
                Loft(wheel,Paddle(1),Paddle(-1),i%2==0?Rust:Copper);
            }
            Place(wheel,"Broken waterwheel",at+hub,3,axle,Mat.Iron);
        }

        // The blowpipes carry different stages of a glass vessel, from
        // the first hot gather to the pinched, hollow throat of a flask.
        void Bench(Vector3 at,float yaw)
        {
            var rack=new Masonry();
            var ware=new Masonry();
            Box(rack,-.17f*U,1.49f,2.66f,3.17f,Scorch);
            Box(rack,1.14f*U,1.66f,.19f,3.32f,Slate);
            for(int side=-1;side<=1;side+=2)
            {
                Box(rack,U*1.347f+W*1.43f*side,1.59f,.282f,.14f,Copper);
                Box(rack,U*1.609f+W*1.43f*side,1.59f,.055f,.21f,Brass);
                Box(rack,U*1.531f+W*1.43f*side,1.55f,.161f,.19f,Gilt);
            }
            // Cross rails and brass forks carry the hot pipes clear of
            // the worktop. Their wooden grips project beyond the edge.
            foreach(float rest in new[]{.084f,.678f})
                Box(rack,U*1.548f+N*rest,.087f,.139f,2.874f,Copper);
            var lamp=new LanternGlass();
            for(int i=0;i<4;i++)
            {
                float large=i*.047f;
                var c=i switch {0=>Amber,1=>Ruby,2=>Turquoise,_=>Indigo};
                var p=W*(i-.5f*3)*.699f+U*1.641f;
                foreach(float rest in new[]{.084f,.678f})
                for(int side=-1;side<=1;side+=2)
                {
                    var q=p+N*rest;
                    Rod(rack,q-U*.049f,q+U*.064f+W*(.058f*side),.018f,.014f,Brass,4);
                }
                Rod(ware,p+N*1.19f,p-N*.141f,.031f,.031f,Gilt,8);
                Rod(ware,p+N*.79f,p+N*1.19f,.058f,.061f,Scorch,8);
                Rod(ware,p+N*1.173f,p+N*1.227f,.071f,.064f,Brass,8);
                Rod(ware,p+N*.774f,p+N*.83f,.067f,.067f,Gilt,8);
                Rod(ware,p,p-N*.218f,.056f,.061f,c);
                if(i==0)Rod(ware,p-N*.191f,p-N*.362f,.119f,.042f,Flame,8);
                else
                {
                    Rod(ware,p-N*.198f,p-N*.426f,.058f,.109f+large,c,8);
                    Rod(ware,p-N*.424f,p-N*.613f,.109f+large,.084f+large,c,8);
                    Rod(ware,p-N*.612f,p-N*.672f,.086f+large,.023f,c,8);
                }
                lamp.Add(p-.426f*N,.613f,c*.43f,LanternGlass.Kind.Halo);
            }
            var bench=Place(rack,"Glassmaker's bench",at,2);
            var vessels=Place(ware,"Blowpipes",at,1,bench,Mat.Glass,lamp);
            bench.obj.transform.rotation=vessels.obj.transform.rotation=Quaternion.Euler(0,yaw,0);
        }
    }
}
