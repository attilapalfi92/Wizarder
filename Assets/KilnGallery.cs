using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class LanternKilns
{
    sealed partial class Works
    {
        internal void GalleryWalk()
        {
            var front=Landing(23.5f);
            var back=Landing(37.5f);
            Flight(8,22,front);
            Flight(52,39,back);
            var plate=new Masonry();
            var underlights=new LanternGlass();
            // Leave a joint at each end of the suspended deck. The landing
            // faces are 11 m apart, but their lower plinths project 16 cm.
            // A flush square end catches both plinths as the hangers fail
            // and tears away the fixed arch before the deck can fall.
            const float span=10.56f,pitch=span/11;
            Box(plate,-U*.39f,6.4f,.37f,span,Iron);
            for(int i=0;i<11;i++)
            {
                var p=W*((i-5)*pitch);
                Box(plate,p-U*.124f,6.1f,.239f,pitch-.006f,Slate);
                for(int side=-1;side<=1;side+=2)
                {
                    var tint=(i+1)%4==0?Indigo:Turquoise;
                    tint=new(tint.r*.223f,tint.g*.223f,tint.b*.223f,.22f);
                    Box(plate,p+L(2.4f*side,-.01f,0),.296f,.03f,.89f,tint);
                    Box(plate,p+L(2.12f*side,-.01f,0),.041f,.036f,pitch,Gilt);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                var q=N*(3.04f*side);
                Box(plate,q-U*.206f,.302f,.411f,span,Copper);
                Rod(plate,q-W*(span*.5f)+U*1.04f,q+W*(span*.5f)+U*1.04f,.097f,.097f,Gilt);
                for(int i=-5;i<=5;i++)
                {
                    var foot=q+W*(i*pitch);
                    Rod(plate,foot-U*.08f,foot+U*1.11f,.061f,.053f,Iron,5);
                    if(i<5)Rim(plate,foot+W*(pitch*.5f)+U*.59f,W,U,.33f,.396f,.078f,Copper,8);
                }
                var lamp=q*.62f-U*1.166f;
                Lantern(plate,underlights,lamp,.82f,Turquoise);
            }
            var deck=Place(plate,Span,P(0,Gallery,30.5f),3,null,Mat.Iron,underlights);
            fires.Add(deck,L(0,-1.1f,0),-2.21f);

            // A cut through any of the four iron hangers drops this entire
            // stretch into the culvert. The two stone flights remain usable.
            for(int side=-1;side<=1;side+=2)
            {
                var rib=new Masonry();
                var lamps=new LanternGlass();
                Rim(rib,U*.12f,W,U,6.77f,7.245f,.39f,Copper,22,0,PI);
                Rim(rib,U*.12f,W,U,7.254f,7.39f,.437f,Gilt,22,0,PI);
                Rim(rib,U*.12f,W,U,6.41f,6.58f,.263f,Gilt,22,0,PI);
                for(int i=0;i<=16;i++)
                {
                    float a=i*PI/16;
                    var d=W*Cos(a)+U*Sin(a);
                    Rod(rib,d*6.42f+U*.12f,d*7.35f+U*.12f,.101f,.11f,Brass,4);
                }
                for(int end=-1;end<=1;end+=2)
                {
                    Box(rib,L(0,.18f,end*6.91f),.69f,.63f,1.35f,Iron);
                    var stem=W*(end*5.78f);
                    Rod(rib,stem,stem+U*4.08f,.091f,.092f,Iron);
                    Lantern(rib,lamps,stem+U*2.27f,.947f,Amber);
                }
                var p=P(3.18f*side,Gallery,30.5f);
                var bow=Place(rib,"Annealing bow",p,3,front,Mat.Iron,lamps);
                back.above.Add(bow);
                for(int end=-1;end<=1;end+=2)
                {
                    var line=new Masonry();
                    Rod(line,-.444f*U,5.56f*U,.117f,.117f,Iron);
                    for(int k=0;k<14;k++)
                        Drum(line,-.34f+k*.436f,.199f,.151f,.151f,k%4==0?Brass:Copper,6);
                    Box(line,-U*.18f,.56f,.49f,.67f,Gilt);
                    Drum(line,5.29f,.62f,.145f,.287f,Gilt,8);
                    var hook=Place(line,Joint,p+W*(end*3.35f),1,bow,Mat.Iron);
                    hook.kgPerMetre=2.3f;
                    hook.above.Add(deck);
                }
            }
        }

        Part Landing(float s)
        {
            var pier=new Masonry();
            var at=P(0,0,s);
            Box(pier,U*1.717f,6.37f,6.387f,2.91f,Red,.947f);
            Box(pier,-U*.48f,7.09f,2.27f,3.32f,Scorch);
            Box(pier,U*.743f,6.67f,.22f,3.19f,Buff);
            Box(pier,U*4.686f,7.28f,.44f,3.121f,Clay);
            for(int side=-1;side<=1;side+=2)
            {
                var p=side*N*3.17f;
                Rod(pier,p+.11f*U,p+4.84f*U,.66f,.43f,Basalt,8);
                Drum(pier,p+U*.478f,.33f,.71f,.74f,Copper,8);
                Drum(pier,p+U*4.12f,.49f,.46f,.736f,Gilt,8);
            }
            var part=Place(pier,"Gallery abutment",at,5);
            var floor=new Masonry();
            Box(floor,-U*.283f,7.36f,.566f,3,Slate);
            // A narrow bronze nosing leaves room for the drop while
            // keeping the tread joint beneath a single foot.
            Box(floor,W*(s<30?1.545f:-1.545f)-U*.045f,5.89f,.09f,.122f,Brass);
            for(int side=-1;side<=1;side+=2)
            {
                var p=side*N*3.17f;
                Box(floor,p+U*.4f,.73f,1.13f,3,Scorch);
                Box(floor,p+U*.98f,.819f,.14f,3,Copper);
                StairRelief.Add(floor,L(side*1.91f,.003f,0),U,s<30?-W:W,1.01f,false);
            }
            return Place(floor,"Gallery landing",at+Gallery*U,4,part);
        }

        void Flight(float start,float end,Part head)
        {
            const int steps=30;
            const float rise=Gallery/steps;
            float direction=Sign(end-start);
            var along=W*direction;
            float run=Abs(end-start)/steps;
            var stairs=new Masonry();
            var lamps=new LanternGlass();
            Vector3 Tread(int i)=>along*(i*run)+U*(i*rise);
            for(int i=0;i<steps;i++)
            {
                var p=Tread(i)+along*(run*.5f);
                Box(stairs,p-U*(.437f-rise),5.92f,.874f,run+.008f,i%5==0?Chalk:Slate);
                if(i%5==0 || i==steps-1)
                {
                    var edge=Tread(i)+along*.101f+U*rise;
                    StairRelief.Lip(stairs,edge-2.73f*N,edge+2.73f*N,U,i<15);
                }
            }
            // The raking cheek and rail are mounted in the same body as
            // the flight so they cannot be left hovering above a breach.
            for(int side=-1;side<=1;side+=2)
            {
                var foot=N*(side*2.938f);
                var top=foot+Tread(steps);
                Rod(stairs,foot-.46f*U,top-.46f*U,.446f,.47f,Red,6);
                Rod(stairs,foot+U*1.14f,top+U*1.14f,.097f,.097f,Gilt);
                Rod(stairs,foot+U*.536f,top+U*.536f,.058f,.059f,Copper);
                for(int i=0;i<=steps;i+=2)
                {
                    var p=foot+Tread(i);
                    Rod(stairs,p-U*.42f,p+U*1.17f,.101f,.084f,Iron);
                    if(i%10==0)Drum(stairs,p+.89f*U,.176f,.127f,.144f,Brass,8);
                }
                Box(stairs,foot+.43f*U,.921f,2.01f,.894f,Scorch);
                Box(stairs,foot+1.47f*U,1.01f,.14f,1.034f,Chalk);
                StairRelief.Add(stairs,foot+.79f*U-.451f*along,-along,U,1.212f,true);
                Lantern(stairs,lamps,foot+U*2.29f,.887f,Amber);
            }
            var flight=Place(stairs,"Kiln gallery stairs",P(0,0,start),5,head,Mat.Stone,lamps);
            fires.Add(flight,L(0,2.219f,0),1.31f);
        }
    }
}
