using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

// The water supplier at Jade Wells keeps a locked sun weight above
// the settling bed. The balcony hangs from the flume, the stair does not.
internal static partial class Eastreach
{
    internal const string LiftSeal="Sunwheel seal",LiftGallery="Cantilever gallery",
        LiftCase="Keeper's canopy",LiftSteps="Keeper's stair",LiftTurn="Keeper's landing";
    internal const float LiftX=-8.3f,LiftZ=12.57f,StepRun=.356f;
    internal const float LiftFloor=10.03f+.45f+.082f-NoriaDrive.Pitch*(NoriaDrive.Axle-NoriaDrive.Inlet-LiftZ);
    internal const float LiftRise=LiftFloor/61;
    internal static Vector3 LiftPoint(float x,float y,float z)
        =>new Vector3(Landmarks[2].x,siteLevel[2],Landmarks[2].y)+Quaternion.Euler(0,-58,0)*new Vector3(x,y,z);
    internal static Vector3 LiftPrize=>LiftPoint(4.33f,LiftFloor,15.92f);
    internal static Vector3 LiftApproach=>LiftPoint(4.33f,LiftFloor,10.52f);
    // The scarab's full breadth belongs in the open crossing. Keeping
    // it centred also leaves room to turn towards either approach.
    internal static Vector3 LiftWatch=>LiftPoint(0,LiftFloor,LiftZ);

