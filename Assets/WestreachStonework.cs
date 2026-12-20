using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

// Keep a separate load path for each bay and truss. The visible forms are
// also the collision surfaces, including the interiors and the bridge deck.
internal static partial class Westreach
{
    static void BuildSites(Breakables props,Transform parent)
    {
        var builder=new Mason(props,parent);
        builder.HartGate();
        builder.Grove();
        builder.Lodge();
        builder.Wheel();
        builder.Aqueduct();
        builder.HighCountry();
    }

    internal static Dictionary<Vector2,Vector2> AbbeyRoute(out HashSet<Vector2> forks)
    {
        // Distances from the abbey over the permanent trails. A marker
        // at a switchback can point away from the abbey as the crow flies.
        var links=new Dictionary<Vector2,List<Vector2>>();
        void Link(Vector2 a,Vector2 b)
        {
            if(!links.TryGetValue(a,out var exits))links[a]=exits=new();
            exits.Add(b);
        }
        foreach(var path in Trails)
        for(int i=1;i<path.Length;i++)
        {
            Link(path[i-1],path[i]);
            Link(path[i],path[i-1]);
        }
        var distance=new Dictionary<Vector2,float>{{Gate,0}};
        var towards=new Dictionary<Vector2,Vector2>();
        var pending=new HashSet<Vector2>{Gate};
        while(pending.Count>0)
        {
            Vector2 from=default;
            float cost=float.PositiveInfinity;
            foreach(var p in pending)if(distance[p]<cost){from=p;cost=distance[p];}
            pending.Remove(from);
            foreach(var p in links[from])
            {
                float step=cost+Vector2.Distance(from,p);
                if(distance.TryGetValue(p,out float known) && known<=step)continue;
                distance[p]=step;towards[p]=from;
                pending.Add(p);
            }
        }

        forks=new();
        foreach(var pair in links)if(pair.Value.Count>=3)forks.Add(pair.Key);
        return towards;
    }

    internal static void AbbeyArrows(GuideCarver carver,Dictionary<Vector2,Vector2> towards,
        HashSet<Vector2> forks,HashSet<Vector2> indicated)
    {
        var mesh=Mason.Arrow();
        // Treat the shared enamel fingers as waymarks in their own
        // right. A second plank there would obscure the inscription.
        var placed=new List<Vector2>(indicated);
        const int layers=Physics.DefaultRaycastLayers & ~(1<<12);
        for(int pass=0;pass<2;pass++)
        foreach(var item in towards)
        {
            var p=item.Key;
            if(indicated.Contains(p))continue;
            bool fork=forks.Contains(p);
            if(fork!=(pass==0) || p.x> -350 || p.y< -1338)continue;
            if(!fork && placed.Exists(q=>(q-p).sqrMagnitude<87*87))continue;
            var dir=(item.Value-p).normalized;
            var bearing=Quaternion.LookRotation(new(-dir.y,0,dir.x));
            for(int trial=0;trial<12;trial++)
            {
                float turn=trial*2.4f+1.57f;
                var at=p+(dir*Cos(turn)+Vector2.Perpendicular(dir)*Sin(turn))*5.64f;
                if(Marches.RoadDistance(at.x,at.y)<3.76f || Reserved(at.x,at.y))continue;
                var foot=Ground(at.x,at.y);
                var eye=foot+Vector3.up*1.91f;
                var axis=bearing*Vector3.right;
                if(Physics.CheckCapsule(foot+Vector3.up*.43f,foot+Vector3.up*2.65f,.244f,layers,QueryTriggerInteraction.Ignore) ||
                    Physics.CheckCapsule(eye-axis*.76f,eye+axis*1.2f,.28f,layers,QueryTriggerInteraction.Ignore))continue;
                carver.Mark(mesh,foot,bearing);
                placed.Add(at);break;
            }
        }
    }

