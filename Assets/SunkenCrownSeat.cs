using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        internal void Interior()
        {
            Treasury(true);
            Treasury(false);
            WaterClock();
            Meridian();
            Channels();
            ThroneDais();
            Diadem();
        }

        void Treasury(bool high)
        {
            float x=high?-75:43, z=high?85:84;
            float floor=high?8:0;
            const float height=7.43f;
            var p=P(x,floor,z);
            Section baseCourse=null;
            if(high)
            {
                var support=Arcade(P(x,0,z),8,18,90);
                baseCourse=Deck(p,14,20,0,support,false,false,"Vault of the ebb");
            }
            else
            {
                var tiles=new Masonry();
                tiles.Block(-U*.143f,new(14,.421f,20),Sand);
                foreach(int s in Sides)tiles.Block(R*(s*4.2f)+U*.05f,new(.486f,.084f,20),Jade);
                Place(tiles,"Vault of the flood",p,5);
            }
            void Wall(float a,float b,float f,bool along)
                =>Rampart(a,b,f,height,along,floor,true,baseCourse);
            if(high)
            {
                Wall(z-10,z+10,x-7,true);
                Wall(z-10,z-2.4f,x+7,true);
                Wall(z+2.4f,z+10,x+7,true);
                foreach(int s in Sides)Wall(x-7,x+7,z+10*s,false);
                Portal(P(x+7,floor,z),2.4f,height,90,SecretDoors[0],baseCourse);
            }
            else
            {
                Wall(x-7,x+7,z+10,false);
                Wall(x-7,x-2.4f,z-10,false);
                Wall(x+2.4f,x+7,z-10,false);
                foreach(int s in Sides)Wall(z-10,z+10,x+s*7,true);
                Portal(P(x,floor,z-10),2.4f,height,0,SecretDoors[1]);
            }
            var guard=new Masonry();
            var glow=high?Aqua:Amber;
            foreach(int s in Sides)
            {
                Pillar(guard,R*(s*3.196f),height,1.195f,true);
                guard.Block(U*2.3f+R*(s*1.875f),new(.266f,4.61f,.26f),Gold,.31f);
                Drum(guard,U*4.84f+R*(s*1.875f),.27f,.641f,glow,.31f);
            }
            guard.Block(U*2.23f-F*.39f,new(4.763f,4.46f,.694f),Blue,.829f);
            Iris(guard,U*2.48f,1.85f,glow);
            var back=high?p-4.637f*R:p-7.12f*F;
            var jamb=Place(guard,"Vault of the two tides",back,6,high?90:0,baseCourse);
            var roof=new Masonry();
            foreach(int s in Sides)
            {
                roof.Block(R*(s*5.719f),new(3.27f,.83f,20.946f),Blue);
                roof.Block(F*(s*7.135f),new(8.289f,.83f,6.674f),Clay);
                roof.Block(F*(s*6.47f)-U*.59f,new(14.162f,.38f,.558f),Gold);
                roof.Block(R*(s*4.719f)-U*.59f,new(.551f,.38f,20.914f),Lime);
            }
            for(int i=0;i<8;i++)Pillar(roof,Radial(i*Tau/8)*4.71f,2.237f,.764f);
            Cupola(roof,U*2.207f,11.1f,high?Jade:Blue);
            Place(roof,"Tide vault skylight",p+U*height,5,under:jamb);
        }

        // Split the two annular floors into eight independent radial wedges.
        // The outer decorative course sits just proud of the sand or tile.
        void Pavement(float at,float radius,bool dry)
        {
            for(int j=0;j<8;j++)
            {
                var wedge=new Masonry();
                for(int t=0;t<4;t++)
                {
                    float angle=(4*j+t)*Tau/32;
                    var a=Radial(angle);var b=Radial(angle+Tau/32);
                    void Arc(float inner,float outer,float y,float d,Color tint)
                    {
                        Vector3 o=U*(y-d*.5f);
                        Slab(wedge,tint,U*d,o+a*inner,o+a*outer,o+b*outer,o+b*inner);
                    }
                    Arc(1.607f,radius,.07f,.35f,t%2==0?Sand:Lime);
                    Arc(radius-1.712f,radius-.458f,.088f,.115f,t%2==0?Blue:Jade);
                    Arc(radius-1.951f,radius-1.738f,.092f,.144f,Gold);
                    Arc(3.912f,4.317f,.088f,.11f,Blue);
                    Vector3 across=Radial(angle+PI/32);
                    Slab(wedge,t%2==0?Gold:Silt,U*.091f,
                        a*4.347f+U*.043f,across*(radius-(t%2==0?2.27f:5.613f))+U*.043f,b*4.347f+U*.043f);
                    if(!dry)continue;
                    Arc(radius-.147f,radius+.756f,j%2==0?2.462f:1.473f,2.975f,Silt);
                    Arc(radius-.291f,radius+.932f,j%2==0?2.585f:1.601f,.249f,Jade);
                }
                Place(wedge,dry?"Empty cistern":"Dial of the crown",P(0,0,at),dry?5:3);
            }
            var centre=new Masonry();
            Drum(centre,-U*.14f,3.286f,.421f,Gold,1,16);
            Place(centre,"Pivot of the dial",P(0,0,at),4);
        }
        void WaterClock()
        {
            Pavement(86,9.149f,true);
            Pavement(145,14.763f,false);
            var clock=new Masonry();
            Drum(clock,U*.496f,7.47f,1.01f,Silt,.89f,12);
            Drum(clock,U*1.25f,6.719f,.617f,Blue,.918f,12);
            Drum(clock,U*2.49f,4.673f,2.33f,Clay,.722f,12);
            Drum(clock,U*3.687f,3.48f,.467f,Lime,1.782f,12);
            Drum(clock,U*4.171f,6.31f,.624f,Jade,.925f,12);
            for(int j=0;j<8;j++)
            {
                var d=Radial(Tau*j/8);
                clock.Rib(d*3.315f+U*1.54f,d*2.415f+U*4.227f,.334f,.176f,Bronze);
                clock.Rib(d*2.572f+U*4.3f,d*4.571f+U*7.816f,.415f,.038f,Gold,6);
                clock.Rib(d*3.116f+U*4.374f,d*3.963f+U*6.78f,.157f,.201f,Verdigris,6);
            }
            var pivot=Place(clock,"Dry water clock",P(0,0,86),7);
            var hand=new Masonry();
            Band(hand,Vector3.zero,4.305f,.582f,1.109f,Bronze,32);
            Band(hand,Vector3.zero,4.106f,.182f,.646f,Aqua,32);
            Iris(hand,Vector3.zero,3.635f,RedGlass);
            hand.Block(U*.8f,new(.517f,10.72f,.694f),Gold,.23f);
            var dial=Place(hand,"Tidal hand",P(0,8.697f,86),4,under:pivot,material:Fabric.Iron);
            Glow(dial,F*.376f,6.192f,RedGlass*.514f);
            Escapement(dial,pivot);
        }

        void Meridian()
        {
            for(int run=0;run<2;run++)
            {
                float start=run==0?0:97;
                float end=run==0?75:130;
                int n=CeilToInt((end-start)/13);
                float d=(end-start)/n;
                for(int i=0;i<n;i++)
                {
                    var tile=new Masonry();
                    tile.Block(-U*.138f,new(9.164f,.417f,d),Sand);
                    foreach(int s in Sides)
                    {
                        tile.Block(R*(s*4.334f)+U*.036f,new(.471f,.097f,d),Silt);
                        tile.Block(R*(s*3.887f)+U*.038f,new(.231f,.099f,d),Jade);
                        tile.Block(R*(s*1.716f)+U*.026f,new(.142f,.124f,d),Lime);
                        for(int j=0;j<5;j++)
                        {
                            var spot=R*(s*3.42f)+U*.042f+F*(d*(j-2)*.192f);
                            tile.Block(spot,new(.391f,.088f,.391f),j%2==0?Blue:Lime,1,4,45);
                        }
                    }
                    Place(tile,"Meridian paving",P(0,0,start+d*(i+.5f)),3);
                }
            }
        }

        // The throne backs onto an open crown. The entire appliance is
        // suspended from masonry bearings. There is no floating shell.
        void ThroneDais()
        {
            var plinth=new Masonry();
            for(int j=0;j<7;j++)
                plinth.Block(U*(.251f+j*.511f),new(16-j*1.26f,.527f,6.22f-j*.243f),
                    j%2==0?Silt:Lime,.989f,8);
            plinth.Block(U*4.183f,new(5.134f,1.268f,3.418f),Blue,.841f);
            plinth.Block(U*5.93f-F*.914f,new(3.924f,3.487f,1.482f),Blue,.622f);
            foreach(int side in Sides)
            {
                plinth.Block(R*(side*2.051f)+U*5.077f,new(.675f,2.242f,2.821f),Gold,.69f);
                Pillar(plinth,R*(side*5.263f)-F*.615f+U*1.49f,10.846f,1.83f,true);
            }
            Iris(plinth,U*6.011f+F*.014f,1.254f,Aqua);
            var throne=Place(plinth,"Sun throne",P(0,0,161),9);
            var top=new Masonry();
            Bow(top,U*12.19f,5.44f,2.868f,1.391f,2.439f,true);
            top.Block(U*16.512f,new(9.857f,1.741f,2.641f),Bronze,.768f);
            Place(top,"Seat of the clock",P(0,0,161),6,under:throne);
        }
        void Diadem()
        {
            Section bearing=null;
            foreach(int side in Sides)
            {
                var column=new Masonry();
                Pillar(column,Vector3.zero,15.6f,6.132f,true);
                column.Block(U*1.184f,new(10.2f,2.78f,8.339f),Blue,.942f,8);
                Drum(column,U*14.986f,6.533f,1.675f,Jade,1.415f,12);
                var first=Place(column,"Royal cistern",P(side*17.817f,0,161),12);
                var shaft=new Masonry();
                Pillar(shaft,Vector3.zero,15.947f,4.891f,true);
                Drum(shaft,U*15.847f,6.111f,1.412f,Sand,1.217f,12);
                var shoulder=R*(-side*5.753f);
                shaft.Rib(U*4.174f,shoulder+U*11.682f,1.07f,.719f,Jade,8);
                shaft.Rib(U*14.72f,shoulder+U*12.763f,.847f,.731f,Gold,8);
                var top=Place(shaft,"Crown pillar",P(side*17.817f,15.573f,161),10,under:first);
                var pavilion=new Masonry();
                for(int k=0;k<8;k++)
                    Pillar(pavilion,Radial(k*Tau/8)*2.996f,5.766f,.879f);
                Drum(pavilion,U*2.779f,2.543f,5.44f,Aqua,.517f);
                Cupola(pavilion,U*5.731f,8.915f,Blue);
                Place(pavilion,"Royal lamp",P(side*17.817f,31.846f,161),6,under:top);

                // Each quarter arc carries its own teeth and remains a
                // distinct target. The left and right yokes meet in the eye.
                foreach(int sign in Sides)
                {
                    var arc=new Masonry();
                    float start=(side<0?PI:0)-PI*.25f+sign*PI*.25f;
                    Band(arc,Vector3.zero,10.191f,2.206f,2.371f,Blue,12,start,PI*.5f);
                    Band(arc,Vector3.zero,12.256f,.718f,2.915f,Gold,12,start,PI*.5f);
                    Band(arc,Vector3.zero,10.061f,.397f,2.969f,Jade,12,start,PI*.5f);
                    Band(arc,Vector3.zero,9.466f,.246f,1.817f,Aqua,12,start,PI*.5f);
                    for(int k=0;k<6;k++)
                    {
                        float theta=start+PI*(k+.5f)/12;
                        var a=Wheel(theta);
                        var b=Vector3.Cross(a,F);
                        float tip=13.564f+Pow(Max(0,a.y),4)*(k%2==0?10.624f:6.923f);
                        Slab(arc,k%2==0?Gold:Jade,F*1.155f,a*11.163f,a*12.622f+b*1.117f,
                            a*tip,a*12.622f-b*1.117f);
                        Slab(arc,k%2==0?Amber:Aqua,F*2.947f,a*10.561f,a*11.43f+b*.47f,
                            a*12.04f,a*11.43f-b*.47f);
                        if(k%2==0)arc.Rib(a*10.132f,a*5.826f,.316f,.09f,Bronze,6);
                    }
                    var crown=Place(arc,"Evening diadem",P(0,28,161),7,under:top,material:Fabric.Iron);
                    if(side<0 && sign>0)bearing=crown;
                }
            }
            var star=new Masonry();
            Iris(star,Vector3.zero,6.012f,Aqua);
            Band(star,Vector3.zero,6.275f,.643f,1.221f,Gold,24);
            star.Block(U*2.327f,new(.633f,16.671f,1.041f),Gold,.362f);
            var lightwell=Place(star,"Crown star",P(0,28,161),5,under:bearing,material:Fabric.Iron);
            Glow(lightwell,F*.894f,14.62f,Aqua*.472f,LanternGlass.Kind.Signal);
        }
    }
}

