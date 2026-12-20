using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

// The kite perches facing the lake. The two eye lamps, head and breast,
// and each wing's coverts and primary feathers can be struck separately.
internal static partial class KiteStair
{
    sealed partial class Perch
    {
        static void Ovoid(Masonry m,Vector3 centre,Vector3 radius,float pitch,Color coat,int n=13)
        {
            var rot=Quaternion.Euler(pitch,0,0);
            Vector3[] Ring(float a)
            {
                var v=new Vector3[n];
                for(int i=0;i<n;i++)
                {
                    float theta=2*PI*i/n;
                    float r=Cos(a);
                    v[i]=centre+rot*Vector3.Scale(radius,new Vector3(Cos(theta)*r,Sin(a),Sin(theta)*r));
                }
                return v;
            }
            var low=Ring(-1.497f);
            for(int j=1;j<=8;j++)
            {
                var high=Ring(-1.497f+j*.37425f);
                Solid(m,low,high,coat*(j==6?1.047f:1));
                low=high;
            }
        }

        Section PerchBeam(Vector3 at)
        {
            var frame=new Masonry();
            var light=new LanternGlass();
            foreach(int s in Both)
            {
                // The two legs stand on the fixed capitals and straddle
                // the paving. The middle deck can fall between them.
                var p=X*(s*3.368f)-Z*2.259f;
                Round(frame,p+Y*.706f,1.933f,1.529f,Slate,.776f);
                Round(frame,p+Y*3.815f,1.446f,5.161f,Chalk,.719f);
                for(int j=0;j<4;j++)
                    Round(frame,p+Y*(1.38f+j*1.575f),1.622f-.091f*j,.247f,j%2==0?Brass:Slate);
                var knee=p+Y*4.574f;
                Bar(frame,knee,p+Z*3.665f+Y*7.231f,.968f,1.181f,Bronze,.579f,6);
                Bar(frame,knee,p-X*(s*3.48f)+Y*6.522f,.792f,.877f,Stone);
                Bar(frame,p+Y*6.356f,p+Z*2.148f+Y*6.935f,1.221f,1.435f,Chalk,.774f);
                var lens=p+Z*.674f+Y*3.682f;
                Halo(frame,lens,.513f,.146f,Bronze);
                Halo(frame,lens,.366f,.074f,Sun);
                for(int k=0;k<3;k++)
                {
                    var p0=p+Y*(1.516f+k*.38f)+Z*.719f;
                    foreach(int side in Both)
                        Bar(frame,p0+X*(side*.43f),p0+Y*.237f,.089f,.084f,k==1?Patina:Gold);
                }
                // Hammered ends of the bird's projecting support bar.
                var seal=X*(s*3.588f)+Y*7.686f+Z*.539f;
                Bar(frame,seal-X*(s*.317f),seal+X*(s*.11f),1.26f,1.26f,Bronze,.861f,10);
                Bar(frame,seal+X*(s*.093f),seal+X*(s*.19f),.907f,.907f,Onyx,.916f,10);
                Bar(frame,seal+X*(s*.168f),seal+X*(s*.26f),.658f,.718f,Gold,.593f);
                Bar(frame,seal+X*(s*.241f),seal+X*(s*.424f),.426f,.413f,Cold,.113f);
                light.Add(lens+Z*.183f,1.782f,new(1.652f,.577f,.117f),LanternGlass.Kind.Halo);
            }
            frame.Block(new(0,6.556f,-2.267f),new(7.958f,.804f,1.819f),Slate);
            frame.Block(new(0,7.217f,-.584f),new(7.697f,.777f,4.847f),Stone);
            frame.Block(new(0,7.617f,-.493f),new(7.967f,.174f,5.183f),Bronze);
            Bar(frame,new(-3.481f,7.686f,.539f),new(3.481f,7.686f,.539f),.833f,1.131f,Brass,1,8);
            var support=Set(frame,Coil,at,4,piers[2],Fabric.Iron,light);
            piers[3].above.Add(support);
            return support;
        }

