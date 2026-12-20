using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class FarSouth
{
    sealed partial class Highworks
    {
        void Gate()
        {
            var hides=new Section[2];
            for(int i=0;i<2;i++)
            {
                int s=Both[i];
                var stair=new Masonry();
                // Two short side ascents leave the middle of the pass open.
                for(int k=0;k<13;k++)
                {
                    float h=.163f*(k+1);
                    stair.Block(new(s*6.64f,h*.5f-.08f,7.7f-.52f*k),
                        new(5.67f,h+.16f,.534f),k%3==0?Lime:Ivory);
                }
                stair.Block(new(6.64f*s,.99f,-2.53f),new(5.67f,2.26f,7.56f),Basalt);
                var ledge=Set(stair,0,default,6);
                var shaft=new Masonry();
                var p=new Vector3(6.64f*s,2.11f,-2.39f);
                Pier(shaft,p,1.82f,10.62f,Ivory,Gold);
                for(int k=0;k<4;k++)
                {
                    var d=Arm(PI*k*.5f)*2.24f;
                    shaft.Rib(p+d,p+Y*10.51f+d*.55f,.42f,.15f,Lime,7);
                    Needle(shaft,p+d+Y*6.19f,.52f,6.14f,Blue,Flame);
                }
                var foot=Set(shaft,1,default,6,ledge);
                var blade=new Masonry();
                Vector3 Tusk(float t)=>p+new Vector3(s*(4.14f*Sin(t*PI)-7.91f*t*t),10.45f+26.37f*t,1.72f*t*s);
                for(int j=0;j<22;j++)
                {
                    float t=j/22f;
                    var a=Tusk(t);var b=Tusk((j+1)/22f);
                    float w=2.17f-1.96f*t;
                    blade.Rib(a,b,w,w-.089f,j%6==3?Bronze:Ivory,10);
                    var edge=Z*w;
                    blade.Rib(a+edge,b+Z*(w-.089f),.146f,.14f,j%5==2?Flame:Gold,6);
                    if(j%5!=0)continue;
                    var tip=a+X*s*w*.84f;
                    Needle(blade,tip,.31f*w,3.2f*w,Blue,Dawn);
                }
                hides[i]=Set(blade,2,default,6,foot);
            }
            var span=new Masonry();
            var at=new Vector3(0,11,-2.39f);
            for(int j=0;j<17;j++)
            {
                var a=at+Radial(PI*j/17)*6.64f;
                var b=at+Radial(PI*(j+1)/17)*6.64f;
                Ray(span,a,b,1.37f,3.44f,j%3==2?Lime:Ivory);
                Ray(span,a+Z*1.78f,b+Z*1.78f,.34f,.31f,Bronze);
            }
            span.Block(at-Y*.565f,new(14,.66f,3.45f),Lime);
            foreach(int s in Both)
            for(int k=1;k<=6;k++)
            {
                float x=k*.91f;
                float h=Sqrt(40-x*x);
                span.Block(at+new Vector3(s*x,h*.5f,0),new(.23f,h+.1f,.7f),Bronze);
            }
            var lintel=Set(span,3,default,5,hides[0]);
            hides[1].above.Add(lintel);
            var flame=new Masonry();
            var glow=new LanternGlass();
            var core=at+Y*12.61f;
            Needle(flame,at+Y*6.6f,1.13f,6.48f,Gold,Dawn);
            Jewel(flame,glow,core,2.37f,Dawn,16);
            Hoop(flame,core,4.23f,.211f,Gold,Quaternion.identity,36);
            Set(flame,4,default,3,lintel,Fabric.Glass,glow);
        }

        void Storm()
        {
            var piers=new Section[3];
            for(int i=0;i<3;i++)
            {
                var foot=Arm(i*Tau/3+PI/6);
                var tower=new Masonry();
                var p=foot*6.71f;
                Pier(tower,p,1.71f,7.56f,Smoke,Lime);
                var a=p+Y*7.42f;
                var b=foot*3.63f+Y*22.4f;
                tower.Rib(a,b,1.39f,.95f,Blue,8);
                for(int k=0;k<5;k++)
                {
                    var level=Vector3.Lerp(a,b,k*.243f);
                    Round(tower,level,1.61f-k*.108f,.39f,Gold,.94f,8);
                }
                Needle(tower,a+foot*1.38f,.762f,11,Smoke,Frost);
                piers[i]=Set(tower,0,default,7);
            }
            var bowl=new Masonry();
            Round(bowl,Y*21.78f,1.27f,4.36f,Blue,4.51f,12);
            Round(bowl,Y*24.13f,6.11f,.77f,Lime,1,12);
            Round(bowl,Y*24.52f,6.34f,.28f,Gold,1,12);
            for(int j=0;j<12;j++)
            {
                var side=Arm(j*Tau/12);
                bowl.Rib(side*1.11f+Y*19.64f,side*6.19f+Y*24.52f,.23f,.14f,Bronze,6);
                if(j%2==1)continue;
                bowl.Rib(side*5.71f+Y*24.32f,side*4.19f+Y*33.13f,.218f,.104f,Gold,6);
                bowl.Rib(side*4.19f+Y*33.13f,Y*36.57f,.111f,.281f,Bronze,6);
            }
            var basin=Set(bowl,1,default,6,piers[0]);
            piers[1].above.Add(basin);piers[2].above.Add(basin);
            var sphere=new Masonry();
            var lamp=new LanternGlass();
            var core=Y*29.48f;
            Jewel(sphere,lamp,core,3.57f,Frost,23);
            for(int j=0;j<60;j++)
            {
                Vector3 Spiral(int n)=>core+Arm(.268f*n)*5.37f+Y*(n*.153f-4.6f);
                sphere.Rib(Spiral(j),Spiral(j+1),.084f,.084f,j%3==0?Frost:Gold,5);
            }
            Set(sphere,2,default,4,basin,Fabric.Glass,lamp);
            var copper=new Masonry();
            lamp=new LanternGlass();
            Round(copper,Y*36.46f,1.33f,.56f,Lime,.67f);
            Needle(copper,Y*36.74f,1.06f,8.64f,Blue,Frost);
            Jewel(copper,lamp,Y*45.36f,.67f,Frost,5);
            Set(copper,3,default,3,basin,Fabric.Iron,lamp);
        }

        void Chorus()
        {
            var chests=new Section[2];
            for(int i=0;i<2;i++)
            {
                var s=Both[i];
                var bench=new Masonry();
                var origin=X*(s*7.41f);
                for(int j=0;j<4;j++)
                    bench.Block(origin+Y*(.11f+j*.22f),new(6.89f-.49f*j,.26f,17.16f-.62f*j),Ivory);
                var bottom=Set(bench,0,default,5);
                var chest=new Masonry();
                chest.Block(Y*2.76f,new(4.77f,3.86f,15.11f),Smoke,.98f);
                for(int j=-4;j<=4;j++)
                {
                    var side=Z*(j*1.73f);
                    Pier(chest,side-X*(s*2.37f),.28f,5.01f,Ivory,Gold);
                    chest.Block(side-X*(s*2.51f)+Y*3,new(.11f,2.64f,.15f),Lilac);
                }
                // Narrow lancets cut through both ends of the wind chest,
                // with a small rose and a line of brass stops under each.
                foreach(int end in Both)
                for(int j=-1;j<=1;j++)
                {
                    var sill=new Vector3(j*1.53f,1.14f,end*7.58f);
                    float h=j==0?2.64f:2.09f;
                    chest.Block(sill+Y*(h*.5f),new(1.16f,h,.19f),Blue);
                    foreach(int side in Both)
                    {
                        var jamb=sill+X*(side*.59f);
                        chest.Rib(jamb,jamb+Y*h,.123f,.103f,Ivory,7);
                        Ray(chest,jamb+Y*h,sill+Y*(h+.78f),.19f,.235f,Lime);
                    }
                    for(int k=-2;k<=2;k++)
                    {
                        float y=h-.31f-.17f*Abs(k);
                        var p=sill+X*(k*.174f)+Z*(end*.13f);
                        chest.Rib(p+Y*.39f,p+Y*y,.047f,.03f,k==0?Lilac:Gold,5);
                        Round(chest,p+Y*.24f,.078f,.147f,Bronze,1,6);
                    }
                    Hoop(chest,sill+Y*(h+.12f)+Z*(end*.09f),.214f,.063f,Gold,Quaternion.identity,10);
                }
                chest.Block(Y*5,new(5.51f,.62f,15.71f),Lime);
                chests[i]=Set(chest,1,origin,6,bottom);
                // Wind cuts the organ mouths in a rising arc. Independent
                // ranks can collapse while their neighbours remain upright.
                for(int row=0;row<3;row++)
                {
                    var pipes=new Masonry();
                    var light=new LanternGlass();
                    for(int j=0;j<7;j++)
                    {
                        float t=j/6f;
                        var p=new Vector3(s*(row-1)*1.38f,5.18f,6.14f-12.28f*t+.163f*row);
                        float h=9+row*3.37f+12.63f*t+2.31f*Sin((t+.21f*row)*Tau);
                        var lip=p+Y*h;
                        Round(pipes,p+Y*(h*.5f),.56f,h,row==1?Bronze:Ivory,.83f);
                        for(int k=0;k<5;k++)
                            Round(pipes,p+Y*h*(.03f+.24f*k),.629f-k*.023f,.233f,Gold);
                        Round(pipes,lip,.48f,.87f,Ivory,1.38f);
                        Round(pipes,lip+Y*.47f,.59f,.077f,Lilac);
                        var mouth=p-X*(s*.45f)+Y*(h*.69f);
                        pipes.Block(mouth,new(.21f,h*.23f,.33f),Smoke);
                        pipes.Block(mouth-X*(s*.117f),new(.06f,h*.21f,.071f),Lilac);
                        light.Add(lip+Y*.56f,2.36f,Lilac,LanternGlass.Kind.Halo);
                    }
                    Set(pipes,2,origin,4,chests[i],Fabric.Iron,light);
                }
            }
            var window=new Masonry();
            var at=Y*12.85f-Z*6;
            var glow=new LanternGlass();
            foreach(int s in Both)
            {
                var p=new Vector3(s*5.4f,4.77f,-6);
                Ray(window,p,at,1.11f,1.48f,Lime);
                Ray(window,p+Z*.81f,at+Z*.81f,.176f,.201f,Gold);
            }
            Hoop(window,at,4.07f,.42f,Ivory,Quaternion.identity);
            Hoop(window,at,3.46f,.128f,Gold,Quaternion.identity);
            for(int i=0;i<12;i++)
            {
                var arm=Radial(i*Tau/12);
                window.Rib(at+arm*.64f,at+arm*3.91f,.19f,.07f,Bronze);
            }
            Jewel(window,glow,at,1.13f,Lilac,12);
            var rose=Set(window,3,default,4,chests[0],Fabric.Iron,glow);
            chests[1].above.Add(rose);
        }

        void Scales()
        {
            // An old toll house. A bronze rook watches both counterweights.
            var foot=-Z*4.91f;
            var plinth=new Masonry();
            for(int i=0;i<3;i++)
                plinth.Block(Y*(.17f+.37f*i),new(6.78f-.52f*i,.38f,4.42f-.44f*i),Basalt,.981f);
            var baseCourse=Set(plinth,0,foot,4);
            var post=new Masonry();
            Pier(post,Y*1.1f,1.53f,13.85f,Blue,Gold);
            foreach(int sign in Both)Needle(post,new(sign*1.54f,1,0),.47f,9.31f,Smoke,Tide);
            var axle=Set(post,1,foot,5,baseCourse);
            var balance=new Masonry();
            var hinge=Y*14.88f;
            var tilt=new Vector3(8.43f,1.38f,0);
            Ray(balance,hinge-tilt,hinge+tilt,.63f,1.06f,Bronze);
            foreach(int s in Both)
            {
                Ray(balance,hinge+Y*1.76f,hinge+tilt*s,.34f,.47f,Gold);
                Hoop(balance,hinge+tilt*s,.65f,.19f,Gold,Quaternion.identity,16);
            }
            var shaft=Set(balance,2,foot,5,axle,Fabric.Iron);
            foreach(int s in Both)
            {
                var pan=new Masonry();
                var chain=new LanternGlass();
                var hook=hinge+tilt*s;
                var p=hook-Y*9.26f;
                for(int i=0;i<3;i++)
                    pan.Rib(hook,p+Arm(Tau*i/3)*2.34f,.073f,.073f,Gold);
                Round(pan,p-Y*.52f,1.02f,1.19f,Blue,2.37f,12);
                Round(pan,p,2.55f,.38f,Gold,1,12);
                Jewel(pan,chain,p+Y*1.22f,.82f,s>0?Coal:Tide,5);
                Set(pan,3,foot,3,shaft,Fabric.Iron,chain);
            }
            var bird=new Masonry();
            var eyes=new LanternGlass();
            var centre=Y*18.71f;
            var head=centre+new Vector3(.47f,1.34f,.62f);
            var look=new Vector3(.77f,0,.64f);
            var brow=Vector3.Cross(Y,look);
            Round(bird,centre-Y*1.14f,.71f,1.27f,Blue,1.76f,10);
            Round(bird,centre-Y*.16f,1.26f,.74f,Blue,.96f,10);
            Round(bird,centre+Y*.56f,1.21f,.74f,Blue,.58f,10);
            Round(bird,head-Y*.27f,.71f,.83f,Bronze,1.27f,10);
            Round(bird,head+Y*.26f,.91f,.38f,Blue,.87f,10);
            Round(bird,head+Y*.66f,.79f,.47f,Blue,.43f,10);
            var beak=head+look*1.97f;
            Ray(bird,head+look*.56f,beak,.82f,.82f,Gold,.38f);
            Ray(bird,beak-look*.1f,beak+look*.28f-Y*.46f,.34f,.35f,Bronze,.072f);
            Ray(bird,head+look*.49f-Y*.13f,beak-Y*.27f,.51f,.53f,Bronze,.07f);
            // Overlapping breast plates and a fan of narrow tail feathers.
            for(int j=-3;j<=3;j++)
            {
                var start=centre+new Vector3(j*.25f,.43f-.089f*Abs(j),1.18f-.071f*Abs(j));
                Ray(bird,start,start+new Vector3(-.104f*j,-1.65f,-.24f),.43f,.21f,j%2==0?Blue:Bronze,.107f);
                Ray(bird,centre-Z*.8f,centre+new Vector3(.43f*j,-1.77f,-3.68f+.27f*Abs(j)),
                    .69f,.25f,j%2==0?Blue:Bronze,.43f);
            }
            foreach(int s in Both)
            {
                var eye=head+look*.55f+brow*(s*.68f)+Y*.23f;
                Jewel(bird,eyes,eye,.194f,Tide);
                Ray(bird,eye-look*.39f+Y*.36f,eye+look*.38f+Y*.12f,.17f,.22f,Gold);
                var footpoint=centre+X*(s*.46f)-Y*2.14f;
                bird.Rib(footpoint,centre+X*(s*.61f)-Y*1.12f,.154f,.261f,Bronze);
                for(int i=-1;i<=1;i++)
                    bird.Rib(footpoint,footpoint+new Vector3(.19f*i,-.13f,.55f),.092f,.051f,Gold);
                var root=centre+X*(s*.72f);
                var wrist=root+new Vector3(s*4.11f,2.81f,-.84f);
                Ray(bird,root,wrist,1.27f,1.46f,Bronze,.73f);
                // Short coverts overlap the long flared flights. Leave a
                // clear notch of sky between neighbouring wingtips.
                for(int i=0;i<13;i++)
                {
                    float t=i/12f;
                    var p=Vector3.Lerp(root,wrist,t);
                    var end=root+new Vector3(s*(2.02f+6.37f*Sin(1.74f*t)), -1.01f+7.71f*t*t,-1.41f-.71f*t);
                    Ray(bird,p,end,.9f,.52f,i%4==1?Gold:Blue,.187f);
                    Ray(bird,p+Z*.54f,Vector3.Lerp(p,end,.51f)+Z*.61f,.58f,.35f,i%3==2?Blue:Bronze,.32f);
                }
            }
            Set(bird,4,foot,3,shaft,Fabric.Iron,eyes);
        }

        void Eyrie()
        {
            var wings=new Section[2];
            for(int i=0;i<2;i++)
            {
                int s=Both[i];
                var foot=new Masonry();
                var p=X*(6.47f*s);
                Pier(foot,p,1.51f,10.21f,Blue,Lime);
                foreach(int side in Both)
                {
                    var toe=p+Z*6.82f*side;
                    Pier(foot,toe,.71f,4.68f,Basalt,Ivory);
                    Ray(foot,toe+Y*4.47f,p+Y*9.61f,.94f,.96f,Smoke);
                }
                var baseCourse=Set(foot,0,default,6);
                var wing=new Masonry();
                var pivot=p+Y*9.94f;
                var bend=new Vector3(2.69f*s,25.84f,0);
                Ray(wing,pivot,bend,2.04f,2.18f,Ivory,.84f);
                for(int k=0;k<8;k++)
                {
                    var b=Vector3.Lerp(pivot,bend,k/8f);
                    Ray(wing,b,b+new Vector3(s*(6.06f-.45f*k),5.61f+.78f*k,0),1.12f,1.43f,k%3==0?Gold:Blue,.061f);
                }
                wings[i]=Set(wing,1,default,6,baseCourse);
            }
            var loft=new Masonry();
            Round(loft,Y*25.81f,3.72f,1.25f,Blue,1.31f,12);
            Round(loft,Y*26.63f,5.13f,.68f,Gold,1,12);
            for(int i=0;i<8;i++)Pier(loft,Arm(i*PI*.25f)*4.43f+Y*26.71f,.36f,9.31f,Lime,Bronze);
            Round(loft,Y*36.08f,5.04f,.73f,Ivory,.94f,12);
            var deck=Set(loft,2,default,5,wings[0]);
            wings[1].above.Add(deck);
            var sky=new Masonry();
            var lamp=new LanternGlass();
            Jewel(sky,lamp,Y*30.92f,3,Flame,17);
            Set(sky,3,default,3,deck,Fabric.Glass,lamp);
            var cap=new Masonry();
            lamp=new LanternGlass();
            Needle(cap,Y*36.31f,4.78f,12.47f,Blue,Dawn);
            lamp.Add(Y*49,5.91f,Dawn,LanternGlass.Kind.Halo);
            Set(cap,4,default,5,deck,glow:lamp);
        }
    }
}
