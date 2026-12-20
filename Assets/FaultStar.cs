using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;
using LightKind=LanternGlass.Kind;

internal static partial class BlueFault
{
    internal const string Plinth="Sidereal stone",Armillary="Glacier armillary",Sun="Fallen sun",
        Sill="Icebound portal",Seal="Glacial lens",Waylight="Sun compass";
    internal static Vector3 Prize=>Here(StarX,0,-16.65f);
    internal static Vector3 Approach=>Here(StarX,0,-9.96f);
    internal static Vector3 Star=>Here(StarX,0,1.2f);

    sealed partial class Cuttings
    {
        static readonly Color Bronze=new(.064f,.055f,.036f),Heat=new(3.67f,1.16f,.169f),
            Morning=new(5.28f,3.18f,1.08f),Slate=new(.132f,.151f,.164f),Stone=new(.365f,.36f,.352f);

        // Latitude and declination rings, each with an independent plane.
        // The outermost one is graduated so it reads across the dark bay.
        static void Band(Masonry m,Vector3 axis,Vector3 zero,float radius,float gauge,int ticks)
        {
            Vector3 y=Vector3.Cross(axis,zero).normalized;
            int n=ticks==0?32:ticks;
            Vector3 last=zero*radius;
            for(int i=1;i<=n;i++)
            {
                float angle=i*2*PI/n;
                var r=zero*Cos(angle)+y*Sin(angle);
                var p=r*radius;
                m.Rib(last,p,gauge,gauge,Bronze,6);
                if(ticks>0)
                {
                    bool major=i%6==0;
                    var c=major?Heat:Bronze;
                    float length=major?.318f:i%2==0?.174f:.098f;
                    m.Rib(p-r*.041f,p+r*length,major?.086f:.042f,.019f,c,5);
                    if(major)m.Rib(p,p-r*.18f,.083f,.017f,Bronze,5);
                }
                last=p;
            }
        }

        void Instrument()
        {
            var foot=new Masonry();
            foot.Block(U*.032f,new(4.21f,.795f,4.21f),Slate,.878f,12);
            foot.Block(U*.486f,new(3.67f,.16f,3.67f),Stone,1.027f,12);
            foot.Block(U*.887f,new(2.92f,.743f,2.92f),Slate,.643f,12);
            foot.Block(U*1.261f,new(2.14f,.182f,2.14f),Stone,1.16f,12);
            var baseRock=Set(foot,Plinth,Star,rock,6,null,Fabric.Stone);
            var body=new Masonry();
            const float lift=3.51f;
            body.Block(-U*(lift-1.435f),new(2.345f,.22f,2.345f),Bronze,.84f,16);
            for(int i=0;i<12;i++)
            {
                Vector3 a=Quaternion.AngleAxis(30*i,U)*X;
                body.Rib(a*1.51f-U*(lift-.516f),a*.929f-U*(lift-1.292f),.103f,.078f,Bronze);
                body.Rib(a*1.38f-U*(lift-.812f),a*1.172f-U*(lift-1.116f),.035f,.03f,Heat);
            }
            Band(body,X,U,2.18f,.088f,48);
            Band(body,Quaternion.AngleAxis(29,N)*U,N,2.073f,.068f,0);
            var axis=Quaternion.AngleAxis(-31,X)*N;
            Band(body,axis,X,1.81f,.061f,0);
            body.Rib(-axis*2.7f,-axis*1.87f,.012f,.108f,Bronze);
            body.Rib(-axis*1.91f,axis*1.91f,.048f,.048f,Bronze);
            body.Rib(axis*1.87f,axis*2.85f,.119f,.015f,Bronze);
            body.Rib(-X*.04f-U*2.18f,-X*.04f+U*2.18f,.04f,.04f,Bronze);
            body.Rib(U*2.24f,U*2.94f,.124f,.012f,Bronze);
            var pivot=Star+U*lift;
            var orbit=Set(body,Armillary,pivot,brass,4,baseRock,Fabric.Iron);
            var core=new Masonry();
            var lamps=new LanternGlass();
            core.Block(-U*.271f,new(.098f,.554f,.098f),Heat,10,8);
            core.Block(U*.271f,new(.976f,.554f,.976f),Morning,.1f,8);
            for(int i=0;i<12;i++)
            {
                float a=i*PI/6;
                Vector3 v=U*Cos(a)+N*Sin(a);
                core.Rib(v*.353f,v*(i%3==0?1.45f:.856f),.146f,.009f,i%3==0?Morning:Heat);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                lamps.Add(sign*X*.422f,1.722f,new(1.41f,.647f,.103f),LightKind.Halo);
                lamps.Add(sign*X*.572f,.44f,new(2.7f,1.49f,.41f),LightKind.Lens);
            }
            Set(core,Sun,pivot,brass,2,orbit,Fabric.Glass,lamps);
        }

