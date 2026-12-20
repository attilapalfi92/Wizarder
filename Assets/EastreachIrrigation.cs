using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Eastreach
{
    // The inlet pier stops short of the wheel's stationary axle bearing.
    internal static float LiftPierZ(int i)=>i==2?21.08f:8.08f+i*6.96f;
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
            const float radius=NoriaDrive.Radius;
            var hub=at+face*F*NoriaDrive.Axle+U*4.09f;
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
                stand.Block(Vector3.zero,new(2.69f,1.14f,1.35f),Copper);
                stand.Block(U*.52f,new(2.72f,.23f,1.36f),Brass,.897f);
                foreach(int s in new[]{-1,1})
                {
                    var chock=R*(s*.998f)+F*sign*.612f;
                    stand.Block(chock,new(.346f,1.21f,.276f),Turquoise,.827f);
                    stand.Rib(chock,chock+F*sign*.263f,.159f,.119f,Brass,6);
                    Drum(stand,R*(s*.998f)+U*.703f,.221f,.167f,Copper,.867f,6);
                }
                bearings[side]=Install(stand,NoriaDrive.Bearing,hub+face*F*sign*1.87f,face,6);
            }
            var wheel=new Masonry();
            foreach(int s in new[]{-1,1})
            {
                var layer=F*(s*.86f);
                Ring(wheel,layer,radius-.65f,.26f,.297f,Timber,42);
                Ring(wheel,layer,radius-.167f,.19f,.22f,Copper,42);
                Ring(wheel,layer,1.15f,.174f,.42f,Brass);
                // The deep scarfed hoop carries the lightly tensioned
                // diagonal stays. Forged shoes clamp each second spoke.
                Ring(wheel,layer,3.046f,.241f,.334f,Timber,36);
                Ring(wheel,layer+F*(s*.176f),3.058f,.079f,.047f,Brass,36);
                Ring(wheel,layer+F*(s*.151f),radius-.629f,.068f,.057f,Brass,42);
                var outward=F*s;
                wheel.Rib(outward*2.507f,outward*2.698f,.695f,.745f,Turquoise,18);
                wheel.Rib(outward*2.667f,outward*2.82f,.745f,.586f,Brass,18);
                var cap=new Vector3[18];
                for(int i=0;i<cap.Length;i++)cap[i]=outward*2.824f+Dial(i*Tau/18)*.601f;
                Prism(wheel,cap,F*.086f,s<0?Copper:Brass);
                for(int i=0;i<18;i++)
                {
                    var arm=Dial(i*Tau/18);
                    var brace=Dial((i+.71f)*Tau/18);
                    wheel.Rib(layer+arm*.31f,layer+arm*(radius-.42f),.159f,.103f,Timber,6);
                    wheel.Rib(layer+arm*3.23f,layer+brace*(radius-.32f),.059f,.046f,Brass);
                    if(i%2!=0)continue;
                    var pin=layer+arm*3.157f;
                    var sides=Vector3.Cross(F,arm);
                    Prism(wheel,new[]{pin-arm*.45f-sides*.118f,pin+arm*.279f-sides*.181f,
                        pin+arm*.279f+sides*.181f,pin-arm*.45f+sides*.118f},F*.448f,
                        i==2 || i==8?Copper:Turquoise);
                    wheel.Rib(pin+outward*.213f,pin+outward*.289f,.137f,.075f,Brass,6);
                    wheel.Rib(layer+arm*.687f,layer+arm*1.803f,.271f,.119f,Copper,6);
                    var strap=layer+arm*7.166f;
                    Prism(wheel,new[]{strap-arm*.295f-sides*.126f,strap+arm*.29f-sides*.245f,
                        strap+arm*.29f+sides*.245f,strap-arm*.295f+sides*.126f},F*.384f,Brass);
                    wheel.Rib(strap+outward*.183f,strap+outward*.227f,.102f,.063f,Copper,6);
                }
            }
            for(int i=0;i<36;i++)
            {
                float a=i*Tau/36;
                var bucket=Dial(a)*(radius-.35f);
                var basePoint=Dial(a)*(radius-.753f);
                var edge=Dial(a+NoriaDrive.Lip)*(radius+.13f);
                Prism(wheel,new[]{basePoint,edge,edge+Dial(a-PI*.5f)*.128f,
                    basePoint+Dial(a-PI*.5f)*.182f},F*1.934f,i%3==1?Turquoise:Ochre);
                // The trailing stave collects the water. A closed cheek
                // faces the lake, the open lip faces the channel.
                var heel=Dial(a+.008f)*(radius+.047f);
                Prism(wheel,new[]{basePoint,heel,heel-Dial(a+PI*.5f)*.096f,
                    basePoint-Dial(a+PI*.5f)*.117f},F*1.93f,Timber);
                Prism(wheel,new[]{basePoint+F*.938f,heel+F*.938f,edge+F*.938f},
                    F*.093f,Turquoise);
                wheel.Rib(heel-F*.961f,edge-F*.961f,.051f,.046f,Brass,6);
                wheel.Rib(bucket-F*1.081f,bucket+F*1.081f,.063f,.067f,Copper,5);
            }
            wheel.Rib(-F*2.84f,F*2.84f,.481f,.481f,Timber,12);
            Sun(wheel,F*2.97f,1.32f,Source);
            var assembly=Install(wheel,NoriaDrive.Wheel,hub,face,5,bearings[0],Fabric.Wood);
            var oiled=new Material(stone);
            oiled.SetFloat("_Noria",1);
            assembly.obj.GetComponent<Renderer>().sharedMaterial=oiled;
            bearings[1].above.Add(assembly);

            // A wide lip under the scoops tapers into the flume. The
            // blue liner loses about 42cm of head on the way to the tower.
            var flume=new Masonry();
            Vector3 Bed(float x,float h,float along)=>new(x,h-NoriaDrive.Pitch*(along-NoriaDrive.Inlet),
                NoriaDrive.Axle-along);
            void Gutter(float a,float b,float w,float end,bool crossing=false)
            {
                void Panel(float h,float thickness,float ea,float eb,Color tint)
                    =>Prism(flume,new[]{Bed(-ea,h,a),Bed(ea,h,a),Bed(eb,h,b),Bed(-eb,h,b)},U*thickness,tint);
                Panel(0,.81f,w+.36f,end+.36f,Clay);
                Panel(.45f,.164f,w+.071f,end+.071f,Turquoise);
                if(crossing)return;
                foreach(int sign in new[]{-1,1})
                {
                    var x=w*sign;var y=end*sign;
                    Prism(flume,new[]{Bed(x,.339f,a),Bed(y,.339f,b),Bed(y,.987f,b),Bed(x,.987f,a)},
                        R*.387f,Bone);
                    flume.Rib(Bed(x,.989f,a),Bed(y,.989f,b),.069f,.069f,Brass,7);
                }
            }
            Gutter(NoriaDrive.Inlet,3.712f,2.83f,1.143f);
            const float cross=NoriaDrive.Axle-LiftZ;
            Gutter(3.712f,cross-1.51f,1.143f,1.143f);
            Gutter(cross-1.51f,cross+1.51f,1.243f,1.243f,true);
            Gutter(cross+1.51f,21.17f,1.143f,1.143f);
            flume.Block(Bed(0,.627f,NoriaDrive.Inlet),new(6,.61f,.213f),Bone);
            var tray=Install(flume,NoriaDrive.Flume,at+U*10.03f,face,6,tower);
            var piers=new Section[3];
            for(int i=0;i<piers.Length;i++)
            {
                float z=LiftPierZ(i);
                var basePoint=at+face*F*z;
                // One deep rigid body for the bank and the trough would
                // eject both dry feet when the buried course was severed.
                // Bed each pier just below its own nine ground samples.
                float lowest=float.PositiveInfinity,highest=float.NegativeInfinity;
                for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)
                {
                    var here=basePoint+face*new Vector3(a*1.32f,0,b*1.03f);
                    float floor=Marches.Height(here.x,here.z)-at.y;
                    lowest=Min(lowest,floor);highest=Max(highest,floor);
                }
                float foot=lowest-.217f,crown=10.03f+Bed(0,-.405f,NoriaDrive.Axle-z).y;
                var pier=new Masonry();
                pier.Block(U*((foot+crown)*.5f),new(2.59f,crown-foot,2.01f),Brick,.626f);
                float shoe=highest+.22f;
                pier.Block(U*((foot+shoe)*.5f),new(2.638f,shoe-foot,2.062f),Clay,.956f);
                pier.Block(U*shoe,new(2.58f,.146f,2.04f),Bone,.986f);
                pier.Block(U*(crown-.486f),new(2.32f,.442f,1.91f),Ochre,1.147f);
                pier.Block(U*(crown-.226f),new(2.66f,.094f,1.968f),Turquoise);
                pier.Block(U*(crown-.103f),new(2.77f,.195f,2.051f),Bone);
                foreach(int s in new[]{-1,1})
                {
                    float reach=s*(i==2 && s>0?2.16f:2.77f);
                    pier.Rib(U*(crown-3.39f),new(0,crown+reach*NoriaDrive.Pitch-.252f,reach),.69f,.432f,Ochre,8);
                }
                piers[i]=Install(pier,NoriaDrive.Pier,basePoint,face,5);
            }
            props.buildings.CarryBetween(tray,2,piers);
            NoriaDrive.Fit(assembly,tray,bearings[0],props);
            KeeperStair(at,face,tray);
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
