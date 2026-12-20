using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;

internal static partial class Westreach
{
    internal static Vector3 OnBridge(float t)
    {
        var from=Ground(BridgeFrom.x,BridgeFrom.y,.064f);
        var to=Ground(BridgeTo.x,BridgeTo.y,.064f);
        float sag=Sin(t*PI);
        return Vector3.Lerp(from,to,t)-Vector3.up*(2.37f*sag*sag);
    }
    sealed partial class Mason
    {
        internal void HighCountry()
        {
            Spires();
            Chapel();
            SuspensionBridge();
            Beacon();
        }

        void Spires()
        {
            var site=Site(5);
            var face=Turn(98);
            for(int side=-1;side<=1;side+=2)
            {
                var at=site+face*new Vector3(side*4.16f,0,side*1.77f);
                float h=side>0?28.8f:19.2f;
                var tower=new Masonry();
                Pier(tower,h,4.15f,Limestone,Slate);
                for(int k=0;k<8;k++)
                {
                    var unit=Radial(k*PI*.25f);
                    var foot=unit*3.69f;
                    var tip=unit*1.72f+Up*(h*.51f);
                    tower.Rib(foot-Up*1.39f,tip,.74f,.206f,Slate,7);
                    tower.Rib(foot*1.16f,tip+unit*.13f,.148f,.089f,Verdigris);
                    var p=unit*1.93f+Up*(h*.61f);
                    tower.Block(p,new(.413f,h*.41f,.413f),Iron,.81f,6);
                    tower.Block(p+unit*.209f,new(.138f,h*.37f,.138f),Ice,.76f,6);
                }
                var shaft=Place(tower,"White Stair watch",at,face,8);
                var gallery=new Masonry();
                Drum(gallery,Up*.51f,6.7f,1.08f,Slate,.88f);
                Drum(gallery,Up*1.16f,5.21f,.37f,Gold,.87f);
                for(int k=0;k<8;k++)
                {
                    var v=Radial(k*PI*.25f);
                    var knee=v*1.71f+Up*8.41f;
                    gallery.Rib(v*2.49f+Up,knee,.276f,.134f,Ashlar,6);
                    gallery.Rib(knee,v*3.11f+Up*12.51f,.294f,.021f,Gold);
                    gallery.Rib(knee,Up*6,.273f,.15f,Verdigris);
                }
                Drum(gallery,Up*4.12f,1.11f,5.71f,Ice,.38f);
                Drum(gallery,Up*7.53f,5.23f,.74f,Limestone);
                float rise=side>0?18.13f:11.34f;
                Drum(gallery,Up*(7.88f+rise*.5f),4.81f,rise,Verdigris,.017f);
                for(int k=0;k<6;k++)
                    Drum(gallery,Up*(7.91f+rise*.147f*k),5.03f-k*.714f,.255f,Slate,.91f);
                var peak=Up*(7.88f+rise);
                gallery.Rib(peak-Up,peak+Up*3.91f,.183f,.038f,Gold,7);
                Drum(gallery,peak+Up*1.97f,.59f,1.11f,Ice,.19f);
                var halo=new LanternGlass();
                halo.Add(Up*4.4f,10.8f,Ice*.48f);
                halo.Add(peak+Up*2.1f,6.73f,Ice*.69f);
                Place(gallery,"Stairwatch lantern",at+Up*h,face,4,shaft,glow:halo);
            }
        }

