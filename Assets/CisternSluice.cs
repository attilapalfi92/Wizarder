using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Course=Structures.Section;

internal static partial class Cistern
{
    internal const string Wheel="Balance of spans",Frame="Sluice bastion",Bar="A drowned yardstick";
    internal static Vector3 LinkAt=>P(19.94f,3.62f,30.72f);
    internal static Vector3 GrilleAt=>P(22,.83f,34);
    sealed partial class Works
    {
        // The timber crossing hangs from the same balance as the iron
        // grating. A direct breach leaves the route above intact. A shot
        // through the glass link sacrifices the upper path instead.
        partial void Sluice()
        {
            Course first=null,second=null;
            foreach(int sign in new[]{-1,1})
            {
                var tower=new Masonry();
                var lights=new LanternGlass();
                var p=P(22,0,34+sign*5.2f);
                tower.Block(U*2.67f,new(3.22f,8.68f,2.81f),Pink,.83f);
                tower.Block(-U*.36f,new(3.68f,1.76f,3.12f),Umber,.92f);
                tower.Block(U*7.48f,new(3.31f,1.42f,3.17f),Limestone,1.17f);
                tower.Block(U*8.21f,new(3.84f,.39f,3.81f),Cobalt);
                tower.Block(U*8.53f,new(3.54f,.27f,3.52f),Gold,.81f);
                Drum(tower,U*8.62f,3.67f,1.12f,Glaze,.682f,12);
                Drum(tower,U*12.21f,.34f,1.043f,Bronze,.883f);
                Lamp(tower,lights,U*13.04f,.688f,Ice);
                for(int i=-1;i<=1;i+=2)
                {
                    var column=V(i*1.31f,0,sign*1.02f);
                    Drum(tower,column,7.17f,.385f,Glaze,.723f,10);
                    for(int k=0;k<5;k++)
                        Drum(tower,column+U*(.13f+1.62f*k),.18f,.421f,Gold,.914f);
                }
                var section=Place(tower,Frame,p,7,lamps:lights);
                if(sign<0)first=section;else second=section;
            }
            var scale=new Masonry();
            scale.Block(U*.5f,new(1.97f,1.03f,11.84f),Ink);
            scale.Block(U*1.07f,new(2.24f,.24f,12.37f),Ivory,1.044f);
            for(int side=-1;side<=1;side+=2)
            {
                scale.Block(V(side*1.02f,.38f,0),new(.193f,.67f,10.3f),Glaze);
                for(int j=-19;j<=19;j++)
                {
                    float h=j%4==0?.579f:j%2==0?.36f:.204f;
                    scale.Block(V(side*1.137f,.04f+h*.5f,j*.25f),new(.107f,h,.064f),j%4==0?Gold:Ivory);
                }
            }
            // A great toothed wheel runs transversely above the lock.
            var hub=V(-1.17f,2.59f,0);
            Rim(scale,hub,S,U,1.3f,.32f,.286f,Bronze,28);
            Rim(scale,hub-E*.164f,S,U,1.43f,.061f,.084f,Gold,28);
            for(int i=0;i<28;i++)
            {
                var arm=Cos(Tau*i/28)*S+Sin(Tau*i/28)*U;
                scale.Rib(hub+1.55f*arm,hub+arm*1.79f,.139f,.124f,Gold,5);
                if(i%2==0)scale.Rib(hub,hub+arm*1.346f,.104f,.058f,Patina);
            }
            scale.Rib(hub-E*.375f,hub+E*2.69f,.328f,.31f,Copper,12);
            for(int i=-1;i<=1;i+=2)
            {
                var axis=hub+E*(1.15f+i*1.24f);
                scale.Rib(axis,axis+S*1.03f-U*1.777f,.171f,.329f,Bronze,6);
                scale.Rib(axis,axis-S*1.03f-U*1.777f,.171f,.329f,Bronze,6);
            }
            var balance=Place(scale,Wheel,P(22,6.94f,34),5,first);
            second.above.Add(balance);

            var cable=new Masonry();
            var linkLight=new LanternGlass();
            Rim(cable,Vector3.zero,S,U,.18f,.299f,.386f,Ruby,12);
            Rim(cable,E*.12f,S,U,.459f,.09f,.131f,Gold,12);
            // A solid lens gives the ring a hittable front face, even
            // for a shot passing straight through its centre.
            var lens=new Vector3[12];
            for(int i=0;i<lens.Length;i++)
            {
                float angle=Tau*i/lens.Length;
                lens[i]=-.23f*E+.271f*(S*Cos(angle)+U*Sin(angle));
            }
            Solid(cable,Ruby,E*.41f,lens);
            cable.Rib(U*.412f,U*3.65f,.081f,.081f,Gold,8);
            cable.Rib(U*3.65f,V(1.12f,3.65f,0),.106f,.134f,Bronze);
            cable.Rib(-U*.43f,-U*1.43f,.108f,.084f,Copper,8);
            // Anchor the eye at the bastion, clear of the path swept
            // by the iron when the grille itself receives the impact.
            cable.Rib(-U*1.43f,V(1.21f,-1.43f,-1.31f),.121f,.117f,Bronze);
            linkLight.Add(-E*.27f,1.48f,Ruby,LanternGlass.Kind.Halo);
            var latch=Place(cable,Link,LinkAt,1,balance,Fabric.Glass,linkLight);
            latch.kgPerMetre=12;

            var bars=new Masonry();
            for(int i=-7;i<=7;i++)
            {
                var a=V(0,-1.29f,.512f*i);
                bars.Block(a+U*3.66f,new(.266f,7.334f,.221f),i%2==0?Bronze:Ink);
                for(int j=0;j<3;j++)
                    bars.Block(a+U*(1.94f+j*1.79f),new(.335f,.31f,.334f),Patina,1,6);
            }
            for(int j=0;j<5;j++)
                bars.Block(V(0,-1.18f+1.79f*j,0),new(.312f,.19f,7.862f),Copper);
            var medallion=V(-.167f,2.63f,0);
            Rim(bars,medallion,S,U,1.22f,.22f,.18f,Gold);
            for(int i=-1;i<=1;i+=2)
                bars.Rib(medallion,medallion+S*i*.831f+U*.874f,.131f,.174f,Glaze);
            bars.Rib(medallion,medallion-U*1.24f,.133f,.174f,Gold);
            // A low sealed plate stops bolts from slipping through bars.
            bars.Block(V(0,-.044f,0),new(.173f,2.427f,7.762f),Patina);
            // Weigh an open lattice by the lengths of the bars instead
            // of treating its seven-metre air space as solid iron.
            Place(bars,Grille,P(22,0,34),3,latch,Fabric.Iron).kgPerMetre=47;

            var weight=new Masonry();
            Drum(weight,-1.081f*U,1.14f,.21f,Gold,3.16f,8);
            Drum(weight,.032f*U,.263f,.683f,Patina,.97f,8);
            Drum(weight,.268f*U,.67f,.652f,Bronze,.269f,8);
            weight.Rib(U*.95f,U*3.96f,.083f,.083f,Copper);
            Place(weight,Counterweight,P(23.1f,3.11f,34),3,latch,Fabric.Iron);

            var walk=new Masonry();
            // Solid 60 cm keel, with the timber ties above it.
            walk.Block(-U*.372f,new(4.8f,.504f,12.04f),Teak);
            for(int k=0;k<26;k++)
            {
                var c=S*(-6+(k+.5f)*12/26);
                walk.Block(c-U*.068f,new(4.81f,.141f,.454f),k%3==0?Teak:Pine);
                for(int sign=-1;sign<=1;sign+=2)
                    Drum(walk,c+E*(sign*1.86f),.021f,.048f,Bronze);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                var edge=E*(sign*2.23f);
                walk.Block(edge-U*.627f,new(.39f,.497f,12),Bronze);
                walk.Block(V(0,-.635f,sign*4.66f),new(5.03f,.378f,.343f),Copper);
                Baluster(walk,edge-S*5.97f,edge+S*5.97f,.832f);
            }
            Place(walk,Span,P(16,Gallery,34),2,latch,Fabric.Wood);

            // Hinged stays stop just outside the playable width. Link,
            // deck and weight are separate bodies when the bearing fails.
            // The two stays fall separately. A combined convex hull
            // would fill the gap between them with an invisible wall.
            foreach(int side in new[]{-1,1})
            {
                var brace=new Masonry();
                brace.Rib(V(-1,1,side*4.66f),V(-3.68f,3.03f,side*4.66f),.149f,.116f,Copper,7);
                brace.Rib(V(-1,.36f,side*4.66f),V(-3.68f,2.48f,side*4.66f),.131f,.073f,Gold);
                Place(brace,Bar,P(22,6.94f,34),2,latch,Fabric.Iron).kgPerMetre=31;
            }
        }
    }
}
