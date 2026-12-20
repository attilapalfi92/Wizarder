using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Eastreach
{
    // Two crown architectures. Dates carry many arched, feather-like leaves
    // and persistent sheaths. Doum palms fork below two pleated fan crowns.
    // Lean the entire root transform so the walking and canopy colliders
    // inherit its exact bearing. Curvature is confined to the upper stem.
    sealed class Palm
    {
        readonly Mesh trunk,near,far;
        readonly bool doum;
        readonly Seed seed;
        readonly Masonry bark=new();
        readonly Leaves full=new(),reduced=new();
        readonly System.Collections.Generic.List<(int near,int far,Vector3 anchor)> fronds=new();
        static readonly Vector3 Up=Vector3.up;
        static readonly Color Bark=new(.193f,.106f,.057f),Straw=new(.498f,.294f,.114f);
        internal Palm(int variant,bool fan,float lean)
        {
            seed=new Seed(1327+variant*4171);
            doum=fan;
            Vector3 Centre(float y)
            {
                float t=y/6.43f;
                return new(lean*t*t*t,y,.045f*Sin(.94f*y));
            }
            float high=doum?4.17f:6.42f;
            float phase=seed.Angle;
            // Raised, overlapping scars left as each old petiole breaks.
            // Keep the taper continuous around the stem and flare at soil.
            int count=doum?21:27;
            float step=(high+.51f)/count;
            for(int j=0;j<count;j++)
            {
                float y=-.5f+j*step;
                float r=(doum?.209f:.183f)+.104f*Blend(1.04f,-.21f,y)+
                    .032f*Sin(y*1.81f+phase)+.033f*Blend(4.15f,high,y);
                var foot=Centre(y);var neck=Centre(y+step+.021f);
                var tint=Color.Lerp(Bark,Straw,seed.Range(.05f,.4f));
                bark.Rib(foot,neck,r+.016f,r+.005f,tint*.69f,9);
                int scars=doum?5:6;
                for(int k=0;k<scars;k++)
                {
                    float split=Sin(j*1.337f+k*3.765f);
                    var arm=Radial((k+.45f*j)*2*PI/scars+phase+.11f*split);
                    var axis=Vector3.Cross(arm,Up);
                    var lower=foot+arm*(r+.012f)-Up*(step*(.289f+.12f*split));
                    var lip=neck+arm*(r+.027f)+Up*(.035f*split);
                    var tip=lip+arm*seed.Range(.016f,.061f)-Up*seed.Range(.035f,.096f);
                    var edge=axis*(r*(.562f-.114f*split));
                    var mid=foot+Up*(step*.69f)+arm*(r-.006f);
                    float fade=seed.Range(.58f,1.23f);
                    bark.Polygon(new[]{lower,mid-edge,tip},foot,tint*fade,-2);
                    bark.Polygon(new[]{lower,mid+edge,tip},foot,tint*(fade*.84f),-2);
                    bark.Polygon(new[]{mid-edge,lip,mid+edge,tip},foot,Straw*(.19f+fade*.37f),-2);
                }
            }
            var top=Centre(high);
            if(doum)
            {
                var split=Radial(phase);
                for(int side=-1;side<=1;side+=2)
                {
                    var elbow=top+split*(.75f*side)+Up*.82f;
                    var head=top+split*side*seed.Range(.99f,1.43f)+Up*(1.83f+.43f*side);
                    bark.Rib(top-Up*.165f,elbow,.192f,.146f,Bark*1.13f,8);
                    bark.Rib(elbow-Up*.061f,head,.146f,.161f,Bark,8);
                    Crown(head,11);
                    Fans(head);
                }
            }
            else
            {
                Crown(top,19);
                Dates(top);
            }
            trunk=bark.Geometry(doum?"Forked doum":"Date scales");
            near=full.Bake(doum?"Fan leaves":"Date fronds");
            far=reduced.Bake("Distant palms");
        }

        void Crown(Vector3 top,int count)
        {
            bark.Block(top-Up*.111f,new(.533f,.56f,.533f),Bark,.69f,9);
            for(int i=0;i<count;i++)
            {
                var radial=Radial(i*2.39996f);
                float pendant=seed.Range(.42f,1.03f);
                var tip=top+radial*seed.Range(.33f,.66f)-Up*pendant;
                bark.Rib(top+radial*.112f,tip,.113f,.012f,Straw*seed.Range(.47f,1.02f),4);
            }
        }
        void Dates(Vector3 top)
        {
            // A low drooping skirt, wide middle canopy, then young upright
            // spears. Each pinnate leaf has two staggered combs of blades.
            int leaves=28+seed.Index(6);
            float phase=seed.Angle;
            for(int j=0;j<leaves;j++)
            {
                float t=j/(leaves-1f);
                var arm=Radial(j*2.39996f+phase+seed.Range(-.167f,.167f));
                var side=Vector3.Cross(arm,Up);
                float length=seed.Range(3.15f,4.06f);
                float height=seed.Range(.16f,.36f);
                float pitch=Lerp(-.17f,1.46f,t)+.071f*Sin(j*4.37f);
                float bend=Lerp(1.87f,.59f,t)*seed.Range(.78f,1.24f);
                float sweep=seed.Range(-.51f,.51f);
                Vector3 Rib(float u)
                {
                    float a=pitch-bend*u*.55f;
                    return top+arm*(Cos(a)*length*u)+Up*(height*t+Sin(a)*length*u)+side*(sweep*u*u);
                }
                var tint=Color.Lerp(new(.061f,.134f,.039f),new(.188f,.341f,.081f),t)*seed.Range(.81f,1.14f);
                if(j<3)tint=Color.Lerp(Bark,Straw,seed.Value);
                else if(j>leaves-3)tint=Color.Lerp(tint,new(.374f,.434f,.119f),.45f);
                const int segments=18;
                for(int k=0;k<segments;k++)
                {
                    float a=k/(float)segments,b=(k+1f)/segments;
                    var x=Rib(a);var y=Rib(b);
                    float girth=.043f*(1-a)+.012f;
                    full.Strip(x-side*girth,x+side*girth,y+side*girth*.94f,y-side*girth*.94f,
                        Color.Lerp(tint,Straw,.43f),a,b);
                    float Spread(float s)=>.021f+(.535f-.064f*t)*Pow(Max(0,Sin(s*PI)),.684f);
                    if(k%2==0)
                    {
                        float h=a+2f/segments;
                        var before=side*Spread(a);var after=side*Spread(h);
                        reduced.Strip(x-before,x+before,Rib(h)+after,Rib(h)-after,tint,a,h);
                    }
                    if(k<1)continue;
                    var along=(y-x).normalized;
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        float l=Spread(a)*seed.Range(.82f,1.29f);
                        float lengthwise=.36f+a*.86f+seed.Range(-.11f,.17f);
                        var reach=side*sign*l+along*(lengthwise*l+.11f);
                        var tip=x+reach-Up*l*(.166f+.55f*a+seed.Range(-.14f,.11f));
                        var start=Vector3.Lerp(x,y,sign<0?.04f:.22f);
                        var end=Vector3.Lerp(x,y,sign<0?.85f:.96f);
                        var blade=tint*seed.Range(.75f,1.24f);
                        // One folded blade with a broad heel and fine point.
                        var centre=Vector3.Lerp(start,tip,.58f)+Up*(.108f*l);
                        full.Strip(start,end,centre+along*.088f,centre,blade,a,b);
                        full.Strip(centre,centre+along*.088f,tip+along*.004f,tip,blade*1.04f,b,b+.035f);
                    }
                }
                fronds.Add((full.StripCount,reduced.StripCount,Rib(.67f)));
            }
            int bunches=2+seed.Index(3);
            for(int j=0;j<bunches;j++)
            {
                var arm=Radial(phase+2*PI*j/bunches);
                var joint=top+arm*.66f-Up*.22f;
                bark.Rib(top,joint,.048f,.023f,Straw);
                for(int i=0;i<13;i++)
                {
                    var spot=joint+Radial(i*2.4f)*seed.Range(.018f,.146f)-Up*(.062f+i*.021f);
                    bark.Block(spot,new(.089f,.153f,.089f),new Color(.611f,.173f,.022f)*seed.Range(.59f,1.19f),.59f,4,17*i);
                }
            }
        }
        void Fans(Vector3 top)
        {
            var phase=seed.Angle;
            for(int i=0;i<17;i++)
            {
                float t=i/16f;
                var arm=Radial(i*2.39996f+phase);
                var axis=Vector3.Cross(arm,Up);
                float angle=Lerp(-1.02f,1.31f,t)+.084f*Sin(2.91f*i);
                var direction=arm*Cos(angle)+Up*Sin(angle);
                var basePoint=top+direction*seed.Range(.72f,1.23f);
                var tint=Color.Lerp(new(.052f,.162f,.083f),new(.237f,.436f,.191f),t)*seed.Range(.86f,1.22f);
                if(i<2)tint=Straw*.73f;
                bark.Rib(top,basePoint,.04f,.022f,Color.Lerp(Straw,tint,.53f),4);
                float spread=seed.Range(.94f,1.23f);
                float radius=seed.Range(.83f,1.21f);
                const int pleats=14;
                Vector3 Edge(int tooth,float length)
                {
                    float a=(tooth*2f/pleats-1)*spread;
                    return basePoint+(direction*Cos(a)+axis*Sin(a))*length*radius-
                        Up*(length*length*.31f+(tooth%2==0?.046f:0));
                }
                for(int tooth=0;tooth<pleats;tooth++)
                {
                    var left=Edge(tooth,.69f);var right=Edge(tooth+1,.69f);
                    var paint=tint*(tooth%2==0?.81f:1.19f);
                    full.Strip(Vector3.Lerp(basePoint,left,.015f),Vector3.Lerp(basePoint,right,.017f),right,left,paint,.16f,.64f);
                    var tip=Vector3.Lerp(Edge(tooth,1),Edge(tooth+1,seed.Range(.77f,1.21f)),.48f);
                    full.Strip(left,right,Vector3.Lerp(tip,right,.047f),tip,paint,.64f,1);
                    if(tooth%2==0)
                        reduced.Strip(Vector3.Lerp(basePoint,left,.015f),Vector3.Lerp(basePoint,right,.015f),
                            Edge(tooth+2,.97f),Edge(tooth,.97f),tint,.16f,1);
                }
                fronds.Add((full.StripCount,reduced.StripCount,basePoint+direction*(radius*.68f)));
            }
        }

        internal void Place(Breakables props,Transform parent,Vector3 pos,float yaw,float tilt,float size,Material log,Material leaf)
        {
            props.Fronds(near,far,fronds);
            var body=Show(parent,doum?"Doum palm":"Date palm",trunk,log);
            var t=body.transform;
            t.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0)*Quaternion.Euler(tilt,0,0));
            t.localScale=Vector3.one*size;
            var crown=Show(t,near.name,near,leaf);
            var distant=Show(t,far.name,far,leaf,14,false);
            var lod=t.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{
                new LOD(.178f,new Renderer[]{body,crown}),
                new LOD(.013f,new Renderer[]{body,distant})
            });
            lod.RecalculateBounds();
            props.Add(body.gameObject,ashSize:1,material:SpellLoad.Material.Wood).leaves=crown.gameObject;
        }
    }
}