        void Chapel()
        {
            var site=Site(6);
            var orientation=Turn(-59);
            Alcove(1,orientation);
            var columns=new Section[6];
            for(int i=0;i<3;i++)
            {
                var middle=site+orientation*Front*(8-i*8);
                for(int j=0;j<2;j++)
                {
                    int sign=2*j-1;
                    var col=new Masonry();
                    Pier(col,8.44f,1.86f,Ashlar,Limestone);
                    var peak=Up*11.47f;
                    Drum(col,peak,1.53f,6.01f,Slate,.02f);
                    for(int tier=0;tier<3;tier++)
                        Drum(col,Up*(8.53f+tier),1.63f-.223f*tier,.29f,Verdigris);
                    var foot=middle+orientation*Right*(sign*5.82f);
                    var support=columns[2*i+j]=Place(col,"Chapel lancet",foot,orientation,4);
                    if(i==0 || i==2 && j==0)continue;
                    var vault=new Masonry();
                    Curve(vault,Up*6.3f,3.97f,.52f,1.25f,Limestone,19,0,PI);
                    Curve(vault,Up*6.3f,3.51f,.17f,1.31f,Slate,19,0,PI);
                    vault.Block(Up*1.28f,new(7.98f,2.71f,.71f),Slate);
                    for(int k=-2;k<=2;k++)
                        vault.Block(new(k*1.39f,4.34f,0),new(.19f,3.76f,.35f),Limestone);
                    var bay=Place(vault,"Chapel side bay",foot+orientation*Front*4,orientation*Turn(90),3,support);
                    columns[2*i+j-2].above.Add(bay);
                }
                // A broken roof leaves the nave open for overhead casts.
                if(i==1)continue;
                var arch=new Masonry();
                Curve(arch,Up*7.87f,5.77f,1.02f,1.75f,Ashlar,29,0,PI);
                Curve(arch,Up*7.87f+Front*.87f,5.41f,.204f,.21f,Gold,31,0,PI);
                var rose=Up*(i==0?13.21f:8.57f);
                float r=i==0?2.63f:4.71f;
                Curve(arch,rose,r,.43f,1.14f,Limestone,32);
                for(int j=0;j<12;j++)
                {
                    var ray=Arc(j*Tau/12);
                    Curve(arch,rose+ray*r*.683f,r*.159f,.089f,.19f,Verdigris,9);
                    Beam(arch,rose+ray*r*.24f,rose+ray*r*.52f,.119f,.15f,Ice);
                    Beam(arch,rose+ray*r,rose+ray*r*(j%3==0?1.36f:1.12f),.157f,.25f,Gold);
                }
                Star(arch,rose,r*.224f,Ice);
                var light=new LanternGlass();
                light.Add(rose+Front*.71f,5.09f,Ice*.58f);
                var ring=Place(arch,"Frost chapel rose",middle,orientation,5,columns[i*2],glow:light);
                columns[2*i+1].above.Add(ring);
            }
        }

        void SuspensionBridge()
        {
            // Sample the actual bank heights. The full span is walkable in
            // either direction even if the global terrain sampler changes.
            var a=Ground(BridgeFrom.x,BridgeFrom.y,.064f);
            var b=Ground(BridgeTo.x,BridgeTo.y,.064f);
            var facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(b-a,Up));
            var banks=new Section[2];
            for(int end=0;end<2;end++)
            {
                var at=end==0?a:b;
                var arch=new Masonry();
                foreach(int side in new[]{-1,1})
                {
                    var p=Right*2.94f*side;
                    Drum(arch,p-Up*.37f,1.62f,3.63f,Ashlar,.87f);
                    Drum(arch,p+Up*3.51f,1.05f,6.37f,Limestone,.71f);
                    Drum(arch,p+Up*6.28f,1.32f,.71f,Slate,.81f);
                    Drum(arch,p+Up*7.43f,.76f,1.79f,Gold,.015f);
                    for(int j=0;j<4;j++)
                        Drum(arch,p+Up*(1.45f+1.23f*j),1.17f-.07f*j,.168f,Iron);
                    arch.Rib(p+Up*6.16f,p*.72f+Up*5.91f,.21f,.19f,Iron);
                    arch.Block(p+Up*4.36f,new(1.04f,.77f,1.04f),Lamp,1,8);
                }
                Curve(arch,Up*5.3f,2.86f,.39f,.71f,Verdigris,15,0,PI);
                Star(arch,Up*8.55f,1.06f,Lamp);
                banks[end]=Place(arch,"Ravine anchorage",at,facing,7);
            }
            const int count=16;
            var deck=new Section[count];
            // Every board is seated in a continuous stringer. A flame can
            // remove one bay, and severing a stone anchor frees that half.
            for(int i=0;i<count;i++)
            {
                float t0=i/(float)count,t1=(i+1f)/count;
                var from=OnBridge(t0);var to=OnBridge(t1);
                var forward=Quaternion.LookRotation(to-from);
                float length=(to-from).magnitude;
                var m=new Masonry();
                m.Block(-Up*.218f,new(4.67f,.274f,length+.057f),Oak);
                const int boards=14;
                for(int k=0;k<boards;k++)
                {
                    float z=length*((k+.5f)/boards-.5f);
                    float w=4.41f+.26f*Sin(i*1.62f+k*4.73f);
                    m.Block(new(0,-.064f,z),new(w,.128f,length/boards-.017f),
                        Oak*(.82f+.24f*Sin(2.71f*k+.92f*i)));
                }
                foreach(int sign in new[]{-1,1})
                {
                    float x=sign*2.08f;
                    float half=length*.5f;
                    var left=new Vector3(x,0,-half);var right=new Vector3(x,0,half);
                    var vertical=Quaternion.Inverse(forward)*Up;
                    var crown=left+vertical*(5.91f-4.36f*Sin(t0*PI));
                    var tip=right+vertical*(5.91f-4.36f*Sin(t1*PI));
                    m.Rib(crown,tip,.081f,.081f,Iron,6);
                    m.Rib(left-vertical*.33f,crown,.067f,.055f,Gold);
                    m.Rib(left+vertical*.94f,right+vertical*.94f,.073f,.074f,Oak);
                    m.Rib(left+vertical*.51f,right+vertical*.51f,.032f,.032f,Iron);
                    m.Rib(left-vertical*.31f,left+vertical*1.14f,.15f,.105f,Oak,6);
                    m.Rib(left-vertical*.31f,right-vertical*.31f,.141f,.143f,Iron,5);
                    m.Block(left+vertical*1.22f,new(.17f,.26f,.17f),i%3==0?Lamp:Gold,.73f,6);
                }
                deck[i]=Place(m,"Ravine footbridge",(from+to)*.5f,forward,3,
                    i==0?banks[0]:i==count-1?banks[1]:null,Fabric.Wood);
            }
            for(int i=0;i<count/2-1;i++)
            {
                deck[i].above.Add(deck[i+1]);
                deck[count-1-i].above.Add(deck[count-2-i]);
            }
        }