    sealed partial class Mason
    {
        const float Tau=2*PI;
        static readonly Vector3 Up=Vector3.up,Front=Vector3.forward,Right=Vector3.right;
        static readonly Color Limestone=new(.46f,.423f,.35f),Ashlar=new(.23f,.261f,.24f),
            Verdigris=new(.103f,.237f,.219f),Slate=new(.135f,.144f,.164f),
            Iron=new(.061f,.053f,.041f),Gold=new(.54f,.313f,.094f),
            Oak=new(.28f,.152f,.054f),Copper=new(.417f,.174f,.077f),
            Lamp=new(5.7f,2.26f,.36f),Green=new(1.47f,5.11f,2.31f),Ice=new(1.74f,4.16f,6.42f);
        readonly Transform parent;
        readonly Structures buildings;
        readonly Material stone,glass,wood;
        internal Mason(Breakables props,Transform parent)
        {
            this.parent=parent;
            buildings=props.buildings;
            stone=new Material(Resources.Load<Shader>("Close"));
            stone.SetFloat("_Shrine",1);
            wood=new Material(Resources.Load<Shader>("WestreachLodge"));
            wood.SetTexture("_Ash",Resources.Load<Texture2D>("Stonework/ash_bark_2k"));
            glass=new Material(Resources.Load<Shader>("LanternGlass"));
        }
        static Vector3 Site(int id)=>Ground(Landmarks[id].x,Landmarks[id].y);
        static Vector3 Arc(float a)=>new(Cos(a),Sin(a),0);
        static Quaternion Turn(float angle)=>Quaternion.Euler(0,angle,0);
        Section Place(Masonry m,string name,Vector3 at,Quaternion turn,int strength,
            Section below=null,Fabric material=Fabric.Stone,LanternGlass glow=null,bool lodge=false)
        {
            var go=m.Build(name,lodge?wood:stone);
            go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(at,turn);
            glow?.Attach(glass,go.transform);
            return buildings.Register(go,strength,below,material);
        }
        static void Drum(Masonry m,Vector3 at,float width,float h,Color c,float taper=1,int sides=8)
            =>m.Block(at,new(width,h,width),c,taper,sides);
        // A square beam between points in the local face plane. Front and
        // back have the same grain and end caps as the exposed side faces.
        static void Beam(Masonry m,Vector3 a,Vector3 b,float w,float d,Color color)
        {
            var offset=Vector3.Cross(Front,b-a).normalized*(w*.5f);
            var side=Front*(d*.5f);
            var centre=(a+b)*.5f;
            Vector3[] rim={a-offset,a+offset,b+offset,b-offset};
            float tag=color.r>1?-3:color.r<.1f?-5:-2;
            m.Polygon(new[]{rim[0]+side,rim[1]+side,rim[2]+side,rim[3]+side},centre,color,tag);
            m.Polygon(new[]{rim[0]-side,rim[1]-side,rim[2]-side,rim[3]-side},centre,color,tag);
            for(int i=0;i<4;i++)
            {
                var p=rim[i];var q=rim[(i+1)%4];
                m.Polygon(new[]{p+side,q+side,q-side,p-side},centre,color,tag);
            }
        }
        static void Curve(Masonry m,Vector3 centre,float r,float width,float depth,Color c,
            int segments,float start=0,float end=Tau)
        {
            float step=(end-start)/segments;
            for(int i=0;i<segments;i++)
            {
                float a=start+i*step;
                var edge=centre+Arc(a-.017f*step)*r;
                var tip=centre+Arc(a+1.017f*step)*r;
                Beam(m,edge,tip,width*(i%5==2?1.12f:1),depth,c.r>1?c:c*(1-.046f*(i%4)));
            }
        }
        static void Pier(Masonry m,float height,float width,Color wall,Color trim)
        {
            m.Block(Up*(height*.5f-1),new(width,height+2,width),wall,.86f,8);
            for(int i=0;i<3;i++)
            {
                float w=width*(1.43f-.145f*i);
                Drum(m,Up*(.17f+.35f*i),w,.37f,i==1?trim:wall,.96f);
                Drum(m,Up*(height-.13f-.29f*i),w-.11f,.31f,i==2?trim:wall,1.055f);
            }
            for(int i=0;i<8;i++)
            {
                var arm=Radial(i*PI*.25f);
                var root=arm*width*.51f+Up*.78f;
                var head=arm*width*.43f+Up*(height-.81f);
                m.Rib(root,head,width*.072f,width*.034f,trim,5);
            }
            for(int i=0;i<2;i++)
                Drum(m,Up*height*(.33f+.34f*i),width*(1.016f-.032f*i),.155f,trim);
        }
        static void Star(Masonry m,Vector3 centre,float radius,Color light,int count=8)
        {
            Curve(m,centre,radius,.091f*radius,.21f*radius,Gold,24);
            Curve(m,centre,radius*.79f,.021f*radius,.11f*radius,light,32);
            for(int i=0;i<count;i++)
            {
                var v=Arc(Tau*i/count)*radius;
                Beam(m,centre+.21f*v,centre+v*(i%2==0?1.32f:1.05f),.082f*radius,.13f*radius,Gold);
            }
            Drum(m,centre-Up*radius*.141f,radius*.44f,radius*.31f,light,1.64f,6);
            Drum(m,centre+Up*radius*.252f,radius*.71f,radius*.49f,light,.03f,6);
        }
        internal void HartGate()
        {
            var site=Site(0);
            var face=Turn(99);
            var posts=new Section[2];
            for(int i=0;i<2;i++)
            {
                var post=new Masonry();
                Pier(post,5.44f,2.39f,Ashlar,Limestone);
                Drum(post,Up*6.62f,1.31f,2.75f,Verdigris,.073f);
                for(int j=0;j<5;j++)
                {
                    float y=1.43f+j*.59f;
                    post.Block(new(0,y,1.111f-.029f*j),new(.41f,.11f,.22f),Green);
                    post.Block(new(0,y+.19f,1.111f-.029f*j),new(.115f,.24f,.204f),Green,.38f);
                }
                posts[i]=Place(post,"Antler gate pier",site+face*Right*((2*i-1)*7),face,5);
            }
            var arch=new Masonry();
            var hub=Up*5.39f;
            Curve(arch,hub,7,1.43f,2.31f,Ashlar,29,0,PI);
            Curve(arch,hub+Front*1.18f,6.69f,.186f,.32f,Gold,31,0,PI);
            Curve(arch,hub,6.21f,.17f,2.09f,Verdigris,29,0,PI);
            foreach(int sign in new[]{-1,1})
            {
                Vector3 Point(float t)=>new(sign*(.34f+7.59f*t),11.82f+2.81f*t+5.67f*t*t,.24f);
                for(int j=0;j<14;j++)
                {
                    float t=j/14f;
                    var start=Point(t);
                    var end=Point((j+1)/14f);
                    arch.Rib(start,end,.36f-.32f*t,.34f-.317f*t,Limestone,8);
                    if(j%3!=1)continue;
                    var prong=start+new Vector3(sign*(.79f-1.69f*t),1.9f+Sin(PI*t)*1.97f,-.13f);
                    var joint=Vector3.Lerp(start,prong,.48f)-Right*sign*.48f;
                    arch.Rib(start,joint,.25f,.16f,Limestone);
                    arch.Rib(joint,prong,.16f,.022f,Limestone);
                    if(j<10)arch.Rib(joint,joint+new Vector3(-sign,1.18f,0),.119f,.017f,Limestone);
                }
            }
            var lintel=Place(arch,"The hart's antlers",site,face,5,posts[0]);
            posts[1].above.Add(lintel);
            var brass=new Masonry();
            var mark=Up*8.44f;
            Star(brass,mark,1.85f,Green,12);
            foreach(int side in new[]{-1,1})
                brass.Rib(mark+Right*side*1.85f,Up*11.44f+Right*side*2.71f,.058f,.058f,Iron);
            var glow=new LanternGlass();
            glow.Add(mark+Front*.74f,3.05f,Green*.46f);
            Place(brass,"The forester's star",site,face,2,lintel,Fabric.Iron,glow);
        }

