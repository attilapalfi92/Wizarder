using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class HangingAbbey
{
    sealed partial class Works
    {
        // The cantors sang against a rank of wind pipes. There are seven
        // independent wind chests. Strike a chest to bring its pipes down.
        void Organ()
        {
            Tower(0,166.3f,87,4.82f,1,"Belfry of the lost voice");
            foreach(int k in Sides)Tower(15.23f*k,162.6f,49.3f,2.86f,k+1,"Cantor's needle");
            for(int j=-3;j<=3;j++)
            {
                var baseAt=P(j*3.69f,0,160.85f-.48f*Abs(j));
                var plinth=new Masonry();
                float h=2.93f+.47f*Abs(j);
                plinth.Block(U*h*.5f-U*.38f,new(3.72f,h+.85f,4.13f),Ash);
                plinth.Block(U*h,new(3.86f,.61f,4.34f),Bone,1.07f);
                plinth.Block(U*(h-.52f),new(3.72f,.152f,4.31f),Gold);
                plinth.Block(U*.33f+F*.4f,new(3.79f,.833f,5.02f),Grey,.896f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var q=F*2.108f+R*sign*.89f;
                    plinth.Block(q+U*h*.465f,new(1.41f,h*.557f,.169f),Red);
                    Lancet(plinth,q+U*h*.509f,.62f,1.06f,.138f,.39f,Gold,4);
                    Column(plinth,q+U*h*.478f,.166f,h*.43f,Bone,.843f);
                }
                var basePart=Place(plinth,"Cantor's dais",baseAt,6);
                var rank=new Masonry();
                var glow=new LanternGlass();
                for(int i=-2;i<=2;i++)
                {
                    var q=U*(h+.295f)+R*i*.694f+F*(1.401f-.34f*Abs(i));
                    float rise=Abs(j) switch{0=>20.63f,1=>12.67f,2=>15.7f,_=>20.37f};
                    float len=rise-1.18f*Abs(i)+.19f*i;
                    Column(rank,q+U*1.21f,.126f,2.46f,Iron,2.04f);
                    Column(rank,q+U*(2.42f+len*.5f),.352f,len,i==0 || j==0?Gold:Jade,.987f,10);
                    Column(rank,q+U*(2.82f+len),.36f,.83f,Gold,1.27f,10);
                    foreach(float y in new[]{2.42f,4.08f,1.95f+len})
                        Column(rank,q+U*y,.383f,.199f,Gold);
                    rank.Block(q+U*3.18f+F*.325f,new(.414f,.94f,.085f),Iron,.636f);
                    rank.Block(q+U*3.13f+F*.373f,new(.155f,.64f,.041f),i==0?Opal:Amber,.38f);
                }
                foreach(float y in new[]{h+.37f,h+4.95f,h+10.62f})
                    rank.Block(U*y+F*.79f,new(3.72f,.29f,1.17f),Iron);
                Light(rank,glow,U*(h+1.43f)+F*2.04f,1.82f,Fire);
                var pipes=Place(rank,"Vesper pipes",baseAt,4,0,basePart,Fabric.Iron,glow);
                if(j!=0)continue;
                var crown=new Masonry();
                var aureole=new LanternGlass();
                var centre=U*14.66f+F*2.63f;
                Rose(crown,centre,5.17f,12,true);
                Hoop(crown,centre,5.74f,.183f,.362f,Gold,36);
                for(int v=0;v<24;v++)
                {
                    var dir=Ring(v*Tau/24);
                    var end=centre+dir*(v%3==0?8.16f:6.74f);
                    crown.Rib(centre+dir*5.14f,end,.29f,.028f,v%3==0?Bone:Gold,6);
                    crown.Rib(centre+dir*5.07f,centre+dir*5.32f,.161f,.148f,Amber,6);
                }
                foreach(int side in Sides)
                {
                    crown.Rib(centre-F+R*side*1.3f,centre+U*6.6f+R*side*8.4f,.136f,.137f,Iron);
                    crown.Rib(centre-F+R*side*1.3f,centre-U*4.2f+R*side*10.35f,.18f,.139f,Iron);
                }
                aureole.Add(centre+F,9.23f,Amber*.49f,LanternGlass.Kind.Halo);
                Place(crown,"The Cantor's halo",baseAt,4,0,pipes,Fabric.Iron,aureole);
            }
        }
        // The altar is on a surviving floor slab. Pews on adjacent slabs
        // should fall with them when the player opens a hole to the crypt.
        void Stall(int sign,int row,float south,bool ruin)
        {
            var pew=new Masonry();
            var glow=new LanternGlass();
            float width=ruin?3.12f:5.07f;
            float x=sign*(ruin?6.041f:5.404f);
            foreach(int end in Sides)
            {
                var leg=R*end*(width*.5f-.086f);
                pew.Block(leg+U*.419f,new(.185f,.83f,1.021f),Oak,.94f);
                Column(pew,leg+F*.323f+U*.671f,.124f,1.34f,Oak);
                Column(pew,leg+F*.323f+U*1.44f,.135f,.357f,Gold,.096f,6);
                pew.Block(leg+U*.078f,new(.327f,.193f,1.18f),Iron);
                if(end==-sign && !ruin && row%2==0)
                    Light(pew,glow,leg-F*.19f+U*1.096f,.457f,Fire);
            }
            var ebony=new Color(.063f,.042f,.036f);
            int seed=17*row+sign+3;
            for(int i=0;i<3;i++)
            {
                var q=F*((i-1)*.264f)+U*.511f;
                var wide=R*width*.497f;
                var rise=U*.069f;
                CutStone(pew,i==0&&ruin?ebony:Oak,-8,F*.256f,q-wide-rise,q-wide+rise,q+wide+rise,q+wide-rise);
            }
            // A split backboard exposes daylight and leaves a ragged row of
            // splinters. Broken rails never bridge an absent panel.
            int panels=ruin?3:5;
            int crack=ruin?1:row==0?1:seed%8;
            float pitch=(width-.293f)/panels;
            for(int k=0;k<panels;k++)
            {
                float x0=(k+.5f-panels*.5f)*pitch;
                var q=R*x0+F*.298f+U*.533f;
                if(k==crack || ruin && k==1+sign)
                {
                    for(int i=0;i<6;i++)
                    {
                        var foot=q+R*((i/6f-.5f)*pitch);
                        var span=R*(pitch/6.02f);
                        float h=.25f+.18f*Sin(seed+5*i)+.32f*Abs(i/2.5f-1);
                        CutStone(pew,i%3==0?Oak:ebony,-8,F*.154f,foot,foot+span,
                            foot+span+U*h,foot+U*(h*.42f));
                    }
                    var chip=q+U*.074f-F*.41f;
                    pew.Block(chip,new(.83f,.069f,.114f),Oak,.82f,4,-25*sign);
                    pew.Block(chip+U*.039f+R*.18f,new(.457f,.072f,.069f),Gold,.57f,4,34);
                    continue;
                }
                bool scorched=ruin || k==crack-sign;
                var half=R*(pitch*.492f);
                var rise=U*.904f;
                CutStone(pew,scorched?ebony:Oak*(.862f+.217f*Cos(k+seed)),-8,F*.157f,
                    q-half,q+half,q+half+rise,q-half+rise);
                pew.Block(q+rise,new(pitch,.104f,.241f),scorched?Rust:Gold,.93f);
                var centre=q+F*.093f+U*.391f;
                var a=R*(pitch*.382f);
                var footPanel=centre-U*.294f;
                var top=centre+U*.358f;
                Stone(pew,scorched?Ash:Red,F*.058f,footPanel-a,footPanel+a,
                    centre+a+U*.17f,top,centre-a+U*.17f);
                var fleur=centre+F*.039f;
                Stone(pew,scorched?Rust:Gold,F*.041f,fleur-U*.209f,fleur+R*.111f,
                    fleur+U*.261f,fleur-R*.111f);
                if(!scorched)
                {
                    Beam(pew,top+F*.026f,centre+a+U*.171f+F*.026f,.04f,.053f,Gold);
                    Beam(pew,top+F*.026f,centre-a+U*.171f+F*.026f,.04f,.053f,Gold);
                }
            }
            if(crack<panels)
            {
                // Scorched fragments inside the footprint drop with the stall.
                for(int i=0;i<(ruin?12:8);i++)
                {
                    var q=R*(.323f*width*Cos(i*3.47f+seed))+F*(.334f*Sin(7*i+seed));
                    pew.Block(q+U*.007f,new(.723f,.038f,.331f),i%3==0?Ash:Flint,.75f,6,13*i);
                    pew.Block(q+U*.036f,new(.436f,.034f,.073f),i%4==2?Rust:Oak,.737f,4,27*i);
                }
            }
            int j=FloorToInt((south-42)/9.5f);
            Place(pew,"Oak choir stall",P(x,.063f,south),2,ruin?16*sign:0,deck[sign<0?2:3,j],Fabric.Wood,glow);
        }
        void Votives(Vector3 p,float turn,Section floor=null)
        {
            var altar=new Masonry();
            var glow=new LanternGlass();
            altar.Block(U*.135f,new(3.41f,.315f,1.68f),Ash,.886f);
            altar.Block(U*.671f,new(2.81f,.872f,1.323f),Grey,.921f);
            altar.Block(U*1.107f,new(3.03f,.136f,1.526f),Gold);
            altar.Block(U*1.256f,new(3.347f,.181f,1.68f),Pearl);
            altar.Block(F*.806f+U*.893f,new(1.08f,1.02f,.094f),Red,.973f);
            Rose(altar,F*.89f+U*.916f,.328f,7,false);
            for(int n=0;n<19;n++)
            {
                float height=.236f+.71f*Repeat(Sin(n*5.1f)*523.23f,1);
                var q=R*1.398f*Sin(n*1.67f)+F*.563f*Cos(n*1.19f)+U*1.34f;
                Column(altar,q+U*(height*.5f),.093f,height,Bone,.964f,6);
                Column(altar,q+U*(height+.07f),.055f,.186f,Fire,.146f,5);
                if(n%4==0)glow.Add(q+U*height,.826f,Fire*.369f,LanternGlass.Kind.Halo);
            }
            Place(altar,"Altar of petitions",p,4,turn,floor,Fabric.Stone,glow);
        }
        // Cloister cemeteries are broken up into small independent graves.
        void Memorial(float x,float south,int index)
        {
            var slab=new Masonry();
            float size=.872f+.25f*Sin(index*2.72f);
            float height=1.6f*size;
            slab.Block(U*.025f-F*.736f,new(1.44f,.342f,3.14f),Grey,.895f);
            slab.Block(U*.218f-F*.765f,new(1.172f,.085f,2.832f),Ash);
            slab.Block(U*.371f,new(1.428f,.513f,1.54f),Flint,.734f);
            slab.Block(U*(.5f*height+.534f),new(1.08f,height,.473f),Grey,.937f);
            var q=U*(height+.51f);
            Lancet(slab,q,.438f,.81f,.158f,.56f,Bone,5);
            Beam(slab,q-U*.718f+F*.269f,q+U*.61f+F*.269f,.144f,.152f,Bone);
            if(index%3!=1)
            {
                Hoop(slab,q+F*.271f,.302f,.098f,.15f,Gold,10);
                slab.Block(q+F*.421f,new(.158f,.338f,.142f),index%4==0?Amber:Gold,.538f,6);
            }
            for(int i=0;i<3;i++)
                slab.Block(U*(.72f+i*.119f)+F*.24f,new(.52f-.063f*i,.044f,.033f),Iron);
            Place(slab,"Monk's grave",P(x,0,south),3,12.13f*Sin(index*1.6f));
        }
        partial void Furnish()
        {
            Organ();
            ArenaInlay.Lay(props,parent,Boss,false);
            float[] rows={47,54,57,64,67,75,85,88,97,100,109};
            foreach(int side in Sides)
            {
                for(int n=0;n<rows.Length;n++)
                {
                    if(n==0 && side==-1 || n==5 && side==1 || n==7 && side==-1)continue;
                    Stall(side,n,rows[n],(n+side)%4==0);
                }
                Votives(P(5*side,.067f,115),0,deck[side<0?2:3,7]);
                Votives(P(6.41f*side,0,155.68f),-side*17);
                Votives(P(6.49f*side,-10,106.6f),-side*27);
                for(int k=0;k<3;k++)
                {
                    int start=k==0?19:k==1?77:138;
                    for(int i=0;i<7;i++)
                    {
                        float x=side*(65.69f+4.37f*(i%3))+.44f*Sin(i*.61f);
                        float s=start+6.32f*(i/3)+.711f*Cos(k*1.3f+i);
                        Memorial(x,s,8*k+i+side);
                    }
                }
            }
        }
    }
}