        // One voussoir of the vault. The reveal and the raised bands
        // use the same centre as the roof so they meet at the springline.
        static void Wedge(Masonry m,float a,float b,float lo,float hi,float depth,float face,Color colour)
        {
            Vector3 V(float angle,float r,float z)=>X*(r*Cos(angle))+U*(2.232f+Sin(angle)*r)+N*z;
            Vector3[] Leaf(float z)=>new[]{V(a,lo,z),V(a,hi,z),V(b,hi,z),V(b,lo,z)};
            Vector3 p=V((a+b)*.5f,(lo+hi)*.5f,(depth+face)*.5f);
            var front=Leaf(face);
            var rear=Leaf(depth);
            float tag=colour.r<.1f?-5:-2;
            m.Polygon(front,p,colour,tag);
            m.Polygon(rear,p,colour,tag);
            for(int j=0;j<4;j++)
            {
                int k=(j+1)%4;
                m.Polygon(new[]{front[j],front[k],rear[k],rear[j]},p,colour,tag);
            }
        }
        void Door()
        {
            var at=Here(StarX,0,-13.45f);
            Section other=null;
            for(int s=-1;s<=1;s+=2)
            {
                var h=new Masonry();
                var jamb=X*(s*2.214f);
                h.Block(jamb-N*2.44f+U*.931f,new(1.417f,2.648f,6.43f),Slate);
                h.Block(X*(s*.91f)-N*5.42f+U*1.522f,new(1.86f,4.07f,.83f),Slate);
                h.Block(X*(s*.69f)-N*5.39f+U*3.84f,new(1.39f,.69f,.85f),Slate,.819f);
                for(int k=0;k<4;k++)
                {
                    h.Block(jamb+N*.671f+U*(.267f+k*.548f),new(1.427f,.534f,1.11f),
                        k%2==0?Stone:new Color(.263f,.265f,.278f));
                    h.Block(jamb+N*1.226f+U*(.267f+k*.548f),new(.849f,.53f,.24f),Slate);
                }
                for(int k=-1;k<=1;k+=2)
                {
                    var rod=jamb+X*(k*.467f)+N*1.25f;
                    h.Block(rod+U*1.146f,new(.312f,2.123f,.34f),Stone,.921f,8);
                    h.Block(rod+U*.393f,new(.428f,.396f,.454f),Bronze,.79f,8);
                    h.Block(rod+U*1.912f,new(.317f,.261f,.342f),Bronze,1.261f,8);
                }
                h.Block(jamb+N*.652f+U*.111f,new(1.754f,.664f,1.992f),Slate,.867f);
                h.Block(jamb+N*.747f+U*2.118f,new(1.454f,.239f,1.553f),Slate,1.103f);
                var baseStone=Set(h,Sill,at,rock,5,null,Fabric.Stone);
                var icefall=new Masonry();
                // Rime has grown around the piers and filled the seam
                // between the sanctuary wall and the back of the gallery.
                for(int k=0;k<9;k++)
                {
                    float lean=(k%3-.94f)*.66f;
                    var root=jamb+X*(s*(1.34f+.416f*Sin(k*3.61f)))-N*(.961f*k-.323f)-U*1.018f;
                    Needle(icefall,root,new(s*lean,Range(3.47f,7.59f)+.41f*k,-.31f),
                        Range(.69f,1.4f),1.22f,Range(.091f,.38f),7);
                }
                Needle(icefall,jamb+X*(s*.811f)+N*.831f-U*.59f,new(s*.541f,2.279f,.82f),.594f,.77f,.11f);
                Set(icefall,Spire,at,ice,4);
                if(s<0){other=baseStone;continue;}
                var roof=new Masonry();
                const int stones=19;
                for(int k=0;k<stones;k++)
                {
                    float a=PI*k/stones,b=PI*(k+1)/stones;
                    bool crown=k==stones/2;
                    Wedge(roof,a,b,1.49f,2.82f,-5.912f,.75f,Slate);
                    Wedge(roof,a+.004f,b-.004f,1.486f,crown?3.096f:2.855f,.737f,crown?1.58f:1.29f,
                        k%3==0?Stone:new Color(.248f,.255f,.268f));
                    Wedge(roof,a,b,1.487f,1.642f,1.231f,1.521f,Bronze);
                    Wedge(roof,a,b,2.636f,2.782f,1.239f,1.446f,Slate);
                    Wedge(roof,a,b,2.797f,2.91f,1.216f,1.439f,Stone);
                }
                var lintel=Set(roof,Sill,at,rock,6,baseStone,Fabric.Stone);
                other.above.Add(lintel);
                var drift=new Masonry();
                for(int k=0;k<11;k++)
                {
                    var root=new Vector3(1.51f*Sin(k*4.16f),4.047f,.067f-k*.573f);
                    Needle(drift,root,new(-.57f,Range(1.913f,4.422f)-root.x*.314f,-1.01f),1.494f,1.41f,.23f);
                }
                Set(drift,Crest,at,ice,2,lintel);
                var beacon=new Masonry();
                var lamps=new LanternGlass();
                Vector3 centre=N*1.751f+U*4.493f;
                for(int i=0;i<36;i++)
                {
                    var v=Quaternion.AngleAxis(10*i,N)*U;
                    var w=Quaternion.AngleAxis(10*(i+1),N)*U;
                    beacon.Rib(centre+v*.557f,centre+w*.557f,.041f,.041f,Bronze);
                    if(i%3!=0)continue;
                    beacon.Rib(centre,centre+v*(i%9==0?.994f:.477f),.141f,.006f,i%9==0?Morning:Heat);
                }
                for(int i=0;i<19;i++)
                {
                    var v=Quaternion.AngleAxis((i+.5f)*180/19-90,N)*U;
                    var q=N*1.332f+U*2.232f;
                    if(i==9)continue;
                    beacon.Rib(q+v*1.732f,q+v*2.419f,.033f,.069f,Bronze);
                    beacon.Rib(q+v*2.418f,q+v*2.58f,.081f,.004f,i%2==0?Heat:Bronze);
                }
                foreach(int sign in new[]{-1,1})
                {
                    var p=X*(sign*2.214f)+N*1.37f+U*1.12f;
                    beacon.Rib(p-U*.53f,p,.014f,.096f,Heat);
                    beacon.Rib(p,p+U*.82f,.097f,.008f,Heat);
                }
                lamps.Add(centre+N*.17f,1.58f,new(1.61f,.509f,.099f),LightKind.Halo);
                Set(beacon,Sun,at,brass,1,lintel,Fabric.Glass,lamps);
            }
            var slab=new Masonry();
            slab.Block(U*1.58f,new(3.35f,4.28f,.704f),Azure(.69f));
            for(int i=-3;i<=3;i++)
            {
                Vector3 root=X*(i*.432f)-U*.387f+N*.429f;
                Needle(slab,root,new(-.058f,4.27f,.194f),.376f,.31f,Range(.16f,.613f),6);
            }
            Set(slab,Seal,at,ice,3);
        }