        internal void Grove()
        {
            var site=Site(1);
            // A pair of gaps faces the two approaches to the ash.
            for(int j=0;j<10;j++)
            {
                if(j is 0 or 5)continue;
                var radial=Radial(j*Tau/10+.22f);
                var pos=site+radial*10.23f;
                float h=4.2f+2.7f*Sin(j*PI/5)*Sin(j*PI/5);
                var body=new Masonry();
                Drum(body,Up*.21f,2.56f,.62f,Slate,.84f);
                body.Block(Up*h*.5f,new(1.72f,h,1.31f),Ashlar,.61f);
                body.Block(Up*(h+.54f),new(1.14f,1.27f,.91f),Verdigris,.063f);
                foreach(int sign in new[]{-1,1})
                {
                    var foot=Front*sign*.62f;
                    Beam(body,foot+Up*1.09f,foot+Up*(h-.44f),.11f,.18f,Gold);
                    for(int i=0;i<5;i++)
                    {
                        var pin=foot+Up*(1.33f+i*.48f);
                        Beam(body,pin,pin+new Vector3((i%2==0?1:-1)*.38f,.29f,0),.092f,.18f,Green);
                    }
                }
                var fire=new LanternGlass();
                fire.Add(Up*(h+1.23f),1.64f,Green*.57f);
                Place(body,"Ash circle",pos,Quaternion.LookRotation(-radial),4,glow:fire);
            }
        }

