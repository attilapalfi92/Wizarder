using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Eastreach
{
    sealed partial class Builder
    {
        partial void Archive()
        {
            Vault(7,false);
            Vault(10,true);
        }

        // The first chamber is open to the light. The painted partition
        // across the rear is a separate, fragile section. Only that wall
        // guards the relic, so breaking it will not bring down the ceiling.
        void Vault(int index,bool mirror)
        {
            var at=Site(index);
            float half=mirror?5.39f:7.02f;
            float back=mirror?-6.35f:-7.27f;
            float front=4.33f;
            float divide=mirror?-1.91f:-2.16f;
            const float opening=2.27f;
            string wallName=mirror?"Mirror pavilion":"Canal archive";
            var shell=new Masonry();
            float z=(back+front)*.5f;
            shell.Block(new(0,3.31f,back),new(half*2+.82f,7.93f,1.15f),Brick);
            var lights=new LanternGlass();
            foreach(int s in new[]{-1,1})
            {
                shell.Block(new(s*half,3.21f,z),new(1.11f,7.93f,front-back),Ochre);
                float width=half-opening;
                shell.Block(new(s*(opening+width*.5f),3.36f,divide),new(width,7.33f,1.06f),Brick);
                shell.Block(new(s*(opening+width*.5f),3.36f,front),new(width,7.33f,1.27f),Clay);
                Column(shell,new(s*(opening+.52f),0,front+.64f),6.78f,1.075f,Bone);
                for(int j=0;j<6;j++)
                {
                    var arm=new Vector3(s*(half-.72f),1.12f+j*.773f,front+.68f);
                    shell.Block(arm,new(1.17f,.211f,.34f),j%3==2?Brass:Turquoise);
                    shell.Block(arm+U*.21f+R*(s*.26f),new(.237f,.311f,.37f),Basalt);
                }
                var lamp=new Vector3(s*(opening+.62f),1.88f,divide+.97f);
                shell.Block(lamp-U*.287f,new(.75f,.35f,.991f),Copper,.735f);
                Drum(shell,lamp,.474f,.457f,Source,.36f,8);
                lights.Add(lamp+U*.091f,2.47f,Source*.64f,LanternGlass.Kind.Flame);
                // The concealed chamber keeps a clear path through its
                // centre to the object on the floor behind the partition.
                for(int row=0;row<3;row++)
                {
                    var shelf=new Vector3(s*(half-1.14f),.71f+1.14f*row,(back+divide)*.5f);
                    shell.Block(shelf,new(1.291f,.15f,divide-back-.93f),Lapis);
                    for(int j=0;j<10;j++)
                    {
                        var scroll=shelf+F*((j-4.5f)*.303f)+U*.209f;
                        shell.Rib(scroll-R*.57f,scroll+R*.57f,.137f,.113f,
                            j%3==1?Clay:Bone,8);
                    }
                }
            }
            shell.Block(new(0,5.98f,divide),new(5.16f,2.32f,1.06f),Clay);
            shell.Block(new(0,6.42f,front),new(5.16f,1.54f,1.17f),Ochre);
            var entry=F*(front+.637f)+U*3.93f;
            Ring(shell,entry,1.911f,.63f,.89f,Brick,17,0,PI);
            Ring(shell,entry,1.84f,.11f,1.06f,Turquoise,17,0,PI);
            var walls=Install(shell,wallName,at,Quaternion.identity,6,lamps:lights);

            var cap=new Masonry();
            cap.Block(Vector3.zero,new(half*2+2.34f,1.24f,front-back+2.21f),Ochre,1.04f);
            if(mirror)
            {
                cap.Block(U*.732f,new(half*2+2.39f,.319f,front-back+2.26f),Turquoise);
                Cupola(cap,U*.921f,9.76f,6.38f,Lapis);
                Sun(cap,U*11.27f,1.94f,Ember);
            }
            else
            {
                for(int i=0;i<4;i++)
                {
                    float depth=front-back+1.98f-i*1.815f;
                    cap.Block(U*(1.21f+i*1.16f),new(2*half+2-i*2.56f,1.21f,depth),
                        i==2?Turquoise:Brick,.843f);
                }
                var crest=U*6.21f;
                Ring(cap,crest,1.76f,.923f,2.1f,Bone,17,0,PI);
                Drum(cap,crest-U*.23f,1.46f,2.37f,Brass,.041f,6);
            }
            Install(cap,mirror?"Prism cupola":"Archive roof",at+new Vector3(0,7.37f,z),Quaternion.identity,5,walls);

            var seal=new Masonry();
            var plate=mirror?Lapis:Turquoise;
            seal.Block(U*2.364f,new(4.558f,4.961f,.372f),plate);
            var emblem=U*2.427f+F*.257f;
            Ring(seal,emblem,1.81f,.166f,.243f,Brass,24);
            Ring(seal,emblem,1.347f,.169f,.113f,Brick,24);
            for(int i=0;i<7;i++)
            {
                float a=i*.89759f+.213f;
                var mid=emblem+Dial(a)*.67f;
                var end=emblem+Dial(a+.233f)*1.47f;
                seal.Rib(emblem,mid,.025f,.044f,Ember,4);
                seal.Rib(mid,end,.043f,.014f,Ember,4);
                seal.Rib(end,emblem+Dial(a)*2.182f,.014f,.037f,Ember,4);
            }
            Sun(seal,emblem+F*.037f,.72f,Ember);
            var halo=new LanternGlass();
            halo.Add(emblem+F*.216f,1.33f,Ember*.41f,LanternGlass.Kind.Halo);
            Install(seal,mirror?"Mirror seal":"Jade seal",at+F*divide,Quaternion.identity,2,walls,Fabric.Glass,halo);
            foreach(int side in new[]{-1,1})
            {
                Jar(at+new Vector3(3.82f*side,0,front+1.82f),side*47,.92f);
                Jar(at+new Vector3(3.13f*side,0,divide-1.74f),side*63,1.13f);
                Jar(at+new Vector3(2.67f*side,0,divide-2.66f),side*12,.81f);
            }
        }

        partial void Horizon()
        {
            var avenue=Site(8);
            var facing=Turn(116);
            Keeper(avenue+facing*R*8.43f,facing,false);
            Keeper(avenue-facing*R*8.43f,facing,false);
            Keeper(Site(11),Turn(-84),true);
            Sluice();
        }

        // The bird with the measuring reed is carved above each intake.
        // Its last surviving likeness on the outer road has lost its crown.
        void Keeper(Vector3 at,Quaternion face,bool broken)
        {
            var seat=new Masonry();
            for(int j=0;j<4;j++)
            {
                float w=9.6f-.58f*j;
                seat.Block(U*(.28f+.67f*j),new(w,.731f,w),j==1?Lapis:Ochre,.963f);
            }
            seat.Block(U*5.77f,new(6.83f,6.64f,6.92f),Clay,.719f);
            seat.Block(U*9.13f,new(6.14f,.94f,6.25f),Lapis,1.22f);
            seat.Block(U*9.84f,new(7.63f,.541f,7.71f),Bone);
            for(int i=0;i<4;i++)
            {
                var outward=Quarter(i);
                var side=Vector3.Cross(outward,U);
                for(int j=-2;j<=2;j++)
                {
                    var start=outward*3.46f+U*2.76f+side*j*1.08f;
                    var end=outward*2.56f+U*8.64f+side*j*.846f;
                    seat.Rib(start,end,.187f,.121f,j==0?Turquoise:Brick,7);
                }
            }
            var baseStone=Install(seat,"Flood keeper plinth",at,face,9);
            var bird=new Masonry();
            Drum(bird,U*1.729f,4.738f,3.591f,Lapis,.739f);
            Drum(bird,U*3.54f,3.683f,.437f,Brass,1.109f);
            Drum(bird,U*4.13f,4.017f,1.022f,Turquoise,.571f);
            foreach(int s in new[]{-1,1})
            {
                var foot=R*(1.09f*s)+F*2.23f;
                for(int i=-1;i<=1;i++)
                    bird.Rib(foot-U*.076f,foot+new Vector3(.48f*i,.11f,1.38f),.31f,.116f,Bone,8);
                bird.Rib(R*(1.83f*s)+U*3.56f-F*.24f,R*(2.19f*s)-F*3.18f,.68f,.35f,Turquoise,9);
                for(int i=0;i<9;i++)
                {
                    var start=new Vector3((1.57f+.088f*i)*s,3.57f-.057f*i,.94f-.34f*i);
                    var end=new Vector3((2.41f+.119f*i)*s,.347f-.08f*i,-1.34f-.293f*i);
                    bird.Rib(start,end,.477f,.121f,i%3==0?Bone:i%2==0?Lapis:Turquoise,7);
                }
            }
            var torso=Install(bird,"Flood keeper",at+U*10.07f,face,6,baseStone);
            var head=new Masonry();
            var jaw=U*3.83f+F*1.09f;
            head.Rib(-U*.51f,U*1.74f-F*.32f,1.174f,.823f,Lapis,12);
            head.Rib(U*1.61f-F*.32f,jaw,.817f,1.137f,Lapis,12);
            Drum(head,jaw,2.21f,1.64f,Basalt,1.091f);
            Drum(head,jaw+U*1.041f,2.51f,.621f,Turquoise,.59f);
            for(int k=0;k<8;k++)
            {
                Vector3 Beak(float t)=>jaw+F*(.74f+4.78f*t)-U*(.083f+.179f*t+1.71f*t*t);
                float a=k/8f,b=(k+1)/8f;
                head.Rib(Beak(a),Beak(b),.617f-.569f*a,.617f-.569f*b,k<2?Brass:Bone,9);
            }
            var eyes=new LanternGlass();
            foreach(int s in new[]{-1,1})
            {
                var eye=jaw+F*.527f+R*(1.041f*s)+U*.18f;
                Drum(head,eye,.598f,.487f,Ember,.87f,8);
                head.Rib(eye+U*.34f+F*.32f,eye+U*.58f-F*1.82f,.116f,.177f,Brass);
                eyes.Add(eye+R*.296f*s,1.97f,Ember*.671f,LanternGlass.Kind.Halo);
            }
            var disk=jaw+U*3.32f-F*.435f;
            Ring(head,disk,1.93f,.534f,.613f,Brass);
            Sun(head,disk,1.94f,Source);
            eyes.Add(disk+F*.49f,5.38f,Source*.647f,LanternGlass.Kind.Lens);
            if(!broken)
                Install(head,"Keeper's crown",at+U*14.52f,face,4,torso,lamps:eyes);
            else
                Install(head,"Keeper's crown",at+face*R*(-9.24f)+U*1.23f,face*Quaternion.Euler(0,0,-92),4);
        }

        void Sluice()
        {
            var at=Site(9);
            var face=Turn(-61);
            var supports=new Section[2];
            for(int i=0;i<2;i++)
            {
                float s=i*2-1;
                var pier=new Masonry();
                pier.Block(U*6.61f,new(4.76f,15.81f,8.761f),Ochre,.817f);
                for(int j=0;j<5;j++)
                {
                    float y=2.11f+j*2.81f;
                    pier.Block(U*y,new(5.24f-.184f*j,.384f,9.31f-.282f*j),j%2==0?Bone:Turquoise);
                }
                foreach(int f in new[]{-1,1})
                {
                    var low=F*f*4.35f;
                    var high=F*f*3.636f+U*14.63f;
                    pier.Rib(low,high,.497f,.359f,Brick,8);
                    pier.Rib(low+F*f*.45f,high+F*f*.34f,.116f,.064f,Brass);
                }
                supports[i]=Install(pier,"Sluice tower",at+face*R*s*7.79f,face,8);
            }
            var beam=new Masonry();
            beam.Block(U*14.91f,new(21.48f,1.31f,8.41f),Brick);
            for(int i=-8;i<=8;i++)
                beam.Block(new(1.224f*i,15.971f,0),new(.671f,.924f,8.56f),i%3==1?Bone:Ochre,.71f);
            var span=Install(beam,"Sluice beam",at,face,5,supports[0]);
            supports[1].above.Add(span);
            var gate=new Masonry();
            for(int j=-5;j<=5;j++)
            {
                float y=6.45f+.25f*Sin(j*1.13f);
                gate.Block(R*j+U*((y+14.82f)*.5f),new(.987f,14.82f-y,.706f),j%2==0?Timber:Brick);
                Drum(gate,R*j+U*(y-.519f),.188f,1.28f,Copper,4.08f,6);
            }
            foreach(int s in new[]{-1,1})
            {
                gate.Block(U*(10.66f+s*2.59f),new(11.23f,.41f,.962f),Brass);
                gate.Rib(R*(4.58f*s)+U*8.36f+F*.699f,R*(4.58f*s)+U*16.42f+F*.699f,.174f,.138f,Copper,7);
                Ring(gate,new(3.24f*s,16.41f,1.16f),2.29f,.413f,1.02f,Copper,24);
                for(int i=0;i<8;i++)
                {
                    var a=new Vector3(3.24f*s,16.41f,1.16f);
                    gate.Rib(a,a+Dial(Tau*i/8)*2.49f,.148f,.1f,Brass);
                }
            }
            Sun(gate,U*10.479f+F*.672f,2.26f,Source);
            Install(gate,"Sluice teeth",at,face,4,span,Fabric.Wood);
        }
    }
}
