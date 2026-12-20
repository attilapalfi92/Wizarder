using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class FarSouth
{
    sealed partial class Highworks
    {
        void Cinder()
        {
            // The cast-iron furnace hangs from two tapering horns. The
            // stone approach passes under the belly and out to the ledge.
            var claws=new Section[2];
            for(int i=0;i<2;i++)
            {
                int s=Both[i];
                var parapet=new Masonry();
                for(int k=0;k<8;k++)
                {
                    var p=X*(5.63f*s)+Z*(7-k*1.98f);
                    float h=k is 0 or 7?2.71f:1.2f+.24f*Cos(k*2.1f);
                    parapet.Block(p+Y*(h*.5f-.29f),new(1.24f,h+.58f,2.02f),Basalt,.89f);
                    parapet.Block(p+Y*h,new(1.45f,.24f,2.04f),Lime);
                    if(k%2==0)Round(parapet,p+Y*(h+.19f),.31f,.47f,Bronze,.43f);
                }
                var baseCourse=Set(parapet,0,default,4);
                var wing=new Masonry();
                Vector3 Claw(float t)=>new(s*(5.6f+3.12f*Sin(PI*t)-3.06f*t*t),1.1f+22*t,t*1.26f);
                for(int k=0;k<14;k++)
                {
                    float t=k/14f;
                    var a=Claw(t);
                    var b=Claw((k+1)/14f);
                    float w=2.27f-1.8f*t;
                    Ray(wing,a,b,w,w*1.23f,k%3==1?Smoke:Basalt,.956f);
                    foreach(int side in Both)
                    {
                        Ray(wing,a+Z*(side*w*.62f),b+Z*(side*(w-.13f)*.62f),w*.32f,.176f,Bronze);
                        Ray(wing,a+Z*(side*w*.67f),b+Z*(side*(w-.13f)*.67f),.063f,.058f,Coal);
                    }
                    if(k%3==1)
                    {
                        var knee=a+X*(s*w*.46f);
                        Ray(wing,knee,knee+new Vector3(s*1.32f,3.14f,0),.51f,.75f,Gold,.036f);
                    }
                }
                for(int side=-1;side<=1;side+=2)
                    Hoop(wing,Claw(.874f)+Z*(side*.34f),.37f,.122f,Bronze,Quaternion.identity,12);
                Needle(wing,Claw(1),.526f,5.78f,Smoke,Flame);
                claws[i]=Set(wing,1,default,7,baseCourse,Fabric.Iron);
            }
            var bowl=new Masonry();
            var halo=new LanternGlass();
            Round(bowl,Y*10.6f,1.08f,3.78f,Smoke,3.22f,16);
            Round(bowl,Y*12.63f,3.89f,.42f,Bronze,1,16);
            Round(bowl,Y*12.92f,3.46f,.29f,Coal,1,16);
            for(int j=0;j<16;j++)
            {
                var d=Arm(j*Tau/16);
                bowl.Rib(Y*8.98f+d,Y*12.51f+d*3.56f,.19f,.12f,Gold,6);
                var ember=Y*13.38f+d*(1.95f+.91f*Sin(j*2.39f));
                float r=.32f+.23f*Cos(j*2.13f);
                Round(bowl,ember,r,r*3.8f,j%2==0?Flame:Coal,.077f);
                halo.Add(ember,r*6,Coal,LanternGlass.Kind.Moth);
            }
            foreach(int s in Both)foreach(int j in Both)
            {
                var p=new Vector3(3*s,12.63f,2*j);
                var hook=new Vector3(4.82f*s,20.33f,1.08f+.34f*j);
                bowl.Rib(p,hook,.068f,.068f,Black,6);
                for(int k=0;k<13;k++)
                    Round(bowl,Vector3.Lerp(p,hook,k/13f),.144f,.15f,Bronze);
            }
            var arm=Set(bowl,2,default,5,claws[0],Fabric.Iron,halo);
            claws[1].above.Add(arm);
            var flame=new Masonry();
            halo=new LanternGlass();
            Jewel(flame,halo,Y*15.83f,1.96f,Coal,19);
            Needle(flame,Y*18.29f,.49f,3.7f,Gold,Flame);
            Set(flame,3,default,2,arm,Fabric.Glass,halo);
        }

        void Lens()
        {
            // A giant armillary sphere materialises over an open rotunda.
            // Sight through the pinhole at the centre of each bronze plate.
            var abutments=new Section[2];
            for(int i=0;i<2;i++)
            {
                int s=Both[i];
                var low=new Masonry();
                for(int k=0;k<4;k++)
                {
                    var p=new Vector3(s*(k==0?5.38f:7.74f),0,4.31f-3.89f*k);
                    Pier(low,p,.65f,5.71f,Lime,Bronze);
                    if(k>1)low.Block(p+Z*1.95f+Y*5.68f,new(1.08f,.77f,3.93f),Ivory);
                }
                Ray(low,new(5.38f*s,5.68f,4.31f),new(7.74f*s,5.68f,.42f),.78f,1.24f,Lime);
                var support=Set(low,0,default,4);
                var mast=new Masonry();
                var basePoint=new Vector3(s*7.74f,5.71f,.42f);
                Pier(mast,basePoint,.82f,12.54f,Blue,Gold);
                foreach(int sign in Both)
                {
                    var tip=basePoint+Y*12.31f;
                    Ray(mast,basePoint+Z*sign*2.03f,tip,.39f,.49f,Bronze,.42f);
                }
                Needle(mast,basePoint+Y*12.54f,.88f,6.91f,Blue,Frost);
                abutments[i]=Set(mast,1,default,5,support);
            }
            var plate=new Masonry();
            var zenith=Y*18.21f;
            var glow=new LanternGlass();
            for(int j=0;j<3;j++)
            {
                float r=7.58f-1.26f*j;
                var turn=Quaternion.Euler(j==0?0:37+18*j,j==1?59:-j*37,17*j);
                Hoop(plate,zenith,r,.192f,j==1?Gold:Bronze,turn,48);
                Hoop(plate,zenith,r-.32f,.046f,j==0?Frost:Ivory,turn,48);
                int marks=24-6*j;
                for(int k=0;k<marks;k++)
                {
                    var d=turn*Radial(Tau*k/marks);
                    plate.Rib(zenith+d*(r-.61f),zenith+d*(r+.37f),.094f,.071f,Gold,5);
                    if(k%3==0)Round(plate,zenith+d*r,.36f,.58f,k%6==0?Frost:Ivory,.93f);
                }
            }
            plate.Rib(zenith-X*7.92f,zenith+X*7.92f,.17f,.17f,Gold,8);
            plate.Rib(zenith-Y*7.63f,zenith+Y*7.63f,.134f,.134f,Gold,8);
            Needle(plate,zenith+Y*7.36f,.73f,8.64f,Blue,Frost);
            glow.Add(Y*34.33f,4.71f,Frost,LanternGlass.Kind.Halo);
            var cell=Set(plate,2,default,5,abutments[0],Fabric.Iron,glow);
            abutments[1].above.Add(cell);
            var glass=new Masonry();
            glow=new LanternGlass();
            Jewel(glass,glow,zenith,2.31f,Frost,24);
            Set(glass,3,default,3,cell,Fabric.Glass,glow);
        }

        void Orchard()
        {
            var yokes=new Section[2];
            for(int i=0;i<2;i++)
            {
                int sign=Both[i];
                var fence=new Masonry();
                for(int j=-3;j<=3;j++)
                {
                    var p=new Vector3(sign*6.84f,0,j*3.18f);
                    var h=2.19f+.54f*Cos(j*2.53f);
                    fence.Block(p+Y*(h*.5f-.12f),new(.47f,h+.36f,.47f),Black,.69f);
                    if(j==3 || j==sign)continue;
                    for(int k=0;k<3;k++)fence.Block(p+Y*(.47f+.49f*k)+Z*1.6f,new(.235f,.18f,3.32f),Fir);
                }
                Set(fence,0,default,3,fabric:Fabric.Wood);
                var crook=new Masonry();
                float h0=sign<0?18.3f:14.2f;
                for(int j=-1;j<=1;j++)
                {
                    var p=new Vector3(sign*5.43f,0,j*3.31f);
                    var top=p+Y*(h0-Abs(j)*6.8f)+X*(j*.53f);
                    Ray(crook,p-Y*.6f,top,.96f,1.13f,Black,.74f);
                    for(int k=0;k<4;k++)
                        Ray(crook,top+X*((k-1.5f)*.14f),top+new Vector3(.34f*k,.34f+.27f*k,.121f*k),
                            .14f,.18f,k%2==0?Fir:Black,.12f);
                    Ray(crook,p+X*sign*2.3f,Vector3.Lerp(p,top,.66f),.64f,.8f,Fir,.77f);
                    if(j==0)continue;
                    Ray(crook,top,new Vector3(sign*5.43f,h0*.74f,0),.45f,.53f,Fir);
                }
                yokes[i]=Set(crook,1,default,4,fabric:Fabric.Wood);
            }
            var timber=new Masonry();
            timber.Block(Y*13.71f,new(13.8f,.96f,1.17f),Fir);
            timber.Block(Y*15.13f,new(12.58f,.39f,.91f),Black);
            foreach(int s in Both)
            {
                Ray(timber,new(5.43f*s,9.51f,0),new(s*1.78f,13.7f,0),.53f,.97f,Fir);
                Ray(timber,new(5.43f*s,14.1f,0),Y*19.6f,.64f,.97f,Black);
                for(int i=0;i<6;i++)
                {
                    var p=new Vector3(s*(.43f+.82f*i),15.14f,0);
                    timber.Block(p+Y*(1.91f-.321f*i),new(.61f,3.86f-.64f*i,.37f),i%3==0?Fir:Black);
                }
            }
            Needle(timber,Y*19.34f,.46f,6.14f,Black,Coal);
            var yoke=Set(timber,2,default,4,yokes[0],Fabric.Wood);
            yokes[1].above.Add(yoke);
            var fire=new Masonry();
            var halo=new LanternGlass();
            fire.Rib(Y*13.71f,Y*10.8f,.164f,.164f,Bronze);
            foreach(float y in new[]{6.65f,8.64f,10.97f})Round(fire,Y*y,y==8.64f?2.41f:1.23f,.225f,Bronze,1,12);
            for(int i=0;i<12;i++)
            {
                var side=Arm(Tau*i/12);
                var mid=side*2.31f+Y*8.64f;
                fire.Rib(mid,side*1.16f+Y*10.97f,.132f,.088f,Black);
                fire.Rib(mid,side*1.16f+Y*6.65f,.132f,.088f,Black);
            }
            Jewel(fire,halo,Y*8.65f,1.39f,Coal,9);
            Set(fire,3,default,3,yoke,Fabric.Iron,halo);
        }

        void Harps()
        {
            // Long luminous strings stretch between the bow and its sound
            // chest. Each ranks as a single fragile section over the path.
            var bows=new Section[2];
            for(int i=0;i<2;i++)
            {
                int s=Both[i];
                var foot=new Masonry();
                var p=new Vector3(7.83f*s,0,-1.51f*s);
                Pier(foot,p,1.75f,4.3f,Basalt,Lime);
                for(int k=0;k<4;k++)
                    foot.Block(p+Y*(.02f+k*.34f),new(5.48f-.47f*k,.41f,9.4f-.75f*k),Smoke,.91f);
                var support=Set(foot,0,default,6);
                var bow=new Masonry();
                float h=s==1?25.8f:30.81f;
                Vector3 Curve(float t)=>p+new Vector3(s*(2.69f*Sin(t*PI)-4.51f*t*t),3.98f+t*h,.8f*Sin(t*PI));
                Vector3 Flank(float t)=>p+new Vector3(-s*(7.08f*t+.74f),4.16f+.34f*Cos(t*Tau),.91f);
                Vector3 Spine(float t)=>p+new Vector3(-s*(7.08f*t+.74f),h*(.71f-.32f*t+.094f*Sin(t*Tau)),.91f);
                for(int j=0;j<18;j++)
                {
                    float t=j/18f,u=(j+1)/18f;
                    Ray(bow,Curve(t),Curve(u),1.58f-t,1.39f-.81f*t,Blue);
                    Ray(bow,Curve(t)+Z*(.71f-.41f*t),Curve(u)+Z*(.71f-.41f*u),.24f,.108f,Gold);
                    if(j==9)Ray(bow,Curve(t),Spine(0),.66f,.7f,Bronze);
                    Ray(bow,Spine(t),Spine(u),.44f,.49f,Bronze);
                    Ray(bow,Flank(t),Flank(u),.83f,.77f,Fir);
                }
                Ray(bow,Flank(1),Spine(1),.28f,.31f,Bronze);
                var lightTop=new LanternGlass();
                Jewel(bow,lightTop,Curve(1),.74f,Tide,8);
                bows[i]=Set(bow,1,default,5,support,Fabric.Iron,lightTop);
                var strings=new Masonry();
                var lightStrings=new LanternGlass();
                for(int j=1;j<18;j++)
                {
                    float t=j/18f;
                    strings.Rib(Flank(t),Spine(t),.05f,.034f,j%3==0?Tide:Gold,5);
                    var knot=Vector3.Lerp(Flank(t),Spine(t),.32f+.184f*Sin(i+j*.52f));
                    Round(strings,knot,.137f,.56f,Tide,.18f,6);
                    if(j%3==0)lightStrings.Add(knot,1.05f,Tide,LanternGlass.Kind.Moth);
                }
                Set(strings,2,default,2,bows[i],Fabric.Iron,lightStrings);
            }
            var nest=new Masonry();
            var glow=new LanternGlass();
            var centre=Y*24.23f;
            foreach(int s in Both)
                nest.Rib(centre,new(s*3.32f,s==1?29.78f:34.79f,-1.51f*s),.09f,.142f,Gold);
            Jewel(nest,glow,centre,1.51f,Tide,18);
            var jewel=Set(nest,3,default,2,bows[0],Fabric.Glass,glow);
            bows[1].above.Add(jewel);
        }
    }
}
