using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Course=Structures.Section;

internal static partial class Cistern
{
    internal const string Gnomon="The noon balance",Cutwater="Stepped cutwater";
    sealed partial class Works
    {
        // Dress the spaces over the pendentives. The sandstone steps
        // recede from the outer face of the bright glazed voussoirs.
        static void Spandrels(Masonry arch,Vector3 along)
        {
            var cross=Vector3.Cross(U,along);
            foreach(int sign in new[]{-1,1})
            {
                var side=along*sign;
                for(int j=0;j<7;j++)
                {
                    float a0=PI*(j*.5f/7);
                    float a1=PI*((j+1)*.5f/7);
                    var lo=side*(3.86f*Cos(a0))+U*(3.86f*Sin(a0));
                    var hi=side*(3.86f*Cos(a1))+U*(3.86f*Sin(a1));
                    var center=cross*.704f;
                    Solid(arch,j%2==0?Pink:Sienna,-2*center,lo+center,hi+center,
                        hi+center+U*(3.933f-hi.y),lo+center+U*(3.933f-lo.y));
                }
                var outside=side*4.109f;
                Solid(arch,Umber,cross*1.417f,
                    outside-cross*.7085f-U*.084f,outside-cross*.7085f+U*3.894f,
                    outside-cross*.7085f+U*3.894f-side*.374f,outside-cross*.7085f-side*.374f);
                for(int i=0;i<4;i++)
                {
                    var stone=outside-side*.191f+U*(i*.927f+.414f);
                    arch.Block(stone,new(.491f,.15f,.491f),Gold,.811f,8);
                }
                foreach(int face in new[]{-1,1})
                {
                    var root=cross*(face*.713f)+side*3.149f+U*2.908f;
                    Rim(arch,root,along,U,.38f,.142f,.119f,Glaze,13);
                    Rim(arch,root+cross*(face*.08f),along,U,.213f,.118f,.084f,Gold,13);
                    arch.Rib(root-U*.32f,root+U*.331f,.058f,.023f,Bronze);
                }
            }
            Solid(arch,Cobalt,-U*.074f,along*4.424f+U*4.027f+cross*.847f,
                along*4.424f+U*4.027f-cross*.847f,-along*4.424f+U*4.027f-cross*.847f,
                -along*4.424f+U*4.027f+cross*.847f);
        }

        // A split bronze scale hangs over the gate. Its graduated
        // edge and the two mismatched bowls repeat on the Weigher.
        void Noon(Course lintel,Vector3 at,bool north)
        {
            var m=new Masonry();var stars=new LanternGlass();
            var pivot=U*15.821f;
            var outward=north?-S:S;
            var light=north?Ice:Amber;
            float start=PI*.713f,turn=PI*1.574f;
            Rim(m,pivot,E,U,3.021f,.704f,.963f,Bronze,31,turn,start);
            Rim(m,pivot,E,U,3.64f,.154f,1.042f,Glaze,31,turn,start);
            for(int side=-1;side<=1;side+=2)
            {
                var plane=outward*(side*.49f);
                Rim(m,pivot+plane,E,U,3.153f,.192f,.156f,Gold,31,turn,start);
                for(int k=0;k<=31;k++)
                {
                    float a=start+turn*k/31;
                    var ray=E*Cos(a)+U*Sin(a);
                    m.Rib(pivot+plane+ray*3.46f,pivot+plane+ray*(k%5==0?4.196f:3.766f),
                        .072f,k%5==0?.113f:.044f,k%5==0?Gold:Ivory,6);
                }
                var foot=U*12.297f+E*(side*4.03f);
                m.Rib(foot,pivot+E*(side*3.313f),.393f,.288f,Patina,9);
                m.Rib(foot,pivot-U*2.93f+E*(side*1.117f),.352f,.179f,Bronze,8);
            }
            m.Block(U*11.921f,new(3.81f,1.847f,1.68f),Glaze,.626f);
            Drum(m,U*12.676f,.37f,1.327f,Gold,.91f,10);
            Drum(m,U*12.993f,4.67f,.188f,Bronze,.773f,8);
            var axis=E+U*(north?-.163f:.163f);
            m.Rib(pivot-axis*2.831f,pivot+axis*2.831f,.133f,.133f,Copper,8);
            foreach(int sign in new[]{-1,1})
            {
                var tip=pivot+axis*(sign*2.129f);
                var baseAt=tip-U*1.541f;
                Rim(m,tip,E,U,.221f,.123f,.369f,Gold,12);
                for(int i=0;i<3;i++)
                {
                    var v=E*Cos(i*Tau/3)+S*Sin(i*Tau/3);
                    m.Rib(tip,baseAt+v*.488f,.037f,.033f,Copper,5);
                }
                Drum(m,baseAt-U*.217f,.221f,.143f,Gold,3.698f,8);
                Drum(m,baseAt,.134f,.551f,Patina,.972f,8);
                if(sign<0)Drum(m,baseAt+U*.122f,.053f,.451f,light,1,8);
                else Drum(m,baseAt+U*.13f,.449f,.33f,Bronze,.527f,8);
            }
            Rim(m,pivot,E,U,.398f,.266f,.513f,Gold,16);
            Lamp(m,stars,pivot,.384f,light);
            Drum(m,U*17.539f,1.547f,.169f,Gold,.04f,8);
            Place(m,Gnomon,at,3,lintel,Fabric.Iron,stars);
        }

