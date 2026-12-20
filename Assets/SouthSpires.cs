using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class FarSouth
{
    // The survey, the world and F12 share the same section inventory.
    internal static string[] SiteParts(int i)
    {
        var parts=Sections(i);
        System.Array.Resize(ref parts,parts.Length+1);
        parts[^1]=SiteNames[i]+" paving";
        return parts;
    }
    static string[] Sections(int i)=>i switch
    {
        0=>new[]{"Cinder parapet","Charcoal claw","Sun crucible","Cinder crown"},
        1=>new[]{"Winter arcade","Lens abutment","Observatory cage","Sidereal lens","Winter study",SecretDoors[0]},
        2=>new[]{"Husk aisle","Scorched crook","Press yoke","Seed cage","Storehouse",SecretDoors[1]},
        3=>new[]{"Harp foot","Harp bow","Wind strings","Wind nest","Singer's cell",SecretDoors[2]},
        4=>new[]{"Ivory stair","Ivory root","Carved tusk","Cloud bridge","Ivory finial"},
        5=>new[]{"Thunder pier","Lantern bowl","Storm globe","Lightning rod"},
        6=>new[]{"Choir bench","Organ chest","Choir pipes","Choir aureole","Cantor's cell",SecretDoors[3]},
        7=>new[]{"Salt counter","Scale pillar","Weigh beam","Balance pan","Copper raven"},
        _=>new[]{"Eyrie wall","Eyrie wing","Eyrie loft","Star cradle","Midnight needle"}
    };

    sealed partial class Highworks
    {
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static readonly int[] Both={-1,1};
        static readonly Color Smoke=new(.121f,.136f,.153f),Basalt=new(.188f,.192f,.206f),
            Blue=new(.09f,.156f,.23f),Ivory=new(.52f,.491f,.406f),Lime=new(.344f,.35f,.322f),
            Bronze=new(.443f,.235f,.087f),Gold=new(.77f,.45f,.107f),Black=new(.108f,.08f,.069f),
            Fir=new(.266f,.13f,.055f),Leaf=new(.091f,.257f,.194f),
            Coal=new(4.61f,.72f,.123f),Flame=new(5.64f,2.36f,.4f),Frost=new(1.57f,4.01f,6.47f),
            Tide=new(1.25f,5.7f,3.61f),Lilac=new(3.81f,1.71f,5.47f),Dawn=new(5.85f,4.38f,2.39f);
        const float Tau=2*PI;
        readonly Transform parent;
        readonly Structures buildings;
        readonly Material slate,marble,light,flagstone;
        int id;
        Vector3 site;
        Quaternion facing;
        string[] parts;
        Material finish;
        internal Highworks(Breakables props,Transform parent)
        {
            this.parent=parent;
            buildings=props.buildings;
            slate=new Material(Resources.Load<Shader>("EastreachStone"));
            flagstone=new Material(slate){name="Worn granite flags"};
            slate.SetFloat("_North",1);
            marble=new Material(Resources.Load<Shader>("Abbey"));
            light=new Material(Resources.Load<Shader>("SouthBeacon"));
        }
        internal void Build(int index)
        {
            id=index;
            site=SitePoint(id);
            facing=Turn(Facing(id));
            parts=SiteParts(id);
            finish=ledges[id]>145?marble:flagstone;
            Pilgrimage();
            finish=index is 5 or 6 or 8?marble:slate;
            switch(id)
            {
                case 0:Cinder();break;
                case 1:Lens();Vault(0,4,Frost);break;
                case 2:Orchard();Vault(1,4,Coal);break;
                case 3:Harps();Vault(2,4,Tide);break;
                case 4:Gate();break;
                case 5:Storm();break;
                case 6:Chorus();Vault(3,4,Lilac);break;
                case 7:Scales();break;
                case 8:Eyrie();break;
            }
        }
        Section Set(Masonry m,int part,Vector3 offset,int hp,Section bearing=null,
            Fabric fabric=Fabric.Stone,LanternGlass glow=null,float turn=0)
        {
            var go=m.Build(parts[part],finish);
            go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(site+facing*offset,facing*Turn(turn));
            glow?.Attach(light,go.transform);
            return buildings.Register(go,hp,bearing,fabric);
        }
        static Quaternion Turn(float yaw)=>Quaternion.Euler(0,yaw,0);
        static Vector3 Arm(float a)=>new(Cos(a),0,Sin(a));
        static Vector3 Radial(float a)=>new(Cos(a),Sin(a),0);
        static void Round(Masonry m,Vector3 p,float radius,float height,Color colour,float taper=1,int n=10)
            =>m.Block(p,new(2*radius,height,2*radius),colour,taper,n);
        static void Ray(Masonry m,Vector3 a,Vector3 b,float width,float depth,Color c,float taper=1)
        {
            var d=(b-a).normalized;
            var side=Vector3.Cross(Abs(d.z)>.96f?Y:Z,d).normalized;
            var along=Vector3.Cross(d,side);
            var u=side*(.5f*width);
            var v=along*(.5f*depth);
            Vector3[] rim={u+v,u-v,-u-v,-u+v};
            var mid=(a+b)*.5f;
            float tag=c.r>1?-3:c.r<.1f?-5:-2;
            for(int i=0;i<4;i++)
            {
                var p=rim[i];var q=rim[(i+1)%4];
                m.Polygon(new[]{a+p,a+q,b+taper*q,b+taper*p},mid,c,tag);
            }
            m.Polygon(new[]{a+rim[0],a+rim[1],a+rim[2],a+rim[3]},mid,c,tag);
            m.Polygon(new[]{b+taper*rim[0],b+taper*rim[1],b+taper*rim[2],b+taper*rim[3]},mid,c,tag);
        }
        static void Hoop(Masonry m,Vector3 centre,float r,float width,Color c,Quaternion turn,
            int steps=32,float start=0,float span=Tau)
        {
            for(int i=0;i<steps;i++)
            {
                var a=centre+turn*Radial(start+span*i/steps)*r;
                var b=centre+turn*Radial(start+span*(i+1)/steps)*r;
                m.Rib(a,b,width,width,c,6);
            }
        }
        static void Needle(Masonry m,Vector3 p,float radius,float h,Color c,Color cap)
        {
            Round(m,p+Y*h*.28f,radius,h*.56f,c,.55f,8);
            Round(m,p+Y*h*.765f,radius*.551f,h*.47f,c,.063f,8);
            for(int i=0;i<3;i++)
            {
                var r=radius*(1.16f-.313f*i);
                Round(m,p+Y*(h*(.08f+.27f*i)),r,.069f*h,i==1?Bronze:Gold,.86f,8);
            }
            Round(m,p+Y*h*.977f,radius*.19f,h*.14f,cap,.08f,6);
        }
        static void Pier(Masonry m,Vector3 p,float radius,float h,Color c,Color trim,int count=8)
        {
            Round(m,p+Y*(.5f*h-.34f),radius,h+.68f,c,.79f,count);
            for(int j=0;j<count;j++)
            {
                var side=Arm(j*Tau/count)*radius;
                m.Rib(p+side+Y*.57f,p+side*.8f+Y*(h-.46f),radius*.113f,radius*.066f,trim,5);
            }
            for(int j=0;j<3;j++)
            {
                Round(m,p+Y*(.095f+.29f*j),radius*(1.41f-.126f*j),.31f,j==1?trim:c,.94f,count);
                Round(m,p+Y*(h-.12f-.243f*j),radius*(1.14f-.085f*j),.277f,j==2?c:trim,1.04f,count);
            }
        }
        // Faceted lamp, ribbed lens and a distant aureole are carried by
        // the same breakable piece. No light survives its own bearing.
        static void Jewel(Masonry m,LanternGlass glow,Vector3 p,float r,Color c,int stars=0)
        {
            Round(m,p-Y*r*.68f,r*.056f,r*1.36f,c,17,8);
            Round(m,p+Y*r*.68f,r*.952f,r*1.36f,c,.055f,8);
            Round(m,p,r*.99f,.18f*r,Gold,1,8);
            for(int j=0;j<8;j++)
            {
                var side=Arm(j*PI*.25f)*r;
                foreach(int sign in Both)
                    m.Rib(p+side,p+Y*(sign*r*1.39f),.048f*r,.027f*r,Bronze,4);
            }
            glow.Add(p,5.3f*r,c,LanternGlass.Kind.Halo);
            for(int i=0;i<stars;i++)
            {
                float a=Tau*i/Max(1,stars);
                var dust=p+r*(2.77f*Arm(a)+Y*1.46f*Sin(3*a));
                glow.Add(dust,r*.32f,c,LanternGlass.Kind.Moth);
            }
        }

        void Vault(int secret,int part,Color c)
        {
            Vector3 at=Quaternion.Inverse(facing)*(Secrets[secret]-site);
            var stone=new Masonry();
            var wall=secret==1?Black:Basalt;
            var trim=secret==1?Fir:Ivory;
            foreach(int side in Both)
            {
                float x=side*1.68f;
                stone.Block(new(x,1.84f,0),new(.47f,3.92f,4.25f),wall);
                Pier(stone,new(x,0,1.91f),.28f,3.63f,trim,Bronze);
                Needle(stone,new(x,3.84f,1.91f),.27f,1.67f,Blue,c);
            }
            stone.Block(new(0,1.84f,-2),new(3.46f,3.92f,.37f),wall);
            stone.Block(Y*3.58f,new(4.16f,.57f,4.73f),trim);
            for(int j=0;j<5;j++)
                stone.Block(Y*(3.97f+j*.29f),new(4.37f-.67f*j,.36f,4.94f),wall,.91f);
            stone.Block(new(0,3.13f,1.84f),new(3.13f,.51f,.47f),Bronze);
            var lamps=new LanternGlass();
            Jewel(stone,lamps,new(0,4.54f,2.51f),.42f,c);
            var support=Set(stone,part,at,5,glow:lamps);
            var shutter=new Masonry();
            for(int i=-4;i<=4;i++)
            {
                float x=i*.316f;
                shutter.Block(new(x,1.4f,0),new(.313f,3,.142f),secret==1?Fir:Blue);
                shutter.Block(new(x,1.4f,.096f),new(.044f,2.86f,.081f),Bronze);
                float z=Abs(i)*.27f;
                shutter.Block(new(x,1.4f,.163f),new(.087f,2.48f-z,.083f),c,.38f,5);
            }
            var crest=Y*1.4f+Z*.237f;
            Hoop(shutter,crest,.62f,.092f,Gold,Quaternion.identity,12,PI*.25f);
            foreach(int side in Both)
                shutter.Block(crest+Y*(side*1.15f),new(3,.12f,.16f),Bronze);
            // The coloured strips are set into iron shutters. An ordinary
            // water bolt should chip their frame without piercing it.
            Set(shutter,part+1,at+Z*1.8f,2,support,secret==1?Fabric.Wood:Fabric.Iron);
        }
    }
}
