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
        eyes=new(4.5f,.42f,.028f,0),
        coal=new(.018f,.014f,.022f,.35f),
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

    internal static GameObject Build(Species kind,bool reduced=false)
    {
        var spec=Catalog[(int)kind];
        var root=new GameObject(spec.Title);
        root.SetActive(false);
        root.layer=12;
        var mat=new Material(Resources.Load<Shader>("Bestiary"));
        mat.SetTexture("_Detail",Resources.Load<Texture2D>("Library/Husk"));
        if(kind==Species.Colossus)mat.SetFloat("_Mineral",1);
        mat.SetTexture("_Skin",Resources.Load<Texture2D>("Library/"+spec.Surface));
        var body=new Shape(reduced); var face=new Shape(reduced);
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
            Color hide=boar?new(.053f,.041f,.032f,.24f):flyer?new(.129f,.03f,.042f,.47f):fur;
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
                        Limb(leg,new(s*(boar?.257f:.213f),.842f,j==0?-.47f:.41f),"Leg");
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
                            float wave=Sin(u*PI),ragged=wave*Pow(v,7)*(.114f+.069f*Sin(u*41+j)+.035f*Sin(u*77));
                            Vector3 p=Vector3.Lerp(wrist,Vector3.Lerp(last,tip,u),v-ragged);
                            p.y+=Sin(v*PI)*(.047f+.091f*wave)+.063f*v*wave;
                            p.z+=.057f*wave*v;
                            return p;
                        }
                        wing.Surface(24,14,false,Skin,new(.308f,.064f,.067f,.33f),
                            (u,v)=>.45f+.6f*Sin(PI*u)+.101f*Sin(24*u+4*v),s>0);
                        for(int k=0;k<7;k++)
                        {
                            float a=.071f+k*.14f;
                            wing.Seam(v=>Skin(a+.039f*Sin(v*5+k),v*.85f),9,.0033f,gum,4);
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
            var hide=scorpion?new Color(.041f,.064f,.081f,.73f):new Color(.026f,.019f,.023f,.47f);
            Carve(body,hide,1.3f,new(-1.181f,.011f,.006f,.666f),new(-1.049f,.275f,.292f,.633f),
                new(-.711f,.491f,scorpion?.263f:.475f,scorpion?.56f:.735f),
                new(-.375f,.42f,.311f,.639f),new(-.154f,.238f,.182f,.546f),
                new(.12f,.373f,.271f,.558f),new(.361f,.266f,.171f,.532f),new(.541f,.051f,.038f,.55f));
            neck=new(0,.57f,.434f);
            Carve(face,hide,.83f,new(-.193f,.081f,.112f,0),new(-.102f,.306f,.208f,0),
                new(.067f,.296f,.189f,.009f),new(.184f,.207f,.142f,-.002f),new(.241f,.036f,.047f,0));
            Eyes(.023f,.228f,.059f,.014f,scorpion?eyes:frost);
            Eyes(.061f,.191f,.152f,.012f,eyes);
            Eyes(.087f,.199f,.073f,.009f,eyes);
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
                face.Curve(new(s*.098f,-.089f,.102f),new(s*.265f,-.189f,.396f),new(s*.031f,-.421f,.277f),.083f,0,scorpion?skull:gristle);
                for(int j=0;j<4;j++)
                {
                    var limb=new Shape(reduced);
                    float z=(j-1.6f)*.39f;
                    var knee=new Vector3(s*(.565f+.183f*Sin(j)),.406f+.218f*Sin(j),z);
                    var end=new Vector3(s*(1.055f+.119f*Sin(j)),-.539f,z*1.87f);
                    var origin=knee*.42f+Vector3.down*.074f;
                    Tendon(limb,hide,19,10,.87f,new(0,0,0,.083f),new(origin.x,origin.y,origin.z,.106f),
                        new(.83f*knee.x,.83f*knee.y,.83f*knee.z,.054f),new(knee.x,knee.y,knee.z,.081f));
                    var bend=knee+new Vector3(s*.467f,-.419f,z*.39f);
                    var heel=Vector3.Lerp(bend,end,.77f);
                    Tendon(limb,scorpion?iron:soot,23,10,1,new(knee.x,knee.y,knee.z,.079f),
                        new((bend.x+knee.x)*.5f,(bend.y+knee.y)*.5f,(bend.z+knee.z)*.5f,.067f),
                        new(bend.x,bend.y,bend.z,.044f),new(heel.x,heel.y,heel.z,.037f),new(end.x,end.y,end.z,.003f));
                    for(int k=0;k<25;k++)
                    {
                        var rootPoint=Vector3.Lerp(knee,bend,k/25f);
                        float n=Grain(1324*j+k);
                        limb.Curve(rootPoint,rootPoint+new Vector3(s*.126f,.064f,.17f*(n-.5f)),
                            rootPoint+new Vector3(s*(.124f+.075f*n),n*.076f,.24f*(n-.5f)),.009f,.001f,claw,4,4);
                    }
                    limb.Curve(knee,knee+new Vector3(s*.068f,.129f,z*.16f),
                        knee+new Vector3(s*.065f,.19f,z*.28f),.051f,0,scorpion?skull:hide,8);
                    Limb(limb,new(s*.211f,.54f,z*.46f),"Leg");
                }
                if(!scorpion) continue;
                var pincer=new Shape(reduced);
                var knuckle=new Vector3(.346f*s,.11f,.471f);
                pincer.Spindle(Vector3.zero,knuckle,.086f,.135f,iron);
                pincer.Ball(knuckle,new(.177f,.151f,.241f),hide,19);
                for(int j=-1;j<=1;j+=2)
                {
                    Tendon(pincer,hide,25,12,1.2f,new(knuckle.x,.11f,.47f,.124f),
                        new(knuckle.x+j*.143f,.14f,.676f,.114f),new(knuckle.x+j*.167f,.11f,.911f,.082f),
                        new(knuckle.x+j*.116f,.031f,1.087f,.049f),new(knuckle.x+j*.039f,-.037f,1.182f,.002f));
                    for(int k=0;k<8;k++)
                    {
                        var p=knuckle+new Vector3(j*.138f,-k*.004f,.191f+k*.047f);
                        pincer.Spindle(p,p+new Vector3(-j*.121f,0,-.045f),.038f,.001f,skull);
                    }
                }
                for(int i=0;i<5;i++)
                {
                    float t=i*.14f;
                    var a=knuckle+new Vector3(.07f*s,.07f,t);
                    pincer.Curve(a,a+new Vector3(.201f*s,.103f,.122f),a+new Vector3(.27f*s,.07f,.303f),.044f,.001f,wax,11);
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
                    float r=.153f-.0071f*k;
                    Tendon(tail,hide,11,11,1.2f,new(a.x,a.y,a.z,r*.68f),new(b.x,b.y,b.z,r),new(d.x,d.y,d.z,r*.72f));
                    for(int sign=-1;sign<=1;sign+=2)
                        tail.Curve(b,b+new Vector3(r*sign,0,-.057f),d+new Vector3(r*sign,.012f,-.164f),r*.5f,.001f,iron,8);
                }
                var tip=Point(3.2f);
                Tendon(tail,claw,27,12,.46f,new(tip.x,tip.y,tip.z,.062f),new(-.126f,1.526f,.172f,.173f),
                    new(-.092f,1.531f,.397f,.112f),new(.004f,1.316f,.606f,.053f),new(0,1.013f,.597f,.002f));
                Barb(tail,tip);
                Limb(tail,new(0,.634f,-.751f),"Tail");
                var flower=root.transform.Find("Tail").gameObject;
                flower.layer=12;
                var mouth=flower.AddComponent<SphereCollider>();
                mouth.center=tip+new Vector3(-.031f,.003f,.15f);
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
            case Species.Drake: Cantor(face); break;
            case Species.Weaver: Brood(body,face); break;
        }
        Limb(body,Vector3.zero,"Body");
        Limb(face,neck,"Head");
        root.transform.localScale=Vector3.one*spec.Size;
        var hurt=root.AddComponent<CapsuleCollider>();
        hurt.radius=spec.Radius;
        hurt.center=Vector3.up*spec.Height*.54f;
        hurt.height=spec.Height;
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
