using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        internal void Walls()
        {
            Entry();
            foreach(int s in Sides)
            {
                Ibis(10.488f*s,-2.598f,-s*23);
                Ibis(32.755f*s,159.37f,-s*48);
                Rampart(14*s,83*s,6,10);
                Rampart(0,83*s,164,15);
                Watchtower(83*s,6,s>0?18:23);
                Watchtower(83*s,164,s>0?27:21);

                float postern=s<0?101:65;
                Rampart(6,postern-5,84*s,11,true);
                Rampart(postern+5,164,84*s,11,true);
                Portal(P(84*s,0,postern),5,9,90*s);
                Watchtower(84*s,postern+10*s,17);

                Rampart(3.2f*s,22*s,36,9);
                Rampart(32*s,56*s,36,9);
                Portal(P(27*s,0,36),5,9);

                Rampart(3.2f*s,39*s,122,7);
                Rampart(122,132,39*s,11,true);
                Rampart(142,164,39*s,11,true);
                Portal(P(39*s,0,137),5,9,90*s);
            }
            Portal(P(0,0,36),3.2f,9,name:Gate);
            sluice=Portal(P(0,0,122),3.2f,7,name:Throne);
        }

        // A wall has independently breachable bays. The bases, recessed
        // blind windows and parapet are part of the same cuttable shell.
        void Rampart(float a,float b,float at,float h,bool along=false,float foot=0,
                     bool covered=false,Section support=null)
        {
            int count=CeilToInt(Abs(b-a)/17f);
            float span=Abs(b-a)/count;
            for(int i=0;i<count;i++)
            {
                float t=Lerp(a,b,(i+.5f)/count);
                var position=along?P(at,foot,t):P(t,foot,at);
                var body=new Masonry();
                bool trim=covered || h<=7;
                body.Block(U*(h*.5f-.06f),new(span,h+.12f,1.41f),i%2==0?Clay:Sand);
                body.Block(U*.483f,new(span,1.07f,2),Silt,.948f);
                body.Block(U*(h-.227f),new(span,.49f,1.83f),Lime);
                body.Block(U*(h-.65f),new(span,.375f,1.64f),Blue);
                body.Block(U*(h-.908f),new(span,.114f,1.69f),Jade);
                int bays=Max(1,RoundToInt(span/5));
                for(int k=0;k<bays;k++)
                {
                    float x=span*((k+.5f)/bays-.5f);
                    float w=span/bays;
                    body.Block(R*(x-w*.5f+.55f)+U*(h*.5f),new(1.23f,h,2.73f),Silt,.75f);
                    var slit=R*(x+.39f)+U*(h*.5f);
                    body.Block(slit,new(w*.425f,h*.494f,1.5f),Silt,.809f);
                    body.Block(slit,new(.416f,h*.331f,1.66f),Blue);
                    body.Block(slit-U*(h*.166f),new(w*.338f,.262f,1.87f),Sand);
                    if(trim)continue;
                    body.Block(R*x+U*(h+.545f),new(w*.626f,1.14f,1.162f),Clay,.82f);
                    body.Block(R*x+U*(h+1.176f),new(w*.552f,.168f,1.293f),Lime);
                    body.Block(R*x+U*(h+1.572f),new(w*.409f,.672f,.981f),Sand,.35f);
                }
                var wall=Place(body,covered?"Gallery wall":"Sun-baked rampart",position,7,along?90:0,support);
                if(along || covered || i!=0)continue;
                if(at==6)Banner(wall,P(17.214f*Sign(t),9.26f,4.168f),0,false);
                else if(at==36 && Abs(t)<18)Banner(wall,P(11.73f*Sign(t),8.31f,34.164f),0,true);
                else if(at==164)Banner(wall,P(8.331f*Sign(t),13.74f,162.113f),0,false);
            }
        }

        void Watchtower(float x,float z,float h)
        {
            var main=new Masonry();
            Drum(main,U*(h*.5f-.11f),8.74f,h+.35f,Silt,.742f,8);
            Drum(main,U*1.1f,9.58f,2.41f,Clay,.926f,8);
            Drum(main,U*(h*.41f),8.29f,.66f,Sand,.963f,8);
            Drum(main,U*(h-.52f),6.55f,1.23f,Lime,1.32f,8);
            Drum(main,U*(h-.119f),8.425f,.324f,Jade,1.09f,8);
            for(int j=0;j<8;j++)
            {
                var outwards=Radial(Tau*j/8);
                main.Rib(outwards*4.286f+U*2.3f,outwards*3.262f+U*(h-1.1f),.422f,.21f,Sand,5);
                main.Rib(outwards*3.687f+U*(h*.61f),outwards*3.419f+U*(h*.83f),.092f,.071f,Blue,4);
            }
            var baseWall=Place(main,"Canal bastion",P(x,0,z),10);
            var lamp=new Masonry();
            for(int j=0;j<8;j++)
                Pillar(lamp,Radial(Tau*j/8)*3.139f,3.65f,.695f);
            Drum(lamp,U*1.82f,1.12f,3.13f,Amber,.619f,8);
            Cupola(lamp,U*3.59f,8.592f,Jade);
            Place(lamp,"Beacon cupola",P(x,h,z),5,under:baseWall);
        }

        void Entry()
        {
            Section bearing=null;
            foreach(int s in Sides)
            {
                var tower=new Masonry();
                tower.Block(U*8.21f,new(8.5f,16.93f,9.4f),Clay,.764f);
                tower.Block(U*1.21f,new(9.84f,2.76f,10.11f),Silt,.918f);
                tower.Block(U*15.93f,new(7.04f,1.64f,8.41f),Blue,1.31f);
                tower.Block(U*16.64f,new(9.515f,.496f,11.35f),Lime);
                foreach(int face in Sides)
                {
                    foreach(int edge in Sides)
                        Pillar(tower,F*(face*4.123f)+R*(edge*2.628f),15.29f,1.215f,true);
                    tower.Block(U*8+F*(face*4.12f),new(2.633f,12.78f,1.43f),Blue,.837f);
                    tower.Block(U*5.82f+F*(face*4.81f),new(.286f,6.892f,.121f),Gold);
                    Iris(tower,U*10.826f+F*(face*4.96f),1.93f,Amber);
                }
                var baseWall=Place(tower,"Floodgate pylon",P(10.53f*s,0,6),11);
                if(s<0)bearing=baseWall;
                var roof=new Masonry();
                for(int i=0;i<8;i++)
                    Pillar(roof,Radial(Tau*i/8)*3.14f,4.71f,.731f);
                Drum(roof,U*2.31f,1.56f,4.15f,Aqua,.758f);
                Cupola(roof,U*4.656f,8.53f,Jade);
                Place(roof,"Floodgate lantern",P(10.53f*s,16.87f,6),5,under:baseWall);
            }
            var arch=new Masonry();
            Bow(arch,U*5.1f,6.71f,8.42f,1.44f,5.942f,true,10);
            Bow(arch,U*6.78f,6.618f,8.466f,.631f,4.232f);
            Iris(arch,U*16.565f,2.592f,Aqua);
            Place(arch,"Gate of twelve drops",P(0,0,6),7,under:bearing);
        }

        // An arch and its relief are independently destructible. The relief
        // fills only the straight-sided opening. A breach leaves the arch up.
        Section Portal(Vector3 where,float r,float h,float turn=0,string name=null,Section floor=null)
        {
            var m=new Masonry();
            float sill=Min(h-2.36f,5.13f);
            foreach(int side in Sides)
            {
                Pillar(m,R*(side*(r+.538f)),sill,1.358f,name!=null);
                m.Block(R*(side*(r+.65f))+U*(h*.5f),new(1.63f,h,2.74f),Silt,.974f);
            }
            Bow(m,U*sill,r,h-sill-.93f,.793f,2.337f,true);
            m.Block(U*(h-.262f),new(2*r+2.724f,.52f,2.625f),Lime);
            var arch=Place(m,name==null?"Caravan arch":"Keeper's arch",where,7,turn,floor);
            if(name==null)return arch;
            var panel=new Masonry();
            bool secret=name!=Gate && name!=Throne;
            var enamel=name==Throne?RedGlass:name==SecretDoors[1]?Amber:Aqua;
            panel.Block(U*sill*.5f,new(2*r,sill,.613f),secret?Silt:Blue);
            panel.Block(U*(sill+.247f),new(2*r,.684f,.704f),Bronze);
            panel.Block(U*(sill+.463f),new(2*r-.13f,.241f,.872f),Gold);
            for(int j=-3;j<=3;j++)
            {
                panel.Block(U*sill*.5f+R*(j*r*.262f),new(.106f,sill,.755f),Bronze);
                panel.Block(U*.287f+R*(j*r*.262f),new(.243f,.403f,.825f),Lime,.443f);
            }
            foreach(int face in Sides)
            {
                var at=U*(sill*.56f)+F*(face*.473f);
                float w=r*.64f;
                Iris(panel,at,w,enamel);
                foreach(int side in Sides)
                {
                    var edge=R*(side*(r-.348f));
                    panel.Rib(at+R*(side*.801f*w),at+edge-U*1.368f,.154f,.064f,Gold,5);
                    panel.Rib(at+edge-U*1.368f,at+edge+U*1.59f,.073f,.022f,enamel,5);
                }
            }
            return Place(panel,name,where,secret?2:3,turn,floor,secret?Fabric.Stone:Fabric.Iron);
        }
    }
}
