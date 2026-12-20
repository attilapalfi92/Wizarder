using UnityEngine;
using static UnityEngine.Mathf;
using Course=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Cistern
{
    internal const string Pylon="Pylon of the first flood",Arc="Gate of cubits",Mast="Beacon of measures",
        Capital="Pale lotus capital",Pass="Horseshoe arch",Beam="Measuring screen",Bench="Cubit's plinth",
        Step="Walk of blue tiles",Shore="Banks of the stepwell",Counting="Counting rods";
    sealed partial class Works
    {
        static void Markings(Masonry m,Vector3 foot,Vector3 side,float height)
        {
            int n=Max(5,RoundToInt(height/.41f));
            var flank=Vector3.Cross(U,side);
            for(int j=0;j<n;j++)
            {
                float h=height*(j+.5f)/n;
                var a=foot+U*h;
                bool full=j%5==0;
                var end=a+side*(full?.796f:j%2==0?.426f:.237f);
                m.Rib(a,end,full?.067f:.039f,.037f,full?Ivory:Gold,5);
                if(full)
                {
                    var gem=end+side*.181f;
                    m.Rib(gem-flank*.079f,gem+flank*.079f,.105f,.059f,j%10==0?Ice:Amber,5);
                }
            }
        }
        // A pair of tall battered piers frames either mouth of the well.
        // The inward faces carry a graduated scale above the water stain.
        void Portal(Vector3 at,bool north)
        {
            var outward=north?-S:S;
            Course a=null,b=null;
            foreach(int sign in new[]{-1,1})
            {
                var p=at+E*sign*6.31f;
                var shaft=new Masonry();
                shaft.Block(U*5.54f,new(5.38f,14.52f,5.31f),Pink,.729f);
                shaft.Block(-U*.01f,new(5.81f,1.45f,5.836f),Umber,.973f);
                shaft.Block(U*.826f,new(5.641f,.324f,5.62f),Glaze,.92f);
                for(int i=-1;i<=1;i+=2)
                {
                    var q=outward*(i*2.491f);
                    shaft.Block(q+U*6.411f,new(2.13f,11.913f,.268f),Cobalt,.923f);
                    for(int j=0;j<4;j++)
                    {
                        float x=(j<2?-1:1)*(j%2==0?1.213f:2.024f);
                        var root=q+E*x;
                        var head=q*.869f+E*(x*.874f)+U*12.26f;
                        shaft.Rib(root,head,.257f,.166f,j%2==0?Glaze:Limestone,9);
                        for(int k=1;k<6;k++)
                            Drum(shaft,Vector3.Lerp(root,head,k/6f),.164f,.333f,Gold,.847f,8);
                    }
                    Markings(shaft,q+outward*(i*.183f)-E*.774f+U*1.18f,E,9.77f);
                    var dial=q+outward*(i*.22f)+U*11.562f;
                    Rim(shaft,dial,E,U,.407f,.168f,.145f,Gold,16);
                    shaft.Rib(dial-outward*.124f,dial+outward*.124f,.17f,.17f,Ice,9);
                }
                shaft.Block(U*11.9f,new(4.182f,.698f,4.627f),Limestone,1.185f);
                shaft.Block(U*12.51f,new(5.037f,.552f,5.438f),Cobalt,1.079f);
                shaft.Block(U*12.909f,new(5.519f,.342f,5.731f),Gold,.929f);
                var pier=Place(shaft,Pylon,p,9);
                if(sign<0)a=pier;else b=pier;

                var crown=new Masonry();
                var lamps=new LanternGlass();
                Drum(crown,Vector3.zero,.431f,2.14f,Umber,.881f,8);
                Drum(crown,U*.431f,1.683f,1.851f,Glaze,.416f,10);
                for(int j=0;j<8;j++)
                {
                    var ray=E*Cos(Tau*j/8)+S*Sin(Tau*j/8);
                    crown.Rib(ray*1.88f+U*.435f,ray*.744f+U*2.116f,.106f,.059f,Gold);
                }
                Drum(crown,U*1.998f,.61f,.899f,Bronze,.711f,8);
                Lamp(crown,lamps,U*3.272f,.844f,north?Ice:Amber);
                crown.Rib(U*4.506f,U*7.614f,.221f,.022f,Gold,9);
                Place(crown,Mast,p+U*13.032f,4,pier,Fabric.Stone,lamps);
            }
            var lintel=new Masonry();
            var apex=U*4.773f;
            Rim(lintel,apex,E,U,4.071f,1.117f,3.123f,Limestone,21,PI);
            foreach(int s in new[]{-1,1})
            {
                var q=apex+S*s*1.608f;
                Rim(lintel,q,E,U,3.921f,.237f,.201f,Cobalt,25,PI);
                Rim(lintel,q,E,U,4.612f,.164f,.246f,Glaze,25,PI);
                for(int i=1;i<20;i++)
                {
                    var ray=U*Sin(PI*i/20)+E*Cos(PI*i/20);
                    lintel.Rib(q+ray*4.18f,q+ray*(i%5==0?5.901f:4.59f),
                        .047f,i%5==0?.157f:.083f,i%5==0?Gold:Bronze,6);
                }
            }
            lintel.Block(U*10.127f,new(9.694f,.551f,3.319f),Sienna,1.048f);
            lintel.Block(U*10.589f,new(9.811f,.467f,3.487f),Cobalt);
            lintel.Block(U*10.927f,new(9.962f,.187f,3.526f),Ivory);
            for(int i=-5;i<=5;i++)
            {
                var root=E*(i*.768f)+U*11;
                lintel.Block(root+.412f*U,new(.518f,.93f,1.331f),Pink,.72f);
                lintel.Block(root+1.114f*U,new(.391f,.471f,.721f),Gold,.088f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var seal=U*10.333f+outward*(s*1.931f);
                Rim(lintel,seal,E,U,.732f,.18f,.343f,Gold,20);
                Rim(lintel,seal,E,U,.262f,.263f,.21f,north?Ice:Amber,16);
                lintel.Rib(seal-U*1.66f,seal+.89f*U,.041f,.105f,Copper,7);
            }
            var opening=Place(lintel,Arc,at,7,a);
            b.above.Add(opening);
            Noon(opening,at,north);
        }
        Course Lotus(Vector3 p,float h)
        {
            var column=new Masonry();
            Drum(column,-U*.676f,1.07f,.931f,Umber,.891f,8);
            Drum(column,U*.287f,.229f,.826f,Limestone,.868f);
            Drum(column,U*.491f,h-.739f,.627f,Pink,.773f);
            for(int i=0;i<10;i++)
            {
                var axis=E*Cos(Tau*i/10)+S*Sin(Tau*i/10);
                var pivot=U*(h-.812f)+axis*.421f;
                column.Rib(U*.592f+axis*.617f,pivot,.077f,.059f,i%2==0?Gold:Glaze);
                column.Rib(pivot,pivot+axis*.52f+U*.603f,.143f,.208f,i%2==0?Glaze:Limestone,7);
            }
            Drum(column,U*(h-.318f),.218f,1.095f,Bronze,.921f,10);
            column.Block(U*(h-.026f),new(2.107f,.341f,2.107f),Ivory);
            return Place(column,Capital,p,4);
        }
        void Portico(Vector3 center,Vector3 along,float h=3.92f)
        {
            var a=Lotus(center-along*3.473f,h);
            var b=Lotus(center+along*3.473f,h);
            var arch=new Masonry();
            var normal=Vector3.Cross(U,along);
            Rim(arch,Vector3.zero,along,U,2.729f,1.24f,1.67f,Umber,15,PI);
            Spandrels(arch,along);
            foreach(int side in new[]{-1,1})
            {
                var p=normal*side*.847f;
                Rim(arch,p,along,U,2.682f,.264f,.183f,Glaze,15,PI);
                Rim(arch,p,along,U,3.417f,.32f,.205f,Ivory,15,PI);
                for(int i=2;i<17;i++)
                {
                    var radial=along*Cos(PI*i/18)+U*Sin(PI*i/18);
                    arch.Rib(p+radial*2.958f,p+radial*3.367f,.051f,.114f,i%3==0?Gold:Pink);
                }
            }
            var at=U*3.967f;
            Solid(arch,Sienna,-U*.38f,at-along*4.587f+normal,at-along*4.587f-normal,
                at+along*4.587f-normal,at+along*4.587f+normal);
            b.above.Add(Place(arch,Pass,center+U*h,4,a));
        }
        void Screen(float e,float s,bool alongEast,float length,float h)
        {
            var wall=new Masonry();
            var side=alongEast?E:S;
            var normal=alongEast?S:E;
            Vector3 Extent(float width,float height,float depth)=>alongEast?
                new(width,height,depth):new(depth,height,width);
            wall.Block(U*(h*.5f-.446f),Extent(length,h+.813f,1.232f),Sienna);
            wall.Block(U*(h+.127f),Extent(length+.18f,.341f,1.514f),Ivory);
            wall.Block(U*(h-.279f),Extent(length+.22f,.165f,1.573f),Glaze);
            int n=Max(2,RoundToInt(length/1.77f));
            for(int i=0;i<=n;i++)
            {
                var at=side*(length*(i/(float)n-.5f));
                wall.Block(at+U*(h*.5f+.113f),Extent(.417f,h+.56f,1.772f),Pink,.744f);
                if(i==n)continue;
                var baseAt=at+side*(length*.5f/n);
                for(int j=-1;j<=1;j+=2)
                {
                    var q=baseAt+normal*(j*.664f);
                    wall.Block(q+U*(h*.5f),Extent(.746f,h-.81f,.141f),i%3==0?Glaze:Cobalt);
                    Markings(wall,q+U*.66f+normal*(j*.1f)-side*.272f,side*.63f,h-1.36f);
                }
            }
            Place(wall,Beam,P(e,0,s),4);
        }
        partial void North()
        {
            Portal(Gate,true);
            Road(Step,Gate,P(0,0,10),5.11f);
            Road(Step,P(-18,0,10),P(11,0,10),4.88f);
            Road(Step,P(11,0,10),P(11,0,16),4.88f);
            Road(Step,P(11,0,16),P(24,0,16),4.792f);
            Road(Step,P(24,0,16),P(24,0,7),4.89f);
            Road(Step,P(24,0,7),P(42,0,7),4.8f);
            Portico(P(6,0,10),S);
            Portico(P(17,0,16),S,3.23f);
            Portico(P(24,0,11),E);
            Portico(P(34,0,7),S);
            Portico(P(48,0,14),E);
            Portico(P(0,0,22),E);
            Screen(6,17.831f,false,7.21f,4.85f);
            Screen(12,4.08f,true,10.13f,5.94f);
            Screen(17,8.011f,false,8.12f,5.41f);
            Screen(34,15.119f,false,8.084f,5.24f);
            Screen(26,1.21f,true,14.98f,5.827f);
            Screen(43,1.21f,true,12.68f,4.632f);
            Screen(52.31f,7.03f,false,10.493f,6.356f);
            Screen(-9.44f,17.169f,true,8.79f,4.293f);
            Screen(-13.593f,3.192f,true,11.26f,4.363f);
            Screen(60.61f,14,true,11.82f,5.684f);
            Screen(67.26f,20,false,12.11f,4.12f);
            Wells();
        }

        void Wells()
        {
            // The lowest coping disappears below water, the upper
            // shelves give the old shutter a readable channel to seal.
            foreach(int side in new[]{-1,1})
            {
                var masonry=new Masonry();
                for(int i=0;i<3;i++)
                {
                    var foot=V(0,-.81f+.319f*i,side*(3.42f+.844f*i));
                    masonry.Block(foot-U*.308f,new(6.762f,.632f,.888f),i==1?Glaze:Ivory);
                    masonry.Block(foot-U*.061f,new(6.772f,.088f,.897f),i==2?Gold:Pink);
                }
                Place(masonry,Shore,P(8.091f,0,34),3);
                Place(masonry,Shore,P(27.521f,0,34),3);
                var rule=new Masonry();
                Drum(rule,-1.793f*U,5.512f,.331f,Ink,.782f,8);
                for(int j=0;j<11;j++)
                {
                    var h=U*(-.85f+.393f*j);
                    Drum(rule,h,.164f,.357f,j%5==0?Gold:Limestone,.941f,8);
                }
                var lights=new LanternGlass();
                Lamp(rule,lights,U*3.929f,.443f,Ice);
                Place(rule,Counting,P(11.8f,0,34+side*4.076f),3,null,Fabric.Iron,lights);
            }
            var opening=new Masonry();
            Path(opening,V(0,.043f,0),V(0,.044f,22),4.22f,.461f,Ivory);
            Place(opening,Bench,P(0,0,11),5);
        }
    }
}