        // A masonry arch and its barrel carry each long bay. The two
        // end wedges sit in the capitals of the supports below the deck.
        static void Barrel(Masonry m,float width)
        {
            var centre=E*(width*.5f)-U*3.581f;
            float r=width*.5f-.636f;
            Vector3 across=E*r,up=U*2.56f;
            Vector3 ArcPoint(float a,float radius)=>radius*(across*Cos(a)+up*Sin(a));
            int count=width>10?25:14;
            for(int i=0;i<count;i++)
            {
                float a=PI*i/count,b=PI*(i+1)/count;
                var foot=centre-S*2.218f;
                Solid(m,i%2==0?Umber:Pink,S*4.436f,
                    foot+ArcPoint(a,1),foot+ArcPoint(b,1),foot+ArcPoint(b,1.173f),foot+ArcPoint(a,1.173f));
                foreach(int sign in new[]{-1,1})
                {
                    var p=centre+S*(sign*2.207f);
                    var left=p+ArcPoint(a,1.097f);var right=p+ArcPoint(b,1.097f);
                    Solid(m,Limestone,S*(sign*.113f),p+ArcPoint(a,.986f),p+ArcPoint(b,.986f),right,left);
                    if(a>.89f && b<2.25f)continue;
                    var inner=left-S*(sign*.513f);var outer=right-S*(sign*.513f);
                    Solid(m,i%3==0?Sienna:Umber,S*sign*.445f,inner,outer,outer+U*(-.538f-outer.y),
                        inner+U*(-.538f-inner.y));
                }
            }
        }

        // The return into the cliff has a battered heel hidden in the
        // rock. The copper mouths point towards the old race below it.
        void CutBank(bool west,float south,float length)
        {
            var root=P(west?-8.94f:62.88f,0,south);
            var face=west?E:-E;
            float Height(float s)=>Gallery*Clamp01((s+south-(west?18:36))/26)-.39f;
            float l=length*.5f;
            float h=Height(-l),k=Height(l);
            var wall=new Masonry();
            var a=-S*l;var b=S*l;
            Solid(wall,Sienna,-face*(west?4.39f:3.037f),a-U,b-U,b+U*k,a+U*h);
            Solid(wall,Umber,-face*2.42f,a+U*(h-.676f)+face*.183f,b+U*(k-.676f)+face*.183f,
                b+U*(k-.23f)+face*.183f,a+U*(h-.23f)+face*.183f);
            Solid(wall,Glaze,-face*2.53f,a+U*(h-.25f)+face*.26f,b+U*(k-.25f)+face*.26f,
                b+U*k+face*.26f,a+U*h+face*.26f);
            int span=RoundToInt(length/1.44f);
            for(int i=0;i<span;i++)
            {
                float s=Lerp(-l,l,(i+.5f)/span);
                float top=Height(s);
                float width=(length/span)*.93f;
                var p=S*s;
                wall.Block(p+face*.09f+U*(top*.5f-.341f),new(.841f,top+.27f,width),i%2==0?Pink:Sienna,.751f);
                wall.Block(p+U*(top-.367f),new(1.137f,.373f,width*.99f),Ivory,1.14f);
                if((i+1)%3==0)
                {
                    var pour=p+U*(top-.477f);
                    wall.Block(pour+face*.792f,new(1.718f,.934f,.949f),Cobalt,.881f);
                    Ring(wall,pour+face*1.672f);
                }
                else
                {
                    var pylon=p+U*(top-.44f)+face*.659f;
                    wall.Rib(p+face*.982f,pylon,.33f,.269f,Umber,7);
                    Drum(wall,pylon-U*.131f,.237f,.447f,Glaze,.79f,8);
                }
            }
            void Ring(Masonry target,Vector3 centre)
            {
                Rim(target,centre,S,U,.235f,.14f,.233f,Gold,12);
                Rim(target,centre+face*.061f,S,U,.046f,.213f,.114f,Ink,12);
            }
            Place(wall,Cutwater,root,6);
        }
    }
}
