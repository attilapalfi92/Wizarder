using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;

internal static partial class Westreach
{
    internal const string Frieze="Ivory hunt",Floor="Lodge floor",Settle="Lodge settle";
    sealed partial class Mason
    {
        // Alpha selects the finish and the grain direction of each plank.
        // Use the same channel on cut pieces and on the review model.
        static readonly Color Tusk=new(.807f,.633f,.376f,.236f),
            Ochre=new(.567f,.289f,.073f,.34f),BoneShade=new(.416f,.266f,.121f,.236f),
            GrainDark=new(.102f,.043f,.021f),Steel=new(.041f,.044f,.048f);
        static Color Sawn(int index,float axis=1,float exposure=1)
        {
            var c=Oak*((.794f+.204f*Sin(1.68f+2.158f*index))*exposure);
            c.a=axis;return c;
        }

        // Tapered relief with a rounded, faceted face. The rim lies against
        // the board. A shallow ridge catches the glancing light above it.
        static void Lentil(Masonry m,Vector3 centre,float x,float y,float rise,float tilt,Color c,int sides=13)
        {
            var edge=new Vector3[sides];
            var cap=new Vector3[sides];
            var right=Arc(tilt);var up=Arc(tilt+PI*.5f);
            var inside=centre+Front*rise*.36f;
            for(int i=0;i<sides;i++)
            {
                float a=Tau*i/sides;
                var ray=right*(x*Cos(a))+up*(y*Sin(a));
                edge[i]=centre+ray;
                cap[i]=centre+ray*.651f+Front*rise;
            }
            for(int i=0;i<sides;i++)
            {
                int j=(i+1)%sides;
                m.Polygon(new[]{edge[i],edge[j],cap[j],cap[i]},inside,c,-2);
            }
            m.Polygon(cap,inside,c,-2);
            m.Polygon(edge,inside,c,-2);
        }

        static void Hart(Masonry m)
        {
            // The white stag stands against the setting sun. Stagger the legs
            // and their cloven feet so the figure reads from the road below.
            Vector3 P(float x,float y,float z=.461f)=>new(x,y,z);
            var sun=P(-.846f,7.48f,.328f);
            Lentil(m,sun,.716f,.716f,.092f,0,Ochre,24);
            Lentil(m,sun+Front*.093f,.55f,.55f,.046f,0,new(1.557f,.524f,.096f),24);
            for(int i=0;i<19;i++)
            {
                var r=Arc(Tau*i/19);
                m.Rib(sun+r*.754f,sun+r*(i%2==0?.87f:.954f),.048f,.008f,Gold,4);
            }
            void Leg(float x,float y,float kneeX,float kneeY,float heelX,float heelY,float z,Color c)
            {
                var root=P(x,y,z);var knee=P(kneeX,kneeY,z);var heel=P(heelX,heelY,z);
                m.Rib(root,knee,.124f,.069f,c,7);
                m.Rib(knee,heel,.069f,.038f,c,7);
                m.Rib(heel,heel+new Vector3(.131f,-.069f,0),.053f,.06f,Ochre,6);
            }
            Leg(-.709f,6.247f,-1.247f,5.907f,-1.689f,5.29f,.426f,BoneShade);
            Leg(.438f,6.211f,.911f,5.73f,1.221f,5.29f,.421f,BoneShade);
            Lentil(m,P(-.14f,6.379f,.394f),1.06f,.366f,.185f,.034f,Tusk,18);
            Lentil(m,P(-.931f,6.349f,.39f),.392f,.438f,.215f,-.123f,Tusk);
            Lentil(m,P(-1.345f,6.594f,.392f),.321f,.129f,.126f,-.551f,Tusk);
            Leg(-.898f,6.284f,-.724f,5.807f,-1.069f,5.291f,.531f,Tusk);
            Leg(.578f,6.279f,1.257f,6.012f,.983f,5.553f,.56f,Tusk);
            var shoulder=P(.556f,6.294f);
            Lentil(m,shoulder,.42f,.445f,.186f,.3f,Tusk);
            m.Rib(shoulder,P(.871f,7.146f,.494f),.412f,.175f,Tusk,11);
            Lentil(m,P(1.135f,7.171f,.451f),.427f,.211f,.194f,-.273f,Tusk);
            Lentil(m,P(.744f,7.354f,.431f),.253f,.102f,.12f,-.423f,Tusk);
            Lentil(m,P(1.563f,7.064f,.486f),.111f,.089f,.062f,.11f,Steel);
            Lentil(m,P(1.107f,7.23f,.646f),.056f,.039f,.026f,.21f,Iron);
            // The near and far antler fork in different directions.
            foreach(int side in new[]{-1,1})
            {
                float z=.468f+.069f*side;
                var start=P(.863f,7.215f,z);
                var bend=P(.932f+.412f*side,7.619f,z);
                var knee=P(.909f+.825f*side,7.742f,z);
                var fork=side<0?P(-.267f,8.789f,z):P(2.049f,8.008f,z);
                m.Rib(start,bend,.087f,.061f,Ochre,7);
                m.Rib(bend,knee,.065f,.044f,Tusk,6);
                m.Rib(knee,fork,.052f,.006f,Tusk,6);
                m.Rib(bend,bend+new Vector3(.061f*side,.42f,0),.054f,.006f,Tusk);
                m.Rib(start+Up*.154f,start+new Vector3(.132f*side,.719f,0),.055f,.007f,Tusk);
                if(side<0)m.Rib(knee,knee+new Vector3(.154f,.594f,0),.049f,.002f,Tusk);
            }
            for(int i=0;i<5;i++)
            {
                var tip=P(.595f+i*.037f,6.87f+.044f*i,.498f);
                m.Rib(tip,tip+new Vector3(-.27f,-.25f-.053f*i,0),.056f,.013f,Tusk);
            }
        }