internal sealed partial class ReviewObjects
{
    static partial void SunkenAnnex(Annex a)
    {
        a.Group("Sunken Crown",-32,108,new Vector2(728,-1273),0,.228f,23,
            "Sun throne","Seat of the clock","Royal cistern","Crown pillar","Royal lamp",
            "Evening diadem","Crown star","Dial of the crown","Pivot of the dial");
        a.Group("Seal of the ebb",-18,108,new Vector2(653,-1197),90,.327f,11,
            "Vault of the ebb","Vault of the two tides","Tide vault skylight","Gallery wall",
            "Fluted aqueduct pier","Keeper's arch",SunkenCrown.SecretDoors[0]);
        a.Sample("Processional steps",-10,108,"Processional steps",.473f);
        a.Group("Herald of the ebb",-35,132,new Vector2(738.488f,-1109.402f),-23,.938f,3,
            "Ibis plinth","Herald of the ebb");
        a.Group("Chamber of rain",-22,132,new Vector2(666,-1175.5f),0,.505f,7,
            "Canal gallery","Fluted aqueduct pier","Chamber of rain","Glazed rain vault",
            "Hour lamp","Banner of two currents");
        var clock=a.Group("Dry water clock",-10,132,new Vector2(728,-1216),90,.268f,22,
            "Empty cistern","Dry water clock","Tidal hand","Tide line","Sluice beacon",
            "Keeper's arch",SunkenCrown.Throne);
        SunkenCrownSluice.Study(clock);

        // Preserve each bay and its bearings as a working model. The
        // western break in the canal includes displaced tiles at its feet.
        void Bay(string title,float x,float east,float south,float facing,float scale,float radius,
            params string[] parts)
        {
            var p=SunkenCrown.P(east,0,south);
            a.Group(title,x,180,new Vector2(p.x,p.z),facing,scale,radius,parts);
        }
        Bay("Gate of twelve drops",-36,0,6,0,.294f,11,
            "Floodgate pylon","Floodgate lantern","Gate of twelve drops","Meridian paving");
        Bay("Canal bastion",-22,84,65,90,.417f,11,
            "Caravan arch","Canal bastion","Beacon cupola");
        Bay("The sluice of dawn",-8,0,36,0,.39f,8.4f,
            "Sun-baked rampart","Keeper's arch",SunkenCrown.Gate);
        Bay("Upper meridian",8,0,86,0,.414f,11,
            "West clock pier","East clock pier","The high meridian");
        Bay("Broken watercourse",22,-43,83.8f,90,.34f,10.5f,
            "Collapsed conduit","Fluted aqueduct pier","Silted watercourse","Discarded tiles");
        Bay("Seal of the flood",36,43,84,0,.362f,11,
            "Vault of the flood","Vault of the two tides","Tide vault skylight","Gallery wall",
            "Keeper's arch",SunkenCrown.SecretDoors[1]);
    }
}
