using UnityEngine;
using static UnityEngine.Mathf;

// The shared catalogue stores only definitions and pigment values. The
// hunt owns each species' prefabs, meshes and materials.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static partial class CreatureArt
{
    internal enum Species
    {
        Hart, Weaver, Drake, Colossus, Tusk, Scourge, Mourner, Maw, Augur, Witness,
        Pilgrim, Husk, Mire, Forester, Jackal, Ram, Warden
    }
    internal const int CommonSpecies=(int)Species.Maw;
    internal sealed class Definition
    {
        public readonly string Title,Surface;
        public readonly int Health;
        public readonly float Pace,Size,Height,Radius;
        public Definition(string title,int hp,float pace,float size,float height,float radius,string surface)
        {Title=title; Health=hp; Pace=pace; Size=size; Height=height; Radius=radius; Surface=surface;}
    }
    internal static readonly Definition[] Catalog={
        new("Palehart",95,1.64f,1.05f,1.3f,.61f,"brown_leather"),
        new("Crypt weaver",56,2.24f,1.04f,.87f,.52f,"mud_cracked_dry_03"),
        new("Bell drake",72,2.55f,.92f,1.25f,.58f,"brown_leather"),
        new("Cairn keeper",215,.66f,1.51f,2.36f,.72f,"lichen_rock"),
        new("Briar tusk",132,1.32f,1.24f,1.24f,.64f,"mud_cracked_dry_03"),
        new("Iron scourge",108,1.49f,1.19f,.93f,.58f,"rusty_painted_metal"),
        new("Veiled mourner",88,1.17f,1,1.95f,.41f,"quatrefoil_jacquard_fabric"),
        new("Sluice Maw",149,1.23f,1,1.32f,.69f,"brown_leather"),
        new("Salt Augur",113,1.41f,1,1.85f,.78f,"mossy_sandstone"),
        new("The Witness",164,.82f,1,2.79f,.34f,"mud_cracked_dry_03"),
        new("Bone pilgrim",59,1.38f,1,1.69f,.31f,"mossy_sandstone"),
        new("Gallows husk",82,1.06f,1.03f,1.61f,.34f,"brown_leather"),
        new("Fen bellower",114,1.27f,1.12f,1.38f,.62f,"lichen_rock"),
        new("Ashwood walker",134,1.55f,1.12f,2.41f,.43f,"lichen_rock"),
        new("Glass jackal",95,2.61f,1.16f,1.04f,.47f,"mossy_sandstone"),
        new("Rime ibex",149,1.72f,1.27f,1.51f,.57f,"brown_leather"),
        new("Keeper of the Lens",224,1.46f,1.42f,2.78f,.61f,"rusty_painted_metal")
    };
    static readonly Color bone=new(.55f,.426f,.273f,.28f),claw=new(.069f,.04f,.028f,.61f),
        fur=new(.119f,.059f,.038f,.21f),ash=new(.12f,.139f,.156f,.54f),
        coal=new(.018f,.014f,.022f,.35f),
        iron=new(.21f,.119f,.057f,.85f);
    // A long skull under shrunken skin. The hooked premaxilla overlaps
    // the lower jaw, leaving the soft black palate visible from below.
    static int Dragon(Shape face,Shape body,Color hide)
    {
        var scale=new Color(.061f,.052f,.047f,.51f);
        var bronze=new Color(.158f,.101f,.05f,.74f);
        var beak=new Color(.23f,.192f,.138f,.44f);
        Carve(face,hide,1.26f,new(-.31f,.055f,.081f,.012f),new(-.123f,.214f,.226f,.022f),
            new(.021f,.221f,.193f,.024f),new(.18f,.175f,.122f,-.007f),
            new(.32f,.112f,.093f,-.037f),new(.481f,.101f,.072f,-.067f),
            new(.582f,.068f,.081f,-.09f),new(.638f,.009f,.031f,-.13f));
        Carve(face,vein,.64f,new(.04f,.096f,.068f,-.111f),new(.172f,.158f,.062f,-.125f),
            new(.351f,.085f,.063f,-.173f),new(.511f,.049f,.042f,-.232f),new(.568f,.008f,.011f,-.25f));
        Carve(face,scale,.96f,new(-.08f,.066f,.032f,-.119f),new(.09f,.164f,.089f,-.154f),
            new(.28f,.128f,.042f,-.224f),new(.474f,.073f,.031f,-.283f),new(.591f,.019f,.028f,-.307f));
        Tendon(face,beak,24,12,1.06f,new(0,-.016f,.467f,.031f),new(-.004f,-.052f,.556f,.072f),
            new(.014f,-.092f,.628f,.052f),new(.005f,-.164f,.656f,.026f),new(-.012f,-.225f,.626f,.001f));
        for(int s=-1;s<=1;s+=2)
        {
            Orbit(face,s,.153f,.147f,true);
            Tendon(face,Dye(skull,.55f),29,11,1.27f,new(.064f*s,-.02f,.519f,.009f),
                new(.09f*s,.03f,.339f,.033f),new(.148f*s,.096f,.143f,.036f),
                new(.123f*s,.187f,-.089f,.081f),new(.168f*s,.206f,-.241f,.061f),
                new(.224f*s,.347f,-.57f,.028f),new(.205f*s,.411f,-.61f-.13f*s,.001f));
            face.Ball(new(.084f*s,-.052f,.503f),new(.018f,.017f,.053f),hollow,12,Quaternion.Euler(21,-16*s,0));
            for(int j=0;j<5;j++)
            {
                float k=j*.026f;
                Tendon(face,j==0?beak:Dye(scale,.63f+Grain(j)),14,7,1.18f,
                    new(.089f*s,-.081f-k*.39f,.397f,.013f),new(.163f*s,-.013f-k,.205f,.023f),
                    new(.217f*s,.012f-k,.027f,.042f),new((.241f+.043f*Grain(j+s))*s,.046f-k*2,-.21f,.014f),
                    new(.319f*s,.123f-2.9f*k,-.42f+.11f*Grain(j),.002f));
            }
            for(int j=0;j<14;j++)
            {
                float t=(j+.39f*Grain(17*j+s))/14;
                float n=Grain(37*j+s);
                float z=.147f+.459f*t;
                float x=s*(.169f-.107f*t);
                float y=-.077f-.079f*t;
                float l=.023f+.052f*n+(j%7==0?.05f:0);
                face.Curve(new(x,y,z),new(x*1.074f,y-.044f,z+.028f),new(.91f*x,y-l,z-.005f),.011f+n*.009f,.0008f,Dye(skull,.51f+.34f*n),6,5);
                face.Curve(new(x*.88f,-.17f-.133f*t,z),new(x*.99f,-.14f-.119f*t,z),
                    new(x*.93f,-.151f-.117f*t+l*.54f,z-.029f),.013f,.0006f,Dye(bone,.67f),5,5);
            }
            for(int j=0;j<15;j++)
            {
                float t=j/15f;
                var a=new Vector3(s*(.153f-.046f*t),-.065f,.161f+.153f*t);
                face.Curve(a,a+new Vector3(.013f*s,-.112f,.009f),a+new Vector3(-.017f*s,-.159f*t-.103f,.021f),
                    .006f,.001f,j%3==0?gristle:vein,6,4);
            }
            for(int j=0;j<122;j+=face.Reduced?4:1)
            {
                float t=Grain(j*s+55), n=Grain(11*j);
                Vector3 p=new((.009f+.153f*n)*s,.151f-.033f*n,.067f-.311f*t);
                Lock(face,p,new(.095f*s,.039f+.108f*t-.149f*n,-.326f*t-.166f),
                    new(.024f*s,.041f,.02f),.007f+.009f*t,Dye(ash,.38f+n*.54f),j*s+457);
            }
        }
        // Cast bronze, flared at the lip and blackened in the throat.
        int bellStart=face.VertexCount;
        face.Surface(25,19,true,(u,t)=>{
            float r=.042f+.074f*t*t*t+.018f*Gauss(27*(t-.9f));
            return new(r*Cos(u*Tau),-.259f-.327f*t,.03f+r*Sin(u*Tau));
        },bronze,(u,t)=>.44f+.14f*Cos(59*t)+.19f*Sin(12*Tau*u));
        face.Ball(new(0,-.582f,.03f),new(.113f,.013f,.113f),pitch,16);
        face.Ball(new(0,-.598f,.03f),new(.03f,.045f,.03f),iron,12);
        for(int j=0;j<390;j+=body.Reduced?3:1)
        {
            float z=Grain(j+31)*1.33f-.714f, a=j*2.4f;
            float rad=(.34f-.25f*z*z)*(.96f+.12f*Grain(j));
            var p=new Vector3(rad*Sin(a),.892f+rad*Cos(a)+.32f*Max(z,0),z);
            Lock(body,p,new(.103f*Sin(a),.109f*Cos(a)-.067f,-.17f-.12f*Grain(j+5)),
                new(.032f*Sin(a),.047f*Cos(a),0),.018f,Dye(ash,.32f+.61f*Grain(j)),j+68);
        }
        return bellStart;
    }

    internal static GameObject Build(Species kind,bool reduced=false,GameObject original=null)
    {
        var spec=Catalog[(int)kind];
        var root=new GameObject(spec.Title);
        root.SetActive(false);
        root.layer=12;
        var mat=original?original.transform.Find("Body").GetComponent<Renderer>().sharedMaterial:
            new Material(Resources.Load<Shader>("Bestiary"));
        if(!original)
        {
            mat.SetTexture("_Detail",Resources.Load<Texture2D>("Library/Husk"));
            if(kind==Species.Colossus)mat.SetFloat("_Mineral",1);
            mat.SetTexture("_Skin",Resources.Load<Texture2D>("Library/"+spec.Surface));
        }
        var body=new Shape(reduced); var face=new Shape(reduced);
        var neck=Vector3.zero;
        bool flyer=kind==Species.Drake;
        int bellStart=0,gillsStart=0;
        void Limb(Shape part,Vector3 at,string name)
        {
            if(name=="Leg" || name=="Arm")
            {
                BeastRig.Mount(part,root.transform,at,mat,name,kind);
                return;
            }
            part.ShadeFolds();
            part.Mount(root.transform,at,mat,name);
        }
        if(kind is Species.Pilgrim or Species.Husk)neck=Penitent(kind,root.transform,mat,body,face);
        else if(kind==Species.Mire)neck=Bellower(root.transform,mat,body,face,Limb);
        else if(kind==Species.Forester)neck=WalkerTree(root.transform,mat,body,face);
        else if(kind is Species.Jackal or Species.Ram)neck=HighlandsBeast(kind,root.transform,mat,body,face,Limb);
        else if(kind==Species.Warden)neck=Astronomer(root.transform,mat,body,face,Limb);
        else if(kind==Species.Witness)neck=Watchman(root.transform,mat,body,face);
        else if(kind==Species.Maw)neck=Sluice(root.transform,mat,body,face,Limb);
        else if(kind==Species.Augur)neck=Augur(body,face,Limb);
        else if(kind==Species.Hart || kind==Species.Tusk || flyer)
        {
            bool boar=kind==Species.Tusk;
            Color hide=boar?new(.053f,.041f,.032f,.24f):flyer?new(.081f,.049f,.049f,.42f):fur;
            neck=flyer?new(0,1.26f,.876f):new(0,boar?.846f:1.08f,.746f);
            if(flyer)
            {
                Carve(body,hide,.83f,new(-.91f,.012f,.03f,.895f),new(-.467f,.22f,.219f,.879f),
                    new(.046f,.39f,.358f,.884f),new(.339f,.327f,.378f,.963f),
                    new(.612f,.214f,.197f,1.12f),new(.895f,.139f,.166f,1.265f));
                bellStart=Dragon(face,body,hide);
            }
            else Carrion(face,body,boar,hide);
            for(int k=0;k<13;k++)
            {
                float z=.51f-k*.094f;
                body.Curve(new(0,.94f,z),new(0,1.24f,z-.09f),new(0,(boar?1.44f:1.32f)+.114f*Cos(k*.27f)+.069f*Grain(k),z-.24f),.083f,.001f,boar?ash:claw);
            }
            foreach(int s in new[]{-1,1})
            {
                if(flyer)
                {
                    var talon=new Shape(reduced);
                    talon.Ball(new(0,-.09f,-.026f),new(.128f,.206f,.187f),hide);
                    talon.Spindle(new(0,-.16f,.04f),new(.071f*s,-.281f,-.47f),.105f,.063f,iron,10);
                    for(int digit=-1;digit<=1;digit++)
                        talon.Curve(new(.061f*s,-.25f,-.38f),new(.066f*s+.12f*digit,-.461f,-.61f),new(.064f*s+.088f*digit,-.532f,-.339f),.054f,.002f,claw,11);
                    Limb(talon,new(.222f*s,.798f,-.43f),"Talon");
                }
                else
                {
                    for(int j=0;j<2;j++)
                    {
                        var leg=new Shape(reduced);
                        float bend=j==0?.112f:-.154f;
                        Tendon(leg,hide,32,17,.65f,new(0,.246f,-.061f,.025f),new(0,.024f,0,.177f),
                            new(.012f*s,-.16f,.049f,.155f),new(.026f*s,-.317f,bend*.43f,.097f),
                            new(0,-.489f,bend,.062f),new(.013f*s,-.538f,bend,.074f),
                            new(-.014f*s,-.699f,.021f,.042f),new(-.016f*s,-.785f,.028f,.058f));
                        leg.Curve(new(.073f*s,-.214f,0),new(.061f*s,-.436f,bend*1.35f),
                            new(.021f*s,-.684f,.025f),.028f,.012f,gristle,13);
                        for(int toe=-1;toe<=1;toe+=2)
                        {
                            Tendon(leg,claw,8,8,.26f,new(0,-.704f,.008f,.023f),
                                new(.031f*toe,-.776f,.059f,.047f),new(.046f*toe,-.796f,.128f,.041f),
                                new(.061f*toe,-.829f,.167f,.001f));
                        }
                        Fetlock(leg,s,bend,hide);
                        BeastRig.Mount(leg,root.transform,new(s*(boar?.257f:.213f),.842f,j==0?-.47f:.41f),mat,
                            "Leg",kind,new(.01f*s,-.504f,bend),new(-.014f*s,-.726f,.02f));
                    }
                }
                if(flyer)
                {
                    var wing=new Shape(reduced);
                    var wrist=new Vector3(s*.969f,.717f,.13f);
                    Tendon(wing,hide,21,11,.68f,new(0,0,0,.139f),new(.43f*s,.191f,-.011f,.112f),
                        new(.67f*s,.434f,.09f,.065f),new(wrist.x,wrist.y,wrist.z,.069f));
                    wing.Curve(wrist,wrist+new Vector3(.061f*s,.162f,.06f),wrist+new Vector3(.17f*s,.143f,.21f),.069f,0,skull);
                    Vector3 last=Vector3.zero;
                    for(int j=0;j<7;j++)
                    {
                        float t=j*PI/12;
                        var tip=new Vector3(s*(.024f+2.51f*Cos(t)),.585f-.81f*t,-.11f-1.458f*Sin(t));
                        wing.Curve(wrist,Vector3.Lerp(wrist,tip,.51f)+Vector3.up*.053f,tip,.039f,.004f,claw);
                        // The finger bones support a curved membrane with veins and irregular trailing edges.
                        Vector3 Skin(float u,float v)
                        {
                            float wave=Sin(u*PI);
                            float rip=Gauss((u-.27f-.39f*Grain(j*s))*21)*Grain(j+3*s)*.23f;
                            float ragged=wave*Pow(v,7)*(.083f+rip+.044f*Sin(u*41+j)+.026f*Sin(u*77));
                            Vector3 p=Vector3.Lerp(wrist,Vector3.Lerp(last,tip,u),v-ragged);
                            p.y+=Sin(v*PI)*(.053f+.137f*wave+.017f*wave*Sin(23*u+2*v))+.063f*v*wave;
                            p.z+=.057f*wave*v;
                            return p;
                        }
                        wing.Surface(24,14,false,Skin,new(.162f,.054f,.047f,.42f),
                            (u,v)=>.19f+.82f*Sin(PI*u)*(.54f+.57f*v)+.126f*Sin(24*u+4*v),s>0);
                        for(int k=0;k<7 && !reduced;k++)
                        {
                            float a=.071f+k*.14f;
                            float Vein(float v)=>Clamp01(a+.042f*Sin(v*5+k)+.017f*Cos(23*v+j));
                            wing.Seam(v=>Skin(Vein(v),v*.94f),18,.0041f,k%3==0?gristle:vein,4);
                            for(int h=0;h<3;h++)
                            {
                                float fork=.29f+.167f*h;
                                float side=h%2==0?1:-1;
                                wing.Seam(v=>Skin(Clamp01(Vein(fork)+side*.13f*v),fork+.249f*v),6,.0018f,vein,3);
                            }
                        }
                        last=tip;
                    }
                    DrakeFlight.Mount(wing,root.transform,mat,s);
                }
            }
            if(flyer)
            {
                var rudder=new Shape(reduced);
                rudder.Curve(Vector3.zero,new(.079f,-.427f,-.632f),new(0,.099f,-1.502f),.121f,.013f,hide,18);
                Limb(rudder,new(0,.951f,-.598f),"Rudder");
            }
            else body.Curve(new(0,.951f,-.598f),new(.079f,.524f,-1.23f),new(0,.24f,-1.11f),.121f,.013f,hide,13);
        }
        else if(kind==Species.Weaver || kind==Species.Scourge)
        {
            bool scorpion=kind==Species.Scourge;
            var hide=scorpion?new Color(.046f,.041f,.037f,.69f):new Color(.026f,.019f,.023f,.47f);
            Carve(body,hide,1.3f,new(-1.181f,.011f,.006f,.666f),new(-1.049f,.275f,.292f,.633f),
                new(-.711f,.491f,scorpion?.263f:.475f,scorpion?.56f:.735f),
                new(-.375f,.42f,.311f,.639f),new(-.154f,.238f,.182f,.546f),
                new(.12f,.373f,.271f,.558f),new(.361f,.266f,.171f,.532f),new(.541f,.051f,.038f,.55f));
            neck=new(0,.57f,.434f);
            Carve(face,hide,.83f,new(-.193f,.081f,.112f,0),new(-.102f,.306f,.208f,0),
                new(.067f,.296f,.189f,.009f),new(.184f,.207f,.142f,-.002f),new(.241f,.036f,.047f,0));
            Spinner(face,body,scorpion);
            if(scorpion)
            {
                for(int j=0;j<9;j++)
                {
                    float z=.125f-j*.127f;
                    float r=.248f+.177f*Sin(PI*j/9);
                    body.Surface(29,8,false,(u,t)=>{
                        float a=u*PI;
                        float size=r+.091f*Sin(PI*t*.59f);
                        return new(Cos(a)*size,.61f+.7f*size*Sin(a),z-.17f*t+.115f*Sin(a));
                    },j%3==0?claw:hide,(u,t)=>.23f+.95f*Sin(t*PI));
                }
            }
            else
            {
                // Pale, thin-walled sacs cluster along the abdomen.
                for(int j=0;j<37;j++)
                {
                    float a=Grain(j+312)*PI,z=Grain(j*5+3)*.64f-.31f;
                    float r=.428f*Sqrt(1-z*z*2.6f);
                    Vector3 p=new(Cos(a)*r,.747f+Sin(a)*r,z-.737f);
                    float size=.042f+.062f*Grain(j*3);
                    body.Ball(p,new(size,size*1.27f,size),j%4==0?vein:Dye(nacre,.53f+.61f*Grain(j)),10);
                    body.Curve(p+Vector3.up*.043f,p+Vector3.up*.12f,p+new Vector3(.026f,.136f,-.17f),.012f,.001f,soot,6,4);
                }
            }
            foreach(int s in new[]{-1,1})
            {
                for(int k=0;k<12;k++)
                {
                    float z=.261f-.093f*k;
                    var a=new Vector3(s*(.22f+.14f*Sin(k*.224f)),.643f,z);
                    body.Curve(a,a+new Vector3(s*.121f,.212f,-.052f),a+new Vector3(s*.097f,.229f+.163f*Grain(31*k+s),-.196f),.065f,.004f,hide);
                }
                // Striated pedipalps and fine sensory hairs follow the fangs.
                face.Curve(new(.041f*s,.098f,.174f),new(.119f*s,.166f,.187f),new(.241f*s,.087f,.091f),.021f,.002f,claw);
                face.Curve(new(.197f*s,-.009f,.153f),new(.361f*s,-.092f,.26f),new(.216f*s,-.204f,.339f),.063f,.01f,claw,12);
                for(int j=0;j<51;j+=reduced?5:1)
                {
                    float a=j*2.4f;
                    var p=new Vector3(s*(.149f+.041f*Cos(a)),-.078f-.028f*Sin(a),.163f+.0013f*j);
                    face.Spindle(p,p+new Vector3(s*.048f*Cos(a),-.134f*Abs(Sin(a)),.117f+.043f*Sin(j)),.006f,0,coal,4);
                }
                face.Curve(new(s*.098f,-.089f,.102f),new(s*.265f,-.189f,.396f),new(s*.031f,-.421f,.277f),.083f,0,scorpion?skull:gristle);
                for(int j=0;j<4;j++)
                {
                    var limb=new Shape(reduced);
                    float z=(j-1.6f)*.39f;
                    float lift=scorpion?.05f:.154f;
                    var knee=new Vector3(s*(.475f+.167f*Sin(j)+.069f*Grain(47*j+s)),.396f+lift+.211f*Sin(j)+.065f*Grain(j*s),z);
                    var end=new Vector3(s*(1.055f+.119f*Sin(j)),-.539f,z*1.87f);
                    var origin=knee*.42f+Vector3.down*.074f;
                    Tendon(limb,hide,13,8,.87f,new(0,0,0,.071f),new(origin.x,origin.y,origin.z,.081f),
                        new(.83f*knee.x,.83f*knee.y,.83f*knee.z,.054f),new(knee.x,knee.y,knee.z,.081f));
                    var bend=knee+new Vector3(s*(.399f+.081f*Grain(38*j)),-.486f-lift,z*.39f);
                    var heel=Vector3.Lerp(bend,end,.77f);
                    Tendon(limb,scorpion?shell:soot,17,8,1,new(knee.x,knee.y,knee.z,.066f),
                        new((bend.x+knee.x)*.5f,(bend.y+knee.y)*.5f,(bend.z+knee.z)*.5f,.067f),
                        new(bend.x,bend.y,bend.z,.044f),new(heel.x,heel.y,heel.z,.037f),new(end.x,end.y,end.z,.003f));
                    ArthropodLeg(limb,s,j,knee,bend,end,scorpion);
                    BeastRig.Mount(limb,root.transform,new(s*.211f,.54f,z*.46f),mat,"Leg",kind,knee,end);
                }
                if(!scorpion) continue;
                var pincer=new Shape(reduced);
                var knuckle=new Vector3(.346f*s,.11f,.471f);
                pincer.Curve(Vector3.zero,knuckle*.54f+Vector3.down*.069f,knuckle,.081f,.121f,shell,10,9);
                pincer.Ball(knuckle,new(.162f,.129f,.231f),hide,19);
                for(int j=-1;j<=1;j+=2)
                {
                    Tendon(pincer,hide,25,12,1.2f,new(knuckle.x,.11f,.47f,.124f),
                        new(knuckle.x+j*.143f,.14f,.676f,.114f),new(knuckle.x+j*.167f,.11f,.911f,.059f),
                        new(knuckle.x+j*.116f,.031f,1.087f,.049f),new(knuckle.x+j*.039f,-.037f,1.182f,.002f));
                    for(int k=0;k<8;k++)
                    {
                        var p=knuckle+new Vector3(j*.138f,-k*.004f,.191f+k*.047f);
                        pincer.Spindle(p,p+new Vector3(-j*(.086f+.055f*Grain(7*k+j)),0,-.045f),.026f,.001f,Dye(skull,.59f));
                        var c=knuckle+new Vector3(j*.215f,-.021f,.147f+.042f*k);
                        pincer.Curve(c,c+new Vector3(j*.062f,.079f,.029f),c+new Vector3(j*.052f,.041f,.119f),
                            .024f,.0007f,Dye(chaff,.55f+.59f*Grain(k*s)),7,5);
                    }
                }
                for(int i=0;i<5;i++)
                {
                    float t=i*.14f;
                    var a=knuckle+new Vector3(.07f*s,.07f,t);
                    pincer.Curve(a,a+new Vector3(.201f*s,.103f,.122f),a+new Vector3((.182f+.123f*Grain(i+s))*s,.07f,.303f),.036f,.001f,Dye(chaff,.79f),11);
                }
                Limb(pincer,new(s*.22f,.506f,.338f),"Claw");
            }
            if(scorpion)
            {
                var tail=new Shape(reduced);
                Vector3 Point(float t)=>new(.159f*Sin(t*1.29f),.528f*(1-Cos(t))+.115f*t,-.704f*Sin(t)+.177f*t);
                for(int k=0;k<10;k++)
                {
                    float t=k*.32f;
                    var a=Point(t);var b=Point(t+.14f);var d=Point(t+.33f);
                    float r=(.153f-.0071f*k)*(.9f+.15f*Grain(8*k));
                    Tendon(tail,hide,11,11,1.2f,new(a.x,a.y,a.z,r*.68f),new(b.x,b.y,b.z,r),new(d.x,d.y,d.z,r*.72f));
                    for(int h=0;h<12;h+=reduced?4:1)
                    {
                        float angle=Tau*h/12;
                        Vector3 edge=Vector3.Cross((d-a).normalized,Vector3.right);
                        var dir=Vector3.right*Cos(angle)+edge*Sin(angle);
                        tail.Curve(a+dir*r*.59f,b+dir*r*1.41f,d+dir*r*.67f,
                            .013f,.002f,h%3==0?gristle:Dye(shell,1.84f),8,5);
                    }
                    for(int sign=-1;sign<=1;sign+=2)
                        tail.Curve(b,b+new Vector3(r*sign,0,-.057f),d+new Vector3(r*sign,.012f,-.164f),r*.5f,.001f,iron,8);
                }
                var tip=Point(3.2f);
                Tendon(tail,claw,27,12,.46f,new(tip.x,tip.y,tip.z,.062f),new(-.126f,1.526f,.172f,.173f),
                    new(-.092f,1.531f,.397f,.112f),new(.004f,1.316f,.606f,.053f),new(0,1.013f,.597f,.002f));
                Barb(tail,tip);
                var hinge=Point(2.13f);
                var flower=BeastRig.Mount(tail,root.transform,new(0,.634f,-.751f),mat,
                    "Tail",kind,Point(1.05f),hinge).gameObject;
                flower.layer=12;
                var mouth=flower.AddComponent<SphereCollider>();
                mouth.center=tip+new Vector3(-.031f,.003f,.15f)-hinge;
                mouth.radius=.235f;
            }
        }
        else neck=kind==Species.Mourner?Mourner(body,face,Limb):Keeper(body,face,Limb);
        switch(kind)
        {
            case Species.Hart: HollowHart(face,body); break;
            case Species.Tusk: Briar(face,body); break;
            case Species.Colossus: Ossuary(face,body); break;
            case Species.Mourner: Lament(face,body); break;
            case Species.Drake: gillsStart=face.VertexCount; Cantor(face); break;
            case Species.Weaver: Brood(body,face); break;
        }
        Limb(body,Vector3.zero,"Body");
        if(flyer)DrakeFlight.MountFace(face,root.transform,neck,mat,bellStart,gillsStart);
        else Limb(face,neck,"Head");
        if(kind==Species.Witness)
        {
            var head=root.transform.Find("Head");
            head.gameObject.layer=12;
            var target=head.gameObject.AddComponent<SphereCollider>();
            target.radius=.761f;
            target.center=new(0,.01f,.066f);
            var cornea=original?original.transform.Find("Head/Corneas").GetComponent<Renderer>().sharedMaterial:
                new Material(Resources.Load<Shader>("Cornea"));
            Eyes(head,cornea,reduced);
        }
        root.transform.localScale=Vector3.one*spec.Size;
        var hurt=root.AddComponent<CapsuleCollider>();
        hurt.radius=spec.Radius;
        hurt.center=Vector3.up*spec.Height*.54f;
        hurt.height=spec.Height;
        if(kind==Species.Maw)
        {
            hurt.direction=2;hurt.height=2.41f;hurt.center=new(0,.705f,.034f);
        }
        if(kind is Species.Jackal or Species.Ram)
        {
            bool ram=kind==Species.Ram;
            hurt.direction=2;hurt.height=ram?2.07f:1.91f;
            hurt.center=new(0,ram?.937f:.741f,.087f);
        }
        if(kind==Species.Witness)
        {
            hurt.height=2.23f;hurt.center=new(0,1.25f,0);
        }
        if(kind==Species.Weaver)
        {
            // Keep one damage volume per animal, including the raised brood sac.
            hurt.height=1.59f;hurt.center=new(0,.808f,-.146f);
        }
        if(kind==Species.Hart||kind==Species.Tusk||kind==Species.Drake)
        {
            hurt.direction=2;hurt.height=2.26f;hurt.center=new(0,.86f,.125f);
        }
        return root;
    }
}