        static void Beak(Masonry bird)
        {
            // The thin bronze cutting edge rolls over a dark lower bill.
            // At the hook the ridge turns down by almost a right angle.
            Vector3[] Rim(float y,float z,float width,float height,float a)
            {
                var centre=Y*y+Z*z;
                var side=X*width;
                var ridge=(Y*Cos(a)+Z*Sin(a))*height;
                return new[]{centre+ridge,centre+side*.69f+ridge*.736f,centre+side,
                    centre+side*.87f-ridge*.143f,centre-side*.87f-ridge*.143f,
                    centre-side,centre-side*.69f+ridge*.736f};
            }
            var baseRing=Rim(14.135f,3.123f,.947f,1.134f,.057f);
            var lip=Rim(14.028f,4.149f,.702f,.973f,.23f);
            var bridge=Rim(13.806f,4.704f,.472f,.754f,.92f);
            var hook=Rim(13.368f,4.809f,.312f,.444f,1.45f);
            var point=Rim(12.835f,4.536f,.048f,.098f,2.29f);
            Solid(bird,baseRing,lip,Gold);
            Solid(bird,lip,bridge,Brass);
            Solid(bird,bridge,hook,Bronze);
            Solid(bird,hook,point,Onyx);
            Bar(bird,new(0,13.842f,3.036f),new(0,13.601f,4.711f),1.329f,.654f,Blue,.511f,7,Y);
            foreach(int side in Both)
            {
                var nostril=new Vector3(.631f*side,14.709f,3.928f);
                Bar(bird,nostril-X*(side*.173f),nostril+X*(side*.105f),.318f,.216f,Bronze,.722f,7,Y);
                Bar(bird,nostril+X*(side*.096f),nostril+X*(side*.123f),.217f,.113f,Coal,.942f,7,Y);
            }
        }

        Section Body(Vector3 at,Section perch)
        {
            var bird=new Masonry();
            Ovoid(bird,new(0,11.655f,-.51f),new(2.585f,3.634f,2.689f),31,Patina);
            Ovoid(bird,new(0,13.976f,1.267f),new(1.941f,2.343f,1.89f),24,Bronze);
            Ovoid(bird,new(0,14.913f,1.907f),new(1.927f,1.669f,1.847f),8,Silver);
            foreach(int s in Both)
            {
                var knee=new Vector3(1.179f*s,9.91f,-.192f);
                var heel=new Vector3(1.337f*s,8.32f,.453f);
                Bar(bird,knee,heel,.913f,1.182f,Bronze,.61f,7);
                for(int j=-1;j<=1;j++)
                {
                    var toe=heel+X*(j*.33f);
                    var claw=toe+new Vector3(.152f*j,-.27f,.852f-.161f*Abs(j));
                    if(j!=0)Bar(bird,heel,toe,.251f,.326f,Brass,1,6);
                    Bar(bird,toe,claw,.272f,.316f,Brass,.74f,6);
                    Bar(bird,claw,claw-Y*.693f-Z*.165f,.249f,.266f,Coal,.097f,6);
                }
                // Split tail, swept behind the retaining wall.
                for(int j=0;j<4;j++)
                {
                    var tip=new Vector3(s*(1.138f+j*.901f),6.349f-.484f*j,-7.177f-j*.671f);
                    Feather(bird,new(s*(.634f+j*.275f),12.07f,-1.663f),tip,1.498f,-Z,
                        j%2==1?Blue:Bronze,Gold);
                }
                for(int row=0;row<3;row++)
                for(int j=0;j<4-row;j++)
                {
                    float x=(.263f+j*.546f);
                    var a=new Vector3(s*x,13.93f-row*1.291f-.318f*x,2.791f-.239f*x*x-row*.46f);
                    Feather(bird,a,a+new Vector3(s*(.336f-.15f*row),-2.384f,-.63f),.898f,Z,
                        (j+row)%2==0?Copper:Bronze,Brass);
                }
                // Dark mantle, swept brow and a narrow silver nape.
                for(int j=0;j<4;j++)
                {
                    var a=new Vector3(1.487f*s,15.187f-j*.365f,2.635f);
                    var b=new Vector3((2.626f-.146f*j)*s,16.638f-j*1.389f,-.873f);
                    Feather(bird,a,b,1.224f,X*s,j%2==1?Blue:Patina,Brass);
                }
                for(int j=0;j<5;j++)
                {
                    float f=j*.25f;
                    var a=new Vector3(s*(.127f+1.325f*f),15.593f+.347f*f,3.474f-.674f*f);
                    var b=new Vector3(s*(.193f+2.187f*f),17.34f-.966f*f,-.137f+.558f*f);
                    Feather(bird,a,b,1.067f,Y+Z*.57f,j%2==1?Silver:Blue,Brass);
                    var cheek=new Vector3(s*(.433f+1.268f*f),14.443f+.292f*f,3.297f-.408f*f);
                    var tip=cheek+new Vector3(s*(.572f+.298f*f),-1.405f+.297f*f,-.336f-.768f*f);
                    Feather(bird,cheek,tip,.741f,Z+X*(.441f*s),j%2==0?Silver:Onyx,Gold);
                }
                var brow=new Vector3(.234f*s,15.113f,3.812f);
                Bar(bird,brow,new(2.153f*s,15.794f,3.092f),.604f,.592f,Onyx,.517f,6);
                Bar(bird,brow+Y*.158f+Z*.141f,new(2.624f*s,16.342f,2.839f),.327f,.359f,Gold,.264f,6);
            }
            Beak(bird);
            return Set(bird,Avian,at,5,perch,Fabric.Iron);
        }