        void Beacon(float x,float v,int sign)
        {
            Vector3 at=new(x,Marches.Height(x,Z+v),Z+v);
            var beacon=new Masonry();
            beacon.Block(U*.697f,new(.651f,2.08f,.651f),Slate,.563f,6);
            beacon.Block(U*1.683f,new(.49f,.202f,.49f),Bronze,.906f,8);
            var lamps=new LanternGlass();
            var heart=U*2.201f;
            for(int i=0;i<8;i++)
            {
                var v0=Quaternion.AngleAxis(45*i,X)*U;
                var v1=Quaternion.AngleAxis(45*(i+1),X)*U;
                beacon.Rib(heart+v0*.482f,heart+v1*.482f,.052f,.052f,Bronze);
            }
            beacon.Rib(heart-U*.507f,heart,.033f,.11f,Heat);
            beacon.Rib(heart,heart+U*.73f,.11f,.009f,Heat);
            beacon.Rib(heart-X*sign*.29f,heart+X*sign*.611f,.106f,.008f,Morning);
            lamps.Add(heart,.867f,new(1.37f,.397f,.074f),LightKind.Halo);
            Set(beacon,Waylight,at,brass,2,null,Fabric.Stone,lamps);
        }

        internal void Sanctuary()
        {
            Instrument();
            Door();
            Beacon(-286,-3.68f,1);
            Beacon(-260,-4.59f,1);
            Beacon(-199,-4.17f,-1);
            Beacon(-151,-3.53f,-1);
            Beacon(-285,4.12f,1);
            Beacon(-153,3.17f,-1);
            Beacon(-263,16.81f,1);
            Beacon(-178,16.61f,-1);
        }
    }
}
