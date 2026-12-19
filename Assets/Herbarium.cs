using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

internal sealed partial class Marches
{
    // Sixteen small silhouettes in a single atlas. Strokes taper along a
    // quadratic spine, so a frond and its pinnae bow in different directions.
    sealed class Herbarium
    {
        const int Side=128,Size=Side*4;
        readonly Color32[] paper=new Color32[Size*Size];
        int page;
        static readonly Color leaf=new(.154f,.347f,.055f),dry=new(.683f,.417f,.116f),
            cream=new(1,.976f,.812f),gold=new(1,.518f,.037f),iris=new(.13f,.35f,1);
        static Vector2 Around(float a)=>new(Cos(a),Sin(a));
        static Vector2 Bend(Vector2 a,Vector2 b,Vector2 c,float t)
        {
            float u=1-t;
            return a*(u*u)+b*(2*u*t)+c*(t*t);
        }
        void Dot(Vector2 p,float r,Color tint)
        {
            int x0=(page%4)*Side,y0=(page/4)*Side;
            for(int y=Max(2,(int)(p.y-r));y<=Min(Side-3,(int)(p.y+r));y++)
            for(int x=Max(2,(int)(p.x-r));x<=Min(Side-3,(int)(p.x+r));x++)
            {
                float dx=x-p.x,dy=y-p.y;
                if(dx*dx+dy*dy>r*r)continue;
                float shade=dx>.2f?.78f:1;
                paper[(y0+y)*Size+x0+x]=new Color(tint.r*shade,tint.g*shade,tint.b*shade);
            }
        }
        void Blade(Vector2 a,Vector2 b,Vector2 c,float r,Color tint,float taper=.9f)
        {
            int steps=Max(1,CeilToInt(((b-a).magnitude+(c-b).magnitude)*1.28f));
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                float width=Max(.69f,r*(1-taper+taper*Sin(PI*t)));
                Dot(Bend(a,b,c,t),width,tint*(.74f+.4f*t));
            }
        }
        void Bloom(Vector2 p,float r,Color tint,int petals)
        {
            for(int j=0;j<petals;j++)
            {
                var arm=Around(2*PI*j/petals);
                Blade(p,p+arm*r*.69f,p+arm*r,.29f*r,tint*Range(.74f,1.1f));
            }
            Dot(p,r*.34f,gold);
        }
        void Fern()
        {
            var a=new Vector2(64,0);
            var b=new Vector2(Range(56f,86f),65);
            var c=new Vector2(64,122);
            for(int j=0;j<24;j++)
            {
                float t=.116f+j*.035f,s=j%2==0?1:-1;
                var p=Bend(a,b,c,t);
                float length=46*Sin((.13f+.86f*t)*PI)*Range(.82f,1.12f);
                var q=p+new Vector2(s*length,Range(9f,23f)*(1.25f-t));
                var colour=leaf*Range(.66f,1.19f);
                Blade(p,p+new Vector2(s*length*.68f,4),q,2.8f,colour);
                for(int k=0;k<4;k++)
                {
                    var joint=Vector2.Lerp(p,q,k*.19f+.14f);
                    var end=joint+new Vector2(s*length*.16f,k%2==0?5:-3.74f);
                    Blade(joint,joint,end,1.45f,colour);
                }
            }
            Blade(a,b,c,1.46f,leaf*1.4f,.32f);
        }
        void Flower(Color tint,bool spike)
        {
            int flowers=spike?3:5;
            for(int i=0;i<flowers;i++)
            {
                var root=new Vector2(64+Range(-8f,8f),0);
                var tip=new Vector2(18+i*(92f/(flowers-1)),i==flowers/2?114:Range(66,108));
                var b=new Vector2(64+(tip.x-64)*.86f,38);
                Blade(root,b,tip,1.4f,leaf,.41f);
                for(int j=0;j<7;j++)
                {
                    float side=j%2==0?1:-1;
                    var p=Bend(root,b,tip,.06f+j*.074f);
                    var q=p+new Vector2(side*Range(9f,19f),Range(5f,12f));
                    Blade(p,q-Vector2.up*3,q,3.64f,leaf*Range(.83f,1.37f));
                }
                if(spike)
                {
                    for(int k=0;k<12;k++)
                    {
                        float f=k/12f;
                        var bud=Bend(root,b,tip,.62f+.38f*f);
                        var outwards=new Vector2((k%2==0?1:-1)*(11-8*f),2.4f);
                        Blade(bud,bud+outwards*.68f,bud+outwards,5.68f-3.24f*f,tint*Range(.82f,1.22f));
                        Dot(bud+outwards,1.9f,cream);
                    }
                }
                else Bloom(tip,Range(5.64f,10.32f),tint,Range(5,9));
            }
        }
        void Reeds(bool seed)
        {
            for(int i=0;i<11;i++)
            {
                float x=Range(6,121),h=Range(53,123);
                var root=new Vector2(Range(47,81),0);
                var middle=new Vector2((root.x+x)*.5f,92);
                var tip=new Vector2(x,h);
                bool head=seed && i%4==0;
                var tint=head?dry:Color.Lerp(leaf,dry,Range(.06f,.44f));
                Blade(root,middle,tip,head?1.26f:Range(1.79f,3.85f),tint*Range(.57f,1.18f),.74f);
                if(!head)continue;
                var start=new Vector2(x,Max(h,78));
                Blade(tip,tip,start+Vector2.up*6,1.2f,dry,.21f);
                Blade(start-Vector2.up*9,start,start+Vector2.up*6,3.7f,new(.253f,.099f,.032f),.23f);
            }
        }
        void Lily(bool open)
        {
            var centre=new Vector2(64,64);
            var tint=new Color(.079f,.259f,.103f);
            for(int j=0;j<180;j++)
            {
                var arm=Around(.27f+j*.032f);
                float r=55+2*Sin(j*.3f);
                Blade(centre,centre+arm*36,centre+arm*r,2.5f,tint*(1+.13f*Sin(j*.524f)),.24f);
            }
            for(int j=0;j<9;j++)
            {
                var dir=Around(.53f+j*.62f);
                Blade(centre,centre+dir*32,centre+dir*47,1.1f,leaf*1.4f);
            }
            if(open)Bloom(centre,23.14f,new(.95f,.79f,.849f),11);
        }
        void Thorn(bool alive)
        {
            for(int i=0;i<15;i++)
            {
                var root=new Vector2(64,0);
                var tip=new Vector2(Range(4,123),Range(37,121));
                var knee=Vector2.Lerp(root,tip,.63f)+Vector2.up*Range(-14,29);
                Blade(root,knee,tip,alive?6.95f:1.69f,alive?new Color(.164f,.253f,.142f):dry*.47f);
                if(alive)continue;
                var twig=Bend(root,knee,tip,.67f);
                Blade(twig,twig+Vector2.up*15,twig+new Vector2(Range(-13,13),17),1.15f,dry*.62f);
            }
        }

        internal Material Draw()
        {
            for(page=0;page<16;page++)
            {
                switch(page)
                {
                    case 0:case 1:case 2: Fern();break;
                    case 3:Flower(iris,true);break;
                    case 4:Flower(new(.92f,.16f,.43f),true);break;
                    case 5:case 6:Flower(cream,false);break;
                    case 7:Flower(gold,false);break;
                    case 8:case 9:Reeds(true);break;
                    case 10:Reeds(false);break;
                    case 11:Lily(false);break;
                    case 12:Lily(true);break;
                    case 13:Thorn(false);break;
                    case 14:Thorn(true);break;
                    default: Flower(iris,false);break;
                }
            }
            var atlas=new Texture2D(Size,Size,TextureFormat.RGBA32,true,true)
                {name="Orra herbarium",wrapMode=TextureWrapMode.Clamp};
            atlas.SetPixels32(paper);
            atlas.Apply(true,true);
            var shade=new Material(Resources.Load<Shader>("Brush"));
            shade.SetTexture("_Brush",atlas);
            shade.SetFloat("_Needles",2);
            return shade;
        }
    }
}
