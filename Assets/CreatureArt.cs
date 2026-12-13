using UnityEngine;
using static UnityEngine.Mathf;

// Prefabs are assembled once per species. Instances share all meshes and materials.
internal static partial class CreatureArt
{
    internal enum Species { Hart, Weaver, Drake, Colossus, Tusk, Scourge, Mourner }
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
        new("Veiled mourner",88,1.17f,1,1.95f,.41f,"quatrefoil_jacquard_fabric")
    };
    static readonly Color bone=new(.55f,.426f,.273f,.28f),claw=new(.069f,.04f,.028f,.61f),
        fur=new(.119f,.059f,.038f,.21f),ash=new(.12f,.139f,.156f,.54f),
        shell=new(.069f,.031f,.027f,.84f),eyes=new(4.5f,.42f,.028f,0),
        coal=new(.018f,.014f,.022f,.35f),garnet=new(.31f,.016f,.012f,.51f),
        frost=new(2.2f,3.5f,4.6f,0),iron=new(.21f,.119f,.057f,.85f);
    // Bell drakes have a long, plated muzzle, swept horns and a hanging throat bell.
    static void Dragon(Shape face,Shape body,Color hide)
    {
        var brass=new Color(.43f,.216f,.071f,.78f);
        var scales=new Color(.076f,.029f,.025f,.56f);
        var fire=new Color(3.7f,.39f,.018f,.2f);
        face.Ball(Vector3.zero,new(.238f,.209f,.312f),scales,22);
        face.Ball(new(0,-.036f,.305f),new(.14f,.1f,.36f),hide,24,Quaternion.Euler(8,0,0));
        face.Ball(new(0,-.177f,.319f),new(.137f,.037f,.302f),coal,18,Quaternion.Euler(11,0,0));
        face.Ball(new(0,-.268f,.31f),new(.113f,.058f,.307f),scales,20,Quaternion.Euler(21,0,0));
        face.Curve(new(0,-.104f,.52f),new(0,-.045f,.69f),new(0,-.234f,.687f),.091f,.001f,claw,12,10);
        for(int j=0;j<9;j++)
        {
            float t=j/8f;
            face.Spindle(new(0,.014f+.13f*t,.49f-.73f*t),new(0,.07f+.35f*t,.433f-.94f*t),.049f+.026f*t,.002f,iron,9);
        }
        foreach(int s in new[]{-1,1})
        {
            face.Ball(new(.127f*s,-.062f,.517f),new(.027f,.031f,.048f),coal);
            face.Curve(new(.1f*s,.064f,.172f),new(.336f*s,.18f,-.257f),new(.273f*s,.39f,-.712f),.099f,0,brass,19,11);
            for(int j=0;j<8;j++)
            {
                float t=j/8f;
                face.Curve(new(.182f*s,.074f-.21f*t,.17f),new(.365f*s,.148f-.27f*t,-.02f),new((.377f+.054f*Sin(t*PI))*s,.184f-.5f*t,-.5f+.3f*t),.048f,0,j%3==0?iron:scales,9);
                float z=.24f+t*.38f;
                face.Spindle(new(s*(.146f-.053f*t),-.111f-.058f*t,z),new(s*(.134f-.054f*t),-.179f-.094f*t,z+.016f),.021f,0,bone);
                face.Spindle(new(s*(.108f-.052f*t),-.18f-.151f*t,z),new(s*(.12f-.054f*t),-.126f-.176f*t,z+.031f),.016f,0,bone);
            }
            face.Curve(new(.14f*s,.077f,.32f),new(.235f*s,.149f,.133f),new(.223f*s,.085f,-.17f),.042f,.066f,brass);
            face.Curve(new(.078f*s,-.29f,.37f),new(.133f*s,-.42f,.23f),new(.131f*s,-.444f,.04f),.035f,0,brass);
        }
        face.Spindle(new(0,-.134f,.029f),new(0,-.416f,.029f),.07f,.026f,iron);
        face.Spindle(new(0,-.392f,.029f),new(0,-.554f,.029f),.062f,.147f,brass,18);
        face.Spindle(new(0,-.542f,.029f),new(0,-.564f,.029f),.152f,.154f,claw,18);
        face.Ball(new(0,-.567f,.029f),Vector3.one*.045f,fire);
        for(int j=0;j<11;j++)
        {
            float z=j*.119f-.588f;
            float rad=.36f*Sqrt(1-z*z/1.04f);
            for(int k=-4;k<=4;k++)
            {
                float a=k*.382f;
                var p=new Vector3((rad+.013f)*Sin(a),.879f+rad*Cos(a),z);
                body.Ball(p,new(.092f,.032f,.16f),k==0?iron:(j+k)%3==0?hide:scales,8,Quaternion.Euler(17,0,-a*Rad2Deg));
            }
        }
    }

    internal static GameObject Build(Species kind)
    {
        var spec=Catalog[(int)kind];
        var root=new GameObject(spec.Title);
        root.SetActive(false);
        root.layer=12;
        var mat=new Material(Resources.Load<Shader>("Bestiary"));
        mat.SetTexture("_Detail",Resources.Load<Texture2D>("Stonework/dark_rock_diff_2k"));
        if(kind==Species.Colossus)mat.SetFloat("_Mineral",1);
        mat.SetTexture("_Skin",Resources.Load<Texture2D>("Library/"+spec.Surface));
        var body=new Shape(); var face=new Shape();
        var neck=Vector3.zero;
        bool flyer=kind==Species.Drake;
        void Limb(Shape part,Vector3 at,string name)=>part.Mount(root.transform,at,mat,name);
        void Eyes(float y,float z,float spacing,float size,Color color)
        {
            foreach(int s in new[]{-1,1})
            {
                var p=new Vector3(s*spacing,y,z);
                face.Ball(p,new(size*1.8f,size*1.43f,size),coal);
                face.Ball(p+Vector3.forward*size*.67f,new(size,size*.74f,size*.59f),color);
                face.Ball(p+Vector3.forward*size*1.19f,new(size*.14f,size*.64f,size*.11f),claw,8);
            }
        }
        if(kind==Species.Hart || kind==Species.Tusk || flyer)
        {
            bool boar=kind==Species.Tusk;
            Color hide=boar?new(.11f,.103f,.091f,.16f):flyer?new(.174f,.032f,.014f,.38f):fur;
            neck=flyer?new(0,1.26f,.876f):new(0,boar?.846f:1.08f,.746f);
            if(flyer)
            {
                Carve(body,hide,.83f,new(-.91f,.012f,.03f,.895f),new(-.467f,.22f,.219f,.879f),
                    new(.046f,.39f,.358f,.884f),new(.339f,.327f,.378f,.963f),
                    new(.612f,.214f,.197f,1.12f),new(.895f,.139f,.166f,1.265f));
                Dragon(face,body,hide);
                Eyes(.04f,.22f,.156f,.029f,eyes);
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
                    var talon=new Shape();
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
                        var leg=new Shape();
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
                        Limb(leg,new(s*(boar?.257f:.213f),.842f,j==0?-.47f:.41f),"Leg");
                    }
                }
                if(flyer)
                {
                    var wing=new Shape();
                    var wrist=new Vector3(s*.91f,.74f,.09f);
                    wing.Spindle(Vector3.zero,wrist,.105f,.068f,ash,12);
                    wing.Curve(wrist,wrist+new Vector3(.061f*s,.162f,.06f),wrist+new Vector3(.17f*s,.143f,.21f),.069f,0,bone);
                    wing.Ball(wrist,new(.109f,.078f,.105f),iron);
                    Vector3 last=Vector3.zero;
                    for(int j=0;j<6;j++)
                    {
                        float t=j*.314f;
                        var tip=new Vector3(s*(.24f+2.16f*Cos(t)),.38f-.38f*t,-.17f-1.26f*Sin(t));
                        wing.Spindle(wrist,tip,.044f,.002f,claw);
                        var prior=last;
                        for(int panel=1;panel<=9;panel++)
                        {
                            var mid=Vector3.Lerp(last,tip,panel/9f)+new Vector3(-.22f*s,.15f,.19f)*Sin(PI*panel/9);
                            wing.Ribbon(wrist,prior,mid,wrist,fur);
                            wing.Spindle(wrist,mid,.011f,.001f,claw,4);
                            prior=mid;
                        }
                        last=tip;
                    }
                    Limb(wing,new(.23f*s,1,0),"Wing");
                }
            }
            body.Curve(new(0,.951f,-.598f),new(.079f,.524f,-1.23f),new(0,flyer?1.05f:.24f,flyer?-2.1f:-1.11f),.121f,.013f,hide,13);
        }
        else if(kind==Species.Weaver || kind==Species.Scourge)
        {
            bool scorpion=kind==Species.Scourge;
            Color hide=scorpion?iron:shell;
            body.Ball(new(0,.61f,-.46f),new(.446f,.389f,.612f),hide,22);
            body.Ball(new(0,.52f,.092f),new(.37f,.258f,.439f),coal,18);
            neck=new(0,.57f,.484f);
            face.Ball(Vector3.zero,new(.286f,.163f,.222f),hide,18);
            Eyes(.031f,.212f,.075f,.024f,scorpion?eyes:frost);
            Eyes(.081f,.142f,.161f,.018f,eyes);
            Eyes(.111f,.167f,.067f,.013f,eyes);
            for(int i=0;i<8;i++)
            {
                float z=i*.111f-.81f;
                body.Ball(new(0,.76f-.24f*Abs(z+.5f),z),new(.35f,.216f,.139f),i%2==0?hide:ash);
            }
            foreach(int s in new[]{-1,1})
            {
                for(int k=0;k<12;k++)
                {
                    float z=.261f-.093f*k;
                    var a=new Vector3(s*(.22f+.14f*Sin(k*.224f)),.643f,z);
                    body.Curve(a,a+new Vector3(s*.134f,.311f,-.052f),a+new Vector3(s*.035f,.37f,-.193f),.083f,.004f,hide);
                }
                // Striated pedipalps and fine sensory hairs follow the fangs.
                face.Curve(new(.014f*s,.091f,.19f),new(.079f*s,.172f,.248f),new(.241f*s,.087f,.163f),.031f,.016f,claw);
                face.Curve(new(.197f*s,-.009f,.153f),new(.361f*s,-.092f,.26f),new(.216f*s,-.204f,.339f),.063f,.01f,claw,12);
                for(int j=0;j<51;j++)
                {
                    float a=j*2.4f;
                    var p=new Vector3(s*(.149f+.041f*Cos(a)),-.078f-.028f*Sin(a),.163f+.0013f*j);
                    face.Spindle(p,p+new Vector3(s*.048f*Cos(a),-.134f*Abs(Sin(a)),.117f+.043f*Sin(j)),.006f,0,coal,4);
                }
                face.Curve(new(s*.098f,-.089f,.102f),new(s*.265f,-.189f,.396f),new(s*.039f,-.343f,.257f),.087f,0,bone);
                for(int j=0;j<4;j++)
                {
                    var limb=new Shape();
                    float z=(j-1.6f)*.39f;
                    var knee=new Vector3(s*(.53f+.148f*Sin(j)),.45f+.18f*Sin(j),z);
                    var end=new Vector3(s*(1.07f+.075f*Sin(j)),-.539f,z*1.74f);
                    limb.Spindle(Vector3.zero,knee,.089f,.056f,hide,10);
                    limb.Ball(knee,Vector3.one*.086f,coal);
                    limb.Spindle(knee*.76f,knee,.07f,.098f,ash,8);
                    var bend=knee+new Vector3(s*.46f,-.416f,z*.45f);
                    limb.Curve(knee,bend,end,.072f,.005f,hide,14);
                    for(int k=0;k<5;k++)
                    {
                        float t=.135f*(k+1);
                        var rootPoint=Vector3.Lerp(Vector3.Lerp(knee,bend,t),Vector3.Lerp(bend,end,t),t);
                        limb.Spindle(rootPoint,rootPoint+new Vector3(s*.073f,.11f,0),.022f,0,claw);
                    }
                    limb.Spindle(knee,knee+new Vector3(s*.087f,.231f,z*.3f),.051f,0,bone);
                    Limb(limb,new(s*.211f,.54f,z*.46f),"Leg");
                }
                if(!scorpion) continue;
                var pincer=new Shape();
                var knuckle=new Vector3(.346f*s,.11f,.471f);
                pincer.Spindle(Vector3.zero,knuckle,.086f,.135f,iron);
                pincer.Ball(knuckle,new(.202f,.191f,.27f),hide);
                for(int j=-1;j<=1;j+=2)pincer.Curve(knuckle,knuckle+new Vector3(j*.3f,0,.2f),knuckle+new Vector3(j*.054f,.035f,.51f),.134f,.006f,claw);
                Limb(pincer,new(s*.22f,.506f,.338f),"Claw");
            }
            if(scorpion)
            {
                var tail=new Shape();
                var last=Vector3.zero;
                for(int k=1;k<14;k++)
                {
                    float t=k*.239f;
                    Vector3 at=new(0,.56f*(1-Cos(t))+.13f*t,-.621f*Sin(t)+.17f*t);
                    tail.Spindle(last,at,.116f,.081f,iron,10);
                    tail.Ball(at,new(.122f,.12f,.136f),hide);
                    last=at;
                }
                tail.Curve(last,last+new Vector3(0,.051f,.548f),last+new Vector3(0,-.375f,.58f),.131f,0,bone);
                Limb(tail,new(0,.634f,-.751f),"Tail");
            }
        }
        else neck=kind==Species.Mourner?Mourner(body,face,Limb):Keeper(body,face,Limb);
        Limb(body,Vector3.zero,"Body");
        Limb(face,neck,"Head");
        root.transform.localScale=Vector3.one*spec.Size;
        var hurt=root.AddComponent<CapsuleCollider>();
        hurt.radius=spec.Radius;
        hurt.center=Vector3.up*spec.Height*.54f;
        hurt.height=spec.Height;
        if(kind==Species.Hart||kind==Species.Tusk||kind==Species.Drake)
        {
            hurt.direction=2;hurt.height=2.26f;hurt.center=new(0,.86f,.125f);
        }
        return root;
    }
}
