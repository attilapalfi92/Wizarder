using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal static partial class Dawnwatch
{
    sealed partial class Theatre
    {
        partial void Towers()
        {
            foreach(int s in Both)BellSpire(s);
            // A band of engraved white and bronze keys around an open
            // circle of untouched snow. Leave the northern entrance clear.
            for(int k=-5;k<=5;k++)
            {
                var keys=new Masonry();
                for(int j=0;j<8;j++)
                {
                    float a=k*22+j*2.75f-11;
                    float r=j%4==0?13.78f:j%2==0?14.12f:14.49f;
                    Wedge(keys,a+.073f,a+2.6f,r,15.52f,-.15f,.024f,j%2==0?Ivory:Night);
                    Wedge(keys,a+.138f,a+2.53f,r+.088f,r+.186f,.003f,.034f,Brass);
                    if(j%4!=0)continue;
                    var p=Arc(a+1.31f,14.59f,.023f);
                    keys.Block(p,new(.237f,.029f,.237f),Gold,.93f,4,45-a);
                }
                Set(keys,"Ivory keys",5);
            }
        }
        void BellSpire(int side)
        {
            var start=N(side*34.21f,0,35.42f);
            var axis=new Vector3(side*.932f,0,.362f).normalized;
            var face=Vector3.Cross(axis,Y)*side;
            var pedestal=new Masonry();
            Round(pedestal,start+Y*2.37f,2.54f,5.09f,Slate,.94f,10);
            Pillar(pedestal,start+Y*4.75f,1.54f,12.46f,Grey,10);
            for(int i=0;i<8;i++)
            {
                var d=Compass(i*PI*.25f);
                var p=start+d*1.86f+Y*5.05f;
                Bar(pedestal,p,p+Y*9.47f-d*.873f,.485f,.532f,Ivory,.623f);
                Pinnacle(pedestal,p+Y*5.61f,.31f,4.27f,Night);
            }
            var foot=Set(pedestal,"Chorus tower",8);
            var sides=new Masonry();
            var jewels=new LanternGlass();
            var ring=start+Y*27.31f+axis*2.56f;
            var basePoint=start+Y*16.24f;
            var mount=ring+Y*6.31f;
            Arch(sides,ring,axis,5.11f,5.11f,1.03f,2.08f,Ivory,32,0,Tau);
            Arch(sides,ring+face*1.11f,axis,5.46f,5.46f,.267f,.294f,Gold,32,0,Tau);
            Arch(sides,ring,axis,4.61f,4.61f,.124f,1.42f,Bronze,32,0,Tau);
            foreach(int sign in Both)
            {
                var rim=ring+axis*(5.61f*sign);
                Bar(sides,basePoint,rim,2.67f,2.77f,Slate,.531f);
                Bar(sides,basePoint+face*1.46f,rim+face*.881f,.311f,.354f,Gold);
                Bar(sides,rim,mount,1.43f,1.96f,Bronze,.618f);
                Bar(sides,mount+axis*(1.44f*sign),mount-Y*1.56f,.871f,1.44f,Grey);
                Pinnacle(sides,rim,.561f,8.51f,Night);
            }
            for(int k=0;k<16;k++)
            {
                float a=k*PI/8;
                var d=axis*Cos(a)+Y*Sin(a);
                sides.Rib(ring+d*4.63f,ring+d*5.54f,.091f,.146f,Brass);
                if(k%2==0)Gem(sides,jewels,ring+5.61f*d+face*1.31f,.334f,Amber,4.39f);
            }
            var frame=Set(sides,"Boreal crown",5,foot,emit:jewels);
            var pendulum=new Masonry();
            var lamp=new LanternGlass();
            pendulum.Rib(mount,ring,.104f,.069f,Gold);
            Gem(pendulum,lamp,ring,1.48f,Opal,6.43f);
            foreach(int s in Both)Round(pendulum,ring+Y*(s*2.17f),.292f,.73f,Gold,.49f);
            Set(pendulum,"Boreal heart",2,frame,Fabric.Glass,lamp);

            var cap=new Masonry();
            var flame=new LanternGlass();
            Round(cap,mount,2.07f,.82f,Bronze,.83f,10);
            Pinnacle(cap,mount,1.71f,27.34f,Night);
            for(int i=0;i<8;i++)
            {
                var d=Compass(i*PI*.25f);
                var p=mount+d*1.17f;
                float height=i%2==0?15.2f:9.37f;
                Bar(cap,p,p+Y*height+d*2.25f,.673f,.66f,Gold,.043f);
            }
            Gem(cap,flame,mount+Y*27.41f,.76f,Amber,9.87f);
            var top=Set(cap,"Boreal needle",4,frame,emit:flame);
            var frost=new Masonry();
            for(int k=-3;k<=3;k++)
            {
                var p=mount+face*(.413f*k);
                var end=p+axis*(1.68f*k)+Y*(22.46f-3.67f*Abs(k));
                Crystal(frost,p,end,.84f);
            }
            Set(frost,"Frozen diadem",3,top,Fabric.Glass,finish:ice);
        }
    }
}
