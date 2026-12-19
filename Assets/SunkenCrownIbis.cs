using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        // Elliptical cross-sections along a curve in the bird's sagittal
        // plane. Close both ends so the beak, neck and body can be sliced.
        static void Enamel(Masonry m,Color c,params (float y,float z,float w,float d)[] stations)
        {
            const int n=10;
            Vector3 Centre(int i)=>new(0,stations[i].y,stations[i].z);
            Vector3[] previous=null;
            for(int i=0;i<stations.Length;i++)
            {
                Vector3 p=Centre(i);
                var tangent=(Centre(Min(i+1,stations.Length-1))-Centre(Max(0,i-1))).normalized;
                var across=Vector3.Cross(R,tangent).normalized;
                var ring=new Vector3[n];
                for(int j=0;j<n;j++)
                {
                    float a=j*Tau/n;
                    ring[j]=p+R*(stations[i].w*Cos(a))+across*(stations[i].d*Sin(a));
                }
                if(i==0)m.Polygon(ring,Centre(1),c,-2);
                else
                {
                    var inside=(p+Centre(i-1))*.5f;
                    for(int j=0;j<n;j++)
                    {
                        int k=(j+1)%n;
                        m.Polygon(new[]{previous[j],previous[k],ring[k],ring[j]},inside,c,-2);
                    }
                }
                if(i==stations.Length-1)m.Polygon(ring,Centre(i-1),c,-2);
                previous=ring;
            }
        }

        // Ibis effigies guard both ends of the royal watercourse. A broken
        // pedestal releases the bird, its halo and the inlaid wing plates.
        void Ibis(float x,float z,float turn)
        {
            var at=P(x,0,z);
            var foot=new Masonry();
            foot.Block(U*.229f,new(4.519f,.751f,5.142f),Silt,.941f,8);
            foot.Block(U*.686f,new(3.946f,.316f,4.713f),Lime,.894f,8);
            foot.Block(U*1.367f,new(3.471f,1.352f,4.216f),Blue,.87f,8);
            foot.Block(U*1.947f,new(3.257f,.174f,4.272f),Gold,1.032f,8);
            foot.Block(U*2.139f,new(3.796f,.263f,4.722f),Jade,1.073f,8);
            for(int j=-1;j<=1;j++)
            {
                var p=U*1.411f+R*(j*.752f)+F*2.034f;
                Slab(foot,j==0?Gold:Verdigris,F*.162f,
                    p+U*.457f,p+R*.239f,p-U*.451f,p-R*.239f);
            }
            var pedestal=Place(foot,"Ibis plinth",at,5,turn);
            var m=new Masonry();
            Enamel(m,Blue,(3.22f,-2.139f,.11f,.127f),(3.741f,-1.152f,.794f,.72f),
                (4,-.331f,1.106f,1.021f),(4.118f,.669f,.998f,.986f),
                (4.166f,1.274f,.701f,.681f),(4.337f,1.543f,.192f,.242f));
            Enamel(m,Jade,(4.317f,.63f,.781f,.745f),(4.887f,1.131f,.616f,.559f),
                (5.427f,1.034f,.494f,.429f),(5.991f,.723f,.361f,.34f),
                (6.443f,.771f,.303f,.294f),(6.824f,1.19f,.39f,.34f));
            Enamel(m,Blue,(6.94f,.89f,.263f,.239f),(6.959f,1.442f,.521f,.517f),
                (6.971f,1.873f,.444f,.453f),(6.907f,2.171f,.196f,.216f));
            Enamel(m,Gold,(6.873f,1.961f,.318f,.286f),(6.827f,2.639f,.184f,.157f),
                (6.547f,3.326f,.11f,.108f),(6.171f,3.801f,.061f,.071f),(5.842f,4.061f,.012f,.018f));
            for(int j=0;j<3;j++)
                Drum(m,U*(5.186f+j*.157f)+F*(1.102f-j*.069f),1.24f-j*.113f,.132f,j==1?Lime:Gold);
            foreach(int side in Sides)
            {
                var direction=R*side;
                var knee=direction*.457f+U*2.329f-F*.201f;
                m.Rib(knee,knee+U*1.754f+F*.462f,.212f,.257f,Gold,7);
                m.Block(knee+F*.56f,new(.529f,.214f,1.661f),Bronze,.7f,6);
                m.Block(direction*.472f+U*7.054f+F*1.733f,new(.176f,.218f,.291f),Amber,.9f,8);
                // Long overlapping metal flight feathers.
                for(int i=0;i<7;i++)
                {
                    var start=direction*(.701f+.351f*Sin(i*PI/7))+U*(4.871f-i*.166f)+F*(.66f+i*.068f);
                    var tip=start-F*(3.252f-.352f*i)-U*(1.981f-.168f*i)-direction*.536f;
                    var spine=Vector3.Lerp(start,tip,.248f)+direction*.143f;
                    Slab(m,i%2==0?Gold:Verdigris,R*.139f,start,spine+U*.156f,tip,spine-U*.245f);
                }
                var support=direction*1.212f+U*5.83f+F*.492f;
                m.Rib(U*4.68f+F*.734f,support,.153f,.061f,Gold);
                m.Rib(U*5.447f+F*.721f,support,.051f,.075f,Gold);
            }
            var halo=U*6.962f+F*.474f;
            Band(m,halo,1.471f,.229f,.247f,Gold,24);
            Band(m,halo,1.346f,.068f,.132f,Aqua,24);
            for(int i=0;i<9;i++)
            {
                var d=Wheel(i*PI/8);
                var across=Vector3.Cross(d,F);
                Slab(m,i%2==0?Jade:Gold,F*.145f,halo+d*1.576f,
                    halo+d*1.74f+across*.189f,halo+d*(i%2==0?2.373f:2.039f),halo+d*1.74f-across*.189f);
            }
            Place(m,"Herald of the ebb",at,5,turn,pedestal,Fabric.Iron);
        }
    }
}
