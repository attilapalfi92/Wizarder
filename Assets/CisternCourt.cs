using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal static partial class Cistern
{
    internal const string Safe="Room of the first measure",Slates="The reckoners' slates",
        Reliquary="Weights of office",Keel="Rim of the scales",Dial="The brass flood dial",
        Needle="Measuring needle",Dipper="The slaked lamps";
    sealed partial class Works
    {
        partial void Treasury()
        {
            var wall=new Masonry();
            var door=P(4,0,46);
            for(int s=-1;s<=1;s+=2)
            {
                wall.Block(V(3.67f*s,2.31f,4),new(.692f,6.28f,8.83f),Pink);
                wall.Block(V(2.68f*s,2.246f,0),new(2.206f,6.01f,1.216f),Limestone);
                // The blue bands count half cubits down from the lintel.
                var shaft=V(1.98f*s,0,-.673f);
                Drum(wall,shaft-.47f*U,4.64f,.374f,Sienna,.78f,10);
                for(int i=0;i<7;i++)
                {
                    Drum(wall,shaft+U*(.18f+.59f*i),.12f,.41f,i%3==0?Glaze:Ivory);
                    Drum(wall,shaft+U*(.33f+.59f*i),.06f,.426f,Bronze);
                }
            }
            wall.Block(V(0,2.43f,8.181f),new(7.87f,6.221f,.655f),Sienna);
            wall.Block(V(0,4.36f,0),new(7.673f,1.637f,1.34f),Umber);
            wall.Block(V(0,5.47f,4),new(8.383f,.544f,9.813f),Ivory,.965f);
            var supports=Place(wall,Safe,door,6);
            var plate=new Masonry();
            plate.Block(U*1.67f,new(3.27f,3.98f,.606f),Cobalt);
            for(int j=-3;j<=3;j++)
                plate.Block(V(j*.438f,1.673f,-.316f),new(.389f,3.54f,.15f),j%2==0?Patina:Glaze);
            var boss=V(0,1.85f,-.409f);
            Rim(plate,boss,E,U,.948f,.223f,.18f,Gold,20);
            Rim(plate,boss,E,U,.481f,.109f,.178f,Bronze,20);
            for(int i=0;i<20;i++)
            {
                var radial=Cos(i*PI/10)*E+Sin(i*PI/10)*U;
                plate.Rib(boss+radial*.658f,boss+radial*.986f,.037f,.068f,i%5==0?Ice:Ivory);
            }
            plate.Rib(boss,-S*.224f+boss,.273f,.126f,Ice,8);
            for(int i=0;i<3;i++)
                plate.Block(V(0,3.256f+.361f*i,-.624f),new(3.547f,.123f,.117f),i==1?Gold:Bronze);
            Place(plate,SecretDoors[0],door,2,supports,Fabric.Stone);

            var ledger=new Masonry();
            for(int i=0;i<11;i++)
            {
                float h=1.373f+.506f*Sin(i*2.23f);
                var at=V((i-5)*.562f,.31f,7.77f);
                ledger.Block(at+U*(h*.5f),new(.481f,h,.296f),i%3==0?Glaze:Ink,.94f);
                for(int j=0;j<6;j++)
                {
                    var line=at+V(-.153f,(.17f+j*.121f)*h,-.164f);
                    ledger.Rib(line,line+E*(.176f+.12f*Abs(Sin(i+7*j))),.016f,.013f,Gold);
                }
            }
            var lights=new LanternGlass();
            var brass=new Masonry();
            for(int sign=-1;sign<=1;sign+=2)
            {
                var lamp=V(2.9f*sign,0,3.9f);
                Drum(brass,lamp,.98f,.384f,Glaze,.67f);
                Drum(brass,lamp+U*.957f,.117f,.373f,Gold);
                Lamp(brass,lights,lamp+U*1.319f,.281f,Amber);
                var hook=V(2.643f*sign,4.27f,-.744f);
                Drum(brass,hook,.33f,.346f,Ink);
                Lamp(brass,lights,hook+U*.55f,.286f,Ice);
            }
            Place(ledger,Slates,door,2,supports);
            Place(brass,Reliquary,door,2,supports,Fabric.Iron,lights);
        }

        partial void Dais()
        {
            // A measuring plate flush with the original ground. Twelve
            // separately destructible sectors expose a level fighting floor.
            for(int j=0;j<12;j++)
            {
                float theta=Tau*j/12;
                var slab=new Masonry();
                Rim(slab,-.164f*U,E,S,10.911f,3.754f,.399f,j%2==0?Pink:Umber,7,PI/6,theta);
                Rim(slab,.026f*U,E,S,11.17f,.317f,.045f,Glaze,7,PI/6,theta);
                Rim(slab,.026f*U,E,S,14.1f,.274f,.044f,Glaze,7,PI/6,theta);
                for(int i=0;i<6;i++)
                {
                    float a=theta+(i+.5f)*PI/36;
                    var v=E*Cos(a)+S*Sin(a);
                    var outer=U*.054f+v*13.874f;
                    Inlay(slab,outer,outer-v*(i==0?2.089f:i%2==0?1.268f:.61f),
                        i==0?.103f:.07f,.078f,i==0?Gold:Ivory);
                }
                Place(slab,Keel,Boss,3);
            }
            var seal=new Masonry();
            Drum(seal,-U*.244f,.283f,5.103f,Patina,1,40);
            Rim(seal,U*.039f,E,S,4.176f,.217f,.034f,Gold,40);
            Rim(seal,U*.039f,E,S,2.732f,.376f,.034f,Cobalt,32);
            for(int i=0;i<8;i++)
            {
                var along=Cos(i*PI/4)*E+Sin(i*PI/4)*S;
                var across=Vector3.Cross(along,U);
                var c=U*.06f;
                Solid(seal,i%2==0?Ivory:Gold,-U*.103f,c+along*.67f,c+along*1.28f+across*.347f,
                    c+along*(i%2==0?3.98f:2.59f),c+along*1.28f-across*.347f);
            }
            Drum(seal,.031f*U,.028f,.551f,Ink,1,12);
            Place(seal,Dial,Boss,6,null,Fabric.Iron);
            for(int j=0;j<12;j++)
            {
                if(j%3==0)continue;
                float a=Tau*j/12;
                var outboard=E*Cos(a)+S*Sin(a);
                var p=Boss+outboard*16.628f;
                // Leave a full-width entrance at the foot of the high ramp.
                if(p.x<755 && p.z> -460)continue;
                var foundation=new Masonry();
                float h=j%2==0?8.7f:5.144f;
                Drum(foundation,-U*.733f,.971f,1.117f,Umber,.879f,8);
                Drum(foundation,U*.197f,.483f,.896f,Gold,.893f,8);
                Drum(foundation,U*.63f,h-.63f,.746f,Cobalt,.616f,8);
                for(int i=0;i<FloorToInt(h-.99f);i++)
                {
                    var position=U*(1.17f+i);
                    Drum(foundation,position,.147f,.81f-i*.042f,Glaze,1,8);
                    Drum(foundation,position+.15f*U,.043f,.82f-i*.042f,Ivory,1,8);
                }
                Drum(foundation,U*(h-.181f),.31f,.613f,Bronze,1.112f,8);
                var support=Place(foundation,Needle,p,4);
                var fire=new Masonry();var lamps=new LanternGlass();
                Lamp(fire,lamps,U*.547f,.467f,j%2==0?Amber:Ice);
                Place(fire,Dipper,p+U*h,2,support,Fabric.Glass,lamps);
            }
        }
    }
}
