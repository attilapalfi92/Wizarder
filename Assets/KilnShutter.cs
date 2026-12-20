using UnityEngine;
using static UnityEngine.Mathf;
using Mat=SpellLoad.Material;

internal static partial class LanternKilns
{
    sealed partial class Works
    {
        void Shutter()
        {
            var at=P(-16,0,20);
            var crane=new Masonry();
            foreach(int side in new[]{-1,1})
            {
                var post=N*(side*2.79f);
                Box(crane,post+3.54f*U,1.13f,10.11f,1.21f,Red);
                Box(crane,post-U*.3f,1.49f,2.47f,1.59f,Basalt);
                Box(crane,post+U*1.04f,1.37f,.303f,1.38f,Chalk);
                Box(crane,post+U*8.1f,1.37f,.42f,1.38f,Buff);
                var guide=post+N*(1.132f*side);
                Box(crane,guide+U*1.48f,1.77f,5.99f,.87f,Scorch);
                Box(crane,guide+U*4.44f,1.88f,.38f,1.134f,Slate);
                Box(crane,guide+U*4.73f,1.93f,.168f,1.221f,Copper);
                Rod(crane,guide-W*.39f+U*2.01f,guide-W*.39f+U*8.685f,.19f,.19f,Iron);
                Box(crane,guide+U*8.391f-.596f*W,.592f,.64f,2.37f,Copper);
                Rod(crane,post+.28f*U-.68f*W,post+8.27f*U-.68f*W,.148f,.167f,Copper,8);
                Box(crane,L(2.332f*side,4.213f,.476f),.311f,8.5f,.176f,Iron);
                Box(crane,L(2.332f*side,4.213f,-.476f),.311f,8.5f,.176f,Gilt);
            }
            Box(crane,U*8.534f,9.51f,.79f,1.49f,Clay);
            Box(crane,U*9,9.79f,.247f,1.87f,Copper);
            Box(crane,U*9.23f,9.88f,.144f,1.91f,Brass);
            Rod(crane,L(0,8.94f,-1.279f),L(0,8.94f,.82f),.369f,.363f,Copper,10);
            // A continuous pair of side rails catches the descending weight.
            for(int side=-1;side<=1;side+=2)
                Rod(crane,L(3.6f+.88f*side,.122f,-1.11f),
                    L(3.6f+.88f*side,8.341f,-1.11f),.092f,.092f,Copper,8);
            Box(crane,L(3.6f,.007f,-.84f),2.121f,.435f,1.68f,Slate);
            Rod(crane,L(3.6f,.118f,-1.135f),L(3.6f,8.723f,-1.135f),.098f,.098f,Iron);
            // The brake's witness ring and the shaft above the red lanyard.
            Rod(crane,L(-3.6f,3.74f,-1.154f),L(-3.6f,3.74f,-.26f),.286f,.286f,Gilt,8);
            Rim(crane,L(-3.6f,3.74f,-1.13f),N,U,.283f,.514f,.207f,Copper,10);
            Rod(crane,L(-3.6f,3.74f,-1.163f),L(-3.6f,8.727f,-1.163f),.087f,.087f,Iron);
            Rod(crane,L(-3.6f,8.727f,-1.163f),L(3.6f,8.727f,-1.163f),.087f,.087f,Iron);
            var frame=Place(crane,KilnHoist.Frame,at,6);

            var seal=new Masonry();
            var lamps=new LanternGlass();
            Box(seal,U*2.091f,4.51f,4.203f,.392f,Copper);
            for(int i=-4;i<=4;i++)
            {
                var p=N*(i*.493f)+U*2.091f;
                Box(seal,p,.422f,3.89f,.47f,i%2==0?Iron:Rust);
                for(int side=-1;side<=1;side+=2)
                {
                    var edge=p+W*(side*.274f);
                    Box(seal,edge,.079f,3.952f,.102f,Gilt);
                    for(int j=-1;j<=1;j++)
                        Rod(seal,edge+U*(j*1.66f),edge+U*(j*1.66f)+W*(side*.134f),.097f,.089f,Brass,6);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                var centre=U*2.23f+W*(side*.349f);
                Rim(seal,centre,N,U,.861f,1.096f,.199f,Gilt,16);
                Rim(seal,centre,N,U,.813f,.893f,.201f,Amber,16);
                // A copper up-chevron is echoed on the weight in reverse.
                for(int sign=-1;sign<=1;sign+=2)
                    Rod(seal,centre+N*(sign*.624f)-.269f*U,centre+.404f*U,.147f,.147f,Brass,5);
                Box(seal,U*(2.084f+side*1.951f),4.61f,.281f,.692f,Copper);
                lamps.Add(centre+W*(side*.09f),1.32f,Amber*.37f,LanternGlass.Kind.Halo);
            }
            var shutter=Place(seal,Lift,at,2,frame,Mat.Iron,lamps);

            var ballast=new Masonry();
            var mass=L(3.6f,4.37f,-1.135f);
            Drum(ballast,mass,1.76f,.685f,.721f,Iron,8);
            Drum(ballast,mass+.122f*U,.119f,.739f,.739f,Brass,8);
            Drum(ballast,mass+1.448f*U,.233f,.736f,.736f,Copper,8);
            Drum(ballast,mass+1.74f*U,.319f,.681f,.161f,Gilt,8);
            for(int side=-1;side<=1;side+=2)
            {
                var p=mass-W*.72f+U*1.22f;
                Rod(ballast,p+N*(.39f*side),p-.49f*U,.13f,.13f,Amber,5);
            }
            var weight=Place(ballast,KilnHoist.Ballast,at,2,frame,Mat.Iron);

            var latch=new Masonry();
            var heat=new LanternGlass();
            var pin=L(-3.6f,1.61f,-1.1f);
            Rod(latch,pin-U*1.39f,pin+U*2.14f,.088f,.084f,Iron,6);
            for(int i=-5;i<=7;i++)
            {
                var p=pin+U*(i*.246f);
                Rim(latch,p,i%2==0?N:W,U*1.45f,.063f,.143f,.079f,Gilt,6);
            }
            Rim(latch,pin,N,U,.382f,.511f,.203f,Brass,12);
            Rim(latch,pin,N,U,.317f,.385f,.227f,Ruby,12);
            Drum(latch,pin-.284f*U,.324f,.068f,.284f,Ruby,8);
            Drum(latch,pin+.031f*U,.384f,.284f,.047f,Flame,8);
            Box(latch,pin-U*1.283f,.508f,.359f,.391f,Gilt);
            heat.Add(pin-.296f*W,1.33f,Ruby,LanternGlass.Kind.Halo);
            var trigger=Place(latch,Chain,at,1,frame,Mat.Iron,heat);
            trigger.kgPerMetre=2;
            fires.Add(trigger,pin-W*.17f,2.83f);

            var drum=new Masonry();
            Rim(drum,default,N,U,1.29f,1.616f,.315f,Copper,18);
            Rim(drum,default,N,U,1.326f,1.449f,.362f,Brass,18);
            for(int i=0;i<12;i++)
            {
                Vector3 dir=N*Cos(i*PI/6)+U*Sin(i*PI/6);
                Rod(drum,dir*.19f,dir*1.31f,.121f,.073f,Gilt,5);
                Rod(drum,dir*1.55f,dir*1.79f,.184f,.119f,Iron,4);
            }
            Rod(drum,-W*.34f,W*.312f,.36f,.36f,Gilt,12);
            var wheel=Place(drum,KilnHoist.Sheave,at+L(0,8.94f,-1.094f),2,frame,Mat.Iron);
            KilnHoist.Mount(frame,trigger,shutter,weight,wheel);
        }
    }
}
