using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;
using Flame=LanternGlass.Kind;

internal sealed partial class HighPass
{
    partial void IceHouse(Section port,Section starboard)
    {
        // The snow reaches higher up the hull at the buried end. Leave
        // solid ribs above the snow on every side except the open stern.
        var shell=new Masonry();
        for(int i=0;i<15;i++)
        {
            float x=(i-7)*.298f;
            shell.Block(new(x,2.61f,-3.73f),new(.297f,3.392f,.219f),Pine(i));
        }
        foreach(int side in Both)
        {
            var line=X*(side*2.174f);
            for(int k=0;k<8;k++)
            {
                float z=(k-3.5f)*.959f;
                shell.Block(line+Z*z+Y*3.017f,new(.247f,2.533f,.949f),Pine(k+side,.61f));
                if(k%2==0)
                    shell.Block(line+Z*z+Y*2.996f+X*(side*.241f),new(.294f,2.699f,.191f),Red);
            }
            for(int j=0;j<5;j++)
            {
                float z=(j-2)*1.876f;
                shell.Block(line+Y*3.034f+Z*z,new(.362f,2.778f,.283f),Pine(9));
                var r=line+Z*z+Y*3.313f;
                shell.Board(r,r-X*(side*1.241f)+Y*.965f,Z,.201f,.284f,Red);
            }
            var cheek=X*(1.916f*side)+Z*3.826f;
            shell.Block(cheek+Y*1.63f,new(.586f,5.064f,.546f),Red,.83f,8);
            for(int k=0;k<4;k++)
            {
                shell.Block(cheek+Y*(k*1.309f-.186f),new(.752f,.17f,.72f),Gold,.867f,8);
                shell.Block(cheek+Y*(k*1.309f-.018f),new(.661f,.121f,.618f),Iron,.899f,8);
            }
            for(int k=0;k<6;k++)
            {
                float z=(k-2.5f)*1.299f;
                Vector3 hub=line+Z*z+Y*3.094f;
                var previous=hub+Z*.403f;
                for(int j=1;j<=18;j++)
                {
                    float a=j*PI/9;
                    Vector3 next=hub+(Z*Cos(a)+Y*Sin(a))*.4f;
                    shell.Rib(previous+X*.187f,next+X*.187f,.058f,.058f,Gold,6);
                    shell.Rib(previous-X*.187f,next-X*.187f,.058f,.058f,Gold,6);
                    previous=next;
                }
                shell.Block(hub,new(.362f,.532f,.525f),Window,.96f,8);
                shell.Block(hub,new(.39f,.591f,.065f),Iron);
            }
        }
        shell.Block(new(0,3.794f,3.707f),new(4.491f,.812f,.504f),Pine(7,.79f));
        var ribs=Place(shell,Cabin,Vector3.zero,6,Fabric.Wood);
        Join(port,starboard,ribs);

        var roof=new Masonry();
        for(int j=0;j<13;j++)
        {
            var at=Z*((j-6)*.61f);
            roof.Block(at,new(5.24f,.253f,.603f),Pine(j,.79f));
            roof.Block(at+Y*.162f,new(5.17f,.076f,.603f),Drift,.922f);
        }
        for(int j=0;j<3;j++)
        {
            var line=X*((j-1)*2.432f);
            roof.Block(line-Y*.181f,new(.349f,.368f,8.162f),Red);
            if(j==1)continue;
            roof.Block(line+Y*.769f,new(.221f,.254f,8.14f),Gold);
            for(int k=-4;k<=4;k++)
            {
                var leg=line+Z*(k*.925f);
                roof.Block(leg+Y*.383f,new(.195f,.96f,.187f),Pine(k),.66f,8);
                roof.Block(leg+Y*.684f,new(.25f,.147f,.25f),Red,.85f,8);
            }
        }
        // A winged compass over the door picks up the motif on the sail.
        var wing=new Vector3(0,-.378f,4.19f);
        for(int j=0;j<14;j++)
        {
            var v=Quaternion.AngleAxis(j*360f/14,Z)*Y;
            roof.Rib(wing,wing+v*(j%7==0?.932f:j%2==0?.67f:.486f),.124f,.006f,Gold);
        }
        foreach(int s in Both)
        {
            for(int j=0;j<5;j++)
            {
                var q=wing+Y*(.323f-j*.172f)+X*(s*.251f);
                roof.Board(q,q+X*(s*(1.73f-j*.193f))+Y*.44f,Z,.085f,.151f,Gold,.31f);
            }
        }
        roof.Block(wing+Z*.148f,new(.366f,.422f,.224f),Window,.761f,8);
        var lantern=new LanternGlass();
        lantern.Add(wing+Z*.329f,1.12f,new(1.51f,.425f,.171f),Flame.Halo);
        var deck=Place(roof,Shutter,Y*4.263f,4,Fabric.Wood,ribs,lantern);
        var icework=new Masonry();
        icework.Block(Vector3.zero,new(3.447f,4.673f,.61f),new(.475f,.64f,.82f));
        for(int i=-7;i<=7;i++)
        {
            var p=X*(i*.233f)+Y*2.21f+Z*.365f;
            float length=2.918f+.34f*Cos(i*2.74f)+1.201f*Cos(i*.97f);
            icework.Rib(p,p-X*.017f-Y*length,.238f,.038f,new(.67f+.153f*Sin(i*3.954f),.64f,.82f),6);
        }
        Place(icework,Door,Y*1.169f+Z*3.403f,3,Fabric.Ice,ribs);
        // Keep the loading edge clear under the upper rail. A single
        // spar carries the high sail and the rigging down when broken.
        SetMast(deck,Y*4.42f-Z*1.026f,1,9,false);
    }