    sealed partial class Builder
    {
        void KeeperStair(Vector3 at,Quaternion face,Section channel)
        {
            var lower=new Masonry();
            var upper=new Masonry();
            var entry=new LanternGlass();
            const float half=1.42f;
            void Run(Masonry body,Vector3 toe,Vector3 along,int first,int count)
            {
                var side=Vector3.Cross(U,along);
                var rise=along*StepRun+U*LiftRise;
                Vector3 P(float index)=>toe+rise*index;
                for(int i=0;i<count;i++)
                {
                    // Vertical risers, a stone stringer and a narrow inlay
                    // on the nosing. The whole width is a walkable tread.
                    var a=P(i);
                    var top=a+U*LiftRise;
                    var end=P(i+1);
                    var underside=U*.417f;
                    Prism(body,new[]{a-underside,end-underside,end,top},side*(half*2),
                        (first+i)%5==0?Bone:Clay);
                    var stripe=top+along*.041f-U*.121f;
                    body.Rib(stripe-side*1.39f,stripe+side*1.39f,.069f,.069f,
                        (first+i)%5==0?Turquoise:Ochre,6);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    var edge=side*(s*1.33f);
                    body.Rib(P(0)+edge-U*.328f,P(count)+edge-U*.328f,.259f,.266f,Brick);
                    body.Rib(P(0)+edge+U*.865f,P(count)+edge+U*.865f,.072f,.072f,Brass,7);
                    for(int k=0;k<=count;k++)
                    {
                        if(k%5!=0 && k<count || k<count && count-k<3)continue;
                        var peg=P(k)+edge;
                        Drum(body,peg+U*.321f,.191f,1.21f,Timber,.817f,6);
                        Drum(body,peg+U*.84f,.222f,.205f,Copper,.624f,6);
                        Drum(body,peg+U*.951f,.101f,.13f,Turquoise,.433f,6);
                    }
                }
            }
            void Pillar(Masonry m,float x,float top,float z)
            {
                var centre=new Vector3(x,top,z);
                var outside=at+face*centre;
                float height=Max(1,outside.y-Marches.Height(outside.x,outside.z)+1.82f);
                m.Block(centre-U*(height*.5f+.271f),new(1.82f,height,1.71f),Brick,.69f,8);
                m.Block(centre-U*1.39f,new(1.67f,1.17f,1.73f),Clay,1.42f,8);
                m.Block(centre-U*.722f,new(2.39f,.212f,2.57f),Turquoise,1.04f);
                m.Block(centre-U*.518f,new(2.53f,.198f,2.73f),Bone,1.037f);
            }
            var foot=new Vector3(LiftX,0,-8.60f);
            Run(lower,foot,F,0,28);
            // The centre pier carries a slope. A flat capital at this
            // height pokes through tread eleven at its downhill edge.
            float mid=14*LiftRise;
            float centreZ=foot.z+14*StepRun;
            Pillar(lower,LiftX,mid-1.08f,centreZ);
            var joint=new Vector3(LiftX,mid,centreZ);
            var along=F*(3.61f*StepRun);
            var edgeRise=U*(3.61f*LiftRise);
            var bottom=joint-U*1.52f;
            var head=joint-U*.343f;
            Prism(lower,new[]{bottom-along,bottom+along,head+along+edgeRise,head-along-edgeRise},R*2.24f,Brick);
            Prism(lower,new[]{head-along-edgeRise-U*.21f,head+along+edgeRise-U*.21f,
                head+along+edgeRise,head-along-edgeRise},R*2.54f,Ochre);
            Pillar(lower,LiftX,28*LiftRise,2.738f);
            lower.Block(new(LiftX,28*LiftRise-.241f,2.738f),new(2*half,.482f,2.74f),Clay);
            for(int s=-1;s<=1;s+=2)
            {
                float edge=LiftX+1.33f*s;
                var marker=foot+R*(1.78f*s)-F*.32f;
                Drum(lower,marker+U*.281f,.734f,1.985f,Brick,.622f,8);
                Drum(lower,marker+U*1.331f,.542f,.261f,Turquoise,1.23f,8);
                Drum(lower,marker+U*1.647f,.425f,.371f,Ember,.57f,6);
                Drum(lower,marker+U*1.916f,.438f,.167f,Brass,.14f,6);
                entry.Add(marker+U*1.59f,2.84f,Ember*.56f,LanternGlass.Kind.Lens);
                lower.Rib(new(edge,28*LiftRise+.865f,1.368f),new(edge,28*LiftRise+.865f,4.108f),
                    .072f,.072f,Brass,7);
            }
            var basework=Install(lower,LiftSteps,at,face,5,lamps:entry);

            Run(upper,new(LiftX,28*LiftRise,4.108f),F,28,20);
            Pillar(upper,LiftX,48*LiftRise,LiftZ);
            upper.Block(new(LiftX,48*LiftRise-.241f,LiftZ),new(2*half,.482f,2.684f),Bone);
            // The outside of the dogleg is closed, the channel side open.
            upper.Block(new(LiftX-1.34f,48*LiftRise+.29f,LiftZ),new(.16f,.58f,2.684f),Ochre);
            upper.Block(new(LiftX,48*LiftRise+.29f,LiftZ+1.262f),new(2.712f,.58f,.16f),Ochre);
            var toe=new Vector3(LiftX+half,48*LiftRise,LiftZ);
            Run(upper,toe,R,48,13);
            upper.Block(new(-1.756f,LiftFloor-.241f,LiftZ),new(1.01f,.482f,2*half),Turquoise);
            for(int s=-1;s<=1;s+=2)
            {
                var root=new Vector3(LiftX,48*LiftRise-3.08f,LiftZ+s*.51f);
                upper.Rib(root,new(-2.118f,LiftFloor-.439f,LiftZ+s*.79f),.283f,.213f,Timber,8);
                upper.Rib(root,new(LiftX,38*LiftRise-.34f,7.61f+s*.42f),.22f,.18f,Timber,7);
            }
            Install(upper,LiftTurn,at,face,5,basework);

            // Tie a separate sun deck to the two projecting corbels. A
            // broken channel drops the valuables to the open bank below.
            var balcony=new Masonry();
            var floor=at+U*LiftFloor;
            balcony.Block(new(4.08f,-.405f,13.37f),new(5.674f,.627f,8.72f),Brick);
            balcony.Block(new(4.08f,-.074f,13.37f),new(5.669f,.148f,8.692f),Bone);
            for(int s=-1;s<=1;s+=2)
            {
                float z=s<0?9.18f:17.56f;
                var side=new Vector3(4.06f,.349f,z);
                balcony.Block(side,new(5.52f,.698f,.31f),Clay);
                balcony.Block(side+U*.362f,new(5.61f,.127f,.368f),Turquoise);
                // Hang both outboard corners from the flume's edge girder.
                // A stay braced against a pier catches its own shaft and
                // levers the balcony off as the footing starts to fall.
                var eye=new Vector3(1.63f,2.23f,z);
                var post=new Vector3(6.56f,.73f,z);
                balcony.Block(new(3.954f,-.859f,z),new(5.642f,.377f,.409f),Timber,.852f);
                balcony.Block(eye-U*1.36f,new(.537f,3.625f,.51f),Ochre,.727f);
                balcony.Block(post-U*.797f,new(.494f,1.933f,.433f),Copper,.874f);
                for(int faceSide=-1;faceSide<=1;faceSide+=2)
                {
                    var shim=F*(faceSide*.177f);
                    balcony.Rib(eye+shim,post+shim,.086f,.068f,Copper,7);
                    balcony.Rib(eye+shim,post-3.36f*R+shim,.143f,.102f,Timber,7);
                }
                foreach(var end in new[]{eye,post})
                {
                    balcony.Rib(end-F*.301f,end+F*.301f,.193f,.193f,Lapis,10);
                    balcony.Rib(end-F*.343f,end+F*.343f,.118f,.118f,Brass,8);
                }
                balcony.Block(eye+U*.353f,new(.63f,.17f,.601f),Turquoise,.761f);
            }
            balcony.Rib(new(6.59f,-.69f,9.03f),new(6.59f,-.69f,17.63f),.178f,.149f,Timber);
            balcony.Block(new(6.764f,.321f,11.419f),new(.281f,.642f,4.47f),Ochre);
            balcony.Block(new(6.764f,.69f,11.419f),new(.343f,.126f,4.47f),Brass);
            var ledge=Install(balcony,LiftGallery,floor,face,5,channel);

            var shrine=new Masonry();
            var door=new Masonry();
            var lamps=new LanternGlass();
            var entrance=new Vector3(4.33f,0,14.16f);
            for(int s=-1;s<=1;s+=2)
            {
                var jamb=entrance+R*(s*1.64f);
                shrine.Block(jamb+U*1.48f,new(.972f,3.16f,.532f),Brick);
                Column(shrine,jamb-F*.29f,2.88f,.561f,Turquoise);
                shrine.Block(jamb+R*(.471f*s)+U*1.48f+F*1.56f,new(.392f,3.226f,3.68f),Ochre);
                shrine.Block(jamb+R*(.492f*s)+U*2.86f+F*1.56f,new(.508f,.233f,3.68f),Lapis);
                var light=jamb+U*2.39f-F*.627f;
                Drum(shrine,light,.19f,.502f,Ember,.49f,6);
                lamps.Add(light,2.691f,Ember*.42f,LanternGlass.Kind.Lens);
                door.Block(new(s*.524f,1.36f,0),new(1.294f,2.727f,.22f),Turquoise);
                for(int i=0;i<3;i++)
                    door.Block(new(s*(1.063f-i*.122f),1.36f,-.119f),new(.071f,2.627f,.074f),
                        i==1?Lapis:Brass);
            }
            var crown=new Vector3(4.33f,3.074f,15.723f);
            shrine.Block(crown+F*1.673f-U*1.594f,new(4.257f,3.19f,.416f),Brick);
            // The family of notches repeats the wheel's thirty-six cups.
            // All of the inlay belongs to the back wall, including the
            // brass high-water marks, so a breach takes the gauge with it.
            var dial=new Vector3(4.33f,1.49f,17.157f);
            Ring(shrine,dial,.727f,.231f,.104f,Lapis,36);
            Ring(shrine,dial-F*.055f,.759f,.067f,.048f,Turquoise,36);
            for(int i=0;i<36;i++)
            {
                var mark=Dial(Tau*(i+.5f)/36);
                bool longMark=i%3==0;
                var pivot=dial-F*.059f;
                shrine.Rib(pivot+mark*(longMark?.664f:.809f),pivot+mark*.944f,
                    longMark?.029f:.014f,.013f,longMark?Bone:Brass,4);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var scale=dial+R*(s*1.396f);
                shrine.Block(scale,new(.396f,2.78f,.105f),Lapis);
                shrine.Block(scale-F*.057f,new(.103f,2.796f,.071f),s<0?Turquoise:Copper);
                for(int i=-8;i<=8;i++)
                {
                    bool full=i%4==0;
                    var mark=scale+U*(i*.149f)-R*(s*(full?.038f:.119f))-F*.086f;
                    shrine.Block(mark,new(full?.44f:.186f,full?.048f:.027f,.04f),full?Bone:Brass);
                }
                var sill=dial+R*(s*1.884f)-F*1.422f-U*1.318f;
                shrine.Block(sill,new(.147f,.303f,3.233f),Turquoise);
                shrine.Block(sill+U*.152f,new(.17f,.044f,3.246f),Brass);
            }
            shrine.Block(crown-F*1.57f-U*.21f,new(4.428f,.543f,.738f),Bone);
            shrine.Block(crown,new(4.832f,.361f,4.153f),Turquoise,1.087f);
            shrine.Block(crown+U*.235f,new(5.318f,.15f,4.61f),Brass);
            Cupola(shrine,crown+U*.301f,3.816f,1.497f,Lapis);
            Drum(shrine,crown+U*2.207f,.287f,.941f,Ember,.088f,8);
            lamps.Add(crown+U*2.14f,3.118f,Ember*.33f,LanternGlass.Kind.Signal);
            Install(shrine,LiftCase,floor,face,5,ledge,lamps:lamps);
            Sun(door,new(0,1.42f,-.276f),.843f,Ember);
            Install(door,LiftSeal,floor+face*entrance,face,2,ledge,Fabric.Wood);
        }
    }
}
