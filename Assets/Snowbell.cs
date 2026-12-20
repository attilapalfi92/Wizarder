using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;
using Flame=LanternGlass.Kind;

// Where the high road folds back on itself, a timber refuge built
// around a working hearth. Keep both ends open so the camera can
// follow a traveller in, and the camp still works after the roof falls.
internal sealed partial class HighPass
{
    internal const string Haven="Snowbell Refuge",Boot="Refuge pier",Pier="Carved larch post",
        Brace="Hammerbeam",Shingle="Storm shingles",Glass="Amber bullseye",Screen="Windbreak",
        Belfry="Bell lantern",Cap="Copper bell cap",Clapper="Bell tongue",
        Bell="Snowbell",Face="White star gable",Roof="Roof snow";
    internal static readonly string[] RefugeParts={Boot,Pier,Brace,Shingle,Glass,Screen,Belfry,Cap,Clapper,Bell,Face,Roof,Boards,Settle};
    // Append to the list so all previously kindled stops retain their bits.
    internal const int Camp=28;
    internal static readonly Vector2 CampSite=new(60,-1672),TrailHead=new(54,-1682);
    internal const float TurnFromNorth=28.61f;
    internal static Vector3 HousePoint(float x,float y,float z)=>
        Hearthfires.At(Camp)+Turn(TurnFromNorth)*new Vector3(x,y,z);