        static void TreeRelief(Masonry m,float x,float h)
        {
            var foot=new Vector3(x,5.18f,.337f);
            var tip=foot+Up*h;
            m.Rib(foot,tip,.051f,.029f,Gold);
            for(int layer=0;layer<4;layer++)
            {
                var centre=tip-Up*(h*(.1f+layer*.18f));
                var spread=Right*(.164f+.074f*layer)*Min(h,1.096f);
                foreach(int sign in new[]{-1,1})
                {
                    var edge=centre+spread*sign-Up*h*.263f;
                    m.Rib(centre,edge,.069f,.021f,layer==0?Tusk:Ochre);
                    m.Rib(centre-Up*.118f,edge+Up*.083f,.058f,.007f,Gold);
                }
            }
        }

        void LodgeGable(Section frame,Vector3 at,Quaternion face)
        {
            var m=new Masonry();
            for(int j=-16;j<=16;j++)
            {
                float x=j*.366f;
                float h=4.426f-.702f*Abs(x);
                m.Block(new(x,4.95f+h*.5f,.211f),new(.361f,h,.216f),Sawn(j,1,.576f));
            }
            var sill=Up*4.876f+Front*.314f;
            m.Block(sill,new(14.73f,.493f,.21f),Sawn(4,.79f));
            Hart(m);
            for(int side=-1;side<=1;side+=2)
            {
                TreeRelief(m,side*2.394f,side>0?2.147f:1.887f);
                TreeRelief(m,side*3.197f,side>0?1.272f:1.612f);
                TreeRelief(m,side*3.948f,.943f);
                TreeRelief(m,side*4.567f,.711f);
                Beam(m,new(0,9.41f,.36f),new(7.61f*side,4.04f,.36f),.229f,.231f,Sawn(6,.79f));
                Beam(m,new(0,9.437f,.49f),new(7.61f*side,4.067f,.49f),.052f,.048f,Gold);
                m.Block(sill+Up*(.216f*side)+Front*.124f,new(14.858f,.049f,.052f),Gold);
                for(int k=1;k<=22;k++)
                {
                    var begin=sill+Right*((k-1)*.315f*side)+Front*.128f;
                    var end=begin+Right*(.315f*side);
                    float bend=k%2==0?.124f:-.124f;
                    foreach(float mirror in new[]{1f,-1f})
                    {
                        var tilt=Up*(mirror*bend);
                        m.Rib(begin-tilt,end+tilt,.031f,.031f,mirror>0?Tusk:Gold,4);
                    }
                }
                // A second, three-dimensional pair of antlers follows the
                // ridge beam, breaking the silhouette against the sky.
                Vector3 Crown(float t)=>new(side*(.048f+3.21f*t),9.349f+.069f*t+1.723f*t*t,
                    .284f-.443f*t*t+.26f*Sin(t*PI));
                for(int k=0;k<13;k++)
                {
                    float t=k/13f;
                    var p=Crown(t);
                    m.Rib(p,Crown((k+1)/13f),.204f-.18f*t,.193f-.184f*t,k<2?Gold:Tusk,8);
                    if(k%3!=2)continue;
                    var joint=p+new Vector3(-side*.17f,.507f,.07f);
                    var tip=joint+new Vector3(side*(.12f-.37f*t),.874f-.437f*t,-.279f);
                    m.Rib(p,joint,.121f,.067f,Tusk,7);
                    m.Rib(joint,tip,.074f,.006f,Tusk,7);
                    if(k==5)m.Rib(joint,joint+new Vector3(-.422f*side,.511f,.153f),.061f,.004f,Tusk);
                }
            }
            var jewel=new Vector3(0,9.436f,.47f);
            Lentil(m,jewel,.281f,.369f,.171f,0,Ochre,8);
            Lentil(m,jewel+Front*.17f,.16f,.24f,.046f,0,Green,6);
            var halo=new LanternGlass();
            halo.Add(jewel+Front*.276f,.95f,Green*.364f,LanternGlass.Kind.Halo);
            Place(m,Frieze,at,face,2,frame,Fabric.Wood,halo,true);
        }

