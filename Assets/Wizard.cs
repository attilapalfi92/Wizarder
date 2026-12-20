using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    readonly Transform root,waist,torso,head,focus;
    // The stock chin ends slightly above its joint, the fitted jaw below it.
    readonly Vector3 headRest;
    static readonly Vector3 SkullBase=new(0,.058f,-.043f);
    const float Forearm=.271f;
    internal const float Palm=.074f;
    Material stockFace,stockEyes;
    readonly int collarFrame=Shader.PropertyToID("_CollarFrame");
    float stockBlink;
    internal void InspectLids(float amount)
    {
        if(likeness!=null){likeness.Blink(amount);return;}
        if(stockBlink==amount)return;
        stockFace.SetFloat("_Blink",amount);
        stockEyes.SetFloat("_Blink",amount);
        stockBlink=amount;
    }
    internal bool StaffVisible { get=>focus.gameObject.activeSelf; set=>focus.gameObject.SetActive(value); }
    internal Vector3 PortraitCenter=>head.TransformPoint(0,.12f,0);
    // Measure only after positioning the skull, including the low
    // seated pose. Leave a small overlap so the same stride cannot
    // repeatedly switch the face and hair at a wall or a doorway.
    internal bool PortraitDetail {get;private set;}
    void DressHead(Transform eye,float closed=0)
    {
        float threshold=PortraitDetail?1.52f:1.29f;
        PortraitDetail=eye==null || (eye.position-PortraitCenter).sqrMagnitude<threshold*threshold;
        if(likeness!=null)likeness.Detail(PortraitDetail,head);
        else
        {
            var desired=PortraitDetail?portraitHair:fieldHair;
            if(locks.sharedMesh!=desired)locks.sharedMesh=desired;
        }
        (likeness?.Skin??stockFace).SetMatrix(collarFrame,torso.worldToLocalMatrix);
        InspectLids(Lerp(Likeness.BlinkWeight(PortraitDetail),1,closed));
    }
    readonly MeshFilter locks;
    readonly Mesh fieldHair,portraitHair;
    readonly Material hair;
    readonly Likeness likeness;
    readonly Transform[] arms=new Transform[2], elbows=new Transform[2],legs=new Transform[2],boots=new Transform[2],shoes=new Transform[2];
    readonly Transform[] wrists=new Transform[2];
    Transform knuckles,fingertips,pointer,pointerTip,thumb;
    readonly Material material=new Material(Resources.Load<Shader>("Vestment"));
    static readonly Color silk=new(.014f,.013f,.019f,.045f), velvet=new(.024f,.023f,.028f,.105f),
        plate=new(.051f,.05f,.066f,.58f),gold=new(.56f,.362f,.148f,.68f),
        silver=new(.55f,.52f,.46f,.76f), ivory=new(.88f,.77f,.59f,.11f),
        jewel=new(.076f,.16f,.32f,.86f);
    internal int Cut=-1;
    internal float CutProgress,AttackWeight;
    internal bool JoinedCut;
    internal Vector3 Shaft=>focus.forward;
    public void ResetPose()
    {
        Meditation=0;
        LeaveLotus();
        studyTime=-1;studyReleases=0;
        Cut=-1;CutProgress=AttackWeight=0;JoinedCut=false;
        previousStroke=default;ClearThread();
        winding=lastStrike=-1;counterStroke=counterRelease=interrupted=false;
        Evade=Flinch=0;
        gait=default;bound=default;
        feet[0]=feet[1]=default;
    }
    public int Footfall
    {
        get
        {
            if(Meditation>0 || gait.fall>.1f)return -1;
            if(bound.active)return bound.phase<.82f?-1:bound.lead;
            if(gait.settling)
            {
                if(gait.replant>=.49f || gait.replant<.27f && feet[gait.anchor].stop.lift>.012f)return -1;
                return gait.anchor;
            }
            // A sprint starts with an airborne interval and has another
            // between each pair of contacts. Do not stamp a passing boot.
            if(gait.pace<.15f || Repeat(gait.phase,.5f)>=gait.stance)return -1;
            return gait.phase<.5f?0:1;
        }
    }
    internal Transform FootContact
    {
        get {int k=Footfall;return k<0?null:shoes[k];}
    }
    public float Evade,Flinch;
    public bool Visible=>root.gameObject.activeSelf;
    internal Vector3 Forward=>root.forward;
    public float StaffClearance=>focus.TransformPoint(Vector3.back*WizardArt.Heel).y-root.position.y;
    public Vector3 Hand=>focus.TransformPoint(Vector3.forward*WizardArt.Core);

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
            new(-.046f,.162f,.122f,0),new(.042f,.157f,.119f,0),new(.083f,.153f,.114f,.003f),
            new(.169f,.163f,.124f,.003f),new(.262f,.18f,.128f,.002f),new(.326f,.19f,.132f,.002f),
            new(.393f,.197f,.122f,-.005f),new(.445f,.188f,.104f,-.009f),new(.474f,.131f,.082f,-.004f),new(.494f,.071f,.067f,0)};
        Vector3 Fit(float a,float t,float lift)
        {
            var p=Shape.Profile(cut,t);
            p.x-=.025f*Abs(Cos(a))*Bell((t-.79f)*9);
            // Set the neckline and the raised yoke embroidery inside the
            // fitted lining. Keep the upper back broad across the scapulae.
            float tuck=Smooth((t-.65f)/.26f)*Max(0,Sin(a));
            p.x-=.018f*tuck;
            p.z-=.017f*tuck;
            // Flatten the raised points of the breast embroidery beneath
            // the side folds instead of leaving bright flecks in the silk.
            float overlap=Smooth((t-.53f)/.13f)*Max(0,Sin(a));
            p.y-=.02f*overlap;
            p.z-=.012f*overlap;
            float fold=Fold(a,t,2)*(.0016f+.004f*Bell((t-.25f)*5));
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
                // The yoke ends inside the neck wrap, below its rolled edge.
                coat.Surface(36,22,false,(u,v)=>A(u*1.62f,Lerp(EdgeAt(u),.851f+.144f*u,v),.007f),ivory,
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
                    // Stitch the three cords to the curved doublet. The
                    // loop ends pass through a crimp at each edge.
                    Vector3 Cord(float u,float raise=0)
                    {
                        float a=.021f+u*(.941f+.164f*j);
                        float h=Lerp(start,.605f,u)-.064f*Sin(PI*u);
                        float lapel=face<0?0:1-Smooth((a-Abs(Edge((h-.101f)/.757f))+.02f)/.065f);
                        float lift=.00135f+.0039f*lapel;
                        return A(a,h,lift+raise);
                    }
                    var metal=j==0?gold:pewter;
                    coat.Seam(u=>Cord(u),42,.0023f,metal,7);
                    foreach(float u in new[]{0f,1f})
                    {
                        var centre=Cord(u,.001f);
                        coat.Ball(centre,new(.0061f,.0054f,.0041f),metal,10);
                        coat.Ball(Cord(u,.0042f),new(.0032f,.0021f,.0021f),ink,8);
                    }
                }
                coat.Seam(t=>A(.062f+.52f*Sin(t*PI),.525f+.357f*t,.014f),26,.005f,trim);
                coat.Seam(t=>A(.05f+.389f*Sin(t*PI),.56f+.29f*t,.015f),26,.0027f,pewter);
                if(side==1 && face<0)
                {
                    Vector3 jewelAt=A(0,.682f,.022f);
                    coat.Ball(jewelAt,new(.034f,.047f,.017f),gold,18);
                    coat.Ball(jewelAt+Vector3.forward*face*.009f,new(.027f,.036f,.014f),plate,18);
                    coat.Ball(jewelAt+Vector3.forward*face*.014f,new(.019f,.029f,.014f),jewel,16);
                }
            }
        }
        Meridian(coat,(x,y,d)=>Fit(-PI*.5f+.47f*x,.317f+.201f*y,.014f+d),.0031f);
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
        coat.Band(leather,48,.003f,(-.011f,.173f,.133f,0),(.009f,.17f,.129f,0),(.046f,.164f,.126f,0));
        for(int i=0;i<2;i++)Piping(coat,new(.043f-.05f*i,.165f+.009f*i,.128f+.005f*i,0),.0032f,pewter);
        coat.Seam(u=>new(.046f*Cos(Tau*u),.017f+.032f*Sin(Tau*u),.137f),36,.0064f,gold,8);
        coat.Spindle(new(0,.016f,.14f),new(.05f,.016f,.14f),.004f,.003f,trim);
        for(int j=0;j<18;j++)coat.Ball(Radial(new(.019f,.171f,.132f,0),j*Tau/18),Vector3.one*.005f,pewter,9);
    }
    static void CoatTails(Shape cloth)
    {
        Vector4[] cut={new(-.295f,.211f,.162f,0),new(-.24f,.207f,.157f,0),new(-.17f,.199f,.15f,0),
            new(-.072f,.182f,.143f,0),new(.008f,.164f,.126f,0),new(.033f,.157f,.117f,0)};
        Vector3 Panel(float a,float t,float lift)
        {
            var p=Shape.Profile(cut,t);
            float edge=(1-t)*(1-t);
            p.x+=edge*(.071f*Abs(Cos(a))+.035f*Sin(a)+.008f*Sin(7*a));
            // Allow for the bulk of the thigh beneath each front dart.
            // Keep the back in its existing position under the long train.
            float front=Smooth(InverseLerp(-.22f,.64f,Sin(a)));
            p.y+=.011f*front*Smooth(1-t);
            p.w+=.018f*front*Smooth(1-t)-.026f*edge*(1-front);
            float fold=.004f*Sin(8*a+2*t)+.002f*Cos(19*a+t)+.007f*Sin(4*a+1.4f*t);
            return Radial(p,a,lift+fold*(1-t));
        }
        Train(cloth);
        // A real vent lets each front panel ride its own knee. Leave some
        // overlap above the slit so there is no opening through the waist.
        foreach(int side in new[]{-1,1})
        {
            float Vent(float t)=>.014f+.061f*(1-t)*(1-t);
            Vector3 Skirt(float u,float t)=>Panel(PI*.5f+side*Lerp(Vent(t),PI,u),t,0);
            cloth.Surface(48,38,false,Skirt,silk,flip:side<0);
            cloth.Seam(u=>Skirt(u,.018f),44,.003f,pewter);
            Vector3 Tail(float u,float t,float lift)
            {
                var p=Panel(PI*.5f+side*(Vent(t)+.018f+u*.424f),t,lift);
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
        Vector4[] cut={new(-.321f,.043f,.044f,0),new(-.282f,.048f,.048f,-.004f),
            new(-.247f,.047f,.053f,0),new(-.191f,.055f,.061f,.006f),new(-.149f,.059f,.067f,.006f),
            new(-.083f,.062f,.066f,0),new(-.035f,.067f,.08f,-.003f),new(.008f,.056f,.064f,-.005f),new(.041f,.029f,.043f,-.004f)};
        Vector3 Brocade(float u,float t,float bias=0)=>Radial(Shape.Profile(cut,t),Tau*u,.005f*Fold(u*Tau,t,s)+bias);
        sleeve.Surface(38,53,true,(u,t)=>Brocade(u,t),silk,
            (u,t)=>.79f+.19f*Fold(u*Tau,t,s));
        Vector3 Mantle(float u,float t,float extra=0)
        {
            float a=Tau*u, outer=s*Cos(a);
            float b=t*1.57f;
            // A low cap tucks in under the scarf and rolls over the deltoid.
            return new((.082f+extra)*Cos(a)*Cos(b)-s*.034f*t,
              -.025f+.098f*Sin(b)-.021f*outer*(1-t),(.099f+extra)*Sin(a)*Cos(b)-.006f);
        }
        sleeve.Surface(52,26,true,(u,t)=>Mantle(u,t),ivory,(u,t)=>.57f+t*.46f);
        // Burnished ribs continue the embroidery towards a central boss.
        // They are laid on the dome in shoulder space, so even a high cast
        // keeps the fastenings seated against the ivory.
        for(int j=0;j<13;j++)
        {
            float centre=(j+.5f)/13;
            sleeve.Seam(t=>Mantle(centre+.01f*Sin(t*PI),.26f+.565f*t,.0008f),12,.00122f,pewter,6);
            sleeve.Ball(Mantle(centre,.256f,.0017f),Vector3.one*.0033f,gold,7);
        }
        sleeve.Seam(u=>Mantle(u,.826f,.0014f),36,.00235f,trim,7);
        sleeve.Ball(Mantle(0,1),new(.019f,.0072f,.023f),gold,15);
        sleeve.Ball(Mantle(0,1)+Vector3.up*.004f,new(.013f,.006f,.017f),plate,14);
        for(int k=0;k<3;k++)
            sleeve.Seam(u=>Mantle(u,k*.065f,.002f),46,k==0?.0051f:.0026f,k==1?pewter:trim);
        for(int j=0;j<13;j++)
            sleeve.Seam(u=>Mantle((j+u)/13,.14f+.123f*Sin(u*PI),.001f),11,.0019f,trim);
        // Lamellar borders below the domed shoulder, each with a rolled lip.
        for(int j=0;j<3;j++)
        {
            float depth=j*.022f;
            Vector3 Lamella(float u,float t)
            {
                float a=Tau*u;
                var p=Mantle(u,.035f*(1-t),.004f-.005f*j+.004f*Sin(t*PI));
                p.y-=depth+t*(.027f+.01f*Cos(a*4));
                return p;
            }
            sleeve.Surface(40,7,true,Lamella,j==0?gold:j==1?ink:plate,(u,t)=>.45f+.55f*t);
            sleeve.Seam(u=>Lamella(u,1),47,.003f,j==0?trim:sun);
        }
        // The binding conforms to the folds even with both arms raised.
        sleeve.Surface(48,5,true,(u,t)=>Brocade(u,.45f+.055f*t,.0017f),plate,
            (u,t)=>.6f+.29f*Sin(t*PI));
        for(int j=0;j<2;j++)
            sleeve.Seam(u=>Brocade(u,.45f+.055f*j,.0021f),56,.00185f,j==0?trim:pewter,6);
        for(int j=0;j<16;j++)sleeve.Ball(Brocade(j/16f,.477f,.0021f),
            new(.003f,.0041f,.003f),j%4==0?trim:pewter,7);
        sleeve.Ball(new(0,-.303f,0),new(.047f,.048f,.051f),silk,18);
        arms[i]=sleeve.Mount(torso,new(s*.196f,.42f,-.003f),material,"Mantle");

        var glove=new Shape();
        Vector4[] cuff={new(-.252f,.058f,.061f,.003f),new(-.209f,.052f,.054f,0),new(-.155f,.044f,.047f,0),
            new(-.099f,.053f,.057f,.002f),new(-.052f,.054f,.055f,0),new(.011f,.046f,.052f,0),new(.035f,.039f,.043f,0)};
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
        BindGlove(glove.Bake("Glove"),i);
    }
    void Legs(int i,int s)
    {
        var pants=new Shape();
        Vector4[] thigh={new(-Thigh-.033f,.049f,.056f,0),new(-Thigh,.059f,.069f,.007f),
            new(-.376f,.064f,.074f,.006f),new(-.292f,.074f,.086f,.006f),new(-.189f,.084f,.105f,.006f),
            new(-.099f,.092f,.115f,-.009f),new(-.036f,.092f,.119f,-.019f),new(.02f,.089f,.112f,0)};
        Vector3 Breeches(float u,float t)
        {
            float a=Tau*u;
            float r=Fold(a,t,1.2f*s)*(.0023f+.0048f*Bell((t-.28f)*6));
            var point=Radial(Shape.Profile(thigh,t),a,r);
            point.x+=s*.012f*Sin(PI*t);
            return point;
        }
        pants.Surface(44,56,true,Breeches,velvet,(u,t)=>.84f+.18f*Fold(Tau*u,t,1.2f*s));
        pants.Seam(t=>Breeches(i*.5f,t),45,.003f,pewter);
        pants.Seam(u=>Breeches(u,.372f+.063f*Sin(Tau*u*3)),45,.0032f,trim);
        pants.Ball(new(0,-Thigh,.004f),new(.059f,.067f,.067f),velvet,20);
        legs[i]=pants.Mount(root,new(.088f*s,HipRest,0),material,"Breeches");
        var boot=new Shape();
        Vector4[] shin={new(-Shin-.03f,.04f,.05f,-.007f),new(-Shin,.041f,.051f,-.002f),
            new(-.368f,.038f,.054f,.003f),new(-.287f,.045f,.06f,0),new(-.202f,.058f,.072f,-.009f),
            new(-.146f,.063f,.076f,-.014f),new(-.086f,.061f,.068f,-.007f),new(-.051f,.066f,.069f,0),new(.009f,.062f,.071f,.004f)};
        boot.Surface(40,54,true,(u,t)=>Radial(Shape.Profile(shin,t),Tau*u,.0036f*Fold(Tau*u,t,s)),leather,
            (u,t)=>.81f+.19f*Fold(Tau*u,t,s));
        var shoe=new Shape();
        // Last, instep and heel rise independently along the length of the foot.
        Vector4[] last={new(-.078f,.0002f,.002f,.035f),new(-.062f,.041f,.095f,.023f),
            new(-.022f,.049f,.126f,.023f),new(.034f,.047f,.136f,.023f),
            new(.081f,.05f,.092f,.014f),new(.132f,.055f,.065f,.008f),new(.173f,.047f,.051f,.009f),
            new(.204f,.027f,.039f,.016f),new(.213f,.00025f,.001f,.024f)};
        Vector3 Shoe(float u,float t)
        {
            var p=Shape.Profile(last,t);
            float a=Tau*u;
            return new(p.y*Cos(a)+s*.006f*Sin(PI*t),-Sole+.002f+p.w+p.z*Pow(Max(.001f,.5f+.5f*Sin(a)),1.49f),p.x);
        }
        shoe.Surface(38,43,true,Shoe,leather,(u,t)=>.75f+.21f*Sin(u*Tau),true);
        shoe.Surface(12,42,true,(u,t)=>{
            var p=Shape.Profile(last,t);
            return new((p.y+.004f)*Cos(Tau*u)+s*.006f*Sin(PI*t),-Sole+.006f+p.w+.014f*Sin(Tau*u),p.x);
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
        shoe.Ball(new(0,-Sole+.02f,-.024f),new(.049f,.02f,.057f),shadow,16);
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
        waist=new GameObject("Sash").transform;
        waist.SetParent(root,false);
        torso=new GameObject("Rib cage").transform;
        torso.SetParent(root,false);
        waist.localPosition=torso.localPosition=Vector3.up*(HipRest+.039f);
        head=new GameObject("Head").transform;
        head.SetParent(torso,false);
        head.localPosition=headRest=new(0,.544f,.043f);
        likeness=Likeness.Mount(head);
        if(likeness==null)
        {
            head.localPosition=headRest=new(0,.52f,.041f);
            hair=new Material(Resources.Load<Shader>("Raven"));
            locks=DefaultHead(head,material,out fieldHair,out portraitHair,hair);
        }
        else hair=likeness.Hair;
        for(int i=0;i<2;i++)
        {
            Arms(i,i*2-1);
            Legs(i,i*2-1);
        }
        BindCoat();
        focus=WizardArt.Staff(wrists[1],material);
    }

    MeshFilter DefaultHead(Transform head,Material material,out Mesh fieldHair,out Mesh portraitHair,Material hair)
    {
        var portrait=Resources.Load<Shader>("Portrait");
        Mesh face=null;
        void Surface(string name,string texture,int part)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(head,false);
            var mesh=Resources.Load<Mesh>("Library/"+name);
            var surface=new Material(portrait);
            surface.SetTexture("_Portrait",Resources.Load<Texture2D>("Library/"+texture));
            surface.SetFloat("_Part",part);
            if(part==0)
            {
                stockFace=surface;
                face=Likeness.BindHead(obj,mesh,surface).sharedMesh;
            }
            else
            {
                if(part==1)stockEyes=surface;
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=surface;
            }
        }
        Surface("Human","Complexion",0);
        Surface("Eyes","BrownEyes",1);
        Surface("Brows","BrowHair",3);
        var raven=new GameObject("Raven hair and beard");
        raven.transform.SetParent(head,false);
        var locks=raven.AddComponent<MeshFilter>();
        locks.sharedMesh=fieldHair=WizardArt.Hair(face,false);
        portraitHair=WizardArt.Hair(face,true);
        var strands=raven.AddComponent<MeshRenderer>();
        strands.sharedMaterial=hair;
        strands.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Diadem(head,material);
        return locks;
    }

    public void Pose(Vector3 at,float yaw,float charge,float elapsed,bool visible,int spell,float pitch,Transform eye=null,int released=-1)
    {
        if(lotusActive)
        {
            if(Meditation<=0)LeaveLotus();
            else focus.localPosition=Vector3.down*Palm;
        }
        root.gameObject.SetActive(visible);
        if(!visible && eye==null){ClearThread();return;}
        float pace=gait.pace,step=gait.Swing,breath=Sin(Time.time*2.57f);
        var cue=Conduct(spell,released,charge,elapsed,pitch,eye!=null || studyTime>=0);
        float attack=Cut<0?0:AttackWeight;
        float cutSweep=Vesper.Sweep(CutProgress);
        float strike=Sin(PI*cutSweep);
        float lead=(Cut==1 || Cut==3)?-1:1;
        float cast=cue.weight;
        float draw=cast*(1-cue.accent),drive=cast*cue.accent+attack*.68f;
        float settle=cue.settle;
        float rest=(1-pace)*(1-cast)*(1-attack);
        float duck=bound.weight*(1-cast)*(1-attack);
        float carry=pace*(1-cast)*(1-attack)*(1-duck);
        float pump=Cos(Tau*(gait.phase-.014f))*carry*(1-2*gait.reverse);
        float sway=Sin(Tau*gait.phase)*carry;
        float sprint=gait.run*carry;
        root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        float motionStep=gait.dt;
        var hips=PlantFeet(cue,attack,eye!=null);
        // The supporting hip rises. The shoulder above it swings back a
        // little later, while the neck compensates to keep the gaze steady.
        float swing=Cos(Tau*(gait.phase-.012f))*pace*(1-2*gait.reverse)*(1-duck);
        float recoil=Cos(2*Tau*(gait.phase-.5f*gait.stance-.021f))*pace;
        float twist=cue.chest.y*cast+rest*8+gait.heading*.4f*(1-cast)
            -swing*(7+4*gait.run)*(1-.67f*cast)-gait.turn*4;
        twist=Lerp(twist,lead*(38-79*Smooth((CutProgress-.13f)/.5f)),attack);
        float dashSide=bound.local.x,dashFront=bound.local.z;
        twist=Lerp(twist,dashSide*32+(bound.lead*2-1)*(7-24*bound.Air),duck);
        torso.localPosition=hips+new Vector3(.009f*rest-.012f*draw,
            .039f+.004f*breath+.007f*recoil,.032f*drive);
        float lean=-11*Flinch+gait.direction.z*(pace*(7+7*gait.run)+5*gait.braking+1.2f*recoil);
        float bank=-gait.direction.x*pace*(6+5*gait.run)-gait.turn*(2+4*pace);
        lean=Lerp(lean,14+dashFront*(14+9*bound.Air)+7*Bell((bound.phase-.875f)*8),duck);
        bank=Lerp(bank,-dashSide*(18+12*bound.Air),duck);
        float rock=Sin(Tau*(gait.phase+.065f))*pace*(2.6f-1.1f*gait.run);
        float bend=lean*(1-.54f*cast)+cue.chest.x*cast+(4+(Cut==3?13:7)*strike)*attack;
        float tilt=bank*(1-.47f*cast)+cue.chest.z*cast+rest*1.52f+rock
            +attack*(3.4f-5*lead*(1-2*cutSweep));
        torso.localRotation=Quaternion.Euler(bend,twist,tilt);
        waist.localPosition=hips+Vector3.up*.039f;
        waist.localRotation=Quaternion.Slerp(Quaternion.Euler(0,gait.heading+step*8,0),torso.localRotation,.23f);
        float gaze=spell==Grimoire.Meteor?-7*draw:0;
        head.localRotation=Quaternion.Euler(Clamp(pitch*.38f,-15,16)+rest*(3+breath*.51f)+gaze-.78f*bend,
            -twist*.82f+gait.turn*7,-.78f*tilt);
        // Rotate around the atlas, between the ears, with the base of the
        // neck still attached to the collar. The chin traces a short arc.
        head.localPosition=headRest+SkullBase-head.localRotation*SkullBase;
        Drape(settle);
        if(hair)
        {
            float cross=-.029f*drive+.018f*settle+.021f*step-.035f*gait.sweep-.018f*dashSide*Evade;
            float wind=-(.043f+.019f*gait.run)*pace*gait.direction.z-.023f*draw+.022f*drive;
            hair.SetVector("_Sway",new Vector4(cross,wind,0,0));
        }
        for(int k=0;k<2;k++)
        {
            float sign=k*2-1;
            float lift=(k==1?65:23)*attack;
            // The shoulder blade lifts with an overhead cue and glides
            // around the ribs on an outstretched downbeat. Keep the plate
            // rooted in the yoke as the elbow reaches its extension limit.
            var target=k==0?cue.left:cue.right;
            float rise=cast*Smooth((target.y-.055f)/.39f);
            float reach=cast*Smooth((target.z-.29f)/.31f);
            arms[k].localPosition=new Vector3(sign*(.196f-.005f*rise),
                .42f+.018f*rise+.0017f*breath,.017f*reach-.003f+.006f*pump*sign);
            // Free arm drives across the chest. The shorter staff-side arc
            // keeps the long shaft outside the path of the leading knee.
            float arc=k==0?pump*(23+14*gait.run)+carry*(10+11*gait.run):-pump*(11+5*gait.run)+carry*3;
            float elbowDrive=k==0?carry*(29+24*gait.run)-pump*9+sway*6:0;
            arms[k].localRotation=Quaternion.Euler(4+rest*(sign*6+breath*1.25f)+arc-lean*carry-lift,
                -sign*11-twist*.6f+(k==0?6*carry-7*pump:0),
                sign*(9+rest*breath+(k==1?1:29)*attack+3*carry+Evade*13));
            elbows[k].localRotation=Quaternion.Euler(-19+rest*4+attack*8-elbowDrive,0,-sign*7);
            if(duck>0)
            {
                // The free hand reaches across the line of travel. Carry the
                // staff low and clear of the outside leg on lateral bounds.
                float driveArm=sign*(bound.lead*2-1)*(1-2*bound.Air)*dashFront;
                float open=k==1?31*bound.Air:0;
                var upper=Quaternion.Euler(-lean*.57f+driveArm*37+dashSide*sign*17,
                    -sign*18-twist*.51f+open,sign*(24+11*bound.Air));
                arms[k].localRotation=Quaternion.Slerp(arms[k].localRotation,upper,duck);
                elbows[k].localRotation=Quaternion.Slerp(elbows[k].localRotation,
                    Quaternion.Euler(k==0?-60-19*bound.Air:-69,0,-sign*9),duck);
            }
        }
        // Support the staff upright. Solve the relaxed forearm at its actual
        // length to keep the ferrule just above the feet through a stride.
        var elbow=elbows[1];
        float targetHeight=WizardArt.Heel+.032f+.046f*carry+.046f*pump+.043f*sprint+.012f*sway;
        float drop=Clamp((at.y+targetHeight-elbow.position.y)/(Forearm+Palm),-.86f,.86f);
        var support=root.rotation*Quaternion.Euler(-90-Asin(drop)*Rad2Deg,11+5*sway,0);
        elbow.rotation=Quaternion.Slerp(support,elbow.rotation,Max(attack,duck));
        if(cast>0)
        {
            var elevation=Quaternion.Euler(Clamp(pitch,-48,51)*(.16f+.38f*cue.accent),0,0);
            Reach(0,elevation*cue.left,cast);
            Reach(1,elevation*cue.right,cast);
        }
        var idle=Quaternion.Euler(-84+breath*1.4f+9*carry+11*sprint+5*sway,
            17-18*carry+7*pump-7*gait.turn,8+11*sway+6*gait.turn);
        // Lead the sidestep with the crystal. Swinging it the opposite way
        // drives the heel through the chest on a backward diagonal bound.
        idle=Quaternion.Slerp(idle,Quaternion.Euler(-34+15*bound.Air,5+27*dashSide,14*bound.Air),duck);
        // Guide the heel around the right side of the rib cage as the
        // shoulder returns from a downbeat, especially when aiming low.
        float wrap=(7+18*Clamp01(pitch/55))*Sin(PI*cast)*cue.accent;
        focus.rotation=root.rotation*Quaternion.Euler(0,-wrap,0)*
            Quaternion.Slerp(idle,Quaternion.Euler(cue.shaft),cast);
        if(Cut>=0)
        {
            // Turn the ribs first. The planted side counterbalances the moving
            // hand, which leads the staff through a different plane on each cut.
            float bankAngle=Vesper.Bank(Cut);
            if(JoinedCut)bankAngle=Lerp(Vesper.Bank((Cut+3)%4),bankAngle,Smooth(CutProgress/.22f));
            var frame=root.rotation*Quaternion.Euler(Clamp(pitch,-33,42),0,bankAngle);
            float start=JoinedCut?Lerp(72,76,Smooth(CutProgress/.19f)):76;
            var direction=frame*Quaternion.Euler(0,lead*Lerp(start,-72,cutSweep),0);
            // Sweep the arm in the same plane as the edge, with the grip
            // outside the shoulder. A level arm beneath an angled cut lets
            // the long ferrule pass straight through the ribs on the return.
            float arc=21+lead*69*(1-2*cutSweep);
            var armTarget=frame*Quaternion.Euler(-55-26*strike,arc,13);
            arms[1].rotation=Quaternion.Slerp(arms[1].rotation,armTarget,attack);
            elbow.localRotation=Quaternion.Slerp(elbow.localRotation,Quaternion.Euler(-39+25*strike,0,-8),attack);
            arms[0].localRotation*=Quaternion.Euler(-17*attack,lead*(41-82*cutSweep)*attack,-24*attack);
            elbows[0].localRotation=Quaternion.Slerp(elbows[0].localRotation,
                Quaternion.Euler(-62+29*strike,-11,-.16f*bankAngle),attack);
            focus.rotation=Quaternion.Slerp(focus.rotation,direction,attack);
        }
        HoldStaff(elbow,cast);
        // As the outside shoulder drops through a sidestep, flatten the
        // staff slightly around the grip before the ferrule can dig in.
        var shaft=focus.forward;
        float limit=Clamp((focus.position.y-at.y-.029f)/WizardArt.Heel,0,1);
        if(shaft.y>limit)
        {
            var flat=Vector3.ProjectOnPlane(shaft,Vector3.up);
            if(flat.sqrMagnitude<.0001f)flat=root.forward;
            var safe=flat.normalized*Sqrt(1-limit*limit)+Vector3.up*limit;
            focus.rotation=Quaternion.FromToRotation(shaft,safe)*focus.rotation;
        }
        float close=Clamp01(.31f*rest+.57f*carry+.37f*sprint+.076f*pump+.21f*Evade+attack*(.74f-.39f*strike));
        wrists[0].localRotation=Quaternion.Slerp(Quaternion.Euler(5*sway,7*pump,-17*drive+7*rest),
            Quaternion.Euler(cue.hand),cast);
        close=Lerp(close,cue.curl,cast);
        float point=cue.point*cast;
        knuckles.localRotation=Quaternion.Euler(0,0,46*close);
        fingertips.localRotation=Quaternion.Euler(0,0,29*close);
        pointer.localRotation=Quaternion.Euler(-5*point,0,Lerp(46*close,-9,point));
        pointerTip.localRotation=Quaternion.Euler(0,0,Lerp(29*close,-3,point));
        thumb.localRotation=Quaternion.Euler(19*close-7*point,-21*close,9*close);
        if(Meditation>0)
        {
            Lotus(eye!=null);
            DressHead(eye,Smooth((Clamp01(Meditation)-.43f)/.40f));
            ClearThread();
            return;
        }
        DressHead(eye);
        Trace(cue,motionStep,visible?eye:null);
    }
}