        internal void Lodge()
        {
            var site=Site(2);
            var face=Turn(85);
            LodgeFloor(site,face);
            var truss=new Section[4];
            for(int i=0;i<truss.Length;i++)
            {
                var frame=new Masonry();
                const float r=6.4f;
                foreach(int side in new[]{-1,1})
                {
                    float x=side*r;
                    frame.Block(new(x,2.42f,0),new(.48f,5.46f,.48f),Oak);
                    Beam(frame,new(x,2.88f,0),new(x-side*2.23f,4.82f,0),.29f,.36f,Oak);
                    Beam(frame,new(x*1.18f,4.26f,0),Up*9.61f,.44f,.51f,Oak);
                    if(i==0)
                    {
                        for(int k=0;k<5;k++)
                        {
                            float a=1.5f+k*.94f;
                            var p=Right*(side*a);
                            frame.Block(p+Up*(6.88f-a*.31f),new(.73f,4.34f-a*.61f,.18f),Oak);
                        }
                    }
                }
                frame.Block(Up*4.86f,new(14.86f,.43f,.48f),Sawn(i,.79f));
                frame.Block(Up*7.17f,new(.31f,4.75f,.31f),Oak);
                var at=site+face*Front*(-8.1f+i*5.4f);
                truss[i]=Place(frame,"Hunting lodge truss",at,face,4,
                    material:Fabric.Wood,glow:i==3?Porch(frame):null,lodge:true);
                if(i==3)LodgeGable(truss[i],at,face);
            }
            for(int i=0;i<3;i++)
            foreach(int side in new[]{-1,1})
            {
                var centre=site+face*Front*(-5.4f+i*5.4f);
                var wall=new Masonry();
                for(int k=0;k<7;k++)
                    wall.Block(Up*(k*.278f+.11f),new(.46f,.269f,5.41f),Sawn(k+7*i,.61f));
                for(int j=0;j<5;j++)
                    wall.Block(Up*(3.112f+j*.346f),new(.41f,.334f,5.41f),Sawn(j+5*i,.61f,.73f));
                for(int j=-2;j<=2;j++)
                {
                    var bar=new Vector3(0,2.47f,j*.95f);
                    wall.Block(bar,new(.17f,1.17f,.13f),Oak);
                    Drum(wall,bar+Up*.253f,.242f,.081f,Gold,.722f);
                    Drum(wall,bar-Up*.257f,.242f,.081f,Gold,1.14f);
                }
                wall.Block(Up*1.959f,new(.64f,.119f,5.41f),Sawn(7,.61f));
                wall.Block(Up*2.978f,new(.58f,.124f,5.41f),Sawn(5,.61f));
                Place(wall,"Hunting lodge wall",centre+face*Right*(side*6.41f),face,3,
                    truss[i],Fabric.Wood,lodge:true);
                if(i==1 && side<0)continue;
                var roof=new Masonry();
                for(int k=0;k<12;k++)
                {
                    float x=k*.781f-4.29f;
                    roof.Block(new(x,0,0),new(.793f,.146f,5.49f),Sawn(k,.61f,.63f));
                    for(int j=-3;j<=3;j++)
                    {
                        var tint=(k%5==0?Verdigris:Slate)*(.93f+.214f*Sin(k*7.19f+j*3.58f));
                        tint.a=.118f;
                        float y=.126f+(k%2)*.019f+.012f*Cos(j*6.3f+k*3.8f);
                        roof.Block(new(x,y,j*.787f),new(.817f,.119f,.776f),tint,.923f);
                    }
                }
                var turn=face*Quaternion.Euler(0,0,-side*35.25f);
                var section=Place(roof,"Lodge shingles",centre+face*new Vector3(3.75f*side,7.17f,0),
                    turn,3,truss[i],Fabric.Wood,lodge:true);
                truss[i+1].above.Add(section);
            }
            var flue=new Masonry();
            flue.Block(new(0,5.77f,-.92f),new(2.74f,12.06f,1.82f),Slate,.73f);
            flue.Block(new(0,11.9f,-.92f),new(2.48f,.52f,1.84f),Limestone,.95f);
            for(int k=0;k<3;k++)
                flue.Block(new(0,11.54f-k*.271f,-.92f),new(2.23f,.112f,1.53f),Iron);
            foreach(int sign in new[]{-1,1})
            {
                flue.Block(new(sign*1.18f,.96f,.72f),new(.59f,2.2f,1.73f),Ashlar,.85f);
                for(int k=0;k<3;k++)flue.Block(new(sign*1.18f,.32f+.61f*k,.72f),new(.643f,.092f,1.746f),Slate);
                flue.Rib(new(-sign*.95f,2.21f,.145f),new(sign*.811f,4.021f,.145f),.043f,.038f,Gold);
                flue.Rib(new(sign*.811f,4.021f,.145f),new(sign*1.139f,4.371f,.145f),.098f,.005f,Limestone,4);
            }
            flue.Block(new(0,2.07f,.7f),new(3.34f,.41f,1.82f),Limestone);
            flue.Block(new(0,2.244f,.717f),new(3.44f,.083f,1.924f),Iron);
            Star(flue,new(0,3.154f,.236f),.518f,Lamp,9);
            var embers=new LanternGlass();
            for(int j=0;j<12;j++)
            {
                var coal=new Vector3(.64f*Sin(2.39f*j),.14f,.76f+.52f*Cos(j*4.87f));
                flue.Block(coal,new(.37f,.26f,.24f),j%3==1?Lamp:Iron,.67f,5);
                embers.Add(coal+Up*.38f,.22f,new(2.36f,.66f,.18f),LanternGlass.Kind.Brazier,1.5f);
            }
            Place(flue,"Lodge hearth",site-face*Front*8.4f,face,5,glow:embers);
            Alcove(0,face);
        }