    partial void Freight(Section port,Section starboard,int type)
    {
        bool torn=type==2;
        float deck=torn?1.466f:1.24f;
        var tray=new Masonry();
        for(int j=0;j<12;j++)
        {
            var beam=Z*((j-5.5f)*.4f);
            tray.Block(beam,new(2.927f,.217f,.391f),Pine(j,.79f));
        }
        foreach(int side in Both)
        {
            var place=Z*(side*2.539f)-Y*.189f;
            tray.Block(place,new(3.24f,.39f,.269f),Red);
            for(int j=0;j<3;j++)
            {
                var arch=place+Z*(side*j*.284f);
                tray.Board(arch-X*1.369f,arch+X*1.369f+Y*.034f,Z,.181f,.177f,Pine(j,.79f));
            }
        }
        var floor=Place(tray,Rack,Y*deck,3,Fabric.Wood);
        Join(port,starboard,floor);
        for(int i=0;i<3;i++)
        {
            var m=new Masonry();
            for(int k=0;k<6;k++)
            {
                var q=Y*(.11f+k*.197f);
                m.Block(q,new(1.063f,.194f,1.12f),Pine(k,.79f));
            }
            foreach(int s in Both)
            {
                m.Block(Y*.571f+Z*(s*.426f),new(1.145f,1.242f,.115f),Iron);
                m.Block(Y*(.589f+s*.487f),new(1.185f,.083f,1.187f),Gold);
                m.Block(Y*.613f+X*(s*.559f),new(.081f,.208f,.342f),Gold);
            }
            var foot=new Vector3(i==0?-.652f:.58f,deck+.113f,i==1?1.761f:-1.581f);
            Place(m,Crate,foot,2,Fabric.Wood,floor,yaw:9.31f*Sin(i+type));
        }
        var bale=new Masonry();
        for(int i=0;i<7;i++)
        {
            float x=.231f*(i%3)-.231f,y=.251f*(i/3);
            if(i==6)x=.048f;
            var p=new Vector3(x,y+.158f,0);
            bale.Rib(p-Z*.508f,p+Z*.508f,.149f,.153f,i%2==0?Green:Pale,9);
            foreach(int s in Both)
            {
                var q=p+Z*(s*.34f);
                bale.Rib(q,q+Z*.058f,.161f,.162f,Gold,9);
            }
        }
        Place(bale,Bag,new(-.71f,deck+.111f,1.73f),1,Fabric.Wood,floor,yaw:17);
        SetMast(floor,Y*(deck+.071f),torn?.531f:.642f,torn?-23:12,torn);
        var rudder=new Masonry();
        rudder.Board(new(0,.191f,.216f),new(0,2.422f,-3.661f),X,.216f,.279f,Pine(3));
        for(int j=0;j<7;j++)
        {
            var pole=new Vector3(0,.761f+.284f*j,-.891f-j*.478f);
            rudder.Board(pole,pole-Y*(.418f+j*.313f)-Z*.708f,X,.177f,.36f,j%3==0?Gold:Red,.643f);
        }
        Place(rudder,Spur,new(0,deck,-2.23f),3,Fabric.Wood,floor,yaw:torn?-41:12);
    }
}
