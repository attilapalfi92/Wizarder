using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class Rookery
{
    internal sealed partial class Works
    {
        // Across the landing the rail changes to pierced wood. The same
        // feather stamp appears on the door of the pigeon loft beyond it.
        static void QuillMark(Masonry m,Vector3 root,float scale,int facing=1)
        {
            var front=facing*N;
            Vector3 Q(float x,float y,float z=0)=>root+scale*(x*E+y*U+z*front);
            Rod(m,Q(0,0,-.041f),Q(0,0,.014f),scale*.37f,scale*.36f,Wax,16);
            Ring(m,Q(0,0,.024f),E,U,.297f*scale,.33f*scale,.047f*scale,Gold,16);
            Rod(m,Q(-.215f,-.226f,.064f),Q(.185f,.216f,.064f),.022f*scale,.012f*scale,Pearl,6);
            for(int j=0;j<6;j++)
            {
                float f=j/5f,a=Lerp(-.087f,.128f,f),r=(.081f-.047f*f);
                for(int s=-1;s<=1;s+=2)
                {
                    float x=a-s*r,y=a+s*r;
                    Solid(m,j%2==0?Paper:Gold,front*.019f*scale,Q(a-.031f,a-.031f,.042f),
                        Q(a+.018f,a+.018f,.042f),Q(x+.045f,y+.052f,.042f),Q(x+.007f,y+.006f,.042f));
                }
            }
        }
        void Wicket(Part deck,Vector3 p)
        {
            var m=new Masonry();
            foreach(float y in new[]{.12f,1.12f})
            {
                m.Block(U*y,new(4.95f,.184f,.317f),Oak);
                m.Block(U*(y+.091f),new(4.958f,.042f,.338f),Gold);
            }
            for(int i=-6;i<=6;i++)
            {
                var at=E*(i*.39f);
                m.Block(at+.624f*U,new(.118f,1.227f,.118f),Elm,.86f,6);
                m.Block(at+1.264f*U,new(.194f,.21f,.194f),Brass,.07f,6);
            }
            var seal=.687f*U;
            Rod(m,seal-N*.136f,seal+N*.136f,.643f,.643f,Ink,16);
            Ring(m,seal-.133f*N,E,U,.531f,.607f,.069f,Gold,16);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<3;j++)
                {
                    var a=seal-.044f*N+U*(.179f*(j-1));
                    var end=a+(1.012f+.326f*j)*s*E+.234f*U;
                    Solid(m,Gold,N*.088f,a-.118f*U,a+.024f*U,end,end-.084f*U-.317f*s*E);
                }
            }
            QuillMark(m,seal-N*.174f,1.297f,-1);
            Place(m,Latch,p,1,deck,Mat.Wood);
        }

        internal void CourierRoof()
        {
            var lower=props.buildings.Find(Flight,P(77.5f,-38,Deck));
            var upper=props.buildings.Find(Rib,P(75,-28.7f));
            var bridge=new Masonry();
            for(int j=-5;j<=5;j++)
            {
                var p=N*(j*.281f);
                bridge.Block(p-.072f*U,new(3.477f,.144f,.264f),j%4==0?Elm:Oak);
                for(int s=-1;s<=1;s+=2)
                    Rod(bridge,p+1.208f*s*E,p+1.208f*s*E+.014f*U,.038f,.026f,Brass,6);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var p=E*(1.59f*s);
                bridge.Block(p-.197f*U,new(.304f,.33f,3.211f),Oak);
                bridge.Block(p+.063f*U,new(.088f,.143f,3.111f),Gold);
                for(int j=-1;j<=1;j++)
                {
                    var foot=p+j*1.344f*N;
                    Rod(bridge,foot,foot+.719f*U,.067f,.047f,Iron,6);
                    Rod(bridge,foot+.712f*U,foot+.818f*U,.097f,.063f,Gold,6);
                }
                Rod(bridge,p+.676f*U-N*1.416f,p+.676f*U+N*1.416f,.046f,.046f,Brass,7);
            }
            var span=Place(bridge,Catwalk,CatCentre,2,null,Mat.Wood);
            props.buildings.CarryBetween(span,2,lower,upper);

            // The loft rests entirely on the second northern vault.
            // If the roof falls, its shutter and case follow it down.
            var vault=props.buildings.Find(Rib,P(69,-21.3f));
            var loft=new Masonry();
            for(int s=-1;s<=1;s+=2)
            {
                var side=E*(s*1.951f);
                loft.Block(side+1.706f*U,new(.29f,3.522f,4.57f),Brick);
                loft.Block(side+1.114f*U-2.205f*N,new(1.26f,2.42f,.423f),Oak);
                loft.Block(side+2.493f*U-2.205f*N,new(1.26f,.764f,.423f),Elm);
                for(int j=0;j<3;j++)
                {
                    var hole=side-2.464f*N+U*(.752f+.774f*j);
                    loft.Block(hole,new(.481f,.47f,.138f),Ink);
                    Rod(loft,hole,hole-.076f*N,.236f,.229f,Ink,10);
                    loft.Block(hole-.298f*U,new(.633f,.095f,.511f),Chalk);
                }
                foreach(float z in new[]{-2.25f,2.25f})
                {
                    var foot=side+z*N;
                    loft.Block(foot+1.83f*U,new(.499f,3.806f,.499f),Stone,.84f,8);
                    loft.Block(foot+.266f*U,new(.622f,.586f,.622f),Ashlar,.84f,8);
                    Ring(loft,foot+.535f*U,E,N,.251f,.305f,.112f,Gold,8);
                }
                var eave=2.628f*s*E+3.135f*U;
                var crest=U*5.478f;
                Band(loft,eave,crest,.235f*U,N*5.679f,Slate);
                loft.Block(eave,new(.224f,.212f,5.761f),Verdigris);
                foreach(int end in new[]{-1,1})
                {
                    var edge=end*2.807f*N;
                    Band(loft,eave+edge,crest+edge,.307f*U,.175f*N,Chalk);
                    Band(loft,eave+edge+.172f*U,crest+edge+.172f*U,.07f*U,.202f*N,Gold);
                }
            }
            loft.Block(1.761f*U+2.266f*N,new(3.917f,3.546f,.311f),Brick);
            loft.Block(3.037f*U-2.241f*N,new(4.451f,.513f,.386f),Oak);
            loft.Block(2.82f*U-2.4f*N,new(4.599f,.203f,.318f),Brass);
            for(int s=-1;s<=1;s+=2)
            {
                var p=3.268f*U+s*2.257f*N;
                Solid(loft,Elm,N*.334f,p-2.131f*E,p+2.131f*E,p+1.987f*U);
                Rosette(loft,p+.67f*U+N*(s<0?-.12f:.434f),E,s*N,.548f,true);
            }
            Rod(loft,5.493f*U-2.84f*N,5.493f*U+2.84f*N,.172f,.172f,Brass);
            Rod(loft,5.533f*U,6.622f*U,.16f,.061f,Iron,6);
            Rook(loft,6.678f*U,.844f,false);
            var at=P(69,-21.3f,Deck);
            var home=Place(loft,Cote,at,3,vault,Mat.Wood);
            Keepers(home);
            var gate=new Masonry();
            for(int i=-4;i<=4;i++)gate.Block(.304f*i*E+U*1.358f,new(.291f,2.765f,.149f),i%2==0?Elm:Oak);
            foreach(float y in new[]{.346f,2.343f})
            {
                gate.Block(y*U-.11f*N,new(2.811f,.124f,.106f),Iron);
                for(int i=-4;i<=4;i++)
                    Rod(gate,.31f*i*E+y*U-.15f*N,.31f*i*E+y*U-.186f*N,.032f,.024f,Gold,6);
            }
            QuillMark(gate,1.438f*U-.133f*N,1.58f,-1);
            Place(gate,RoofDoor,P(69,-23.68f,Deck),1,home,Mat.Wood);
            Pendant(at+U*4.668f,.679f,home,false,.844f);
        }

        internal void LedgerStones()
        {
            // A border set flush with the paving continues below the
            // vault. The unworn earth beneath is a separate collider.
            void Bay(float x,float z,float wide,float longSide)
            {
                var p=new Masonry();
                p.Block(-.082f*U,new(wide,.214f,longSide),Stone);
                for(int s=-1;s<=1;s+=2)
                {
                    p.Block(.031f*U+s*E*(wide*.5f-.25f),new(.223f,.022f,longSide),Basalt);
                    p.Block(.043f*U+s*E*(wide*.5f-.245f),new(.033f,.009f,longSide),Brass);
                    p.Block(.029f*U+s*N*(longSide*.5f-.089f),new(wide,.013f,.17f),Smoke);
                }
                Ring(p,.029f*U,E,N,.481f,.529f,.019f,Brass,16);
                for(int s=-1;s<=1;s+=2)
                {
                    Solid(p,Brass,.009f*U,.035f*U+N*.444f,.035f*U+E*.226f*s,.035f*U-N*.167f);
                    Solid(p,Smoke,.009f*U,.035f*U-N*.447f,.035f*U+E*.226f*s,.035f*U-N*.166f);
                }
                Place(p,Pavement,P(x,z),2);
            }
            foreach(float x in new[]{63,69,75,81,87})
                foreach(float z in new[]{-28.73f,-21.32f})
                {
                    if(x==75 && z>-25)continue;
                    Bay(x,z,5.989f,7.397f);
                }
        }
    }
}