        // The rear closet and the side chapel have separate, breakable
        // closures. A low spell can punch the weak panel out of its frame.
        void Alcove(int index,Quaternion rotation)
        {
            bool timber=index==0;
            var at=Ground(Secrets[index].x,Secrets[index].y);
            var walls=new Masonry();
            foreach(int side in new[]{-1,1})
            {
                walls.Block(new(side*1.33f,1.43f,0),new(.23f,2.98f,3.43f),timber?Oak:Slate);
                Drum(walls,new(side*1.33f,1.41f,1.62f),.316f,3.02f,timber?Iron:Gold);
            }
            walls.Block(new(0,1.43f,-1.67f),new(2.82f,2.98f,.18f),timber?Oak:Slate);
            walls.Block(Up*2.93f,new(3.08f,.31f,3.61f),timber?Oak:Limestone,.93f);
            var frame=Place(walls,timber?"Lodge closet":"Chapel niche",at,rotation,4,
                material:timber?Fabric.Wood:Fabric.Stone,lodge:timber);
            var screen=new Masonry();
            for(int i=-3;i<=3;i++)
            {
                var post=Right*(i*.341f)+Up*1.37f;
                screen.Block(post,new(.336f,2.81f,.108f),timber?Oak*(1+i*.061f):Verdigris);
                if(!timber)
                {
                    screen.Block(post+Front*.077f,new(.097f,2.73f,.085f),Iron);
                    screen.Block(post+Front*.122f,new(.041f,1.96f-Abs(i)*.43f,.063f),Ice,.26f);
                }
            }
            for(int i=0;i<2;i++)
                screen.Block(new(0,.51f+1.68f*i,.093f),new(2.57f,.144f,.17f),Iron);
            Star(screen,new(0,1.36f,.207f),.42f,timber?Lamp:Ice,6);
            Place(screen,SecretDoors[index],at+rotation*Front*1.54f,rotation,1,frame,
                timber?Fabric.Wood:Fabric.Iron,lodge:timber);
        }

