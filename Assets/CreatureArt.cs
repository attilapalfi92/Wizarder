using UnityEngine;
using static UnityEngine.Mathf;

// Prefabs are assembled once per species. Instances share all meshes and materials.
internal static class CreatureArt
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
        void Teeth(float y,float z,float w,int count)
        {
            for(int j=0;j<count;j++)
            {
                float x=w*(j*2f/(count-1)-1);
                float len=(j==0||j==count-1)?.14f:.046f+.025f*Abs(Sin(j*3));
                face.Spindle(new(x,y,z-Abs(x)*.31f),new(x*.97f,y-len,z-Abs(x)*.22f),.019f,0,bone);
            }
        }
        if(kind==Species.Hart || kind==Species.Tusk || flyer)
        {
            bool boar=kind==Species.Tusk;
            Color hide=boar?new(.11f,.103f,.091f,.16f):flyer?new(.174f,.032f,.014f,.38f):fur;
            body.Ball(new(0,.83f,0),new(boar?.49f:.36f,boar?.47f:.365f,.85f),hide,24);
            body.Ball(new(0,.92f,.34f),new(.399f,.42f,.44f),hide,20);
            neck=flyer?new(0,1.26f,.876f):new(0,boar?.82f:1.16f,.698f);
            body.Curve(new(0,.91f,.31f),neck+Vector3.up*.013f,neck,.34f,.233f,hide);
            if(flyer)
            {
                Dragon(face,body,hide);
                Eyes(.04f,.22f,.156f,.043f,eyes);
            }
            else
            {
                face.Ball(Vector3.zero,new(.25f,.249f,.306f),boar?hide:bone,20);
                face.Ball(new(0,-.056f,.275f),new(.136f,.124f,.278f),boar?hide:bone,18);
                // Nasal cavity, maxilla and paired cheek ridges.
                for(int s=-1;s<=1;s+=2)
                {
                    face.Curve(new(.033f*s,.192f,.126f),new(.078f*s,.14f,.361f),new(.077f*s,-.091f,.551f),.043f,.012f,boar?ash:bone);
                    face.Ball(new(.033f*s,-.057f,.526f),new(.028f,.046f,.029f),coal,10,Quaternion.Euler(0,s*14,s*19));
                    face.Curve(new(.215f*s,.046f,.139f),new(.282f*s,-.082f,.24f),new(.103f*s,-.153f,.39f),.057f,.023f,boar?ash:bone);
                    face.Curve(new(.185f*s,-.046f,.211f),new(.165f*s,-.164f,.205f),new(.122f*s,-.206f,.158f),.028f,.003f,claw);
                    for(int j=0;j<6;j++)
                    {
                        float z=.462f-j*.044f;
                        face.Spindle(new(.106f*s,-.12f,z),new((.114f+.013f*j)*s,-.199f-.023f*Sin(j),z),.019f,.001f,bone);
                    }
                    for(int j=0;j<25;j++)
                    {
                        float t=j*.118f;
                        face.Curve(new(s*.211f,.047f*Cos(t),.036f+Sin(t)*.134f),new(.279f*s,-.14f+Cos(t)*.189f,-.096f),
                                   new((.313f+.068f*Sin(9*t))*s,-.27f+Cos(t)*.24f,-.165f-.14f*Sin(t)),.036f,.001f,claw);
                    }
                }

                // Separate clumps follow the shoulder and flank instead of a uniform mane.
                for(int k=0;k<480;k++)
                {
                    float a=k*2.4f;
                    float z=.69f*Sin(k*1.643f);
                    float rad=Sqrt(Max(.05f,1-z*z/.73f));
                    Vector3 start=new((boar?.475f:.351f)*Cos(a)*rad,.83f+(boar?.46f:.36f)*Sin(a)*rad,z);
                    Vector3 end=start+new Vector3(.076f*Cos(a),.096f*Sin(a)-.075f,-.18f-.092f*Sin(k*64));
                    body.Spindle(start,end,.032f,.001f,k%6==0?ash:hide,4);
                }
                face.Ball(new(0,-.2f,.306f),new(.151f,.047f,.219f),claw);
                Teeth(-.157f,.508f,.122f,9);
                Eyes(.02f,.222f,.143f,.029f,eyes);
            }
            for(int k=0;k<13;k++)
            {
                float z=.51f-k*.094f;
                body.Curve(new(0,1.13f-z*z*.14f,z),new(0,1.42f,z-.09f),new(0,1.35f+.128f*Cos(k*.27f),z-.24f),.078f,.001f,boar?ash:claw);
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
                    face.Curve(new(.052f*s,.044f,.292f),new(.219f*s,.141f,.221f),new(.293f*s,.159f,.07f),.042f,.005f,boar?ash:bone);
                    face.Spindle(new(s*.18f,.136f,0),new(s*.43f,.296f,-.137f),.089f,.001f,hide);
                    if(boar)
                    {
                        face.Curve(new(s*.12f,-.18f,.34f),new(s*.48f,-.13f,.5f),new(s*.31f,.23f,.45f),.061f,0,bone,14);
                        face.Curve(new(s*.178f,-.148f,.25f),new(s*.38f,-.025f,.3f),new(s*.356f,.142f,.266f),.046f,0,bone);
                    }
                    else
                    {
                        face.Curve(new(.117f*s,.17f,0),new(.49f*s,.31f,-.14f),new(.61f*s,1.01f,-.36f),.085f,.001f,bone,14);
                        for(int k=0;k<5;k++)
                        {
                            float t=k*.131f;
                            face.Curve(new((.25f+t*.58f)*s,.259f+t,-.065f-t*.46f),new((.44f+t*.65f)*s,.316f+t,-.13f),
                                new((.55f+t*.6f)*s,.54f+t,.06f-.49f*t),.039f,.001f,bone);
                        }
                    }
                    for(int j=0;j<2;j++)
                    {
                        var leg=new Shape();
                        float bend=j==0?.112f:-.154f;
                        leg.Ball(new(0,-.139f,0),new(.157f,.274f,.195f),hide);
                        leg.Spindle(new(0,-.24f,0),new(0,-.502f,bend),.129f,.069f,hide,12);
                        leg.Ball(new(0,-.5f,bend),new(.088f,.107f,.084f),claw);
                        leg.Spindle(new(0,-.5f,bend),new(.022f*s,-.777f,.035f),.069f,.051f,claw,12);
                        for(int toe=-1;toe<=1;toe++)leg.Curve(new(.036f*toe,-.767f,.038f),new(.054f*toe,-.805f,.163f),new(.058f*toe,-.84f,.186f),.056f,.01f,coal);
                        Limb(leg,new(s*.259f,.842f,j==0?-.47f:.41f),"Leg");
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
        else
        {
            bool specter=kind==Species.Mourner;
            Color hide=specter?coal:ash;
            neck=new(0,1.832f,.126f);
            body.Band(hide,36,.067f,(.73f,.263f,.245f,0),(1.22f,.283f,.21f,0),(1.61f,.536f,.316f,0),(1.78f,.293f,.15f,0));
            face.Ball(Vector3.zero,new(.214f,.267f,.217f),specter?coal:ash,22);
            face.Ball(new(0,-.13f,.111f),new(.127f,.138f,.132f),claw);
            face.Spindle(new(0,.074f,.217f),new(0,-.17f,.315f),.071f,.01f,bone);
            Eyes(.016f,.202f,.089f,.023f,specter?frost:eyes);
            Teeth(-.139f,.258f,.11f,7);
            if(specter)
            {
                // A scalloped silk cowl with a deep opening and a torn train.
                Vector3 Fold(float a,float t)
                {
                    float w=.286f+.351f*t+.011f*Sin(23*a+2*t);
                    float y=2.17f-1.65f*t-.44f*Pow(t,3)*(.63f+.26f*Sin(17*a)+.17f*Sin(a*33));
                    return new(w*Sin(a),y,.03f+(.299f+.223f*t)*Cos(a)-.36f*t*t);
                }
                for(int j=0;j<62;j++)
                {
                    float a=.87f+4.54f*j/62,b=.87f+4.54f*(j+1)/62;
                    for(int k=0;k<7;k++)
                    {
                        float t=k/7f,u=(k+1)/7f;
                        var color=j<2||j>=60?iron:k==6?new Color(.057f,.029f,.025f,.23f):coal;
                        body.Ribbon(Fold(a,t),Fold(a,u),Fold(b,u),Fold(b,t),color);
                    }
                }
                face.Ball(new(0,.12f,-.083f),new(.299f,.291f,.276f),coal,30);
                for(int s=-1;s<=1;s+=2)
                {
                    face.Curve(new(0,.346f,.125f),new(.303f*s,.311f,.148f),new(.224f*s,-.163f,.177f),.08f,.062f,coal,15,10);
                    face.Curve(new(0,.312f,.204f),new(.305f*s,.236f,.227f),new(.21f*s,-.282f,.198f),.014f,.009f,iron,21);
                    for(int f=0;f<10;f++)
                    {
                        float x=s*(.149f+.008f*f);
                        face.Curve(new(x,.11f,.131f),new(x*1.28f,-.152f,.269f),new(x*1.29f,-.414f+.115f*Cos(f),.183f),.015f,.002f,f%4==1?iron:coal);
                    }
                }
            }
            else
            {
                // Course the shoulders and breast in chipped, overlapping slabs.
                for(int row=0;row<5;row++)
                for(int j=0;j<9;j++)
                {
                    float a=(j-4)*.323f+row*.056f;
                    float y=1.602f-.135f*row-.124f*Cos(a);
                    float d=.465f-.03f*row;
                    body.Ball(new(d*Sin(a),y,.349f*Cos(a)),new(.129f,.141f,.085f),
                        (j+row)%5==0?claw:ash,7,Quaternion.Euler(-16,a*Rad2Deg,j*23));
                }
                face.Spindle(new(0,.14f,0),new(0,.259f,-.07f),.292f,.217f,claw,10);
                face.Spindle(new(0,.214f,-.064f),new(0,.342f,-.069f),.282f,.311f,ash,10);
            }
            foreach(int s in new[]{-1,1})
            {
                face.Curve(new(s*.004f,.049f,.229f),new(s*.112f,.106f,.288f),new(s*.202f,.139f,.042f),.042f,.071f,specter?iron:ash,12,7);
                face.Curve(new(s*.036f,-.04f,.201f),new(s*.181f,-.058f,.211f),new(s*.148f,-.253f,.054f),.031f,.004f,specter?claw:ash,11);
            }
            for(int k=-4;k<=4;k++)
            {
                float a=k*.32f;
                if(specter)
                    face.Curve(new(.229f*Sin(a),.148f,.153f*Cos(a)),new(.352f*Sin(a),.358f,.121f*Cos(a)),new(.438f*Sin(a),.468f+.118f*Cos(k*2),-.048f),.035f,.002f,iron,14);
                else
                    face.Spindle(new(.237f*Sin(a),.28f,.204f*Cos(a)-.064f),new(.248f*Sin(a),.38f+.04f*Cos(2*k),.213f*Cos(a)-.068f),.041f,.044f,ash,5);
            }
            if(specter)
            {
                body.Band(coal,72,.106f,(.05f,.429f,.398f,-.195f),(.44f,.36f,.314f,-.09f),(1.21f,.29f,.212f,0));
                for(int j=0;j<25;j++)
                {
                    float a=j*PI*2/25;
                    body.Curve(new(.274f*Sin(a),1.17f,.231f*Cos(a)),new(.332f*Sin(a),.682f,.358f*Cos(a)),new(.495f*Sin(a),.061f+.12f*Sin(j),.41f*Cos(a)-.27f),.051f,.005f,j%3==0?iron:coal);
                }
            }
            foreach(int s in new[]{-1,1})
            {
                for(int k=0;k<(specter?8:2);k++)
                {
                    float h=1.68f-k*.091f;
                    body.Curve(new(.019f*s,h-.082f,.277f),new(.44f*s,h,.369f),new(.29f*s,h+.07f,0),specter?.022f:.054f,.01f,specter?bone:iron);
                }
                var arm=new Shape();
                arm.Spindle(Vector3.zero,new(.116f*s,-.491f,0),.17f,.112f,hide);
                for(int i=0;i<5;i++)
                {
                    var at=new Vector3((.065f+i*.048f)*s,-i*.185f,.13f*i);
                    if(i>0)arm.Spindle(at+new Vector3(-.05f*s,.193f,-.137f),at,specter?.102f:.191f,specter?.083f:.168f,hide,7);
                    arm.Ball(at,new Vector3(.91f,1.3f,1)*(specter?.116f:.236f-i*.01f),hide,9,Quaternion.Euler(21,i*31,17));
                    if(specter)
                    {
                        for(int j=-2;j<=2;j++)
                            arm.Curve(at+new Vector3(s*.031f,.014f,j*.035f),at+new Vector3(s*.159f,-.194f,-.134f),at+new Vector3(s*.206f,-.57f+.164f*Cos(5*i+j),-.357f+j*.035f),.049f,.004f,j==0?iron:coal,8);
                    }
                    else
                    {
                        arm.Spindle(at,at+new Vector3(.293f*s,.094f,0),.182f,.125f,ash,5);
                        for(int j=-1;j<=1;j++)
                            arm.Ball(at+new Vector3(j*.104f*s,0,.134f),new(.106f,.153f,.096f),j==1?iron:ash,7,Quaternion.Euler(32,i*41,j*32));
                    }
                    arm.Curve(new(.254f*s,-.72f,.46f),new(.3f*s,-.88f,.32f+i*.064f),new(.188f*s,-1.1f,.3f+i*.069f),.042f,.006f,bone);
                }
                Limb(arm,new(s*.431f,1.653f,0),"Claw");
                if(!specter)
                {
                    var leg=new Shape();
                    leg.Spindle(Vector3.zero,new(0,-.91f,.026f),.218f,.158f,ash,9);
                    for(int k=0;k<5;k++)leg.Ball(new(0,-k*.216f,.09f*Sin(k)),new(.203f,.249f,.232f),k==2?iron:ash,13);
                    leg.Ball(new(0,-.954f,.103f),new(.207f,.121f,.337f),ash);
                    Limb(leg,new(.23f*s,1.04f,0),"Leg");
                }
            }
            body.Gem(new(0,1.43f,.33f),.128f,specter?frost:eyes);
        }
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
