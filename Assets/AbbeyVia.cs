using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal static partial class HangingAbbey
{
    internal const string Via="Pilgrims' way",Medallion="Vesper compass",Drift="Wind-packed snow";
    sealed partial class Works
    {
        static readonly Color DownInlay=new(.079f,.546f,.61f),UpInlay=new(.868f,.513f,.128f);

        // Each length is a separate breakable raft of stones. Even the
        // small inlaid arrows stop at the joint and travel with the debris.
        void Way(Vector3 start,Vector3 end,float width,Color inlay,int seed,bool lane=true,bool worn=false)
        {
            var d=end-start;
            int count=Max(1,CeilToInt(d.magnitude/6.73f));
            float half=d.magnitude/(2*count);
            float yaw=Atan2(d.x,d.z)*Rad2Deg;
            var turn=Quaternion.Euler(0,yaw,0);
            for(int k=0;k<count;k++)
            {
                var origin=Vector3.Lerp(start,end,(k+.5f)/count);
                origin.y=Marches.Height(origin.x,origin.z);
                var work=new Masonry();
                int ordinal=seed+17*k;
                float sample=0;
                float Rand()=>Repeat(Sin(ordinal*31.279f+(++sample)*9.843f)*467.479f,1);
                float Level(float x,float z)
                {
                    if(origin.z<=-1106)return 0;
                    var p=origin+turn*new Vector3(x,0,z);
                    return Marches.Height(p.x,p.z)-origin.y;
                }
                int centre=Max(1,RoundToInt(half*1.52f));
                float w=width*.5f;
                float inner=w*.468f;
                // Set broken corners at different depths. Small remnants
                // near each shoulder disappear completely beneath the snow.
                void Flag(float x0,float x1,float z0,float z1,bool edge)
                {
                    float gap=worn?.049f+.092f*Rand():.011f+.017f*Rand();
                    float a=x0+gap,b=x1-gap,c=z0+gap,h=z1-gap;
                    float level=edge?.005f+.059f*Rand():.044f+.019f*Rand();
                    if(edge && Rand()<(worn?.473f:.098f))return;
                    if(worn)level+=edge?-.018f:-.029f*Rand();
                    float small=Min(b-a,h-c);
                    float r=small*(.051f+.173f*Rand());
                    float cut=small*(.047f+(Rand()>.87f?.419f:.16f)*Rand());
                    float age=Rand();
                    var tint=Color.Lerp(Flint,Pearl,.047f+.45f*age);
                    float depth=.244f;
                    // Bed a single rigid flag against the grade at its
                    // centre. Inlays and stone share this exact plane.
                    float cx=(a+b)*.5f,cz=(c+h)*.5f;
                    float datum=level+Level(cx,cz);
                    float dx=(Level(b,cz)-Level(a,cz))/(b-a);
                    float dz=(Level(cx,h)-Level(cx,c))/(h-c);
                    Vector3 Surface(float x,float z,float y)=>new(x,datum+(x-cx)*dx+(z-cz)*dz+y,z);
                    Vector3 Q(float x,float z)=>Surface(x,z,-depth*.5f);
                    Vector3[] rim={
                        Q(a+r,c),Q(b-cut,c),Q(b,c+cut),Q(b,h-r*.72f),
                        Q(b-r,h),Q(a+cut*.77f,h),Q(a,h-cut),Q(a,c+r)};
                    CutStone(work,tint,-11.01f-.284f*Rand(),U*depth,rim);
                    if(edge || worn && (k+seed)%3!=0)return;
                    void Fillet(float x1,float z1,float x2,float z2,float breadth,Color foil)
                    {
                        if(Max(x1,x2)<a || Min(x1,x2)>b || Max(z1,z2)<c || Min(z1,z2)>h)return;
                        // Clip each band to the actual broken corners.
                        // Leave the snow in the joints visible through it.
                        float lo=0,hi=1;
                        for(int i=0;i<rim.Length;i++)
                        {
                            var u=rim[i];
                            var edgeDir=rim[(i+1)%rim.Length]-u;
                            var n=new Vector2(-edgeDir.z,edgeDir.x).normalized;
                            float p=n.x*(x1-u.x)+n.y*(z1-u.z)-breadth*.5f-.006f;
                            float q=n.x*(x2-u.x)+n.y*(z2-u.z)-breadth*.5f-.006f;
                            if(p<0 && q<0)return;
                            if(p<0)lo=Max(lo,p/(p-q));
                            if(q<0)hi=Min(hi,p/(p-q));
                        }
                        var dy=new Vector2(z1-z2,x2-x1);
                        if((hi-lo)*dy.magnitude<.036f)return;
                        dy=dy.normalized*breadth*.5f;
                        Vector3 Foil(float t,float side)=>Surface(Lerp(x1,x2,t)+side*dy.x,
                            Lerp(z1,z2,t)+side*dy.y,-.006f);
                        CutStone(work,foil,-10,U*.035f,Foil(lo,-1),Foil(lo,1),Foil(hi,1),Foil(hi,-1));
                    }
                    foreach(int side in Sides)
                    {
                        float x=side*(inner-.156f);
                        float wear=(k+seed)%4==2?.54f:.039f;
                        var colour=worn?Ash:lane?inlay:side>0?DownInlay:UpInlay;
                        if(!worn)Fillet(x,-half+.038f,x,half-wear,.087f,colour);
                        if(half<=.95f)continue;
                        float margin=half-.314f;
                        if(!worn)Fillet(x*.778f,-margin,x*.778f,margin,.032f,Gold);
                        Fillet(x*.71f,-.113f,0,.357f,.119f,colour);
                        if(!worn)Fillet(x*.64f,-.426f,0,.003f,.048f,colour);
                    }
                }
                for(int i=0;i<centre;i++)
                {
                    float a=Lerp(-half,half,i/(float)centre);
                    float b=Lerp(-half,half,(i+1f)/centre);
                    if(worn && i!=centre/2 && Rand()<.175f)continue;
                    if((i+ordinal)%4!=1 || half<1.7f)Flag(-inner,inner,a,b,false);
                    else
                    {
                        float seam=(Rand()-.5f)*inner*.7f;
                        Flag(-inner,seam,a,b,false);
                        Flag(seam,inner,a,b,false);
                    }
                }
                foreach(int side in Sides)
                {
                    int n=Max(1,centre+(side<0?1:-1));
                    for(int i=0;i<n;i++)
                    {
                        float a=Lerp(-half,half,i/(float)n);
                        float b=Lerp(-half,half,(i+1f)/n);
                        float outer=w*(.81f+.182f*Rand());
                        Flag(side<0?-outer:inner,side<0?-inner:outer,a,b,true);
                    }
                }
                Place(work,Via,origin,2,yaw);
            }
        }

        // The roundel under the rose echoes its tracery. Seen facing
        // south, the left branch glows amber and the right one blue.
        void Roundel(float x,float s,float radius,Color colour,bool fork=false)
        {
            var m=new Masonry();
            var centre=U*.063f;
            float outer=radius*.958f;
            Column(m,-U*.077f,outer,.261f,Slate,.977f,16);
            for(int i=0;i<24;i++)
            {
                float a=i*Tau/24;
                var d=Arm(a);
                var l=Arm(a-.123f);var r=Arm(a+.123f);
                var tint=fork?(d.x>.01f?UpInlay:d.x<-.01f?DownInlay:Pearl):colour;
                Vector3 At(Vector3 ray,float scale)=>centre+ray*(scale*outer);
                void Band(float start,float end,Color c,float tag=-10)=>
                    CutStone(m,c,tag,U*.033f,At(l,start),At(l,end),At(r,end),At(r,start));
                Band(.871f,.933f,i%5==2?Ash:Gold,-11.143f);
                Band(.832f,.851f,tint);
                Band(.211f,.237f,Gold);
                float peak=i%2==0?.808f:.549f;
                float low=i%2==0?.278f:.368f;
                float broad=Lerp(low,peak,.576f);
                CutStone(m,i%2==0?tint:Bone,-10,U*.033f,
                    At(d,low),At(r,broad),At(d,peak),At(l,broad));
                if(i%2==1)
                    Band(.684f,.751f,i%3==1?Pearl:tint);
            }
            Column(m,U*.053f,radius*.167f,.067f,Gold,.964f,12);
            Column(m,U*.084f,radius*.105f,.029f,fork?Pearl:colour,.65f,8);
            Place(m,Medallion,P(x,0,s),3);
        }

        void Processional()
        {
            // Only fragments remain on the exposed ridge above the hearth.
            // Stop short of each turn to avoid overlapping the corner stones.
            var road=Westreach.Trails[9];
            Vector3 Trail(int i)=>new(road[i].x,136,road[i].y);
            Way(Vector3.MoveTowards(Trail(1),Trail(2),6),Vector3.MoveTowards(Trail(2),Trail(1),1.2f),
                3.61f,Ash,181,worn:true);
            Way(Vector3.MoveTowards(Trail(2),Trail(3),1.2f),Vector3.MoveTowards(Trail(3),Trail(2),3.16f),
                3.83f,Ash,203,worn:true);
            Way(P(0,0,-36),P(0,0,22.8f),6.44f,Gold,11,false);
            Roundel(0,26,3.2f,Gold,true);
            Way(P(0,0,29.2f),P(0,0,32.6f),6.2f,Pearl,21);
            // The west branch turns through the north postern. The east
            // one skirts the stair's single low pier before it turns back.
            Way(P(-3.2f,0,26),P(-54.9f,0,26),4.21f,DownInlay,43);
            Roundel(-57,26,2.1f,DownInlay);
            Way(P(-57,0,28.1f),P(-57,0,59.9f),4.21f,DownInlay,61);
            Roundel(-57,62,2.1f,DownInlay);
            Way(P(-54.9f,0,62),P(-52.071f,0,62),4.21f,DownInlay,83);
            Way(P(3.2f,0,26),P(58.9f,0,26),4.21f,UpInlay,107);
            Roundel(61,26,2.1f,UpInlay);
            Way(P(61,0,23.9f),P(61,0,18.1f),4.21f,UpInlay,131);
            Roundel(61,16,2.1f,UpInlay);
            Way(P(58.9f,0,16),P(56.071f,0,16),4.21f,UpInlay,167);
            Drifts();
        }

        // Hard wind crust over the packed snow. The windward edge is
        // much lower and longer than the bank against the masonry.
        void Drifts()
        {
            void Bank(float x,float s,float width,float depth,float height,float angle)
            {
                var m=new Masonry();
                const int count=19;
                Vector3 Edge(int i,float t)
                {
                    float a=i*Tau/count;
                    float r=(1-t)*(.94f+.049f*Sin(a*5+x)+.069f*Cos(a*3-s));
                    float y=height*(t*(1.71f-.71f*t)+.084f*r*Sin(a*4+x+t))-.153f;
                    float px=width*(r*Cos(a)+.161f*t-.263f*t*t);
                    float pz=depth*(r*Sin(a)-.476f*t);
                    return new(px,y,pz);
                }
                Vector3 inside=U*.024f;
                Color tint=new(.536f,.654f,.751f);
                void Face(Vector3 a,Vector3 b,Vector3 c)=>m.Polygon(new[]{a,b,c},inside,tint,-12);
                for(int i=0;i<count;i++)
                {
                    Face(Edge(i,0),Edge(i+1,0),-U*.211f);
                    for(int j=0;j<3;j++)
                    {
                        var a=Edge(i,j/3f);var b=Edge(i+1,j/3f);
                        var c=Edge(i,(j+1)/3f);var d=Edge(i+1,(j+1)/3f);
                        Face(a,b,c);
                        if(j<2)Face(c,d,b);
                    }
                }
                var drift=Place(m,Drift,P(x,0,s),1,angle,substance:Fabric.Glass);
                drift.kgPerMetre=52;
            }
            foreach(int side in Sides)
            {
                Bank(side*11.94f,.468f,5.79f,2.31f,side<0?1.19f:.947f,side*9);
                Bank(side*14.46f,11.42f,5.621f,2.31f,1.31f,180-side*12);
                Bank(side*8.09f,8.43f,2.39f,1.725f,.714f,180);
                Bank(side*19.88f,4.24f,4.74f,2.28f,.814f,side*7);
                Bank(side*12.87f,31.359f,7.73f,2.58f,1.07f,side*6);
                Bank(side*5.659f,32.217f,2.663f,1.676f,.655f,side*9);
            }
        }
    }
}