    internal void Refuge()
    {
        centre=Hearthfires.At(Camp);facing=Turn(TurnFromNorth);
        var beams=new Section[3];
        foreach(int side in Both)
        {
            Section prev=null;
            for(int j=0;j<3;j++)
            {
                Vector3 q=X*(side*4.34f)+Z*((j-1)*3.84f);
                var pier=Upright(q);
                if(j>0)Windbreak(q-Z*1.92f,side,pier,prev);
                prev=pier;
                var body=new Masonry();
                float length=3.84f+(j==1?0:1.25f);
                float shift=(j-1)*.625f;
                body.Block(Z*shift+Y*3.87f,new(.558f,.492f,length),Pine(7,.61f));
                body.Board(new(0,3.71f,0),new(-side*4.47f,7.28f,0),Z,.397f,.345f,Pine(5,.79f));
                body.Board(new(0,2.271f,0),new(-side*1.941f,4.981f,0),Z,.249f,.31f,Pine(1));
                body.Block(new(-side*2.17f,4.167f,0),new(4.9f,.294f,.332f),Pine(3,.79f));
                body.Block(new(-side*2.12f,4.989f,0),new(.192f,1.707f,.254f),Pine(7));
                body.Block(new(-side*3.893f,5.362f,0),new(.247f,2.533f,.292f),Pine(11));
                foreach(int direction in Both)
                {
                    var foot=Z*(direction*.023f)+Y*2.614f;
                    var head=Z*(direction*1.22f)+Y*3.944f;
                    body.Board(foot,head,X,.21f,.257f,Pine(4));
                }
                var frame=Place(body,Brace,q,4,Fabric.Wood,pier);
                if(side<0)beams[j]=frame;
                else
                {
                    if(j==1)Tower(beams[j],frame);
                    else Gable(q.z,j-1,beams[j],frame);
                }
                Canopy(side,j,q.z+shift,length,frame);
            }
        }
        Decking();
    }
    Section Upright(Vector3 q)
    {
        var bed=new Masonry();
        float lo=Min(-.63f,Below(q)-.707f);
        bed.Block(Y*(lo+.41f)*.5f,new(1.117f,.41f-lo,1.14f),Rock,.899f,8);
        bed.Block(Y*.446f,new(1.06f,.213f,1.09f),Gravel,.91f,8);
        var baseRock=Place(bed,Boot,q,4,Fabric.Stone);
        var post=new Masonry();
        post.Block(Y*2.152f,new(.56f,3.311f,.574f),Pine(2),.867f,8);
        post.Block(Y*.72f,new(.775f,.346f,.77f),Pine(3),.883f,8);
        for(int k=0;k<8;k++)
        {
            var d=Turn(45*k)*X;
            Vector3 centre=d*.271f+Y*1.531f;
            post.Rib(centre,centre+.461f*Y,.052f,.002f,Gold,5);
            post.Rib(centre,centre-.418f*Y,.052f,.002f,Gold,5);
        }
        for(int k=0;k<4;k++)
        {
            float y=k switch {0=>.862f,1=>2.13f,2=>2.207f,_=>3.517f};
            float width=k==0?.74f:k==3?.717f:.624f;
            post.Block(Y*y,new(width,k%3==0?.114f:.048f,width),k==1?Gold:Iron,1,8);
        }
        return Place(post,Pier,q,3,Fabric.Wood,baseRock);
    }
    // The shutters stop at window height. Glass, shutters and the
    // masonry feet respond independently to a horizontal cut.
    void Windbreak(Vector3 q,int side,Section a,Section b)
    {
        var walls=new Masonry();
        for(int j=0;j<13;j++)
        {
            if(j>4 && j<11)
            {
                for(int k=-1;k<=1;k+=2)
                    walls.Block(Z*(k*1.276f)+Y*(.013f+j*.294f),new(.306f,.289f,.918f),Pine(j,.61f));
            }
            else walls.Block(Y*(.013f+j*.294f),new(.324f,.289f,3.57f),Pine(j,.61f));
        }
        for(int j=-1;j<=1;j+=2)
        {
            walls.Block(Y*2.21f+Z*(j*.84f),new(.437f,1.86f,.221f),Pine(7));
            walls.Block(Y*(2.21f+j*.886f),new(.53f,.137f,2.37f),Red);
            var foot=new Vector3(.197f*side,.24f,j*.076f);
            walls.Board(foot,foot+new Vector3(0,.99f,1.39f*j),X,.121f,.136f,Pine(1,.61f));
        }
        var root=Place(walls,Screen,q,3,Fabric.Wood,a);
        b.above.Add(root);
        var panes=new Masonry();
        panes.Block(Vector3.zero,new(.117f,1.733f,1.581f),Window);
        var glow=new LanternGlass();
        foreach(int f in Both)
        {
            var at=X*(f*.081f);
            glow.Add(at+X*(f*.095f),1.751f,new(.726f,.229f,.039f),Flame.Halo);
            float r=.638f;
            var tip=at+Z*r;
            for(int j=1;j<=24;j++)
            {
                float t=j*PI/12;
                var end=at+(Z*Cos(t)+Y*Sin(t))*r;
                panes.Rib(tip,end,.038f,.038f,Iron);
                if(j%3==0)panes.Rib(end,at,.036f,.011f,Iron);
                tip=end;
            }
            panes.Block(at,new(.116f,.318f,.318f),Gold,.813f,8);
            panes.Block(at,new(.069f,1.77f,.045f),Iron);
            panes.Block(at,new(.069f,.045f,1.61f),Iron);
        }
        Place(panes,Glass,q+Y*2.21f,1,Fabric.Glass,root,glow);
    }
    void Canopy(int side,int j,float z,float length,Section bearing)
    {
        var roof=new Masonry();
        var stone=new Masonry();
        var origin=new Vector3(side*2.65f,5.341f,z);
        Vector3 Point(float t,float h=0)=>new(side*(5.56f*t-2.65f),2.165f-4.26f*t+h,0);
        roof.Board(Point(0),Point(1),Z,length,.303f,Pine(0,.79f));
        for(int i=0;i<12;i++)
        {
            float t=i/12f;
            roof.Board(Point(t,.134f),Point(t+.089f,.218f),Z,length-.006f,.102f,Slate);
        }
        roof.Block(Point(1),new(.253f,.31f,length),Red);
        foreach(int end in Both)
            roof.Board(Point(0)+Z*(end*(length*.5f-.078f)),
                Point(1.023f)+Z*(end*(length*.5f-.078f)),Z,.174f,.461f,Pine(j,.79f));
        var cap=Place(roof,Shingle,origin,5,Fabric.Wood,bearing);
        stone.Board(Point(-.012f,.379f),Point(1.013f,.358f),Z,length,.215f,Drift);
        for(int k=0;k<9;k++)
        {
            float u=(k+.5f)/9;
            var root=Point(.96f,.379f)+Z*(length*(u-.5f));
            float h=Sin(12.68f*u+3.68f*j);
            stone.Block(root,new(.636f,.285f+.127f*h,length*.157f),Drift,.77f,8);
            if(h<.07f)stone.Rib(root+X*side*.331f,root+X*side*.369f-Y*(.651f-.79f*h),.091f,.007f,Drift,6);
        }
        Place(stone,Roof,origin,2,Fabric.Ice,cap,finish:wood);
    }
    static void Join(Section a,Section b,Section child)
    {
        a.above.Add(child);
        b.above.Add(child);
    }
    void Gable(float z,int sign,Section a,Section b)
    {
        var face=new Masonry();
        for(int i=-11;i<=11;i++)
        {
            float h=2.921f-.2489f*Abs(i);
            face.Block(X*(i*.33f)+Y*(h*.5f),new(.321f,h,.23f),Pine(i));
        }
        var centre=Y*1.21f+Z*(.234f*sign);
        for(int k=0;k<12;k++)
        {
            var dir=Quaternion.AngleAxis(k*30,Z)*Y;
            float r=k%3==0?1.04f:k%2==0?.862f:.681f;
            var tangent=Vector3.Cross(dir,Z);
            face.Board(centre-dir*.069f,centre+dir*r,tangent,.289f,.203f,k%3==0?Pale:Gold,.037f);
        }
        face.Block(centre+Z*(.139f*sign),new(.412f,.442f,.376f),Window,.948f,8);
        foreach(int s in Both)
        {
            face.Board(X*(3.904f*s),Y*3.26f,Z,.334f,.282f,Red);
            for(int j=0;j<6;j++)
            {
                float span=.922f-.116f*j;
                var q=X*(s*(1.41f+.382f*j))-Y*.113f;
                face.Rib(q,q-Y*span,.166f,.036f,Pine(j),8);
                face.Block(q-Y*(span*.646f),new(.241f,.203f,.241f),j%2==0?Gold:Red,.672f,8);
            }
        }
        var glow=new LanternGlass();
        glow.Add(centre+Z*(.38f*sign),1.25f,new(1.26f,.524f,.086f),Flame.Halo);
        var frieze=Place(face,Face,new(0,4.24f,z),3,Fabric.Wood,lights:glow);
        Join(a,b,frieze);
    }
    void Tower(Section a,Section b)
    {
        var frame=new Masonry();
        foreach(int u in Both)
        foreach(int v in Both)
        {
            var foot=new Vector3(u*1.068f,-1.618f,v*1.07f);
            frame.Block(foot+Y*2.251f,new(.313f,4.502f,.311f),Pine(u+v),.87f,8);
            frame.Block(foot+Y*4.23f,new(.446f,.169f,.447f),Gold,1,8);
            var p=foot+Y*3.07f;
            frame.Board(p,p+new Vector3(-u*.906f,1.397f,0),Z,.213f,.181f,Red);
            frame.Board(p,p+new Vector3(0,1.397f,-v*.908f),X,.213f,.181f,Red);
        }
        frame.Block(Y*2.719f,new(2.581f,.322f,2.581f),Pine(0,.79f));
        frame.Block(Y*.061f,new(2.487f,.47f,2.486f),Pine(5,.61f));
        var watch=Place(frame,Belfry,Y*7.767f,5,Fabric.Wood);
        Join(a,b,watch);
        var cap=new Masonry();
        cap.Block(Y*.074f,new(3.561f,.21f,3.56f),Slate,.912f);
        cap.Block(Y*.303f,new(3.327f,.284f,3.327f),Drift,.73f);
        cap.Block(Y*.856f,new(2.811f,1.034f,2.811f),Green,.643f,8);
        cap.Block(Y*2.472f,new(1.849f,2.452f,1.849f),Green,.136f,8);
        for(int j=0;j<8;j++)
        {
            var d=Turn(j*45+22.5f)*X;
            cap.Rib(d*1.513f+Y*.372f,d*.981f+Y*1.33f,.077f,.053f,Gold,6);
            cap.Rib(d*.981f+Y*1.33f,d*.113f+Y*3.736f,.057f,.027f,Gold);
        }
        cap.Block(Y*3.689f,new(.411f,.329f,.411f),Gold,.71f,8);
        cap.Rib(Y*3.79f,Y*5.162f,.093f,.011f,Gold,8);
        cap.Block(Y*4.27f,new(.348f,.473f,.348f),Window,.37f,8);
        var glints=new LanternGlass();
        glints.Add(Y*4.212f,2.317f,new(1.38f,.521f,.088f),Flame.Halo);
        Place(cap,Cap,Y*10.634f,4,Fabric.Iron,watch,glints);

        // Turn a hollow, flared bell. Continue back along the inside so
        // a low shot from below can hit its independently hung tongue.
        var bell=new Masonry();
        var curve=new (float radius,float height)[]{
            (.004f,1.89f),(.147f,1.89f),(.131f,1.68f),(.357f,1.61f),
            (.49f,1.391f),(.51f,1.324f),(.487f,1.28f),(.548f,.773f),
            (.631f,.466f),(.733f,.29f),(.832f,.216f),(.832f,.127f),
            (.739f,.131f),(.691f,.234f),(.478f,.478f),(.39f,1.13f),
            (.306f,1.379f),(.004f,1.49f),(.004f,1.89f)};
        Vector3 Band(int k,float a)=>new(Cos(a)*curve[k].radius,curve[k].height,Sin(a)*curve[k].radius);
        for(int j=0;j<36;j++)
        {
            float r=j*PI/18,t=(j+1)*PI/18;
            for(int k=0;k<curve.Length-1;k++)
            {
                var colour=k is 4 or 5 or 9 or 10?Gold:new Color(.343f,.166f,.045f,.34f);
                Vector3 p=Band(k,r),q=Band(k+1,r),s=Band(k+1,t),u=Band(k,t);
                var normal=Vector3.Cross(q-p,u-p).normalized;
                bell.Polygon(new[]{p,q,s,u},p+normal,colour,-5);
            }
        }
        var dome=Place(bell,Bell,Y*8.511f,3,Fabric.Iron,watch);
        var tongue=new Masonry();
        tongue.Rib(Y*(-.39f),Y*1.576f,.068f,.093f,Iron,8);
        tongue.Block(Y*(-.134f),new(.319f,.34f,.319f),Gold,.86f,8);
        var hammer=Place(tongue,Clapper,Y*8.511f,1,Fabric.Iron,dome);
        world.refugeBell=SnowbellChime.Mount(dome,hammer);
    }
}
