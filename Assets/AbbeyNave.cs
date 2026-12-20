using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class HangingAbbey
{
    sealed partial class Works
    {
        void Facade(int s,int front)
        {
            var gates=new Masonry();
            var glow=new LanternGlass();
            const float sill=9.3f,w=.871f,h=7.19f;
            foreach(int side in Sides)
            {
                var baseAt=R*6.36f*side;
                Pier(gates,baseAt,6.4f,1.21f,Bone);
                Light(gates,glow,R*5.9f*side+U*3.64f+F*1.82f,1.26f,Fire);
                Arcade(gates,side<0?-16:7,side<0?-7:16,-.09f,21.59f,2.73f,sill,h,w,
                    new[]{side*10.449f-1.193f,side*10.449f+1.193f});
                gates.Block(R*11.49f*side+U*21.49f,new(9.56f,.67f,3.11f),Bone);
                gates.Block(R*11.49f*side+U*8.51f,new(9.36f,.444f,3.27f),Bone,.89f);
                gates.Block(R*11.49f*side+U*8.12f,new(9.16f,.31f,2.97f),Flint);
                gates.Block(R*11.49f*side+U*.48f,new(9.26f,1.29f,3.34f),Ash,.956f);
                foreach(int k in Sides)
                {
                    Vector3 niche=R*(side*10.449f+k*1.193f);
                    Lancet(gates,niche+U*5.25f,.895f,1.74f,.127f,3.17f,Bone,6);
                    foreach(int edge in Sides)
                        gates.Block(niche+R*.956f*edge+U*3.04f,new(.121f,4.44f,3.17f),Bone);
                    Stone(gates,Flint,F*3.01f,niche+U*1.212f,niche+R*.682f+U*5.22f,
                        niche+U*6.416f,niche-R*.682f+U*5.22f);
                }
                // On either approach the court opens onto two side
                // routes. The matching relief recurs at the actual stair.
                var plaque=R*side*9.256f+U*4.83f+F*1.52f;
                StairRelief.Add(gates,plaque,F,U,1.967f,side>0);
                var arm=R*side*11.642f+U*4.83f+F*1.526f;
                var tint=side>0?Gold:Enamel;
                Beam(gates,arm-R*side*.493f,arm+R*side*.468f,.164f,.162f,tint);
                foreach(int k in Sides)
                    Beam(gates,arm+U*k*.394f,arm+R*side*.465f,.186f,.164f,tint);
                Beam(gates,R*15.21f*side+U*20.81f,U*39,.972f,2.71f,Bone);
                Beam(gates,R*15.21f*side+U*20,U*37.7f,.29f,3.02f,Gold);
                Tower(side*15.47f,s,front==1?51.4f:44.36f,2.667f,side+1,"Stair belfry");
                var wing=new Masonry();
                wing.Block(U*4.47f,new(13.7f,9.36f,2.17f),Grey);
                wing.Block(U*9.1f,new(13.95f,.46f,2.44f),Bone);
                foreach(int j in Sides)Pier(wing,R*(j*5.71f)+U*9.25f,8.52f,.961f,Grey);
                Lancet(wing,U*15.7f,5.46f,6.65f,1.124f,2.21f,Bone);
                Pier(wing,-R*side*5.83f,9.7f,1.11f,Bone);
                Place(wing,"Gallery portal",P(side*22.6f,0,s),6,front==1?0:180);
            }
            Gable(gates);
            Needle(gates,U*38.1f,.738f,6.87f);
            var foundation=Place(gates,"Narthex",P(0,0,s),9,front==1?0:180,emit:glow);
            foreach(int side in Sides)
            {
                Window(foundation,side*9.256f,sill,w,h,Sapphire,Citrine,front==1?-1:0);
                Window(foundation,side*11.642f,sill,w,h,Peacock,Garnet,front==1?-1:0);
            }
            Fanlight(foundation);
            var rose=new Masonry();
            var halos=new LanternGlass();
            Wheel(rose,U*24.46f);
            foreach(int side in Sides)halos.Add(U*24.46f+F*side*1.46f,7.61f,Opal*.116f,LanternGlass.Kind.Halo);
            Place(rose,"Vesper rose",P(0,0,s),5,front==1?0:180,foundation,Fabric.Glass,halos);
            Screen(front==1?Lattice:Choir,P(0,0,s),10.94f,7.68f,0,5,front==1?Fabric.Wood:Fabric.Iron);
        }
        void BaySide(int sign,int lo,int hi)
        {
            float span=hi-lo;
            var bay=new Masonry();
            const float sill=11.594f,w=1.02f,h=5.162f;
            int n=FloorToInt(span/4.3f);
            var centres=new float[n];
            for(int i=0;i<n;i++)centres[i]=(i+.5f)*span/n-span*.5f;
            Arcade(bay,-span*.5f,span*.5f,-.169f,20.691f,1.84f,sill,h,w,centres);
            bay.Block(U*1.061f,new(span+.12f,2.26f,2.58f),Flint,.92f);
            foreach(float y in new[]{8.76f,10.03f,19.82f,20.63f})
                bay.Block(U*y,new(span+.073f,.412f,2.27f),Bone,.97f);
            var where=P(sign*30,0,(lo+hi)*.5f);
            var lower=Place(bay,"Vesper aisle",where,7,90);
            for(int i=0;i<n;i++)
            {
                int phase=(i+lo/3)%4;
                var field=phase switch {0=>Sapphire,1=>Citrine,2=>Garnet,_=>Peacock};
                Window(lower,centres[i],sill,w,h,field,phase==1?Garnet:Citrine,sign<0?1:0);
            }
            var roof=new Masonry();
            // Local +Z points east. Pitch up towards the nave, so that
            // the high edge rests on its shafts and the eaves face the yard.
            float ridge=-sign*19.97f;
            Stone(roof,Slate,Vector3.right*span,new(0,20.47f,0),new(0,26.28f,ridge),
                new(0,26.92f,ridge),new(0,21.11f,0));
            roof.Block(U*26.52f+F*ridge,new(span,.94f,.66f),Flint);
            foreach(int end in Sides)
            {
                var foot=new Vector3(span*.42f*end,0,0);
                Needle(roof,foot+U*20.68f,.913f,7.33f);
                roof.Rib(foot+U*21.1f,foot+U*26.92f+F*ridge,.282f,.244f,Gold);
                roof.Rib(foot+U*20.47f,foot+U*26.28f+F*ridge,.344f,.326f,Bone);
                var spring=foot+U*19.414f;
                var tip=foot+U*26.25f+F*ridge;
                roof.Rib(spring,tip,.373f,.17f,Flint,6);
                // Paired curved braces carry the riven ends over the gaps
                // between the high vaults. Both feet bear on the wall.
                var joint=spring;
                for(int k=1;k<=5;k++)
                {
                    float t=k/5f;
                    var brace=Vector3.Lerp(spring,tip,t)-U*6.839f*t*(1-t);
                    roof.Rib(joint,brace,.233f,.234f,Bone,6);
                    if(k==2 || k==3)
                        roof.Rib(brace,foot+F*(ridge*t)+U*(20.45f+5.83f*t),.14f,.143f,Gold);
                    joint=brace;
                }
            }
            Place(roof,"Aisle roof",where,5,90,lower);
        }

        Section HighVault(int s,int bay)
        {
            var piers=new Section[2];
            for(int side=0;side<2;side++)
            {
                int sign=side*2-1;
                var shaft=new Masonry();
                Pier(shaft,Vector3.zero,22.31f,1.54f,Grey);
                Column(shaft,U*4.169f,1.79f,.168f,Gold);
                Column(shaft,U*20.08f,1.89f,.812f,Flint,1.18f);
                foreach(float y in new[]{4.44f,9.51f,15.82f})
                {
                    Column(shaft,U*y,1.704f,.308f,Bone,.929f);
                    Column(shaft,U*(y+.204f),1.604f,.087f,Gold);
                }
                for(int i=0;i<4;i++)
                {
                    var d=Arm((i+.5f)*PI*.5f);
                    var sideFace=Vector3.Cross(U,d)*.38f;
                    var q=d*1.479f+U*12.985f;
                    Stone(shaft,Flint,d*.179f,q-U*3.216f,q+sideFace+U*.85f,
                        q+U*2.28f,q-sideFace+U*.85f);
                    var tip=q+d*.11f+U*.797f;
                    Stone(shaft,Gold,d*.113f,tip-U*1.861f,tip+sideFace*.53f,
                        tip+U*.77f,tip-sideFace*.53f);
                }
                foreach(int edge in Sides)
                    shaft.Rib(U*16.2f,U*22.23f+F*4.181f*edge,.47f,.376f,Flint,7);
                int row=Clamp((int)((s-42)/9.5f),0,7);
                piers[side]=Place(shaft,"Nave shaft",P(sign*10,0,s),8,below:deck[side==0?2:3,row]);
            }
            var span=new Masonry();
            Lancet(span,U*21.2f,9.63f,12.27f,1.58f,2.93f,Grey);
            Lancet(span,U*21.11f,9.41f,12.14f,.419f,3.17f,Gold);
            foreach(int sign in Sides)
            {
                Beam(span,R*(sign*11.13f)+U*21.26f,U*36.29f,1.18f,1.32f,Bone);
                Needle(span,R*(sign*10)+U*22.02f,.716f,bay%2==0?9.31f:6.11f);
                if(bay%2==0)
                {
                    var spur=new Masonry();
                    var q=R*(sign*36.66f);
                    Pier(spur,q,16.52f,1.31f,Grey);
                    foreach(int face in Sides)
                    {
                        var root=q+F*face*1.283f;
                        Lancet(spur,root+U*10.67f,.685f,1.82f,.199f,.606f,Bone,5);
                        foreach(int k in Sides)
                            Column(spur,root+R*k*.78f+U*7.643f,.139f,6.17f,Bone,.92f,6);
                        Stone(spur,Flint,F*.188f,root+U*4.42f,root+R*.625f+U*10.53f,
                            root+U*11.79f,root-R*.625f+U*10.53f);
                        spur.Block(root+U*4.592f,new(2.07f,.323f,.771f),Bone,1.087f);
                        var gem=root+F*face*.133f+U*10.107f;
                        Stone(spur,Gold,F*.227f,gem-U*2.67f,gem+R*.391f,gem+U*1.193f,gem-R*.391f);
                    }
                    // The path passes the inside of the flying buttress.
                    Lancet(spur,R*sign*23.3f+U*13.64f,12.89f,10.41f,.986f,1.65f,Bone);
                    Beam(spur,q+U*16.21f,R*(sign*10)+U*26.91f,1.247f,2.13f,Grey);
                    Beam(spur,q+U*16.84f,R*(sign*10)+U*27.54f,.242f,2.29f,Bone);
                    Beam(spur,q+U*15.64f,R*(sign*10)+U*26.34f,.187f,2.227f,Gold);
                    foreach(int j in new[]{1,3,5})
                    {
                        var foot=Vector3.Lerp(q+U*16.783f,R*(sign*10)+U*27.483f,j/6f);
                        Needle(spur,foot,.384f,j==1?4.76f:2.711f);
                    }
                    Needle(spur,q+U*16.43f,1.07f,9.02f);
                    Place(spur,"Flying buttress",P(0,0,s),6);
                }
            }
            var load=Place(span,"Crown vault",P(0,0,s),6,below:piers[0]);
            piers[1].above.Add(load);
            return load;
        }

        partial void BuildBasilica()
        {
            Facade(34,1);Facade(126,-1);
            foreach(int sign in Sides)
            {
                BaySide(sign,34,44);BaySide(sign,56,74);
                BaySide(sign,86,100);BaySide(sign,111,116);BaySide(sign,124,128);
                foreach(int door in new[]{50,80,106,120})
                {
                    var bay=new Masonry();
                    float wide=door==120?3.56f:door==106?5.1f:5.64f;
                    float sill=door==106?23.7f:door==120?6.67f:15.54f;
                    Lancet(bay,U*sill,wide,wide*1.31f,.94f,2.51f,Bone);
                    foreach(int end in Sides)
                        Pier(bay,R*end*(wide+.62f),sill,.735f,Grey);
                    Place(bay,"Transept arch",P(30*sign,0,door),5,90);
                }
            }
            var rhythm=new[]{42,60,72,93,119};
            Section bearing=null;
            for(int i=0;i<rhythm.Length;i++)
            {
                var vault=HighVault(rhythm[i],i);
                if(i==2)bearing=vault;
                if(i is 1 or 3)continue;
                float span=i==0?18:i==2?18:12;
                var slate=new Masonry();
                foreach(int side in Sides)
                {
                    var a=R*(side*14.17f)+U*20.82f;
                    Stone(slate,Slate,F*span,a,a+U*.766f,U*38.08f,U*37.33f);
                    for(int n=0;n<4;n++)
                    {
                        var q=F*((n-1.5f)*span/4);
                        slate.Rib(q+a+U*.71f,q+U*38.15f,.214f,.172f,Iron,6);
                    }
                }
                slate.Block(U*38.07f,new(.48f,.34f,span),Gold);
                Place(slate,"Riven roof",P(0,0,rhythm[i]),5,below:vault);
            }
            Vesper(bearing);
        }
        void Vesper(Section basePart)
        {
            var chains=new Masonry();
            for(int i=0;i<6;i++)
            {
                var d=Arm(i*Tau/6);
                chains.Rib(U*18+d*4.86f,U*34+d*9.83f,.138f,.175f,Iron,6);
                for(int n=0;n<8;n++)
                {
                    var q=Vector3.Lerp(U*18+d*4.86f,U*34+d*9.83f,(n+.5f)/8);
                    Column(chains,q,.245f,.286f,Gold,.89f,6);
                }
            }
            var mount=Place(chains,"Six chains",P(0,0,80),4,below:basePart,substance:Fabric.Iron);
            var lamp=new Masonry();
            var flare=new LanternGlass();
            for(int i=0;i<14;i++)
            {
                Vector3 a=Arm(i*Tau/14),b=Arm((i+1)*Tau/14);
                lamp.Rib(U*1.8f+a*4.91f,U*1.8f+b*4.91f,.232f,.232f,Gold,6);
                lamp.Rib(U*1.8f+a*4.91f,U*.2f+b*3.87f,.117f,.116f,Iron);
                lamp.Rib(U*.2f+b*3.87f,U*1.8f+b*4.91f,.121f,.117f,Gold);
                lamp.Rib(U*.2f+a*3.87f,U*.2f+b*3.87f,.177f,.177f,Gold,6);
                Light(lamp,flare,U*2.54f+a*4.91f,.81f,Fire);
            }
            Column(lamp,U*1.81f,1.76f,2.76f,Gold,.46f,12);
            Column(lamp,U*3.63f,.391f,3.14f,Iron,.45f);
            Light(lamp,flare,U*.014f,2.16f,Opal);
            Place(lamp,"The hanging pyx",P(0,16,80),4,below:mount,substance:Fabric.Iron,emit:flare);
        }
    }
}
