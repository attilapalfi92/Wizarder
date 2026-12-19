using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    // These two pieces are reused by regular patrols. The armature stays
    // identical, including the original wrist and its prayer cord.
    internal static Renderer Equipment(Hunt.Mob m,Renderer sample)
    {
        bool guard=m.species==Species.Pilgrim;
        Transform wrist=null;
        for(int j=0;j<m.joints.Length;j++)
            if(m.parts[j]=="Arm" && (m.bind[j].x<0)==guard)
            {
                wrist=m.joints[j].GetChild(0).GetChild(0);
                break;
            }
        if(!wrist)return null;
        if(sample)return Object.Instantiate(sample,wrist,false);
        var kit=new Shape();
        if(guard)Buckler(kit);
        else Lamp(kit);
        kit.ShadeFolds();
        return kit.Mount(wrist,Vector3.zero,m.head.GetComponent<Renderer>().sharedMaterial,
            guard?"Pilgrim shield":"Watch lantern").GetComponent<Renderer>();
    }

    static void Buckler(Shape m)
    {
        var rim=new Color(.159f,.128f,.086f,.73f);
        var panel=new Color(.129f,.049f,.024f,.31f);
        Vector3 Board(float u,float t)
        {
            float a=Tau*u;
            float crack=.15f*Gauss((u-.293f)*58)+.11f*Gauss((u-.687f)*72)+.03f*Sin(17*a);
            float r=t*(1-crack*Pow(t,4));
            return new(.281f*Sin(a)*r*(.92f+.19f*Cos(a)),.031f+.329f*r*Cos(a),
                .061f+.073f*(1-r*r)+.004f*Cos(8*a)*r);
        }
        m.Surface(64,17,true,Board,panel,(u,t)=>.61f+.38f*Sin(PI*t)+.29f*Cos(Board(u,t).x*98));
        m.Seam(u=>Board(u,1),64,.019f,rim,7);
        m.Seam(u=>Board(u,.89f),64,.009f,rust,5);
        for(int i=0;i<32;i++)
        {
            float u=i/32f;
            m.Ball(Board(u,.943f)+Vector3.forward*.009f,Vector3.one*.012f,iron,7);
            if(i%4!=0)continue;
            m.Seam(t=>Board(u,t*.86f)+Vector3.forward*.004f,14,i%8==0?.023f:.012f,rim,6);
        }
        m.Ball(new(0,.031f,.137f),new(.094f,.094f,.033f),rust,17);
        m.Ball(new(0,.031f,.161f),new(.06f,.06f,.049f),iron,17);
        m.Spindle(new(0,-.14f,.023f),new(0,.116f,.019f),.021f,.019f,soot,8);
        for(int s=-1;s<=1;s+=2)
            m.Curve(new(0,.119f*s,.017f),new(.026f,.155f*s,.09f),new(0,.121f*s,.132f),
                .016f,.014f,rim,9,5);
    }

    static void Lamp(Shape m)
    {
        var bronze=new Color(.461f,.208f,.046f,.78f);
        var light=new Color(4.75f,1.66f,.184f,.61f);
        Vector3 Cage(float u,float h,float r)=>new(.049f+r*Sin(u*Tau),h,.036f+r*Cos(u*Tau));
        // A leather strap through the ring bears the lamp's weight even
        // when the husk spreads its fingers to cry out.
        m.Curve(new(-.017f,.011f,-.014f),new(.071f,.007f,.031f),new(.052f,-.058f,.042f),
            .016f,.012f,cord,12,6);
        m.Curve(new(.052f,-.058f,.042f),new(.024f,-.074f,.007f),Vector3.zero,
            .012f,.015f,cord,12,6);
        m.Seam(t=>new(.043f+.082f*Cos(Tau*t),-.131f+.089f*Sin(Tau*t),.037f),19,.009f,iron,6);
        m.Spindle(Cage(0,-.217f,0),Cage(0,-.289f,0),.038f,.119f,iron,8);
        m.Spindle(Cage(0,-.287f,0),Cage(0,-.529f,0),.084f,.086f,light,8);
        m.Spindle(Cage(0,-.512f,0),Cage(0,-.567f,0),.123f,.052f,iron,8);
        for(int i=0;i<8;i++)
        {
            float u=i/8f;
            m.Spindle(Cage(u,-.263f,.092f),Cage(u,-.536f,.101f),.012f,.014f,soot,6);
            m.Ball(Cage(u,-.267f,.095f),Vector3.one*.017f,bronze,8);
        }
        for(int i=0;i<4;i++)
        {
            float h=i switch {0=>-.289f,1=>-.311f,2=>-.493f,_=>-.516f};
            m.Seam(u=>Cage(u,h,.101f),24,.009f,bronze,6);
        }
        m.Gem(Cage(0,-.567f,0),.041f,bronze);
    }

    // Six guardians share a body plan with common enemies. Their head or
    // shoulder assembly is a single extra rigid joint, built only once.
    internal static Renderer Regalia(Hunt.Mob m)
    {
        var shape=new Shape();
        Transform socket=m.head;
        switch(m.species)
        {
            case Species.Colossus:socket=m.root.Find("Body");Belfry(shape);break;
            case Species.Mire:socket=m.root.Find("Body");Orchard(shape);break;
            case Species.Forester:Autumn(shape);break;
            case Species.Jackal:Furnace(shape);break;
            case Species.Ram:Diadem(shape,m.Level>=32);break;
            default:return null;
        }
        var mat=socket.GetComponent<Renderer>().sharedMaterial;
        shape.ShadeFolds();
        return shape.Mount(socket,Vector3.zero,mat,"Regalia").GetComponent<Renderer>();
    }

    // A portion of the gate has been bent into an arch over the Sexton.
    static void Belfry(Shape m)
    {
        var bronze=new Color(.398f,.207f,.067f,.68f);
        Vector3 Arch(float a,float width=0)=>new((.69f+width)*Sin(a),1.859f+(.8f+width)*Cos(a),-.301f);
        m.Seam(t=>Arch(3.62f*t-1.81f),68,.037f,soot,8);
        m.Seam(t=>Arch(3.31f*t-1.61f,.089f),68,.014f,bronze,7);
        for(int i=-8;i<=8;i++)
        {
            float a=i*.194f;
            var stem=Arch(a,-.046f);
            var blade=Arch(a,i==0?.41f:i%2==0?.24f:.139f);
            m.Spindle(stem,blade,.032f,.007f,iron,5);
            m.Gem(blade,.021f,bronze);
            if(i%2==0)continue;
            var at=stem-Vector3.up*(.19f+.151f*Grain(i));
            m.Curve(stem,(stem+at)*.5f+Vector3.forward*.02f,at,.008f,.009f,bronze,8);
            m.Surface(15,12,true,(u,t)=>{
                float radius=.044f*(.47f+.74f*t*t+.071f*Sin(17*t));
                return at+new Vector3(radius*Sin(u*Tau),-.096f*t,radius*Cos(u*Tau));
            },bronze,(u,t)=>.86f+.2f*Cos(18*t+u));
            m.Ball(at-Vector3.up*.103f,Vector3.one*.018f,iron,8);
        }
        for(int s=-1;s<=1;s+=2)
        {
            m.Curve(new(.35f*s,1.57f,-.107f),new(.77f*s,1.666f,-.24f),Arch(1.34f*s),
                .086f,.042f,iron,13,7);
            m.Curve(Arch(.25f*s),Arch(.5f*s,-.473f),Arch(.938f*s),.014f,.012f,bronze,15);
        }
    }

    // Three broad luminous pitcher fungi rise above the shoulder reeds.
    static void Orchard(Shape m)
    {
        var cap=new Color(.471f,.087f,.058f,.69f);
        var spores=new Color(2.48f,1.704f,.164f,.61f);
        for(int j=-1;j<=1;j++)
        {
            var foot=new Vector3(.082f*j,1.142f,-.145f+.077f*j);
            var throat=new Vector3(.386f*j,1.82f-.227f*Abs(j)+.035f*j,-.213f+.093f*j);
            var axis=new Vector3(.27f*j,1,.211f).normalized;
            float w=j==0?.331f:.22f;
            m.Curve(foot,(foot+throat)*.5f+new Vector3(-.133f*j,.069f,-.146f),throat,.087f,.049f,peat,17,9);
            var x=Vector3.Cross(axis,Vector3.forward).normalized;
            var z=Vector3.Cross(x,axis);
            Vector3 Gill(float u,float t)
            {
                float a=Tau*u;
                float r=.047f+w*Pow(t,.64f)*(.874f+.074f*Cos(11*a)+.039f*Sin(17*a+j));
                float h=.136f*Sin(PI*.91f*t)+.026f*t*Cos(6*a);
                return throat+(Cos(a)*x+Sin(a)*z)*r+axis*h;
            }
            m.Surface(56,13,true,Gill,cap,(u,t)=>.77f+.19f*Cos(23*Tau*u)+.18f*Sin(29*t));
            m.Seam(t=>Gill(t,1),56,.009f,straw,6);
            for(int i=0;i<31;i++)
            {
                float u=i/31f;
                m.Seam(t=>Gill(u,t)-axis*.011f,9,.011f,Dye(ochre,.86f),5);
                if(i%3!=0)continue;
                var p=Gill(u,.947f);
                var fruit=p-Vector3.up*(.087f+.239f*Grain(73*i+j));
                m.Curve(p,p+new Vector3(.044f*Sin(i),-.163f,.061f),fruit,.007f,.003f,lichen,11);
                m.Ball(fruit,new(.019f,.034f,.019f),spores,8);
            }
        }
    }

    // Antlered sprays of the last red leaves in an evergreen valley.
    static void Autumn(Shape m)
    {
        var copper=new Color(.531f,.102f,.019f,.39f);
        var scarlet=new Color(.369f,.032f,.012f,.23f);
        for(int s=-1;s<=1;s+=2)
        {
            var knots=new Vector4[]{new(.109f*s,.127f,-.083f,.059f),new(.194f*s,.273f,-.054f,.045f),
                new(.341f*s,.46f,-.137f,.041f),new(.472f*s,.696f,-.17f,.028f),
                new(.508f*s,.841f+.07f*s,-.171f,.001f)};
            Tendon(m,wood,31,9,1.17f,knots);
            for(int i=0;i<14;i++)
            {
                var p=(Vector3)Shape.Profile(knots,.24f+.704f*i/14);
                var tip=p+new Vector3(.218f*s*Sin(i*1.74f),.126f+.11f*Grain(i),.129f*Cos(i*3.1f+s));
                m.Curve(p,tip-Vector3.up*.139f,tip,.019f,.001f,wood,11);
                for(int j=0;j<8;j++)
                {
                    float a=j*2.4f+i*.91f;
                    var stem=new Vector3(.127f*Sin(a),.074f-.115f*Grain(j*i+s),.121f*Cos(a));
                    var leaf=j%5==0?ochre:j%2==0?scarlet:copper;
                    Leaf(m,tip,stem,.041f,Dye(leaf,.73f+.56f*Grain(i*19+j)),1.314f*Sin(a));
                }
            }
            m.Curve(new(.134f*s,.148f,0),new(.223f*s,-.031f,.097f),new(.158f*s,-.31f,.153f),
                .021f,.002f,ochre,15,5,.041f);
        }
    }

    static void Furnace(Shape m)
    {
        var ember=new Color(3.07f,.43f,.027f,.81f);
        for(int s=-1;s<=1;s+=2)
        {
            // Splinters of obsidian run the length of the jaw and then
            // project below it. Two long tusks flank the living canines.
            for(int j=0;j<9;j++)
            {
                float t=j/8f;
                var p=new Vector3((.053f+.069f*t)*s,-.154f+.113f*t,.314f-.296f*t);
                var end=new Vector3(s*(.033f+.18f*t),-.159f-.129f*Sin(t*PI),-.072f-.127f*t);
                Splinter(m,p,end,.039f+.017f*t,glass,15*j+s);
                m.Gem(p+end*.42f+Vector3.right*.037f*s,.018f,ember);
            }
            var hinge=new Vector3(.078f*s,-.067f,.271f);
            Tendon(m,glass,23,8,1.17f,Knot(hinge,.047f),new(.118f*s,-.15f,.334f,.034f),
                new(.129f*s,-.263f,.354f,.026f),new(.109f*s,-.362f,.269f,.001f));
            for(int k=0;k<6;k++)
            {
                float h=k/5f;
                var at=new Vector3(.09f*s*(1-h),.086f+.062f*h,.08f);
                var thorn=new Vector3(s*(.22f-.151f*h),.194f+.147f*h,-.083f-.179f*h);
                Splinter(m,at,thorn,.041f,glass,31*k+s);
            }
        }
    }

    static void Diadem(Shape m,bool avalanche)
    {
        var glaze=new Color(1.9f,3.97f,5.26f,.64f);
        var gilt=new Color(.61f,.331f,.078f,.87f);
        for(int s=-1;s<=1;s+=2)
        {
            if(avalanche)
            {
                // Old Avalanche carries a second broken pair above the
                // original curl, encrusted with windward ice.
                var horns=new Vector4[]{new(.113f*s,.096f,-.061f,.116f),new(.166f*s,.418f,-.161f,.114f),
                    new(.349f*s,.671f,-.279f,.079f),new(.603f*s,.72f,-.507f,.046f),
                    new(.791f*s,.633f,-.754f,.002f)};
                Tendon(m,Dye(slate,.71f),36,18,1.24f,horns);
                for(int j=0;j<29;j++)
                {
                    var at=(Vector3)Shape.Profile(horns,.16f+.806f*Grain(j*53+s));
                    var blade=new Vector3(.127f*Sin(j*2.4f),.076f+.266f*Grain(91*j+s),.149f*Cos(j*2.4f));
                    Splinter(m,at,blade,.041f+.038f*Grain(j+s),quartz,j+s);
                    if(j%4==1)m.Gem(at+blade*.72f,.028f,glaze);
                }
            }
            else
            {
                Vector3 Bow(float t)=>new(.488f*s*Sin(t*PI*.54f),.141f+.286f*Sin(t*PI),.162f-.099f*t);
                m.Seam(Bow,29,.021f,gilt,8);
                for(int j=0;j<14;j++)
                {
                    float t=j/14f;
                    var p=Bow(t);
                    var d=new Vector3(.171f*s*t,.209f+.184f*Sin(t*PI)+.119f*Cos(j*2.7f),-.113f*t);
                    Splinter(m,p,d,.033f,quartz,43*j+s);
                    m.Gem(p,.018f,j%3==1?glaze:gilt);
                }
            }
        }
        m.Gem(new(0,.17f,.137f),.063f,glaze);
    }
}
