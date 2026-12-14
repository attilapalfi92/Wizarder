using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    readonly Transform root,torso,head,focus,viewGlove,viewStaff,viewPalm;
    readonly Material hair=new Material(Resources.Load<Shader>("Raven"));
    readonly Transform[] arms=new Transform[2], elbows=new Transform[2],legs=new Transform[2],boots=new Transform[2],shoes=new Transform[2];
    readonly Material material=new Material(Resources.Load<Shader>("Vestment"));
    static readonly Color silk=new(.014f,.013f,.019f,.045f), velvet=new(.024f,.023f,.028f,.105f),
        plate=new(.051f,.05f,.066f,.58f),gold=new(.56f,.362f,.148f,.68f),
        silver=new(.55f,.52f,.46f,.76f), ivory=new(.88f,.77f,.59f,.11f),
        jewel=new(.076f,.16f,.32f,.86f);
    float gesture;
    public void ResetPose()
    {
        gesture=0;
        gait=default;
        feet[0]=feet[1]=default;
    }
    public bool Visible=>root.gameObject.activeSelf;
    internal Vector3 Forward=>root.forward;
    public float StaffClearance=>focus.TransformPoint(Vector3.back*WizardArt.Heel).y-root.position.y;
    public Vector3 Hand=>(Visible?focus:viewStaff).TransformPoint(Vector3.forward*WizardArt.Core);

    const float Tau=2*PI;
    static float Bell(float t)=>Exp(-t*t);
    static readonly Color trim=new(.48f,.325f,.167f,.73f),shadow=new(.009f,.006f,.005f,.29f),
        leather=new(.037f,.022f,.014f,.33f), pewter=new(.181f,.146f,.115f,.77f);
    // Compression ridges run diagonally into the seams and die away across the joint.
    static float Fold(float a,float t,float seed)
    {
        float b=t*29+Sin(a+seed)*2.6f+Sin(7*t+2*a)*.91f;
        float w=Sin(b)+.64f*Sin(1.9f*b-1.5f)+.27f*Cos(4*b);
        return w*(.58f+.42f*Cos(a*2-5*t))+Sin(7*a+3*t+seed)*.32f+Sin(12*a-7*t)*.14f;
    }
    static Vector3 Radial(Vector4 p,float a,float extra=0)
        =>new((p.y+extra)*Cos(a),p.x,p.w+(p.z+extra)*Sin(a));
    static void Piping(Shape cloth,Vector4 row,float width,Color tint)
        =>cloth.Seam(u=>Radial(row,Tau*u),46,width,tint,6);

    static void Doublet(Shape coat)
    {
        Vector4[] cut={
            new(-.046f,.159f,.117f,0),new(.042f,.151f,.112f,0),new(.083f,.148f,.106f,.003f),
            new(.169f,.158f,.117f,.004f),new(.262f,.184f,.129f,.002f),new(.326f,.192f,.137f,.002f),
            new(.393f,.19f,.126f,-.009f),new(.443f,.197f,.103f,-.012f),new(.477f,.137f,.09f,-.008f),new(.501f,.071f,.074f,0)};
        Vector3 Fit(float a,float t,float lift)
        {
            var p=Shape.Profile(cut,t);
            p.x-=.029f*Abs(Cos(a))*Bell((t-.79f)*9);
            float fold=Fold(a,t,2)*(.0018f+.005f*Bell((t-.25f)*5));
            return Radial(p,a,lift+fold);
        }
        coat.Surface(64,86,true,(u,t)=>Fit(Tau*u,t,0),velvet,(u,t)=>.83f+.12f*Fold(Tau*u,t,2));
        foreach(int side in new[]{1,-1})
        {
            Vector3 Front(float a,float t,float lift)=>Fit(PI*.5f+a,t,lift);
            float Edge(float u)=>side*(.33f+.28f*u+.16f*Sin(PI*u));
            coat.Surface(18,42,false,(u,t)=>Front(Edge(t)*u,.101f+.757f*t,.004f),ivory,
                (u,t)=>.77f+.15f*t+.092f*Fold(u,t,1),side<0);
            coat.Seam(t=>Front(Edge(t),.101f+.757f*t,.005f),36,.004f,trim);
            for(int k=0;k<2;k++)
            {
                int face=k==0?1:-1;
                Vector3 A(float u,float t,float lift)=>Fit(face*PI*.5f+side*u,t,lift);
                // Ivory shoulder yoke with scalloped inlay on the chest and back.
                float EdgeAt(float u)=>.456f+.202f*Sqrt(u)+.044f*Sin(PI*u);
                coat.Surface(36,22,false,(u,v)=>A(u*1.62f,Lerp(EdgeAt(u),.995f,v),.007f),ivory,
                    (u,v)=>.62f+.35f*v+.08f*Cos(u*52f),side<0);
                coat.Seam(u=>A(u*1.62f,EdgeAt(u),.009f),42,.006f,pewter);
                coat.Seam(u=>A(u*1.62f,EdgeAt(u)+.026f,.01f),42,.0025f,trim);
                for(int j=0;j<8;j++)
                {
                    float start=.051f+.159f*j;
                    coat.Seam(u=>A(start+.269f*u,EdgeAt((start+.269f*u)/1.62f)+.054f+.053f*Sin(PI*u),.011f),13,.0027f,gold);
                }
                for(int j=0;j<3;j++)
                {
                    float start=.37f-.083f*j;
                    coat.Seam(u=>A(.06f+u*(.89f+.164f*j),Lerp(start,.605f,u)-.064f*Sin(PI*u),.008f),29,.0022f,j==0?gold:pewter);
                }
                coat.Seam(t=>A(.062f+.52f*Sin(t*PI),.525f+.357f*t,.014f),26,.005f,trim);
                coat.Seam(t=>A(.05f+.389f*Sin(t*PI),.56f+.29f*t,.015f),26,.0027f,pewter);
                if(side==1)
                {
                    Vector3 jewelAt=A(0,.682f,.022f);
                    coat.Ball(jewelAt,new(.034f,.047f,.017f),gold,18);
                    coat.Ball(jewelAt+Vector3.forward*face*.009f,new(.027f,.036f,.014f),plate,18);
                    coat.Ball(jewelAt+Vector3.forward*face*.014f,new(.019f,.029f,.014f),jewel,16);
                }
            }
        }
        // Two stitched lapel edges follow the curved chest and run into the belt.
        foreach(int side in new[]{-1,1})
        {
            for(int k=0;k<27;k++)
            {
                float t=k/28f;
                Vector3 Stitch(float f)=>Fit(PI*.5f+side*(.31f+.28f*f+.16f*Sin(PI*f)),.101f+.757f*f,.007f);
                coat.Spindle(Stitch(t),Stitch(t+.017f),.0016f,.0016f,pewter,5);
            }
        }
        coat.Seam(t=>Fit(PI*.5f,.092f+t*.49f,.007f),28,.0031f,pewter);
        for(int j=0;j<7;j++)coat.Ball(Fit(PI*.5f,.171f+.061f*j,.009f),Vector3.one*.0057f,gold,9);
        coat.Band(silk,52,.014f,(.454f,.092f,.092f,0),(.511f,.08f,.077f,0),(.542f,.074f,.073f,0));
        coat.Band(ivory,52,0,(.526f,.083f,.082f,0),(.551f,.081f,.081f,0),(.554f,.048f,.047f,0));
        Piping(coat,new(.531f,.083f,.082f,0),.003f,gold);
        coat.Band(leather,48,.003f,(-.011f,.173f,.133f,0),(.009f,.17f,.129f,0),(.046f,.164f,.126f,0));
        for(int i=0;i<2;i++)Piping(coat,new(.043f-.05f*i,.165f+.009f*i,.128f+.005f*i,0),.0032f,pewter);
        coat.Seam(u=>new(.046f*Cos(Tau*u),.017f+.032f*Sin(Tau*u),.137f),36,.0064f,gold,8);
        coat.Spindle(new(0,.016f,.14f),new(.05f,.016f,.14f),.004f,.003f,trim);
        for(int j=0;j<18;j++)coat.Ball(Radial(new(.019f,.171f,.132f,0),j*Tau/18),Vector3.one*.005f,pewter,9);
    }
    static void CoatTails(Shape cloth)
    {
        Vector4[] cut={new(-.319f,.233f,.171f,0),new(-.26f,.219f,.166f,0),new(-.17f,.207f,.154f,0),
            new(-.072f,.188f,.146f,0),new(.008f,.164f,.126f,0),new(.038f,.157f,.117f,0)};
        Vector3 Panel(float a,float t,float lift)
        {
            var p=Shape.Profile(cut,t);
            float edge=(1-t)*(1-t);
            p.x+=edge*(.071f*Abs(Cos(a))+.035f*Sin(a)+.008f*Sin(7*a));
            p.w-=.026f*edge;
            float fold=.004f*Sin(8*a+2*t)+.002f*Cos(19*a+t)+.007f*Sin(4*a+1.4f*t);
            return Radial(p,a,lift+fold*(1-t));
        }
        cloth.Surface(96,38,true,(u,t)=>Panel(u*Tau,t,0),silk);
        cloth.Seam(u=>Panel(u*Tau,.018f,.001f),85,.003f,pewter);
        foreach(int side in new[]{-1,1})foreach(int sign in new[]{-1,1})
        {
            Vector3 Tail(float u,float t,float lift)
            {
                float gap=sign==1?.052f*(1-t)*(1-t):0;
                var p=Panel(sign*PI*.5f+side*(gap+u*.474f),t,lift);
                p.y+=.031f*u*(1-t)*(1-t)-.008f;
                return p;
            }
            cloth.Surface(23,44,false,(u,t)=>Tail(u,t,.005f),ivory,(u,t)=>.69f+.17f*t+.09f*Sin(u*8+t),side<0);
            for(int j=0;j<2;j++)cloth.Seam(t=>Tail(1-.059f*j,t,.007f),24,.003f,j==0?gold:pewter);
            cloth.Seam(t=>Tail(0,t,.006f),24,.002f,pewter);
            cloth.Seam(u=>Tail(u,.027f,.007f),18,.002f,trim);
            for(int j=0;j<18;j++)cloth.Ball(Tail(.974f,.032f+j*.046f,.008f),Vector3.one*.0028f,silver,6);
        }
    }

    void Arms(int i,int s)
    {
        var sleeve=new Shape();
        Vector4[] cut={new(-.322f,.049f,.049f,0),new(-.282f,.053f,.055f,-.004f),
            new(-.247f,.052f,.059f,0),new(-.191f,.061f,.069f,.006f),new(-.149f,.066f,.074f,.006f),
            new(-.083f,.066f,.073f,0),new(-.035f,.076f,.09f,-.003f),new(.008f,.056f,.069f,-.005f),new(.041f,.029f,.043f,-.004f)};
        sleeve.Surface(38,53,true,(u,t)=>Radial(Shape.Profile(cut,t),Tau*u,.005f*Fold(u*Tau,t,s)),silk,
            (u,t)=>.79f+.19f*Fold(u*Tau,t,s));
        Vector3 Mantle(float u,float t,float extra=0)
        {
            float a=Tau*u, outer=s*Cos(a);
            float b=t*1.57f;
            return new((.089f+extra)*Cos(a)*Cos(b)-s*.013f*t,
              -.038f+.128f*Sin(b)-.021f*outer*(1-t),(.109f+extra)*Sin(a)*Cos(b)-.006f);
        }
        sleeve.Surface(46,21,true,(u,t)=>Mantle(u,t),ivory,(u,t)=>.57f+t*.46f);
        for(int k=0;k<3;k++)
            sleeve.Seam(u=>Mantle(u,k*.065f,.002f),46,k==0?.0051f:.0026f,k==1?pewter:trim);
        for(int j=0;j<13;j++)
            sleeve.Seam(u=>Mantle((j+u)/13,.14f+.123f*Sin(u*PI),.001f),11,.0019f,trim);
        Piping(sleeve,new(-.157f,.069f,.079f,.006f),.003f,trim);
        arms[i]=sleeve.Mount(torso,new(s*.196f,.403f,-.006f),material,"Mantle");

        var glove=new Shape();
        Vector4[] cuff={new(-.252f,.068f,.069f,.003f),new(-.209f,.061f,.059f,0),new(-.155f,.051f,.052f,0),
            new(-.099f,.057f,.064f,.002f),new(-.052f,.061f,.06f,0),new(.011f,.051f,.058f,0),new(.039f,.042f,.045f,0)};
        Vector3 BellCuff(float u,float t,float extra=0)
        {
            var p=Shape.Profile(cuff,t);
            p.x-=.027f*s*Cos(u*Tau)*Bell(t*4);
            return Radial(p,Tau*u,extra+.0026f*Fold(Tau*u,t,3));
        }
        glove.Surface(38,48,true,(u,t)=>BellCuff(u,t),silk);
        for(int j=0;j<3;j++)glove.Seam(u=>BellCuff(u,j*.046f,.002f),43,j==0?.004f:.002f,j==1?pewter:trim);
        for(int j=0;j<7;j++)
        {
            glove.Seam(u=>BellCuff((u+j)/7,.103f+.19f*Sin(u*PI),.002f),16,.0026f,silver);
            glove.Gem(BellCuff((j+.5f)/7,.174f,.005f),.009f,trim);
        }
        glove.Band(leather,26,.04f,(-.317f,.031f,.044f,.003f),(-.244f,.032f,.04f,0),(-.197f,.042f,.043f,0));
        glove.Ball(new(0,-.305f,0),new(.031f,.051f,.043f),leather,20);
        for(int j=0;j<4;j++)
        {
            float z=.031f-.02f*j,y=-.326f+.004f*j;
            glove.Ball(new(.018f*s,y,z),new(.014f,.015f,.011f),pewter,10);
            if(i==0)
            {
                // The free hand spreads its fingers to shape the spell.
                float tip=y-.081f+.009f*Abs(j-1);
                var joint=new Vector3(-.013f,y-.043f,z*1.38f);
                var end=new Vector3(.01f+.007f*j,tip,z*1.63f);
                glove.Curve(new(-.018f,y,z),new(-.019f,y-.026f,z*1.31f),joint,.011f,.009f,leather);
                glove.Curve(joint,new(-.008f,tip+.006f,z*1.58f),end,.009f,.007f,leather);
                glove.Ball(end,new(.007f,.007f,.007f),leather,8);
                if(j==1)glove.Spindle(joint,Vector3.Lerp(joint,end,.15f),.011f,.011f,gold,10);
                continue;
            }
            glove.Curve(new(.019f*s,y,z),new(.024f*s,y-.055f,z),new(-.017f*s,y-.04f,z),.012f,.009f,leather,10);
            glove.Curve(new(-.017f*s,y-.04f,z),new(-.028f*s,y-.035f,z),new(-.026f*s,y-.019f,z),.009f,.007f,leather);
        }
        if(i==0)
            glove.Curve(new(.02f,-.295f,.026f),new(.052f,-.324f,.072f),new(.055f,-.353f,.06f),.016f,.009f,leather);
        else glove.Curve(new(-.02f*s,-.295f,.026f),new(-.044f*s,-.339f,.048f),new(-.013f*s,-.354f,.015f),.016f,.01f,leather);
        elbows[i]=glove.Mount(arms[i],Vector3.down*.295f,material,"Glove");
    }
    void Legs(int i,int s)
    {
        var pants=new Shape();
        Vector4[] thigh={new(-.463f,.06f,.069f,.006f),new(-.407f,.066f,.075f,.016f),
            new(-.354f,.077f,.089f,.006f),new(-.292f,.081f,.097f,0),new(-.189f,.091f,.11f,.004f),
            new(-.099f,.098f,.124f,-.009f),new(-.036f,.096f,.123f,-.019f),new(.02f,.09f,.116f,0)};
        Vector3 Breeches(float u,float t)
        {
            float a=Tau*u;
            float r=Fold(a,t,1.2f*s)*(.003f+.007f*Bell((t-.28f)*6));
            var point=Radial(Shape.Profile(thigh,t),a,r);
            point.x+=s*.012f*Sin(PI*t);
            return point;
        }
        pants.Surface(44,56,true,Breeches,velvet,(u,t)=>.84f+.18f*Fold(Tau*u,t,1.2f*s));
        pants.Seam(t=>Breeches(i*.5f,t),45,.003f,pewter);
        pants.Seam(u=>Breeches(u,.372f+.063f*Sin(Tau*u*3)),45,.0032f,trim);
        legs[i]=pants.Mount(root,new(.088f*s,.929f,0),material,"Breeches");
        var boot=new Shape();
        Vector4[] shin={new(-.462f,.048f,.053f,-.007f),new(-.409f,.047f,.057f,-.002f),
            new(-.367f,.042f,.06f,.003f),new(-.287f,.05f,.066f,.002f),new(-.202f,.065f,.083f,-.008f),
            new(-.146f,.071f,.087f,-.011f),new(-.086f,.069f,.077f,-.007f),new(-.051f,.078f,.08f,.004f),new(.013f,.074f,.081f,.011f)};
        boot.Surface(40,54,true,(u,t)=>Radial(Shape.Profile(shin,t),Tau*u,.0036f*Fold(Tau*u,t,s)),leather,
            (u,t)=>.81f+.19f*Fold(Tau*u,t,s));
        var shoe=new Shape();
        // Last, instep and heel rise independently along the length of the foot.
        Vector4[] last={new(-.084f,.0002f,.002f,.035f),new(-.067f,.045f,.106f,.023f),
            new(-.022f,.054f,.133f,.023f),new(.034f,.052f,.142f,.023f),
            new(.081f,.056f,.102f,.014f),new(.142f,.062f,.075f,.008f),new(.184f,.052f,.06f,.009f),
            new(.214f,.028f,.047f,.01f),new(.223f,.00025f,.001f,.021f)};
        Vector3 Shoe(float u,float t)
        {
            var p=Shape.Profile(last,t);
            float a=Tau*u;
            return new(p.y*Cos(a)+s*.009f*Sin(PI*t),Shin-.516f+p.w+p.z*Pow(Max(.001f,.5f+.5f*Sin(a)),1.49f),p.x);
        }
        shoe.Surface(38,43,true,Shoe,leather,(u,t)=>.75f+.21f*Sin(u*Tau),true);
        shoe.Surface(12,42,true,(u,t)=>{
            var p=Shape.Profile(last,t);
            return new((p.y+.004f)*Cos(Tau*u)+s*.009f*Sin(PI*t),Shin-.51f+p.w+.014f*Sin(Tau*u),p.x);
        },shadow,null,true);
        for(int j=0;j<4;j++)
        {
            float t=.369f+j*.062f;
            Vector3 Eyelet(float side,float f)=>Shoe(.25f+side*.105f,f)+Vector3.up*.001f;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var stud=Eyelet(sign,t);
                shoe.Ball(stud,new(.0056f,.0039f,.0064f),trim,8);
                shoe.Curve(stud,Shoe(.25f,t+.03f)+Vector3.up*.025f,Eyelet(-sign,t+.062f),.0027f,.0027f,leather);
            }
        }
        shoe.Ball(new(0,Shin-.497f,-.027f),new(.054f,.022f,.062f),shadow,16);
        for(int j=0;j<3;j++)
        {
            float a=.255f+.307f*j;
            var p=Shape.Profile(shin,a);
            boot.Band(plate,32,0,(p.x-.012f,p.y+.006f,p.z+.007f,p.w),(p.x+.01f,p.y+.006f,p.z+.007f,p.w));
            Piping(boot,new(p.x+.009f,p.y+.006f,p.z+.007f,p.w),.0028f,trim);
            boot.Ball(Radial(p,s>0?.45f:PI-.45f,.008f),new(.01f,.015f,.018f),pewter,10);
        }
        shoe.Seam(u=>Shoe(.5f*u,.669f)+Vector3.up*.002f,22,.003f,trim);
        shoe.Ball(new(0,-.014f,-.005f),new(.047f,.056f,.053f),leather,18);
        boots[i]=boot.Mount(legs[i],Vector3.down*Thigh,material,"Riding boot");
        shoes[i]=shoe.Mount(boots[i],Vector3.down*Shin,material,"Foot");
    }

    internal Wizard()
    {
        root=new GameObject("Aurel • human sorcerer").transform;
        material.SetTexture("_Weave",Resources.Load<Texture2D>("Library/quatrefoil_jacquard_fabric"));
        material.SetTexture("_Hide",Resources.Load<Texture2D>("Library/brown_leather"));
        foreach(var map in new[]{"nor_gl","arm"})
        {
            material.SetTexture("_Silk_"+map,Resources.Load<Texture2D>("Library/quatrefoil_jacquard_fabric_"+map+"_1k"));
            material.SetTexture("_Calf_"+map,Resources.Load<Texture2D>("Library/brown_leather_"+map+"_1k"));
        }
        var coat=new Shape();
        Doublet(coat);
        torso=coat.Mount(root,Vector3.up*.975f,material,"Doublet");
        head=new GameObject("Head").transform;
        head.SetParent(torso,false);
        head.localPosition=new Vector3(0,.567f,.029f);
        var portrait=Resources.Load<Shader>("Portrait");
        void Surface(string name,string texture,int part)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(head,false);
            obj.AddComponent<MeshFilter>().sharedMesh=Resources.Load<Mesh>("Library/"+name);
            var surface=new Material(portrait);
            surface.SetTexture("_Portrait",Resources.Load<Texture2D>("Library/"+texture));
            surface.SetFloat("_Part",part);
            obj.AddComponent<MeshRenderer>().sharedMaterial=surface;
        }
        Surface("Human","Complexion",0);
        Surface("Eyes","BrownEyes",1);
        Surface("Brows","BrowHair",3);
        WizardArt.Hair(head,hair);
        for(int i=0;i<2;i++)
        {
            Arms(i,i*2-1);
            Legs(i,i*2-1);
        }
        BindCoat();
        focus=WizardArt.Staff(elbows[1],material);
        viewGlove=Object.Instantiate(elbows[1]);
        viewStaff=viewGlove.GetChild(0);
        viewPalm=Object.Instantiate(elbows[0]);
        foreach(var arm in new[]{viewGlove,viewPalm})
        {
            foreach(var renderer in arm.GetComponentsInChildren<MeshRenderer>())
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            arm.gameObject.SetActive(false);
        }
    }

    public void Pose(Vector3 at,float yaw,float charge,float elapsed,bool visible,int spell,float pitch,Transform eye=null)
    {
        root.gameObject.SetActive(visible);
        bool first=eye!=null && !visible;
        viewGlove.gameObject.SetActive(first);
        if(!first)viewPalm.gameObject.SetActive(false);
        if(!visible && !first)return;
        float pace=gait.pace,step=gait.Swing,breath=Sin(Time.time*2.57f);
        // Sweep in, turn the wrist up and brace. On release the shoulder leads
        // the wrist, then the head and the coat settle on separate beats.
        bool storm=spell==3, frost=spell==2, halo=spell==1;
        float t=elapsed/(storm?.83f:frost?.68f:1);
        // Hold the brace while the flames converge. The hands finish the
        // forward stroke as the disc begins to move.
        if(halo)t=Max(0,elapsed-Pyre.MergeTime+.105f);
        // Unwind an incomplete gesture on cancellation without firing the thrust.
        gesture=eye==null || elapsed<.16f?charge:Max(charge,gesture-Time.unscaledDeltaTime*6);
        float draw=Max(SmoothStep(0,1,gesture),1-SmoothStep(0,1,t/.115f));
        float wind=Sin(PI*gesture)*(1-draw*.35f);
        float drive=SmoothStep(0,1,t/.105f)*(1-SmoothStep(0,1,(t-.118f)/.35f))*(1-charge);
        float flick=SmoothStep(0,1,t/.084f)*(1-SmoothStep(0,1,(t-.095f)/.25f))*(1-charge);
        float settle=Bell((t-.34f)*9)*(1-charge);
        float rest=(1-pace)*(1-draw)*(1-drive);
        float roll=Sin(Time.unscaledTime*4.2f)*draw;
        float gather=halo?Sin(PI*gesture):0;
        float sustain=halo?draw*(1-drive):0;
        float orbit=Time.unscaledTime*3.9f;
        float carry=pace*(1-draw)*(1-drive);
        float pump=Cos(Tau*(gait.phase-.09f))*carry*(1-2*gait.reverse);
        float sway=Sin(Tau*gait.phase)*carry;
        float sprint=gait.run*carry;
        if(first)
        {
            gait.heightKnown=false;
            if(viewGlove.parent!=eye)viewGlove.SetParent(eye,false);
            float brace=Clamp01(draw+.53f*wind+.47f*drive);
            viewPalm.gameObject.SetActive(brace>.01f);
            if(brace>.01f)
            {
                if(viewPalm.parent!=eye)viewPalm.SetParent(eye,false);
                var palm=new Vector3(-.34f+.114f*brace+.063f*wind-.104f*drive,
                    -.52f+.363f*brace+.011f*roll+.046f*wind,.45f+.083f*draw+.081f*wind);
                palm+=new Vector3(-.074f*gather+.045f*Cos(orbit)*sustain,
                    .103f*gather+.032f*Sin(orbit)*sustain,.066f*sustain);
                // Reach from below the left edge of the view. Keep the elbow
                // offscreen as the palm scoops up and rolls towards the disc.
                viewPalm.localRotation=Quaternion.Euler(-109-25*brace+6*wind+6*sustain,
                    25+16*wind-9*gather,4+roll*6+drive*12+9*gather);
                viewPalm.localPosition=palm-viewPalm.localRotation*(Vector3.down*.318f);
            }
            var grip=new Vector3(.282f+.012f*step-.075f*wind+.033f*draw-.077f*drive,
                -.265f+.01f*Abs(step)+.003f*breath+.059f*draw+.046f*drive-.028f*wind,
                .432f-.043f*draw+.18f*drive);
            grip+=new Vector3(.121f*gather+.034f*sustain,.066f*gather-.023f*roll*sustain,.051f*sustain);
            // The hand absorbs the step while the camera and reticle stay steady.
            grip+=new Vector3(.015f*sway-.026f*sprint-.014f*gait.turn,
                -.013f*carry*Cos(2*Tau*gait.phase)+.015f*pump-.013f*sprint,
                .038f*pump-.046f*sprint+.025f*gait.braking);
            viewGlove.localRotation=Quaternion.Euler(-70-10*draw-21*drive,-19,8+wind*27);
            viewGlove.localPosition=grip-viewGlove.localRotation*viewStaff.localPosition;
            var angle=Quaternion.Euler(-38-(storm?1:-7)*draw+wind*10+flick*26+4*settle+roll,
                -5+2*draw-9*wind-3*drive+step*2,14+draw*60-95*flick);
            angle*=Quaternion.Euler(5*pump+13*sprint+4*gait.braking,3*sway+2*sprint-4*gait.turn,6*pump);
            if(halo)angle*=Quaternion.Euler(15*gather+4*sustain,21*gather+6*sustain,-44*gather);
            viewStaff.localRotation=Quaternion.Inverse(viewGlove.localRotation)*angle;
            return;
        }
        root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        var hips=PlantFeet(draw,drive,eye!=null);
        float twist=draw*23-wind*16-drive*29+rest*9+gait.heading*.38f*(1-draw)-step*(7+5*gait.run);
        torso.localPosition=hips+new Vector3(.013f*rest-.029f*wind,.039f+.004f*breath,.055f*drive);
        float lean=gait.direction.z*(pace*(8+9*gait.run)+4*gait.braking);
        float bank=-gait.direction.x*pace*(7+6*gait.run)-gait.turn*(2+4*pace);
        torso.localRotation=Quaternion.Euler(lean+drive*14-draw*5,twist,draw*-6+drive*5+rest*1.52f+bank+step*3);
        head.localRotation=Quaternion.Euler(Clamp(pitch*.38f,-15,16)+rest*(4+breath*.51f)+draw*5-drive*10-.72f*lean,-twist*.78f+gait.turn*6,draw*4-rest*1.35f-bank*.73f-step*2);
        Drape(settle);
        hair.SetVector("_Sway",new Vector4(-.029f*drive+.018f*settle+.021f*step-.034f*gait.turn-.012f*gait.direction.x*pace,-.043f*pace-.019f*gait.run*pace-.023f*draw+.022f*drive,0,0));
        for(int k=0;k<2;k++)
        {
            float sign=k*2-1;
            float aim=Clamp(pitch,-56,60);
            float lift=k==1?(storm?56:41)*draw+(102-.74f*aim)*drive+22*wind:
                (75-.42f*aim)*draw+31*drive+54*wind;
            // Free arm drives across the chest. The shorter staff-side arc
            // keeps the long shaft outside the path of the leading knee.
            float swing=k==0?pump*(26+14*gait.run):-pump*(15+6*gait.run);
            float elbowDrive=k==0?carry*(24+26*gait.run)-pump*9:0;
            arms[k].localRotation=Quaternion.Euler(4+rest*(sign*7+breath*1.25f)+swing-lean*carry-lift,
                -sign*12-twist*.68f+(k==0?8*carry-8*pump:0),
                sign*(11+draw*(k==1?32:14)+wind*16+rest*breath+drive*(k==1?1:46)+4*carry));
            if(halo)
            {
                float sweep=sign*(gather*23+Sin(orbit+sign)*5*sustain);
                arms[k].localRotation*=Quaternion.Euler(12*gather+4*roll*sustain,sweep*.43f,sweep);
            }
            elbows[k].localRotation=Quaternion.Euler(-21+rest*(sign*4-4)-draw*(k==1?72:19)+drive*15-wind*39-elbowDrive,0,-sign*9);
        }
        // Support the staff upright. Solve the relaxed forearm at its actual
        // length to keep the ferrule just above the feet through a stride.
        float free=Clamp01(draw+drive+wind);
        var elbow=elbows[1];
        float targetHeight=WizardArt.Heel+.055f+.035f*carry+.046f*pump+.036f*sprint;
        float drop=Clamp((at.y+targetHeight-elbow.position.y)/.345f,-.86f,.86f);
        var support=root.rotation*Quaternion.Euler(-90-Asin(drop)*Rad2Deg,15+5*sway,0);
        elbow.rotation=Quaternion.Slerp(support,elbow.rotation,free);
        var idle=Quaternion.Euler(-82+breath*1.4f+15*carry+18*sprint+6*sway,
            22-22*carry+6*pump-7*gait.turn,8+11*sway+6*gait.turn);
        var raised=Quaternion.Euler((storm?-55:frost?-20:-31)+roll*2+pitch*.38f,8+roll*3,spell==1?76:34);
        var poised=Quaternion.Slerp(idle,raised,draw)*Quaternion.Euler(19*wind,29*wind,67*wind);
        if(halo)poised*=Quaternion.Euler(29*gather+3*roll*sustain,26*gather+12*sustain,34*gather);
        var thrust=Quaternion.Euler(pitch+8,storm?-14:-4,-58);
        focus.rotation=root.rotation*Quaternion.Slerp(poised,thrust,flick)*Quaternion.Euler(settle*9,-settle*13,settle*23);
    }
}