        internal void Wheel()
        {
            var site=Site(3);
            var face=Turn(21);
            var frames=new Section[2];
            for(int k=0;k<2;k++)
            {
                var support=new Masonry();
                var tip=Up*12.84f;
                foreach(int side in new[]{-1,1})
                {
                    var heel=Right*(side*4.84f);
                    Drum(support,heel,2.48f,2.32f,Ashlar,.86f);
                    Beam(support,heel,tip,.99f,1.28f,Copper);
                    Beam(support,heel*.6f,tip,.28f,.92f,Iron);
                }
                support.Block(Up*2.36f,new(8.42f,.46f,.89f),Iron);
                support.Block(tip,new(2.34f,2.27f,1.92f),Slate,.8f,6);
                frames[k]=Place(support,"Mill bearing",site+face*Front*((k*2-1)*3.69f),face,6);
            }
            var wheel=new Masonry();
            var centre=Up*12.84f;
            wheel.Rib(centre-Front*5.2f,centre+Front*5.2f,.88f,.88f,Iron,12);
            Curve(wheel,centre,2.27f,.69f,3.87f,Copper,20);
            foreach(int sign in new[]{-1,1})
            {
                var hub=centre+Front*(sign*1.52f);
                Curve(wheel,hub,10.72f,.69f,.41f,Oak,41);
                Curve(wheel,hub,9.82f,.22f,.31f,Copper,41);
                for(int j=0;j<16;j++)
                {
                    var dir=Arc(j*Tau/16);
                    Beam(wheel,hub+dir*.42f,hub+dir*10.8f,.37f,.32f,Oak);
                    Beam(wheel,hub+dir*3.33f,hub+Arc((j+.79f)*Tau/16)*9.97f,.17f,.16f,Iron);
                }
            }
            for(int i=0;i<41;i++)
            {
                if(i is 14 or 15 or 26)continue;
                var outward=Arc(i*Tau/41);
                var edge=centre+outward*11.76f;
                Beam(wheel,centre+outward*10.47f,edge,.27f,3.94f,i%3==0?Verdigris:Oak);
                if(i%4==0)wheel.Block(edge,new(.43f,.47f,4.37f),Gold);
            }
            var drum=Place(wheel,"The dry millwheel",site,face,7,frames[0],Fabric.Wood);
            frames[1].above.Add(drum);
        }