        void Beacon()
        {
            var site=Site(8);
            var rotation=Turn(-34);
            var baseStone=new Masonry();
            for(int i=0;i<5;i++)Drum(baseStone,Up*(.18f+i*.44f),9.94f-i*.85f,.49f,Ashlar,.92f);
            Drum(baseStone,Up*7.44f,5.89f,10.71f,Slate,.44f);
            for(int i=0;i<8;i++)
            {
                var v=Radial(i*Tau/8);
                var bottom=v*3.06f+Up*2.17f;
                var upper=v*1.37f+Up*12.73f;
                baseStone.Rib(bottom,upper,.47f,.26f,Limestone,7);
                baseStone.Rib(bottom+v*.41f,upper+v*.14f,.14f,.092f,Gold,5);
            }
            Drum(baseStone,Up*12.89f,4.11f,.71f,Verdigris);
            var foot=Place(baseStone,"South beacon",site,rotation,7);
            var assembly=new Masonry();
            var glow=new LanternGlass();
            for(int i=0;i<6;i++)
            {
                var arm=Radial(i*Tau/6);
                var edge=arm*6.76f+Up*4.81f;
                var bow=arm*2.71f+Up*1.08f;
                assembly.Rib(arm*.78f-Up*.63f,bow,.57f,.36f,Slate,7);
                assembly.Rib(bow,edge,.34f,.17f,Gold,7);
                assembly.Rib(edge,edge+Up*3.09f,.57f,.01f,Iron,6);
                assembly.Rib(edge,arm*4.91f+Up*1.83f,.071f,.032f,Iron,5);
                Drum(assembly,arm*4.91f+Up*1.72f,.54f,.87f,Lamp,.073f);
                glow.Add(arm*4.91f+Up*1.91f,1.73f,Lamp*.47f);
            }
            Drum(assembly,Up*2.8f,2.1f,5.62f,Gold,.51f);
            Drum(assembly,Up*6.81f,.57f,3.01f,Lamp,4.52f);
            Drum(assembly,Up*10.97f,2.63f,5.51f,Lamp,.019f);
            glow.Add(Up*9.91f,12.44f,Lamp*.83f);
            Place(assembly,"Six lanterns",site+Up*13.06f,rotation,4,foot,Fabric.Iron,glow);
        }
    }
}
