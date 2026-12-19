using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    sealed partial class Waymarks
    {
        internal void DrownedBell()
        {
            var green=new Color(1.36f,5.43f,2.58f);
            var stone=new Color(.194f,.227f,.153f);
            var site=At(-250,-126,-1.5f);
            Beacon(site,Quaternion.Euler(4,79,-11),9.92f,4.1f,7.35f,stone,Verdigris,green,"Drowned bell");
            // The remains of the old causeway lean alternately inward and out.
            for(int i=0;i<6;i++)
            {
                float x=-244+i/2*3.22f,z=-126+(i%2==0?3.87f:-3.87f);
                var p=At(x,z,-1.28f);
                var stonework=new Masonry();
                float h=2.94f+1.19f*Cos(i*2.5f);
                Column(stonework,h,1.16f,stone,green);
                var lights=new LanternGlass();
                if(i%3!=1)
                {
                    Band(stonework,Up*(h+.42f),.33f,.67f,green,.81f);
                    Band(stonework,Up*(h+.94f),.66f,.48f,Bronze,.08f);
                    lights.Add(Up*(h+.49f),1.47f,green*.47f);
                }
                Place(stonework,"Sluice post",p,Quaternion.Euler(8*Sin(i*8),18*i,14*Sin(i*3.8f)),3,null,lights);
            }
        }

        internal void ForesterGate()
        {
            var site=At(234,-130);
            var facing=Quaternion.Euler(0,-53,0);
            var left=Beacon(site+facing*Vector3.left*4.48f,facing,6.48f,1.87f,4.94f,
                Verdigris,Slate,Sun,"Forester gate");
            var right=Beacon(site+facing*Vector3.right*4.48f,facing,6.48f,1.87f,4.94f,
                Verdigris,Slate,Sun,"Forester gate");
            var arch=new Masonry();
            var lights=new LanternGlass();
            var centre=Up*6.46f;
            Arch(arch,centre,3.93f,1.04f,1.37f,Verdigris,23);
            // Votive pendants hang below the western half of the arch.
            for(int i=0;i<11;i++)
            {
                float a=.62f+.163f*i;
                var joint=centre+Arc(a)*4;
                var tip=joint-Up*(1.38f+2.34f*Abs(Cos(i*1.4f)));
                arch.Rib(joint,tip,.027f,.013f,Bronze,4);
                Band(arch,tip,.19f,.37f,Sun,.17f,5);
                Band(arch,tip+Up*.24f,.23f,.13f,Gilt,.63f,5);
                lights.Add(tip,1.44f,Sun*.25f);
            }
            var opening=centre+Up*6.95f;
            Hoop(arch,opening,2.02f,.13f,Bronze);
            Hoop(arch,opening,1.77f,.073f,Gilt);
            for(int j=0;j<12;j++)
            {
                var a=Arc(j*Tau/12);
                arch.Rib(opening+a*1.79f,opening+a*(j%3==0?3.36f:2.55f),.14f,.014f,Gilt);
                if(j%2==0)arch.Rib(opening+a*.36f,opening+a*1.74f,.13f,.041f,Bronze);
            }
            Band(arch,opening,.74f,1.12f,Sun,.22f);
            lights.Add(opening,4.13f,Sun*.46f);
            var top=Place(arch,"The copper branches",site,facing,5,left,lights);
            right.above.Add(top);
        }

        internal void SunCradle()
        {
            var site=At(-244,-394);
            var facing=Quaternion.Euler(0,43,0);
            var red=new Color(.64f,.287f,.118f);
            var sand=new Color(.74f,.53f,.26f);
            var baseStone=new Color(.264f,.109f,.073f);
            for(int side=-1;side<=1;side+=2)
            {
                float h=side<0?19.28f:26.18f;
                var p=site+facing*(Vector3.right*side*8.72f);
                var tilt=facing*Quaternion.Euler(0,0,-side*4.63f);
                var baseCourse=new Masonry();
                Band(baseCourse,Up*(-1.61f),7.3f,6.72f,red,.82f,4);
                for(int tier=0;tier<4;tier++)
                    Band(baseCourse,Up*(1.89f+tier*.41f),6.18f-.374f*tier,.42f,tier==3?Gilt:baseStone,.93f,4);
                Band(baseCourse,Up*((h+3.31f)*.5f),4.73f,h-3.31f,sand,.53f,4);
                for(int k=0;k<4;k++)
                {
                    var rot=Quaternion.Euler(0,k*90,0);
                    var dir=rot*Vector3.forward;
                    var head=Up*(h-.31f)+dir*1.26f;
                    var toe=Up*3.44f+dir*2.36f;
                    baseCourse.Rib(toe,head,.429f,.188f,baseStone,5);
                    baseCourse.Rib(toe+.26f*dir,head+.116f*dir,.108f,.054f,Gilt,5);
                    for(int j=0;j<6;j++)
                    {
                        var rune=Vector3.Lerp(toe,head,.21f+j*.102f);
                        baseCourse.Block(rune+dir*.31f,new(1.29f-.099f*j,.18f,.21f),Sun,.76f,4,90*k);
                        baseCourse.Block(rune+dir*.31f+Up*.22f,new(.24f,.46f,.24f),Sun,.11f,4,90*k);
                    }
                }
                Band(baseCourse,Up*h,2.97f,.41f,red,1,4);
                var support=Place(baseCourse,"Saffron obelisk",p,tilt,9);
                var cap=new Masonry();
                var peak=p+tilt*(Up*h);
                Band(cap,Up*.66f,2.86f,.93f,baseStone,.93f,4);
                Band(cap,Up*1.39f,2.65f,.59f,Sun,.94f,4);
                Band(cap,Up*3.69f,2.87f,4.18f,Gilt,.018f,4);
                var fire=new LanternGlass();
                fire.Add(Up*1.36f,6.2f,Sun*.54f,LanternGlass.Kind.Halo);
                fire.Add(Up*5.76f,4.13f,Sun*.48f);
                Place(cap,"Saffron pyramidion",peak,tilt,4,support,fire);
            }
            // A buried solar wheel, with its missing segment facing the dunes.
            var wheel=new Masonry();
            var centre=Up*1.21f;
            Arch(wheel,centre,6.92f,1.41f,2.38f,red,32,-.32f,PI+.22f);
            Arch(wheel,centre+Vector3.forward*1.23f,6.69f,.52f,.34f,Gilt,32,-.32f,PI+.22f);
            for(int j=0;j<=12;j++)
            {
                var arm=Arc(PI*j/12);
                var crown=centre+arm*(j%3==0?10.64f:9.1f);
                wheel.Rib(centre+arm*8,crown,.424f,.022f,baseStone,4);
                wheel.Rib(centre+arm*6.19f,centre+arm*7.07f,.022f,.36f,Gilt,4);
            }
            Band(wheel,centre+Up*6.53f,1.47f,2.75f,Sun,.21f,6);
            var sun=new LanternGlass();
            sun.Add(centre+Up*6.28f,8.5f,Sun*.43f);
            Place(wheel,"Sun cradle",site+facing*Vector3.back*4,facing,8,null,sun);
            for(int i=0;i<7;i++)
            {
                var q=site+facing*new Vector3((i%2==0?1:-1)*6.22f,0,7+i/2*5.12f);
                if(Reserved(q.x,q.z,2) || RoadDistance(q.x,q.z)<5)continue;
                var plinth=new Masonry();
                Band(plinth,Up*(-.27f),3.41f,3.73f,red,.76f,4);
                Band(plinth,Up*1.78f,2.72f,.47f,baseStone,.83f,4);
                float height=1.91f+1.34f*Cos(3.81f*i);
                Band(plinth,Up*(1.88f+height*.5f),2.14f,height,sand,.41f,4);
                Place(plinth,"Buried processional",At(q.x,q.z,-.86f),facing*Quaternion.Euler(2*i,0,15*Sin(i)),4);
            }
        }

        internal void Abbey()
        {
            var site=At(236,-393);
            var facing=Quaternion.Euler(0,-51,0);
            var left=Beacon(site+facing*Vector3.left*5.11f,facing,11.17f,2.71f,9.4f,Chalk,Verdigris,Ice,"Alpine cloister");
            var right=Beacon(site+facing*Vector3.right*5.11f,facing,11.17f,2.71f,6.8f,Chalk,Verdigris,Ice,"Alpine cloister");
            var facade=new Masonry();
            var accent=new LanternGlass();
            var centre=Up*6.88f;
            Arch(facade,centre,4.24f,1.1f,2.39f,Chalk,22);
            Arch(facade,centre+Vector3.forward*1.22f,4.46f,.27f,.44f,Slate,22);
            var window=Up*14.21f;
            Arch(facade,window,2.41f,.48f,1.21f,Chalk,26,0,Tau);
            Hoop(facade,window,2.38f,.13f,Gilt);
            Hoop(facade,window,.62f,.17f,Verdigris,16);
            for(int i=0;i<9;i++)
            {
                var arm=Arc(i*Tau/9);
                var seed=window+arm*1.51f;
                Hoop(facade,seed,.58f,.082f,Bronze,10);
                facade.Rib(window+arm*.52f,seed,.16f,.071f,Verdigris);
                facade.Rib(seed,window+arm*2.43f,.049f,.104f,Verdigris);
                Band(facade,seed,.271f,.66f,Ice,.44f);
            }
            Band(facade,window,.59f,1.25f,Ice,.37f);
            accent.Add(window,4.7f,Ice*.43f);
            for(int side=-1;side<=1;side+=2)
            {
                var start=Up*10.5f+Vector3.right*side*4.71f;
                var tip=Up*18.79f;
                facade.Rib(start,tip,.46f,.22f,Chalk,8);
                facade.Rib(start+Up*.43f,tip+Up*.43f,.19f,.15f,Bronze);
                for(int j=0;j<8;j++)
                    Band(facade,Vector3.Lerp(start,tip,j/8f)+Up*.52f,.47f,1.78f,Chalk,.044f,6);
            }
            Band(facade,Up*20.28f,.52f,3.57f,Bronze,.017f);
            var arch=Place(facade,"Rose window",site,facing,6,left,accent);
            right.above.Add(arch);
            for(int i=0;i<6;i++)
            {
                var p=site+facing*new Vector3((i%2==0?1:-1)*5.11f,0,-5-i/2*5);
                var tracer=new Masonry();
                Column(tracer,4.71f+2.41f*Sin(4*i),1.35f,Chalk,Ice);
                Place(tracer,"Chapel aisle",At(p.x,p.z),facing,4);
            }
        }
    }
}
