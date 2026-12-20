using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class HeartwoodBarrow
{
    const string GateStone="Pillar of the stag",GateHead="Antlered lintel",Lintel="Thorn pediment",
        Tomb="The thorn chamber",Sod="Turf roof",Doorpost="Mossy jamb";
    sealed partial class Builder
    {
        // In the Barrow the two swept horns mark a threshold. The pierced
        // amber star between them lights a passage even in deep shade.
        static void Antlers(Masonry m,LanternGlass lamps,Vector3 p,float size,bool spirit=false)
        {
            void Branch(int side)
            {
                Vector3 V(float x,float y,float z=0)=>p+size*(X*(side*x)+U*y+N*z);
                var crown=new[]{
                    V(.031f,0),V(.791f,.183f),V(1.271f,.742f,.131f),V(2.102f,.962f,.23f),
                    V(2.94f,1.631f,.321f),V(3.28f,2.52f,.37f),V(3.13f,3.473f,.24f)
                };
                Bend(m,crown,new[]{size*.219f,size*.186f,size*.192f,size*.154f,
                    size*.141f,size*.091f,size*.022f},Brass,8);
                void Tine(int origin,Vector3 joint,Vector3 tip)=>
                    Bend(m,new[]{crown[origin],joint,tip},
                        new[]{size*.143f,size*.099f,size*.014f},Gold,7);
                Tine(1,V(1.012f,.834f,.075f),V(.88f,1.401f,.031f));
                Tine(2,V(1.681f,1.491f,-.11f),V(1.512f,2.326f,-.07f));
                Tine(3,V(2.378f,1.688f,.195f),V(2.328f,2.836f,.172f));
                Tine(4,V(3.616f,1.925f,.071f),V(3.991f,2.514f,-.01f));
                Tine(5,V(2.841f,3.132f,.573f),V(2.396f,3.473f,.452f));
                Rod(m,V(.173f,.068f,.17f),V(.813f,.229f,.134f),size*.076f,size*.064f,Gold,6);
            }
            Branch(-1);Branch(1);
            Hoop(m,p,X,U,size*.629f,size*.14f,size*.212f,DarkGold,18);
            Hoop(m,p+N*(size*.117f),X,U,size*.552f,size*.073f,size*.101f,Gold,18);
            var tint=spirit?Wisp:Fire;
            var core=p+N*(size*.228f);
            Rod(m,core-U*(size*.41f),core,size*.012f,.186f*size,tint);
            Rod(m,core,core+U*(size*.41f),size*.186f,.012f*size,tint);
            lamps.Add(core,size*2.31f,tint*.74f,LanternGlass.Kind.Halo);
            lamps.Add(core,size*.667f,tint*.43f);
        }

        void Portal(Vector3 at,float yaw,float scale,bool complete)
        {
            var rotation=Quaternion.Euler(0,yaw,0);
            var jambs=new Part[2];
            for(int side=-1;side<=1;side+=2)
            {
                var post=new Masonry();
                var lanterns=new LanternGlass();
                float h=(complete || side<0?7.144f:4.37f)*scale;
                float lean=side*(complete?.089f:.241f);
                Menhir(post,-U*.381f,h+.413f,3.11f*scale,3.568f*scale,Lichen,.697f,lean);
                Menhir(post,-U*.29f,1.214f*scale,3.617f*scale,3.962f*scale,Shale,.927f);
                Menhir(post,U*(h-.406f*scale),.689f*scale,2.926f*scale,3.34f*scale,Limestone,.92f);
                var rib=X*(side*1.962f*scale)-N*.57f;
                Menhir(post,rib-U*.226f,h*.692f,1.826f*scale,3.319f*scale,Shale,.498f,lean*1.47f);
                Menhir(post,rib+X*(side*1.418f*scale)-U*.24f,h*.414f,1.853f*scale,3.244f*scale,
                    Lichen,.513f,lean*2.6f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var q=N*(sign*1.92f*scale)+U*(2.43f*scale);
                    Rod(post,q-N*(sign*.97f*scale),q,.329f*scale,.163f*scale,Oxide);
                    Flame(post,lanterns,q+U*(.19f*scale),1.163f*scale,!complete);
                    for(int i=0;i<3;i++)
                    {
                        float y=3.633f+i*1.006f;
                        if(y*scale>h-.23f*scale)continue;
                        var dot=(U*y+N*(sign*(1.563f-i*.086f)))*scale;
                        Hoop(post,dot,X,U,.431f*scale,.101f*scale,.239f*scale,Brass,11);
                        Rod(post,dot-U*.272f*scale,dot+U*.268f*scale,.044f*scale,.063f*scale,Gold);
                    }
                }
                jambs[(side+1)/2]=Place(post,GateStone,at+rotation*X*(side*5.137f*scale),
                    7,lights:lanterns,yaw:yaw);
            }
            if(!complete)return;
            var m=new Masonry();
            var lights=new LanternGlass();
            Menhir(m,-U*.158f,1.843f,14.094f*scale,3.211f*scale,Shale,.966f,.024f,bevel:.049f);
            m.Block(U*1.59f,new(14.23f*scale,.368f,3.439f*scale),Grass,.961f);
            var face=N*(1.641f*scale);
            m.Block(face+U*.357f,new(11.79f*scale,.147f,.209f),Brass);
            Antlers(m,lights,face+U*.86f,1.365f*scale);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Votive(m,X*(sign*5.23f*scale)+face+U*.731f,2.873f,1.48f,Oxide);
                var ends=X*(sign*6.014f*scale);
                Rod(m,ends+U*1.51f,ends+U*2.614f,.591f,.256f,Shale,9);
                Flame(m,lights,ends+U*2.917f,1.531f);
                Rod(m,ends+U*.813f,ends+U*.813f+face,.231f,.171f,Oxide,8);
            }
            var crown=Place(m,GateHead,at+U*(7.239f*scale),7,jambs[0],lights:lights,yaw:yaw);
            jambs[1].above.Add(crown);
        }

        internal void Thresholds()
        {
            Portal(Gate,0,1,true);
            Portal(Rear,180,.817f,false);
            // Weathered monoliths lead from the fork to the outer walkway.
            Portal(P(25,0,22),-35,.743f,false);
        }

        internal void Chamber()
        {
            var front=P(-9,0,97);
            var hall=new Masonry();var lights=new LanternGlass();
            for(int side=-1;side<=1;side+=2)
            {
                var wall=X*(side*4.15f)-N*4.645f;
                hall.Block(wall+U*2.04f,new(2.4f,4.73f,9.094f),Shale);
                for(int j=0;j<5;j++)
                {
                    var p=X*(side*3.786f)-N*(j*1.673f+1.219f);
                    Menhir(hall,p-U*.238f,4.528f,2.08f,1.672f,j%2==0?Lichen:Limestone,.91f);
                    Rod(hall,p+U*3.248f,p+U*4.217f-X*side*1.741f,.371f,.332f,Shale);
                }
                for(int j=0;j<3;j++)
                {
                    var q=X*(side*2.544f)-N*(2.113f+j*2.41f);
                    hall.Block(q+U*.475f,new(.992f,1.04f,.814f),Shale,.735f);
                    Flame(hall,lights,q+U*1.198f,.792f,true);
                }
            }
            hall.Block(-N*9.081f+U*2.062f,new(8.56f,4.741f,1.991f),Shale);
            var back=-N*7.92f+U*1.691f;
            Hoop(hall,back,X,U,1.731f,.228f,.46f,Brass,24);
            Hoop(hall,back+N*.129f,X,U,1.331f,.077f,.381f,DarkGold,22);
            for(int i=0;i<9;i++)
            {
                var n=X*Sin(Tau*i/9)+U*Cos(Tau*i/9);
                Rod(hall,back+n*1.114f,back+n*1.625f,.069f,.146f,Gold);
                var bud=back+n*1.657f+N*.241f;
                Rod(hall,bud,bud+N*.163f,.106f,.067f,Honey);
                lights.Add(bud+N*.164f,.382f,Honey*.34f,LanternGlass.Kind.Halo);
            }
            var wallPart=Place(hall,Tomb,front,7,lights:lights);

            var piers=new Part[2];
            for(int side=-1;side<=1;side+=2)
            {
                var post=new Masonry();var wisp=new LanternGlass();
                Menhir(post,-U*.281f,4.452f,2.64f,2.14f,Lichen,.912f);
                Menhir(post,X*(side*1.963f)-N*.42f-U*.283f,3.938f,2.94f,2.93f,Shale,.79f);
                var sconce=N*1.279f+U*1.946f;
                Rod(post,sconce-N*.589f,sconce,.246f,.231f,DarkGold);
                Flame(post,wisp,sconce+U*.179f,.971f,true);
                piers[(side+1)/2]=Place(post,Doorpost,front+X*side*2.953f,4,lights:wisp);
            }
            var lintel=new Masonry();var flame=new LanternGlass();
            lintel.Block(U*3.938f,new(9.58f,1.073f,2.262f),Limestone,.927f);
            lintel.Block(U*4.463f,new(11.73f,.331f,2.761f),Moss,.95f);
            Antlers(lintel,flame,U*4.146f+N*1.339f,.883f,true);
            var head=Place(lintel,Lintel,front,4,piers[0],lights:flame);
            piers[1].above.Add(head);

            var roof=new Masonry();
            roof.Block(U*4.429f-N*5,new(11.69f,.729f,10.221f),Shale);
            roof.Block(U*5.093f-N*5.677f,new(13.121f,.869f,11.43f),Grass,.82f,8);
            roof.Block(U*5.719f-N*5.832f,new(10.22f,.863f,9.119f),Moss,.574f,9);
            roof.Block(U*6.27f-N*5.763f,new(5.869f,.479f,5.37f),Grass,.691f,8);
            var cap=Place(roof,Sod,front,6,wallPart);
            head.above.Add(cap);

            // A full-thickness, metal-bound door with an openwork seal.
            // A weak hit scars the heart. A heavy cast exposes the chamber.
            var gate=new Masonry();
            for(int j=-4;j<=4;j++)
                gate.Block(X*(j*.371f)+U*1.653f,new(.369f,3.601f,.462f),j%2==0?Wood:Bark);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var clasp=U*(1.716f+sign*1.186f)+N*.239f;
                gate.Block(clasp,new(3.32f,.192f,.114f),DarkGold);
                for(int j=-3;j<=3;j++)
                    Rod(gate,clasp+X*(j*.471f),clasp+X*(j*.471f)+N*.116f,.071f,.04f,Gold);
            }
            var lockAt=U*1.721f+N*.298f;
            Hoop(gate,lockAt,X,U,1.089f,.115f,.186f,Brass,17);
            Hoop(gate,lockAt,X,U,.817f,.061f,.131f,Oxide);
            var spark=new LanternGlass();
            Antlers(gate,spark,lockAt+N*.179f,.34f);
            Rod(gate,lockAt-U*.79f,lockAt+U*.83f,.167f,.071f,Gold);
            Place(gate,SecretDoors[0],front,3,surface:Mat.Wood,lights:spark);
        }
    }
}
