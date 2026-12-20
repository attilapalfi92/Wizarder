using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;
using LiftKit=RookLift;

internal static partial class Rookery
{
    internal sealed partial class Works
    {
        static Masonry BridgeLeaf()
        {
            var m=new Masonry();
            var centre=-E*3.463f;
            m.Block(centre-U*.149f,new(6.854f,.242f,5.051f),Oak);
            for(int i=0;i<22;i++)
            {
                var plank=centre+E*((i-10.5f)*.311f);
                m.Block(plank-U*.024f,new(.297f,.048f,5.036f),i%5==0||i%3==0?Elm:Oak);
                if(i>0)m.Block(plank-E*.156f-U*.268f,new(.013f,.011f,4.82f),Ink);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var band=centre+N*(i*1.82f);
                m.Block(band,new(6.849f,.02f,.079f),Gold);
                m.Block(band-N*(i*.16f),new(6.849f,.02f,.019f),Brass);
                m.Block(band-U*.304f,new(6.849f,.103f,.219f),Iron);
                for(int k=0;k<11;k++)
                {
                    var tack=band+E*((k-5)*.622f)-U*.35f;
                    Rod(m,tack,tack-U*.045f,.063f,.05f,Brass,6);
                }
                for(int j=0;j<2;j++)
                {
                    var from=centre+E*(j==0?-3.185f:3.185f)-U*.315f;
                    var to=band-E*(j==0?1.47f:-1.47f)-U*.315f;
                    var width=Vector3.Cross(to-from,U).normalized*.121f;
                    Band(m,from,to,width,U*.052f,Brass);
                }
            }
            // The stamped emblem reads upright on the closed span. It
            // becomes the soffit of the passage when the gate is released.
            var boss=centre-U*.307f;
            Rod(m,boss+U*.055f,boss-U*.048f,1.407f,1.36f,Iron,24);
            Ring(m,boss-U*.064f,N,-E,1.249f,1.358f,.074f,Brass,24);
            Ring(m,boss-U*.061f,N,-E,1.141f,1.176f,.046f,Verdigris,24);
            LetterWings(m,boss-U*.054f,N,-E,-U,1.19f);
            Rod(m,boss-U*.138f,boss-U*.201f,.187f,.148f,Amber,8);
            for(int i=0;i<12;i++)
            {
                float a=i*PI/6;
                var nail=boss+(N*Cos(a)+E*Sin(a))*1.305f-U*.096f;
                Rod(m,nail,nail-U*.031f,.045f,.03f,Gold,6);
            }
            return m;
        }

        static Masonry BridgeCheek(int s)
        {
            var m=new Masonry();
            var edge=N*(s*2.459f);
            m.Block(edge-E*3.454f-U*.095f,new(6.842f,.455f,.182f),Iron);
            m.Block(edge-E*3.454f+U*.149f,new(6.849f,.052f,.195f),Brass);
            m.Block(edge-E*3.602f+U*.708f,new(5.763f,.094f,.103f),Gold);
            for(int i=0;i<7;i++)
            {
                var strut=edge-E*(.807f+i*.9255f);
                m.Block(strut+U*.399f,new(.117f,.589f,.143f),Iron,.784f,6);
                if(i==6)continue;
                Rod(m,strut+U*.209f,strut-E*.839f+U*.678f,.035f,.026f,Brass,5);
            }
            var eye=edge-E*6.36f+U*.42f;
            Ring(m,eye,E,U,.088f,.196f,.133f,Gold,12);
            Rod(m,eye-N*.098f,eye+N*.098f,.082f,.082f,Basalt,8);
            return m;
        }

        static Masonry Cord()
        {
            var m=new Masonry();
            Rod(m,default,U,.053f,.053f,Iron);
            for(int i=0;i<8;i++)
            {
                var p=U*((i+.5f)*.125f);
                Rod(m,p-U*.008f,p+U*.008f,.059f,.059f,i%2==0?Brass:Verdigris,6);
            }
            return m;
        }

        static Masonry Windlass(int s)
        {
            var m=new Masonry();
            var q=N*s;
            Rod(m,-q*.092f,q*2.137f,.135f,.135f,Iron,10);
            Rod(m,-q*.107f,q*.19f,.244f,.244f,Brass,12);
            Rod(m,-q*.132f,-q*.102f,.114f,.114f,Blue,8);
            Ring(m,q*.146f,E,U,.689f,.85f,.211f,Iron,24);
            Ring(m,q*.052f,E,U,.765f,.839f,.049f,Gold,24);
            for(int j=0;j<8;j++)
            {
                float t=j*PI/4;
                var a=E*Cos(t)+U*Sin(t);
                var b=U*Cos(t)-E*Sin(t);
                Rod(m,q*.12f+a*.195f,q*.12f+a*.721f,.066f,.044f,Brass,6);
                Band(m,q*.145f+a*.833f,q*.145f+a*.909f,b*.117f,q*.143f,Gold);
            }
            Rod(m,q*1.382f,q*1.802f,.416f,.416f,Basalt,16);
            for(int k=0;k<2;k++)
                Ring(m,q*(1.374f+k*.44f),E,U,.363f,.496f,.074f,Brass,16);
            return m;
        }