        void Eyes(Vector3 at,Section body)
        {
            foreach(int s in Both)
            {
                var m=new Masonry();
                var lamps=new LanternGlass();
                var p=new Vector3(s*1.176f,14.881f,3.381f);
                var axis=(Z+X*(.516f*s)-Y*.233f).normalized;
                Bar(m,p-axis*.471f,p+axis*.071f,1.394f,1.043f,Onyx,.895f,10,Y);
                Bar(m,p+axis*.064f,p+axis*.156f,1.194f,.911f,Bronze,.875f,10,Y);
                Bar(m,p+axis*.143f,p+axis*.292f,.891f,.721f,Cold,.783f,10,Y);
                Bar(m,p+axis*.276f,p+axis*.411f,.356f,.499f,Blue,.797f,9,Y);
                lamps.Add(p+axis*.476f,1.591f,new(.341f,1.893f,2.792f),LanternGlass.Kind.Halo);
                Set(m,Eye,at,1,body,Fabric.Glass,lamps);
            }
        }

        void Wing(int s,Vector3 at,Section body)
        {
            var inner=new Masonry();
            var outer=new Masonry();
            Vector3 Arm(float t)=>new(s*(1.392f+7.169f*t),
                13.632f+5.99f*t-.51f*Sin(t*PI),.35f+1.365f*t);
            Bar(inner,Arm(0),Arm(1),2.39f,2.774f,Bronze,.639f,8);
            Bar(inner,Arm(0)+Y*.962f,Arm(1)+Y*.623f,.621f,.788f,Gold,.531f,8);
            for(int i=0;i<9;i++)
            {
                float t=i/8f;
                var shoulder=Arm(t);
                var end=new Vector3(s*(3.517f+10.08f*t),8.94f+6.66f*t,-4.279f+2.452f*t);
                Feather(inner,shoulder,end,1.927f,Z,i%3==1?Bronze:Blue,Brass);
                Feather(inner,shoulder+Z*.918f,Vector3.Lerp(shoulder,end,.742f)+Z*.823f,
                    1.572f,Z,i%2==0?Patina:Copper,Gold);
                Feather(inner,shoulder+Z*1.164f,shoulder+new Vector3(s*1.862f,-1.585f,.668f),
                    1.281f,Z,i%2==0?Brass:Silver,Gold);
                // Layered metal quills cover the broad structural spar,
                // including the rear silhouette seen on the saddle walk.
                var p=shoulder+Y*(1.21f-.347f*t);
                var apex=p+new Vector3(1.943f*s,1.894f+1.151f*t*t,-.254f);
                Feather(inner,p,apex,1.081f,Y,i%2==0?Brass:Bronze,Gold);
                var covert=Vector3.Lerp(shoulder,end,.549f);
                Feather(inner,p+Z*.769f,covert+Z*1.112f,1.54f,Z,i%3==0?Patina:Bronze,Gold);
                Feather(inner,p-Z*.662f,covert-Z*.619f,1.49f,-Z,i%2==0?Patina:Blue,Brass);
            }
            // A fan with a deep slotted edge. The outer quills are
            // joined to the wrist rather than the neighbouring quills.
            for(int i=0;i<10;i++)
            {
                float t=i/9f;
                var end=new Vector3(s*(14.692f+5.37f*Sin(PI*t)-1.751f*t),
                    16.944f+11.423f*t,-2.028f+4.047f*t);
                var wrist=Arm(.808f+.206f*t);
                Feather(outer,wrist,end,2.333f,Z,i%3==0?Blue:Bronze,Gold);
                Feather(outer,wrist+Z*.83f,Vector3.Lerp(wrist,end,.711f)+Z*.964f,
                    1.877f,Z,i%2==0?Patina:Brass,Silver);
                Feather(outer,wrist+Z*1.171f,Vector3.Lerp(wrist,end,.437f)+Z*1.346f,
                    1.716f,Z,Copper,Gold);
            }
            var shoulderJoint=Set(inner,Pinion,at,3,body,Fabric.Iron);
            Set(outer,Pinion,at,2,shoulderJoint,Fabric.Iron);
        }

        partial void Crest()
        {
            var at=Point(Tower);
            var frame=PerchBeam(at);
            var body=Body(at,frame);
            Eyes(at,body);
            foreach(int s in Both)Wing(s,at,body);
        }
    }
}