internal sealed partial class ReviewObjects
{
    static partial void DungeonAnnex(Annex a)
    {
        a.Group("The Hanging Abbey",9,108,new Vector2(-778,-1150),0,.213f,16,
            "Stair belfry","Thorn belfry","Cloister spire","Narthex","Vesper rose","Clerestory glass",HangingAbbey.Lattice,
            HangingAbbey.Via,HangingAbbey.Medallion,HangingAbbey.Drift);
        a.Group("The vesper organ",21,108,new Vector2(-778,-1277),0,.314f,14,
            "Cantor's dais","Vesper pipes","The Cantor's halo");
        a.Group("The hanging pyx",31,108,new Vector2(-778,-1196),0,.589f,4,
            "Six chains","The hanging pyx");
        a.Sample("Altar of petitions",39,108,"Altar of petitions",1,180);
        a.Sample("Clerestory glass",-13.5f,168,"Clerestory glass",.84f,180);
        a.Group("Ossuary and processional",-22.5f,168,new Vector2(-778,-1229.75f),0,.316f,6.4f,
            "Ossuary niche","Processional floor");
        a.Group("Crypt stair beacons",9,132,new Vector2(-830.17f,-1178),-90,.855f,5,
            "Ossuary stair post");

        // Reassemble contiguous bays from the live abbey. Keep each
        // vault and stair with its working supports, including the
        // separate high arches that can be shot out from under a span.
        Vector2 Abbey(float x,float south)
        {
            var at=HangingAbbey.P(x,0,south);
            return new(at.x,at.z);
        }
        a.Group("Porta Vespera",-37,192,Abbey(0,6),0,.172f,13.5f,
            "Porta Vespera","Processional tower","Thorn belfry","Cloister spire",HangingAbbey.Via,HangingAbbey.Drift);
        a.Group("Abbey curtain and watch",-26.2f,192,Abbey(-79,12),-37,.224f,11.33f,
            "Abbey curtain","Abbey bartizan","Thorn belfry","Cloister spire");
        a.Group("The riven nave",-11.5f,192,Abbey(0,42),0,.168f,10.2f,
            "Nave shaft","Crown vault","Flying buttress","Riven roof");
        a.Group("Transept and aisle",10,192,Abbey(30,44),90,.342f,8.98f,
            "Aisle roof","Transept arch","Vesper aisle","Clerestory glass");
        a.Group("Belfry of the lost voice",19,192,Abbey(0,164),0,.133f,15.84f,
            "Belfry of the lost voice","Cantor's needle","Thorn belfry","Cloister spire");
        a.Sample("The chancel doors",27.3f,192,HangingAbbey.Choir,.677f,180);
        a.Group("Western postern",37.3f,192,Abbey(-57,40),0,.195f,18,
            "Abbey postern","Abbey curtain");

        a.Group("Processional stair",-35,204,Abbey(31,23),0,.249f,26.24f,
            "Gallery portal","Gallery pier","Processional stair","Abbey gallery");
        a.Group("Cloister return",-22,204,Abbey(-41,141),180,.312f,16,
            "Cloister return","Gallery pier");
        a.Group("Choir return",-9.3f,204,Abbey(31,155),0,.303f,4.5f,
            "Choir return","Gallery pier");
        a.Group("Bell stair",9.3f,204,Abbey(-58,76),90,.322f,10.2f,
            "Bell stair","Gallery pier");
        a.Group("The sky bridge",22,204,Abbey(14.5f,106),0,.256f,15.8f,
            "Sky bridge","Sky pier");
        a.Group("The vesper bridge",35.5f,204,Abbey(-9.5f,80),0,.296f,9.84f,
            "The vesper bridge",HangingAbbey.Bearing);

        a.Group("The painted saints",-35,216,Abbey(0,52),180,.77f,2.35f,
            "The first burial",HangingAbbey.SecretDoors[0]);
        a.Group("Crypt side aisle",-19,216,Abbey(-18,68),0,.516f,9.35f,
            "Ossuary arch","Recumbent saint","Underpass abutment");
        a.Group("Monks' graves",-7.6f,216,Abbey(-70,19),0,.62f,5.1f,
            "Monk's grave");
        a.Group("Splintered choir stalls",13,216,Abbey(-5.78f,55.5f),180,.792f,2.5f,
            "Oak choir stall","Vault floor");
        a.Group(ArenaInlay.Rose,22,216,Abbey(0,145),0,.305f,.4f,ArenaInlay.Rose);
        a.Group("Gable reliquary",31,216,Abbey(63,106),-90,.693f,2.6f,
            "Gable chapel",HangingAbbey.SecretDoors[1]);
    }
}