        static Masonry CounterBell()
        {
            var m=new Masonry();
            Ring(m,U*.658f,N,U,.074f,.149f,.112f,Iron,9);
            Rod(m,-U*.518f,U*.351f,.416f,.209f,Iron,12);
            Rod(m,U*.351f,U*.563f,.208f,.081f,Gold,12);
            Rod(m,-U*.625f,-U*.509f,.48f,.416f,Brass,12);
            Rod(m,-U*.641f,-U*.591f,.486f,.48f,Gold,12);
            Rod(m,-U*.329f,-U*.268f,.397f,.376f,Verdigris,12);
            Rod(m,-U*.72f,-U*.62f,.08f,.177f,Iron,8);
            for(int s=-1;s<=1;s+=2)
            {
                var eye=.31f*E+U*.121f+N*(s*.56f);
                Ring(m,eye,E,N,.052f,.093f,.113f,Gold,10);
                Rod(m,E*.148f+N*(s*.163f),eye-E*.028f-N*(s*.07f),.047f,.038f,Brass,6);
            }
            return m;
        }

        Part LiftTower(int s,LiftKit.Side rig)
        {
            var q=N*s;
            var m=new Masonry();
            // The weight drops alongside the narrow spandrel. Leave the
            // east landing and its two load-bearing feet independent.
            m.Block(U*.145f,new(2.021f,.782f,1.327f),Basalt,.933f);
            m.Block(U*.623f,new(1.881f,.192f,1.241f),Chalk);
            m.Block(U*2.436f,new(1.784f,3.434f,1.184f),Stone,.862f);
            m.Block(U*4.217f,new(1.742f,.155f,1.166f),Brass);
            m.Block(U*4.408f-E*.169f-q*.252f,new(2.03f,.281f,1.772f),Ashlar);
            m.Block(U*4.59f-E*.279f-q*.277f,new(1.932f,.125f,1.807f),Iron);
            // Twin bronze guides pass through the travelling eyes on the
            // weight. Leave a real gap for the ears to slide in and out.
            foreach(float across in new[]{-.468f,.652f})
            {
                var guide=E*.645f+q*across;
                Rod(m,guide+U*4.623f,guide+U*12.24f,.034f,.034f,Verdigris,7);
                m.Block(guide+U*4.708f,new(.164f,.18f,.164f),Brass);
                m.Block(guide+U*12.257f-E*.432f,new(1.114f,.159f,.15f),Iron);
                Rod(m,guide+U*12.134f,guide+U*12.218f,.071f,.071f,Gold);
            }
            var pivot=U*5.018f-E*.106f;
            m.Block(pivot-q*.459f,new(.472f,.769f,1.143f),Stone,.813f);
            Rod(m,pivot-q*.93f,pivot-q*1.6f,.198f,.163f,Iron,10);
            Rod(m,pivot-q*1.53f,pivot-q*1.628f,.242f,.218f,Gold,10);
            foreach(float n in new[]{-.786f,.71f})
            {
                var foot=U*4.648f+q*n-E*.321f;
                m.Block(foot+U*3.867f,new(.503f,7.739f,.418f),Stone,.834f);
                for(int j=0;j<5;j++)
                {
                    var point=foot+U*(.466f+1.746f*j);
                    m.Block(point,new(.636f,.16f,.513f),j%2==0?Brass:Chalk);
                }
                Rod(m,foot-E*.271f,foot+U*7.377f-E*.243f,.042f,.037f,Gold,5);
            }
            m.Block(U*12.552f-E*.264f,new(1.042f,.501f,1.903f),Chalk);
            m.Block(U*12.827f-E*.214f,new(1.256f,.119f,1.968f),Brass);
            m.Block(U*13.128f-E*.214f,new(1.175f,.508f,1.864f),Slate,.622f);
            m.Block(U*13.414f-E*.214f,new(.842f,.128f,1.214f),Gold);
            var anchor=P(74.89f,-38+s*3.962f);
            var tower=Place(m,LiftKit.Tower,anchor,7);
            m=new Masonry();
            Rook(m,default,.595f,true);
            Place(m,LiftKit.Vane,anchor+14.11f*U-.214f*E,2,tower,Mat.Iron,s>0?180:0);

            var axle=LiftKit.Axle(s);
            rig.drum=Place(Windlass(s),LiftKit.Drum,axle,3,tower,Mat.Iron);
            rig.cable=Place(Cord(),LiftKit.Cable,axle,1,rig.drum,Mat.Iron);
            rig.cable.kgPerMetre=5.1f;
            rig.rail.above.Add(rig.cable);
            rig.tail=Place(Cord(),LiftKit.Tail,axle,1,rig.cable,Mat.Iron);
            rig.tail.kgPerMetre=4.66f;
            rig.weight=Place(CounterBell(),LiftKit.Weight,LiftKit.Bell(s),3,rig.tail,Mat.Iron);
            return tower;
        }
    }
}