        internal void Aqueduct()
        {
            var site=Site(4);
            var face=Turn(-58);
            float level=site.y+11;
            var feet=new Vector3[6];
            var piers=new Section[feet.Length];
            for(int i=0;i<feet.Length;i++)
            {
                var p=site+face*Right*((i-2.5f)*14);
                feet[i]=Ground(p.x,p.z);
                level=Max(level,feet[i].y+6);
            }
            for(int i=0;i<feet.Length;i++)
            {
                float h=level-feet[i].y;
                var support=new Masonry();
                // The two splayed buttresses land three metres from the
                // pier's axis. Bed all three footings separately so neither
                // their heels nor their downhill rims hang above the bank.
                float Foundation(float z,float width)
                {
                    float low=float.PositiveInfinity,high=float.NegativeInfinity;
                    for(int j=0;j<=16;j++)
                    {
                        var offset=Front*z;
                        if(j<16)offset+=Radial(j*PI/8)*(width*.5f/Cos(PI/8));
                        var at=feet[i]+face*offset;
                        float local=Marches.Height(at.x,at.z)-feet[i].y;
                        low=Min(low,local);high=Max(high,local);
                    }
                    float head=z==0?.16f:Min(high+.29f,h-1.86f);
                    float bottom=Min(head-.54f,low-.58f);
                    Drum(support,Front*z+Up*((bottom+head)*.5f),width,head-bottom,Slate,.942f);
                    if(z!=0)
                        Drum(support,Front*z+Up*head,width*.979f,.21f,Ashlar,.87f);
                    return head;
                }
                Foundation(0,4.16f);
                Pier(support,h,2.84f,Ashlar,Limestone);
                foreach(int side in new[]{-1,1})
                {
                    float z=side*3;
                    float toe=Foundation(z,2.18f);
                    support.Rib(new(0,toe-.18f,z),new(0,h-.87f,side*.957f),.831f,.49f,Slate);
                }
                piers[i]=Place(support,"High watercourse pier",feet[i],face,6);
            }
            for(int i=1;i<feet.Length;i++)
            {
                var bay=new Masonry();
                var mid=Vector3.Lerp(feet[i-1],feet[i],.5f);mid.y=level;
                float span=i==1?1.34f:PI;
                Curve(bay,Vector3.zero,6.95f,1.34f,3.1f,Limestone,31,0,span);
                Curve(bay,Front*1.63f,6.53f,.32f,.28f,Slate,31,0,span);
                if(i>1)
                {
                    bay.Block(Up*7.72f,new(14,.61f,3.71f),Slate);
                    foreach(int sign in new[]{-1,1})
                    {
                        // Narrow open spandrels carry the channel between
                        // the crown of this arch and the adjacent pier.
                        for(int j=0;j<4;j++)
                        {
                            float x=3.05f+1.18f*j;
                            float bottom=Sqrt(7.48f*7.48f-x*x)-.2f;
                            var axis=Right*(sign*x);
                            bay.Block(axis+Up*((bottom+7.49f)*.5f),new(.52f,7.49f-bottom,2.83f),Ashlar,.81f);
                            bay.Block(axis+Up*7.31f,new(.81f,.29f,2.97f),Limestone,1.11f);
                        }
                        var edge=Front*sign*1.65f;
                        bay.Block(edge+Up*8.61f,new(14,1.23f,.42f),Ashlar);
                        for(int j=-3;j<=3;j++)
                            bay.Block(edge+Up*8.71f+Right*2*j,new(.38f,1.67f,.76f),Verdigris,.73f);
                    }
                }
                var course=Place(bay,"High watercourse",mid,face,5,piers[i]);
                if(i>1)piers[i-1].above.Add(course);
            }
        }

        internal static Mesh Arrow()
        {
            var shape=new Masonry();
            Drum(shape,Up*.96f,.218f,2.78f,Oak,.68f);
            Drum(shape,Up*.12f,.42f,1.11f,Slate,.67f);
            Drum(shape,Up*2.36f,.303f,.23f,Gold,.72f);
            Drum(shape,Up*2.61f,.19f,.33f,Iron,.055f);
            shape.Block(new(.22f,1.91f,0),new(1.97f,.493f,.19f),Slate,.961f);
            foreach(int side in new[]{-1,1})
            {
                GuideCarver.TwinSpires(shape,new(-.555f,1.91f,.117f*side));
                var point=new Vector3(.95f,1.91f,.109f*side);
                Beam(shape,point-Right*1.287f,point,.063f,.047f,Lamp);
                for(int j=-1;j<=1;j+=2)
                    Beam(shape,point,point+new Vector3(-.31f,.144f*j,0),.076f,.048f,Lamp);
            }
            return shape.Geometry(GuideCarver.Abbey);
        }
    }
}
