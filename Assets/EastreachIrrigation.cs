using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Eastreach
{
    sealed partial class Builder
    {
        partial void Lifts()
        {
            Windcatcher();
            Stepwell();
            Calendar();
        }

        static void Cupola(Masonry m,Vector3 basePoint,float width,float height,Color roof)
        {
            const int count=9;
            float SectionWidth(float t)=>width*Max(.031f,Cos(t*PI*.5f))*(1+.148f*Sin(t*PI));
            float Rise(float t)=>height*Sin(t*PI*.5f);
            for(int i=0;i<count;i++)
            {
                float t=i/(float)count,next=(i+1)/(float)count;
                float bottom=Rise(t),top=Rise(next);
                Drum(m,basePoint+U*((bottom+top)*.5f),SectionWidth(t),top-bottom+.013f,
                    i==1?Brass:roof*(i%2==0?1:.89f),SectionWidth(next)/SectionWidth(t),16);
            }
            for(int i=0;i<12;i++)
            {
                var side=Radial(i*Tau/12);
                Vector3 Rib(float t)=>basePoint+U*Rise(t)+side*(.507f*SectionWidth(t));
                for(int j=0;j<7;j++)
                    m.Rib(Rib(j/7f),Rib((j+1)/7f),width*.011f,width*.012f,Brass,5);
            }
            Drum(m,basePoint+U*(height+.24f*width),.137f*width,.483f*width,Brass,.057f,8);
        }

        void Windcatcher()
        {
            var at=Site(2);
            var face=Turn(-58);
            var pump=new Masonry();
            for(int i=0;i<5;i++)
            {
                float w=12.03f-.48f*i;
                pump.Block(U*(.138f+.381f*i),new(w,.437f,w),i%3==2?Lapis:Clay,.98f);
            }
            pump.Block(U*9.11f,new(9.47f,15.36f,9.47f),Ochre,.733f);
            for(int i=0;i<4;i++)
            {
                var dir=Quarter(i);
                var right=Vector3.Cross(U,dir);
                var foot=dir*4.56f+U*1.74f;
                var head=dir*3.51f+U*16.46f;
                for(int j=-2;j<=2;j++)
                {
                    var lower=foot+right*(j*1.603f);
                    var upper=head+right*(j*1.252f);
                    pump.Rib(lower,upper,.518f,.376f,j%2==0?Bone:Brick,8);
                    pump.Rib(lower+dir*.512f,upper+dir*.376f,.126f,.094f,Turquoise);
                }
            }
            for(int i=0;i<4;i++)
            {
                float w=7.62f+i*.467f;
                pump.Block(U*(15.98f+i*.525f),new(w,.568f,w),i==1?Lapis:i==2?Turquoise:Clay,1.072f);
            }
            var support=Install(pump,"Windcatcher",at,face,9);
            var crown=new Masonry();
            var lamps=new LanternGlass();
            for(int i=0;i<4;i++)
            {
                var dir=Quarter(i);
                var right=Vector3.Cross(U,dir);
                var joint=dir*3.65f+right*3.65f;
                Column(crown,joint,8.88f,1.17f,Bone);
                for(int j=0;j<8;j++)
                {
                    var point=dir*3.32f+U*(.46f+j*1.083f);
                    // Angled louvres catch the wind over the settling shaft.
                    Prism(crown,new[]{point-right*3.3f,point+right*3.3f,point+right*3.3f+U*.49f-dir*.85f,
                        point-right*3.3f+U*.49f-dir*.85f},U*.153f,j%3==2?Copper:Timber);
                }
                Drum(crown,joint+U*9.88f,.796f,2.79f,Brass,.067f,6);
                lamps.Add(joint+U*10.74f,2.67f,Source*.44f,LanternGlass.Kind.Lens);
            }
            crown.Block(U*8.83f,new(9.4f,.63f,9.4f),Bone,1.09f);
            crown.Block(U*9.29f,new(9.8f,.38f,9.8f),Lapis,.929f);
            Cupola(crown,U*9.41f,8.62f,4.93f,Turquoise);
            Drum(crown,U*17.18f,.71f,2.49f,Source,.117f,6);
            lamps.Add(U*17.13f,9.16f,Source*.71f,LanternGlass.Kind.Signal);
            Install(crown,"Windcatcher shutters",at+U*17.73f,face,6,support,lamps:lamps);
            Noria(at,face,support);
        }
        static Vector3 Quarter(int i)=>i==0?F:i==1?R:i==2?-F:-R;
        void Noria(Vector3 at,Quaternion face,Section tower)
        {
            const float radius=7.72f;
            var hub=at+face*F*24.8f+U*4.09f;
            var bearings=new Section[2];
            for(int side=0;side<2;side++)
            {
                float sign=2*side-1;
                var stand=new Masonry();
                foreach(int s in new[]{-1,1})
                {
                    var foot=R*(s*4f)-U*9.18f;
                    var head=R*(s*.57f)+U*.31f;
                    stand.Rib(foot,head,.873f,.531f,Brick,9);
                    stand.Rib(foot+F*sign*.824f,head+F*sign*.499f,.103f,.079f,Bone);
                    Drum(stand,foot+U*.56f,2.42f,2.17f,Clay,.74f,8);
                }
                stand.Block(-U*2.62f,new(4.41f,.57f,.81f),Bone);
                stand.Block(Vector3.zero,new(2.69f,1.14f,1.35f),Brass);
                bearings[side]=Install(stand,"Noria bearing",hub+face*F*sign*1.87f,face,6);
            }
            var wheel=new Masonry();
            foreach(int s in new[]{-1,1})
            {
                var layer=F*(s*.86f);
                Ring(wheel,layer,radius-.65f,.26f,.297f,Timber,42);
                Ring(wheel,layer,radius-.167f,.19f,.22f,Copper,42);
                Ring(wheel,layer,1.15f,.174f,.42f,Brass);
                for(int i=0;i<18;i++)
                {
                    var arm=Dial(i*Tau/18);
                    var brace=Dial((i+.71f)*Tau/18);
                    wheel.Rib(layer+arm*.31f,layer+arm*(radius-.42f),.159f,.103f,Timber,6);
                    wheel.Rib(layer+arm*3.23f,layer+brace*(radius-.32f),.059f,.046f,Brass);
                }
            }
            for(int i=0;i<36;i++)
            {
                float a=i*Tau/36;
                var bucket=Dial(a)*(radius-.35f);
                var basePoint=Dial(a)*(radius-.753f);
                var edge=Dial(a+.094f)*(radius+.13f);
                Prism(wheel,new[]{basePoint,edge,edge+Dial(a-PI*.5f)*.128f,
                    basePoint+Dial(a-PI*.5f)*.182f},F*1.934f,i%3==1?Turquoise:Ochre);
                wheel.Rib(bucket-F*1.081f,bucket+F*1.081f,.063f,.067f,Copper,5);
            }
            wheel.Rib(-F*2.84f,F*2.84f,.481f,.481f,Timber,12);
            Sun(wheel,F*2.97f,1.32f,Source);
            var assembly=Install(wheel,"Tide wheel",hub,face,5,bearings[0],Fabric.Wood);
            bearings[1].above.Add(assembly);

            // The open flume carries the wheel's discharge into the tower.
            var flume=new Masonry();
            flume.Block(new(0,0,13.46f),new(2.72f,.81f,19.59f),Clay);
            flume.Block(new(0,.45f,13.46f),new(1.97f,.163f,19.66f),Turquoise);
            foreach(int sign in new[]{-1,1})
                flume.Block(new(sign*1.15f,.65f,13.46f),new(.412f,.648f,19.66f),Bone);
            for(int i=0;i<3;i++)
            {
                float z=8.08f+i*6.96f;
                flume.Block(new(0,-7.97f,z),new(2.59f,15.34f,2.01f),Brick,.57f);
                foreach(int s in new[]{-1,1})
                    flume.Rib(new(0,-4.03f,z),new(0,-.33f,z+s*3.14f),.69f,.432f,Ochre,8);
            }
            Install(flume,"Lift channel",at+U*11.03f,face,6,tower);
        }

        void Stepwell()
        {
            var at=Site(4);
            var face=Turn(-14);
            var sides=new Section[2];
            for(int j=0;j<2;j++)
            {
                float s=j*2-1;
                var arcade=new Masonry();
                for(int i=0;i<4;i++)
                {
                    float z=-6.1f+i*5.46f;
                    Column(arcade,F*z,5.42f,1.38f,Bone);
                    if(i==3)continue;
                    foreach(int f in new[]{-1,1})
                    {
                        var a=new Vector3(0,4.36f,z+2.73f+f*2.73f);
                        arcade.Rib(a,a+U*1.76f-F*2.73f*f,.34f,.17f,Lapis,8);
                    }
                }
                arcade.Block(new(0,5.73f,2.11f),new(1.92f,.73f,18.67f),Clay,1.14f);
                arcade.Block(new(0,6.26f,2.11f),new(2.27f,.373f,19.11f),Turquoise);
                for(int i=0;i<13;i++)
                    Drum(arcade,new(0,6.89f,-6.48f+i*1.41f),.76f,.98f,i%3==1?Brass:Bone,.09f,6);
                sides[j]=Install(arcade,"Salt colonnade",at+face*R*(8.14f*s),face,6);
            }
            var lintel=new Masonry();
            Ring(lintel,U*5.32f,7.57f,.81f,1.43f,Clay,21,0,PI);
            Ring(lintel,U*5.32f,7.32f,.267f,1.59f,Turquoise,21,0,PI);
            for(int i=-5;i<=5;i++)
            {
                var drop=R*i*1.226f;
                float low=7.77f-.28f*Abs(i);
                float top=5.42f+Sqrt(61-drop.sqrMagnitude);
                lintel.Rib(drop+U*low,drop+U*top,.028f,.023f,Brass);
                Drum(lintel,drop+U*(low-.272f),.41f,.61f,Source,.24f,6);
            }
            var arch=Install(lintel,"Spring arch",at+face*F*10.28f,face,5,sides[0]);
            sides[1].above.Add(arch);
            for(int j=0;j<3;j++)
            {
                var flight=new Masonry();
                for(int i=0;i<7;i++)
                {
                    int step=j*7+i;
                    float z=10.61f+step*.796f;
                    var point=at+face*F*z;
                    float y=Max(Marches.Height(point.x,point.z)-at.y+.099f,.35f-.155f*Max(0,step-5));
                    float w=13.4f-step*.236f;
                    flight.Block(new(0,y-.52f,z),new(w,1.04f,.826f),step%4==0?Bone:Clay);
                    foreach(int s in new[]{-1,1})
                        flight.Block(new(s*(w*.5f-.517f),y+.16f,z),new(.991f,.356f,.816f),Turquoise);
                }
                Install(flight,"Lime steps",at,face,4);
            }
            for(int i=0;i<7;i++)
                Jar(at+face*new Vector3((i%2==0?1:-1)*6.41f,0,-5.71f+i*1.68f),i*21,.88f+.22f*Cos(i*3.1f));
        }

        void Calendar()
        {
            var at=Site(5);
            var face=Turn(-104);
            var legs=new Section[2];
            for(int k=0;k<2;k++)
            {
                int s=k*2-1;
                var pillar=new Masonry();
                pillar.Block(U*4.87f,new(5.37f,11.24f,7.43f),Brick,.721f);
                for(int i=0;i<5;i++)
                    pillar.Block(U*(.17f+i*.53f),new(6.87f-i*.39f,.56f,8.46f-i*.37f),i==3?Turquoise:Clay,.96f);
                pillar.Block(U*10.49f,new(4.98f,.814f,5.89f),Bone,1.16f);
                pillar.Block(U*11.04f,new(5.86f,.49f,6.73f),Lapis);
                for(int j=0;j<7;j++)
                {
                    var a=new Vector3(-1.92f+j*.635f,2.21f,3.61f);
                    pillar.Rib(a,new(a.x*.82f,10.43f,2.69f),.211f,.146f,j%2==0?Ochre:Brass);
                }
                legs[k]=Install(pillar,"Solstice plinth",at+face*R*(8.68f*s),face,8);
            }
            var dial=new Masonry();
            Ring(dial,Vector3.zero,9.34f,1.63f,3.44f,Clay,48);
            Ring(dial,Vector3.zero,9.21f,.39f,3.87f,Turquoise,48);
            Ring(dial,Vector3.zero,10.71f,.31f,3.81f,Brass,48);
            Ring(dial,Vector3.zero,7.83f,.371f,1.11f,Lapis,45);
            for(int j=0;j<48;j++)
            {
                var dir=Dial(j*Tau/48);
                var side=Vector3.Cross(F,dir);
                var point=dir*10.53f+F*1.791f;
                float length=j%4==0?2.43f:.94f;
                Prism(dial,new[]{point-side*.162f,point+side*.162f,point-dir*length},F*.376f,
                    j%4==0?Source:Bone);
                if(j%4==0)dial.Rib(dir*7.94f,dir*9.53f,.19f,.411f,Brass,8);
            }
            var crown=Install(dial,"Calendar ring",at+U*15.53f,face,7,legs[0]);
            legs[1].above.Add(crown);
            var needle=new Masonry();
            var glow=new LanternGlass();
            for(int j=0;j<3;j++)
            {
                var arm=Dial(.26f+j*Tau/3);
                var wing=Vector3.Cross(arm,F);
                Prism(needle,new[]{arm*1.12f,arm*2.73f-wing*.517f,arm*8.04f,arm*2.73f+wing*.517f},
                    F*.613f,Brass);
            }
            Sun(needle,Vector3.zero,2.83f,Source);
            glow.Add(F*.43f,9.53f,Source*.77f,LanternGlass.Kind.Lens);
            foreach(int s in new[]{-1,1})
            {
                var arm=new Vector3(s*9.66f,6.86f,0);
                needle.Rib(arm,arm+U*5.28f,.623f,.029f,Copper,8);
                needle.Rib(arm,arm*.851f,.37f,.62f,Brass);
            }
            Install(needle,"Calendar needle",at+U*15.53f,face,3,crown,Fabric.Iron,glow);
        }
    }
}
