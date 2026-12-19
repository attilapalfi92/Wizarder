using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    static readonly Color peat=new(.065f,.093f,.043f,.67f), lichen=new(.192f,.211f,.054f,.39f),
        wood=new(.095f,.054f,.027f,.26f), straw=new(.382f,.261f,.091f,.26f),
        leaf=new(.077f,.109f,.035f,.26f), ochre=new(.426f,.157f,.024f,.3f);

    // A folded leaf has two lit planes and a raised midrib. Its shoulder
    // and tip stay attached even on the distant template.
    static void Leaf(Shape m,Vector3 p,Vector3 stem,float width,Color tint,float curl)
    {
        var right=Vector3.Cross(stem,Abs(stem.normalized.y)>.94f?Vector3.right:Vector3.up).normalized;
        var normal=Vector3.Cross(right,stem).normalized;
        Vector3 Vein(float t)=>p+stem*t+normal*(width*curl*Sin(t*PI));
        m.Surface(4,6,false,(u,t)=>{
            float rim=Sin(t*PI)*width*(.78f+.24f*(1-t));
            return Vein(t)+right*((2*u-1)*rim)+normal*(Abs(2*u-1)*rim*.54f);
        },tint,(u,t)=>.63f+u*.24f+t*.28f);
        if(!m.Reduced && width>.043f)m.Curve(p,Vein(.5f)+normal*width*curl,
            p+stem,width*.057f,.0005f,Dye(tint,1.89f),6,4);
    }

    // An amphibian caravan. Its lungs hang in front of the sternum and
    // the floating garden on its back bends away from each exhalation.
    static Vector3 Bellower(Transform root,Material mat,Shape body,Shape face,
        System.Action<Shape,Vector3,string> mount)
    {
        bool far=body.Reduced;
        Color lacquer=new(.037f,.054f,.018f,.78f), amber=new(.777f,.349f,.039f,.81f),
            belly=new(.324f,.262f,.098f,.58f);
        Carve(body,peat,.78f,new(-.96f,.046f,.024f,.773f),new(-.724f,.36f,.315f,.776f),
            new(-.374f,.537f,.419f,.84f),new(-.074f,.556f,.444f,.827f),
            new(.271f,.445f,.31f,.819f),new(.461f,.284f,.192f,.879f),new(.54f,.039f,.058f,.89f));
        for(int j=0;j<9;j++)
        {
            float z=-.76f+.119f*j;
            float w=.372f+.17f*Sin(j*.38f);
            body.Curve(new(-w,.796f,z),new(0,.023f,z-.035f),new(w,.796f,z),
                .051f,.061f,j%3==0?belly:peat,27,9);
        }
        for(int s=-1;s<=1;s+=2)
        {
            // Overlapping bracket fungi with a pale curled margin.
            for(int j=0;j<(far?9:22);j++)
            {
                float n=Grain(51*j+s),z=.14f-.83f*Grain(j*s+63);
                var p=new Vector3(s*(.431f-.211f*Abs(z)),.843f+.244f*n,z);
                float r=.146f+.198f*Grain(7*j);
                Vector3 Cap(float u,float t)
                {
                    float a=Lerp(-1.51f,1.61f,u);
                    float rim=t*r*(.96f+.069f*Sin(11*a)+.056f*Cos(29*a));
                    return p+new Vector3(s*Cos(a)*rim,.1f*Sin(2.8f*t)+t*(.02f*Sin(7*a+j)-.07f*n),rim*Sin(a));
                }
                body.Surface(17,8,false,Cap,j%4==0?ochre:lichen,(u,t)=>.49f+.53f*t+.18f*Sin(23*t+3*u));
                if(!far)body.Seam(t=>Cap(t,1),17,.0053f,straw,4);
            }
            var reeds=new Shape(far);
            for(int j=0;j<(far?15:44);j++)
            {
                float a=j*2.4f,r=.28f*Grain(19*j+s),height=.28f+.66f*Grain(93*j-s);
                var start=new Vector3(r*Cos(a),-.062f,r*Sin(a));
                var bend=start+new Vector3(.14f*s,.51f*height,-.037f);
                var end=start+new Vector3(.26f*s+.098f*Cos(a),height,-.29f+.111f*Sin(a));
                reeds.Curve(start,bend,end,.013f,.004f,j%2==0?straw:leaf,13,5);
                if(j%4==0)
                {
                    var dir=(end-bend).normalized;
                    Tendon(reeds,Dye(ochre,.81f),14,8,1.23f,Knot(end-dir*.13f,.006f),
                        Knot(end-dir*.111f,.029f),Knot(end,.026f),Knot(end+dir*.026f,.004f));
                    reeds.Spindle(end,end+dir*.083f,.003f,.0006f,straw,4);
                }
                else Leaf(reeds,start,end-start+new Vector3(.21f*s,.015f,.11f*Sin(a)),.031f,
                    Dye(leaf,.73f+.82f*Grain(81*j)),1.6f);
            }
            mount(reeds,new(.206f*s,1.116f,-.269f),"Reeds");
            for(int i=0;i<2;i++)
            {
                bool front=i==0;
                Vector3 socket=new(.338f*s,.677f,front?.19f:-.519f);
                Vector3 knee=new(.394f*s,-.061f,front?.253f:-.227f);
                Vector3 heel=new(.546f*s,-.609f,front?.074f:-.098f);
                var leg=new Shape(far);
                Tendon(leg,peat,34,16,.98f,Knot(knee*-.196f,.063f),Knot(knee*.062f,.148f),
                    Knot(knee*.518f,.112f),Knot(knee,.079f),Knot(Vector3.Lerp(knee,heel,.39f),.058f),
                    Knot(Vector3.Lerp(knee,heel,.82f),.032f),Knot(heel,.053f));
                for(int j=-1;j<=1;j++)
                {
                    var p=knee+new Vector3(.041f*s,.062f*j,.018f*j);
                    leg.Curve(p,p+new Vector3(.17f*s,-.184f,.087f*j),heel,
                        .017f,.008f,j==0?lichen:lacquer,12);
                    var end=heel+new Vector3(j*.157f,-.052f,.152f-.071f*j*j);
                    leg.Curve(heel,heel+new Vector3(j*.079f,.024f,.12f),end,.037f,.008f,peat,10);
                    leg.Ball(end,new(.021f,.014f,.036f),amber,8);
                    if(j!=0)leg.Surface(6,8,false,(u,t)=>{
                        float reach=t*(.95f-.27f*Sin(PI*u));
                        return heel+new Vector3(j*.157f*reach*u,-.052f*reach+.025f*Sin(PI*reach),
                            .152f*reach-.071f*reach*u);
                    },Dye(lichen,.59f),(u,t)=>.49f+.56f*t);
                }
                for(int j=0;j<13;j++)
                {
                    var p=knee*Grain(j+4*s)+new Vector3(.062f*s,.079f,.031f*Sin(j));
                    leg.Ball(p,Vector3.one*(.01f+Grain(17*j)*.036f),j%4==0?lichen:peat,10);
                }
                BeastRig.Mount(leg,root,socket,mat,"Leg",Species.Mire,knee,heel);
            }
        }
        var sac=new Shape(far);
        Vector3 Lung(float a,float b)
        {
            float r=.309f*Cos(b)*(.98f-.14f*Sin(b)+.061f*Cos(5*a-1.7f*b)+.035f*Cos(13*a+b));
            return new(Sin(a)*r+.012f*Sin(3*b),.345f*Sin(b)+r*.056f*Sin(7*a+b),
                r*.91f*Cos(a)+.011f*Cos(b*7));
        }
        sac.Surface(52,31,true,(u,t)=>Lung(u*Tau,PI*(t-.5f)),belly,null,true,
            (u,t)=>Dye(Color.Lerp(lacquer,amber,.21f+.68f*Sin(t*PI)),
                .61f+.22f*Cos(5*u*Tau+t)+.11f*Sin(17*u*Tau+9*t)));
        for(int j=0;j<21;j++)
        {
            float a=Tau*Grain(113*j);
            float reach=.68f+.32f*Grain(63*j);
            Vector3 Vein(float t)=>Lung(a+.167f*Sin(6*t+j)+.052f*Sin(19*t),PI*(.49f-t*reach));
            sac.Seam(Vein,25,.002f+.004f*Grain(97*j),j%3==0?gristle:Dye(peat,.67f),5);
            if(far)continue;
            for(int k=0;k<5;k++)
            {
                var b=Grain(53*j+k)*1.78f-1.13f;
                var bud=Lung(a+.179f*Cos(13*j+k),b);
                float r=.007f+.017f*Grain(73*j+17*k);
                sac.Ball(bud,Vector3.one*r,Dye(lichen,.52f+.86f*Grain(j)),7);
                if(Grain(52*j+k)>.81f)
                    sac.Ball(bud+new Vector3(.11f,0,.81f)*r,Vector3.one*r*.72f,
                        new(2.32f,1.18f,.051f,.72f),8);
            }
            if(j%2==1)
            {
                var tip=Vein(.87f);
                sac.Curve(tip,tip+new Vector3(.071f*Sin(j),-.093f,.062f),
                    tip+new Vector3(.057f*Sin(3*j),-.192f,.081f),.011f,.0003f,leaf,13,5,.021f);
            }
        }
        mount(sac,new(0,.683f,.504f),"Gullet");
        Carve(face,lichen,.67f,new(-.229f,.221f,.121f,0),new(-.093f,.436f,.211f,.019f),
            new(.073f,.383f,.176f,.031f),new(.218f,.275f,.126f,.041f),
            new(.339f,.172f,.101f,.021f),new(.401f,.052f,.037f,.023f));
        Throat(face,new(0,.022f,.369f),Quaternion.Euler(-19,0,0),.153f,.093f,.069f,24);
        for(int s=-1;s<=1;s+=2)
        {
            var p=new Vector3(.218f*s,.151f,.142f);
            face.Ball(p,new(.123f,.131f,.124f),peat,23);
            face.Ball(p+new Vector3(.009f*s,.026f,.086f),new(.081f,.076f,.068f),lacquer,23);
            var iris=p+new Vector3(.013f*s,.029f,.137f);
            face.Ball(iris,new(.053f,.045f,.027f),Dye(amber,.63f),21);
            face.Ball(iris+new Vector3(0,0,.02f),new(.042f,.018f,.012f),pitch,17);
            face.Ball(iris+new Vector3(.014f,.013f,.032f),new(.007f,.004f,.002f),chalk,7);
            Tendon(face,Dye(lichen,.77f),27,10,.81f,Knot(p+new Vector3(-.104f*s,-.009f,.066f),.041f),
                Knot(p+new Vector3(-.068f*s,.063f,.123f),.029f),Knot(p+new Vector3(.014f*s,.091f,.107f),.046f),
                Knot(p+new Vector3(.079f*s,.051f,.094f),.031f),Knot(p+new Vector3(.104f*s,-.038f,.012f),.014f));
            face.Curve(p+new Vector3(-.082f*s,.039f,.126f),p+new Vector3(.028f*s,-.104f,.154f),
                p+new Vector3(.096f*s,.024f,.102f),.027f,.009f,peat,17);
            for(int j=0;j<(far?7:29);j++)
            {
                float a=j*2.4f;
                var lump=p+new Vector3(.082f*s*Cos(a),.053f+.081f*Sin(a),.059f+.028f*Sin(7*a));
                face.Ball(lump,Vector3.one*(.009f+.021f*Grain(j+s)),j%5==0?lichen:peat,8);
            }
            for(int j=0;j<12;j++)
            {
                float u=j/12f;
                var start=new Vector3((.21f+.103f*u)*s,-.044f,.187f-.284f*u);
                face.Curve(start,start+new Vector3(.19f*s,-.009f,.081f),
                    start+new Vector3(.105f*s,-.153f-.322f*Grain(j+s),.027f),
                    .019f,.0006f,j%3==0?lichen:peat,13,5,.027f);
            }
        }
        return new(0,1.034f,.351f);
    }

    // Twisted timber bound around an open chest, with independent branches
    // at the shoulders, elbows and wrists. The mask turns inside the crown.
    static Vector3 WalkerTree(Transform root,Material mat,Shape body,Shape face)
    {
        bool far=body.Reduced;
        var amber=new Color(3.57f,.977f,.111f,.42f);
        var aspen=new Color(.479f,.368f,.219f,.27f);
        var bark=new Color(.115f,.076f,.037f,.27f);
        var hollowHeart=new Color(.025f,.031f,.011f,.24f);
        void Graft(Shape piece,Vector3 joint,float radius,int side)
        {
            piece.Ball(joint,new(radius,radius*1.41f,radius*.98f),bark,13);
            for(int i=0;i<4;i++)
            {
                float a=i*2.4f;
                Vector3 Runner(float t)
                {
                    float f=a+side*t*(4+.46f*i);
                    return joint+new Vector3(radius*Cos(f),radius*(3.2f*t-1.52f),radius*Sin(f));
                }
                piece.Seam(Runner,17,radius*.141f,i==2?lichen:wood,6);
                var node=Runner(.28f+.16f*i);
                var sprout=node+new Vector3(.091f*side,.046f,.051f*Cos(a));
                piece.Curve(node,node+Vector3.up*.063f,sprout,.013f,.002f,bark,7);
                Leaf(piece,sprout,new(.067f*side,.033f*Sin(a)-.091f,.086f*Cos(a)),.034f,
                    i==2?ochre:leaf,.59f);
            }
        }
        for(int i=0;i<17;i++)
        {
            float a=i*Tau/17;
            float width=.034f+.017f*Grain(9*i);
            Vector4 Reed(float t)
            {
                float f=a+t*.94f+.17f*Sin(t*8+a);
                float w=.071f+.16f*Gauss((t-.68f)*4.37f)+.093f*Gauss((t-.09f)*7);
                return new(Cos(f)*w,.924f+1.264f*t,Sin(f)*w-.071f*Sin(t*PI),width*(1+.33f*Cos(a+21*t)));
            }
            Tendon(body,i%5==0?Dye(straw,.53f):bark,37,10,1.27f,
                Reed(0),Reed(.14f),Reed(.31f),Reed(.47f),Reed(.62f),Reed(.79f),Reed(1));
            if(i%4==0)body.Seam(t=>Reed(t),21,.06f,hollowHeart);
        }
        // A small fire is visible through the split in the sternum.
        body.Ball(new(0,1.732f,.118f),new(.111f,.181f,.089f),hollowHeart,17);
        for(int j=-2;j<=2;j++)
        {
            float x=.022f*j;
            body.Curve(new(x,1.628f,.192f),new(1.3f*x,1.731f,.279f),new(.81f*x,1.843f,.182f),
                .01f,.002f,j==0?amber:ochre,17);
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=0;j<6;j++)
            {
                float y=1.892f-.075f*j;
                Tendon(body,Dye(wood,1.24f),23,10,1.23f,new(0,y-.031f,-.179f,.037f),
                    new(.218f*s,y+.061f,-.167f,.051f),new(.267f*s,y-.01f,-.042f,.038f),
                    new(.189f*s,y-.056f,.134f,.032f),new(.062f*s,y-.021f,.15f,.003f));
            }
            var leg=new Shape(far);
            Vector3 knee=new(.048f*s,-.489f,.213f),heel=new(.158f*s,-.991f,-.095f);
            for(int j=0;j<7;j++)
            {
                float a=j*Tau/7;
                var off=new Vector3(.071f*Cos(a),0,.074f*Sin(a));
                Tendon(leg,Dye(bark,.73f+.69f*Grain(j)),33,8,1.08f,Knot(off*.68f+Vector3.up*.08f,.048f),
                    Knot(off*1.44f+knee*.19f,.062f),Knot(off*.66f+knee*.73f,.042f),Knot(knee+off,.032f),
                    Knot(Vector3.Lerp(knee,heel,.41f)-off,.033f),Knot(heel+off*.63f,.023f));
            }
            leg.Curve(knee,knee+new Vector3(.13f*s,.109f,.227f),
                knee+new Vector3(.163f*s,.27f,.21f),.061f,.0004f,bark,11,7);
            Graft(leg,heel+Vector3.up*.076f,.076f,s);
            for(int j=0;j<7;j++)
            {
                float a=Tau*j/7;
                var p=heel+new Vector3(.164f*Sin(a),-.075f,.243f*Cos(a)+.06f);
                leg.Curve(heel,heel+new Vector3(.192f*Sin(a),-.131f,.123f*Cos(a)),p,
                    .047f,.002f,Dye(wood,1.4f),11);
            }
            BeastRig.Mount(leg,root,new(.145f*s,1.072f,-.003f),mat,"Leg",Species.Forester,knee,heel);

            var arm=new Shape(far);
            Vector3 elbow=new(.158f*s,-.464f,-.118f),wrist=new(.218f*s,-.933f,.141f);
            Graft(arm,wrist,.067f,s);
            for(int j=0;j<6;j++)
            {
                float a=j*Tau/6;
                var off=new Vector3(.061f*Cos(a),.028f*Sin(a),.057f*Sin(a));
                Tendon(arm,j%3==1?Dye(straw,.49f):bark,30,8,1.35f,Knot(off.x*s*Vector3.up+off,.066f),
                    Knot(elbow*.44f-off,.047f),Knot(elbow+off,.041f),
                    Knot(Vector3.Lerp(elbow,wrist,.52f)-off,.041f),Knot(wrist+off*.46f,.021f));
            }
            for(int j=0;j<6;j++)
            {
                float z=(j-2)*.039f;
                Vector3 anchor=wrist+new Vector3(.093f*s,-.246f,z);
                Tendon(arm,wood,17,8,1.12f,Knot(wrist,.024f),Knot(anchor+new Vector3(0,.096f,z),.04f),
                    Knot(anchor,.022f),Knot(anchor+new Vector3(-.103f*s,-.144f+Abs(z),z),.017f),
                    Knot(anchor+new Vector3(-.192f*s,-.18f+.54f*Abs(z),z*1.8f),.002f));
            }
            for(int j=0;j<8;j++)
            {
                var start=elbow+new Vector3(.039f*s,.027f*Sin(j),.017f*j);
                var end=start+new Vector3(.156f*s,.126f+.212f*Grain(7*j),-.18f);
                arm.Curve(start,end+new Vector3(.04f*s,-.18f,.035f),end,.028f,.001f,bark,13);
                Leaf(arm,end,end-start,.043f,leaf,.97f);
            }
            BeastRig.Mount(arm,root,new(.304f*s,1.888f,0),mat,"Arm",Species.Forester,elbow,wrist);

            // A bifurcating pollard grows from the back. Every drooping
            // strand hangs from a specific point along the woody curve.
            var beam=new Vector4[]{new(.107f*s,1.617f,-.146f,.132f),new(.334f*s,1.918f,-.058f,.137f),
                new(.431f*s,2.12f,-.119f,.083f),new(.688f*s,2.27f,-.173f,.056f),
                new(.75f*s,2.639f,-.212f,.027f),new(.986f*s,2.81f+.17f*s,-.213f,.001f)};
            Tendon(body,bark,38,13,1.14f,beam);
            for(int j=0;j<15;j++)
            {
                float t=.13f+.8f*j/15;
                var start=(Vector3)Shape.Profile(beam,t);
                var end=start+new Vector3((.45f*Grain(j*18+s)-.119f)*s,.33f*Grain(j+s)+.027f,-.22f*Sin(j*3.1f+s));
                body.Curve(start,end-Vector3.up*.21f,end,.032f,.002f,bark,11);
                for(int k=0;k<(far?3:13);k++)
                {
                    float a=k*2.4f;
                    Leaf(body,end,new(.126f*Sin(a),.047f-.137f*Grain(14*j+k),.117f*Cos(a)),
                        .043f,k%5==1?ochre:Dye(leaf,.84f+.81f*Grain(j+k)),.71f);
                }
                if(j%2==1)continue;
                var cord=start+new Vector3(.127f*s,-.291f-.571f*Grain(j+s),.053f);
                body.Curve(start,start+new Vector3(.17f*s,-.18f,.21f),cord,.017f,.0008f,leaf,13,5,.041f);
            }
            for(int j=0;j<31;j+=far?3:1)
            {
                var p=new Vector3(.29f*s,1.956f,.08f)+new Vector3(.091f*s*Sin(j),.071f*Sin(2*j),.102f*Cos(j));
                Leaf(body,p,new(.156f*s,-.227f-.17f*Grain(11*j),.07f*Sin(j*7)),.053f,
                    j%6==0?ochre:Dye(leaf,.61f+1.33f*Grain(j+s)),.44f);
            }
        }
        // Axial grain around an axe-cut mask. Two dark triangular openings
        // frame a pair of embers deep under the split forehead.
        var rings=new Vector4[]{new(-.248f,.015f,.02f,.109f),new(-.154f,.086f,.071f,.091f),
            new(-.043f,.138f,.127f,.068f),new(.093f,.184f,.157f,.022f),
            new(.241f,.119f,.128f,-.026f),new(.331f,.031f,.012f,.018f)};
        Vector3 Visor(float a,float t)
        {
            var p=Shape.Profile(rings,t);
            return new(p.y*Sin(a),p.x+.008f*Sin(a*14),p.w+p.z*Cos(a)+.013f*Cos(a*9+t*5));
        }
        face.Surface(48,37,true,(u,t)=>Visor(Tau*u,t),aspen,
            (u,t)=>.74f+.22f*Cos(u*Tau*18+t*6)+.1f*Sin(63*t),true);
        // The central seam opens into a crooked split between the brows.
        face.Seam(t=>Visor(.096f*Sin(9*t)+.051f*Sin(23*t),.54f+.436f*t),21,.008f,hollowHeart);
        for(int s=-1;s<=1;s+=2)
        {
            var q=Quaternion.Euler(0,s*24,s*17);
            face.Ball(new(.083f*s,.038f,.169f),new(.077f,.038f,.029f),hollow,17,q);
            face.Ball(new(.071f*s,.036f,.202f),new(.011f,.025f,.012f),amber,13,q);
            face.Curve(new(.011f*s,.069f,.201f),new(.133f*s,.094f,.193f),
                new(.181f*s,.151f,.045f),.026f,.013f,wood,14);
            for(int j=0;j<6;j++)
            {
                float a=.097f+j*.189f;
                face.Seam(t=>Visor((a+.17f*Sin(t*1.71f+.22f*j))*s,.628f-.037f*Sin(a*7)+t*.277f),
                    16,.0027f+.0026f*Grain(8*j),j==2?straw:bark,4);
            }
            for(int i=0;i<8;i++)
            {
                float n=Grain(i+7*s);
                Vector3 p=new(s*(.018f+.013f*i),-.026f,.207f-.008f*i);
                face.Curve(p,p+new Vector3(-.022f*s,-.101f,.018f),
                    new(.023f*s,-.219f-.169f*n,.169f-.07f*n),.015f,.0006f,i%3==0?soot:bark,17,6);
            }
            var crown=new Vector4[]{new(.098f*s,.151f,-.013f,.068f),new(.217f*s,.233f,-.033f,.064f),
                new(.283f*s,.368f,-.072f,.046f),new(.294f*s,.493f,-.16f,.02f),
                new(.247f*s,.621f+.071f*s,-.166f,.002f)};
            Tendon(face,Dye(bark,1.5f),24,11,1.18f,crown);
            for(int j=0;j<(s==1?4:3);j++)
            {
                var bud=(Vector3)Shape.Profile(crown,.218f+.15f*j);
                var end=bud+new Vector3(s*(.051f+.113f*Grain(7*j)),.081f+.093f*Grain(j*s),.093f*Cos(j*4));
                face.Curve(bud,end-Vector3.up*.106f,end,.024f,.001f,bark,10);
                if(j==2)Leaf(face,end,new Vector3(.029f*s,-.116f,-.017f),.042f,ochre,.61f);
            }
        }
        return new(0,2.234f,.113f);
    }
}