        static LanternGlass Porch(Masonry frame)
        {
            var glow=new LanternGlass();
            for(int side=-1;side<=1;side+=2)
            {
                var post=Right*(6.4f*side);
                var lamp=post+Up*2.983f+Front*.841f;
                for(int i=0;i<3;i++)
                {
                    float h=i==0?.231f:i==1?1.12f:4.29f;
                    frame.Block(post+Up*h,new(.598f,.149f,.598f),Steel);
                    frame.Block(post+Up*(h+.102f),new(.559f,.069f,.559f),Gold);
                }
                frame.Block(post+Up*.523f,new(.542f,1.047f,.542f),Sawn(side));
                frame.Rib(post+Up*3.862f,lamp+Up*.817f,.081f,.046f,Iron);
                frame.Rib(post+Up*3.144f,lamp+Up*.817f,.058f,.034f,Gold);
                frame.Rib(lamp+Up*.917f,lamp,.031f,.03f,Iron);
                Drum(frame,lamp,.329f,.651f,Lamp,.927f,6);
                for(int i=0;i<6;i++)
                {
                    var p=lamp+Radial(i*Tau/6)*.191f;
                    frame.Rib(p-Up*.367f,p+Up*.367f,.027f,.022f,Steel);
                }
                Drum(frame,lamp+Up*.438f,.576f,.253f,Gold,.193f,6);
                Drum(frame,lamp-Up*.413f,.162f,.205f,Gold,3.01f,6);
                Drum(frame,lamp-Up*.579f,.036f,.167f,Iron,2.749f,6);
                glow.Add(lamp+Front*.25f,1.52f,Lamp*.414f,LanternGlass.Kind.Halo);
                for(int i=0;i<6;i++)
                {
                    var knot=post+Up*(1.56f+i*.37f)+Front*.257f;
                    Lentil(frame,knot,.079f,.166f,.034f,i%2==0?.56f:-.56f,Ochre,6);
                }
            }
            return glow;
        }

        void LodgeFloor(Vector3 site,Quaternion face)
        {
            for(int bay=0;bay<3;bay++)
            {
                var m=new Masonry();
                var at=site+face*Front*(bay*4.13f-1.926f);
                m.Block(Up*(-.069f),new(12.25f,.162f,4.125f),GrainDark);
                for(int j=-5;j<=5;j++)
                {
                    float z=j*(4.13f/11);
                    float seam=Sin(j*3.643f+bay)*2.43f;
                    for(int side=-1;side<=1;side+=2)
                    {
                        float x=(side*6.171f+seam)*.5f;
                        m.Block(new(x,.041f,z),new(6.147f-seam*side,.072f,.361f),
                            Sawn(j+side*5+bay*7,.79f,.759f));
                        m.Block(new(seam+side*.083f,.074f,z),new(.036f,.017f,.036f),Steel,1,6);
                    }
                }
                var floor=Place(m,Floor,at,face,2,material:Fabric.Wood,lodge:true);
                if(bay==0)continue;
                int flank=bay==1?1:-1;
                var seat=new Masonry();
                seat.Block(Up*.513f,new(.811f,.114f,3.452f),Sawn(6,.61f));
                for(int side=-1;side<=1;side+=2)
                {
                    var post=Front*(side*1.483f);
                    seat.Block(post+Up*.247f,new(.742f,.51f,.164f),Oak,.816f);
                    seat.Block(post+Right*(flank*.35f)+Up*.922f,new(.143f,1.139f,.144f),Oak);
                    Drum(seat,post+Right*(flank*.35f)+Up*1.573f,.187f,.224f,Gold,.081f,6);
                }
                for(int j=0;j<3;j++)
                    seat.Block(Right*(flank*.369f)+Up*(.746f+j*.259f),new(.116f,.226f,3.247f),Sawn(j,.61f));
                Place(seat,Settle,at+face*Right*(flank*5.493f)+Up*.079f,face,1,floor,Fabric.Wood,lodge:true);
            }
        }
    }
}
