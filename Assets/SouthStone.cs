using UnityEngine;
using static UnityEngine.Mathf;
using static Westreach;

internal static partial class FarSouth
{
    sealed partial class Highlands
    {
        enum Stone { Granite,Serac,Chalk,Boulder,Cairn }
        static readonly string[] names={"Storm granite","Glacier serac","Ivory flute","Glassmere boulder","Summit cairn"};
        readonly Mesh[,] outcrops=new Mesh[5,5];
        readonly Material[] finishes=new Material[5];

        // A tilted stack of irregular rings forms a real solid with broken
        // bedding planes. The ice folds shear away into a narrow, sharp fin.
        static void Spire(Masonry m,Sequence rand,Stone type,Vector3 at,float size)
        {
            bool ice=type==Stone.Serac,pale=type==Stone.Chalk,rounded=type==Stone.Boulder;
            float height=rounded?.89f:ice?3.96f:pale?4.7f:1.75f;
            height*=rand.Range(.81f,1.18f);
            float rake=rand.Range(.17f,.69f);
            float strike=rand.Unit*PI*2;
            var dip=Radial(strike);
            int n=ice?6:pale?11:9;
            var spokes=new Vector3[n];
            for(int i=0;i<n;i++)
            {
                var arm=Radial(i*2*PI/n+rand.Range(-.11f,.11f))*rand.Range(.82f,1.17f);
                arm.z*=ice?.42f:pale?.74f:.82f;
                spokes[i]=arm;
            }
            int layers=ice?4:pale?8:6;
            var lower=new Vector3[n];
            for(int row=0;row<=layers;row++)
            {
                float t=(row-1f)/(layers-1);
                float width=ice?Lerp(1.04f,.15f,t*t):pale?Lerp(.7f,.36f,t)+.078f*Cos(row*3.1f):
                    rounded?Sqrt(Max(.08f,1-t*t)):Lerp(1.19f,.54f,t)+.032f*Cos(3.11f*row);
                if(row==0)width=1.12f;
                var centre=at+size*(dip*rake*t+Vector3.up*(row==0?-1.69f:height*t));
                var ring=new Vector3[n];
                for(int i=0;i<n;i++)
                {
                    var arm=spokes[i]*width;
                    arm.y=(ice?.83f:.31f)*Vector3.Dot(arm,dip)+rand.Range(-.102f,.102f);
                    ring[i]=centre+size*arm;
                }
                float grain=rand.Range(.82f,1.06f);
                var tint=ice?Color.white:pale?new Color(.285f,.263f,.229f)*grain*Lerp(.51f,1,t):
                    new Color(grain,0,rounded?.49f:.09f,rounded?.04f:.79f*Blend(.55f,1,t));
                if(row==0)m.Polygon(ring,at,tint,-2);
                else
                {
                    var inside=centre-Vector3.up*(size*.12f);
                    for(int i=0;i<n;i++)
                    {
                        int k=(i+1)%n;
                        m.Polygon(new[]{lower[i],lower[k],ring[k]},inside,tint,-2);
                        m.Polygon(new[]{lower[i],ring[k],ring[i]},inside,tint,-2);
                    }
                }
                if(row==layers)m.Polygon(ring,at+dip*(rake*size),tint,-2);
                lower=ring;
            }
        }
        Mesh Crag(Stone kind)
        {
            var m=new Masonry();
            if(kind==Stone.Cairn)
            {
                float y=-.31f;
                for(int j=0;j<7;j++)
                {
                    float width=1.65f-.198f*j;
                    float h=j==0?.73f:random.Range(.17f,.39f);
                    var centre=Radial(j*1.52f)*random.Range(.025f,.13f);
                    var tint=new Color(random.Range(.73f,1.35f),0,.12f,j==6?.91f:.11f);
                    m.Block(centre+Vector3.up*(y+h*.5f),new(width,h,width*.75f),tint,.81f,7,random.Range(-48,48));
                    y+=h-.027f;
                }
            }
            else
            {
                Spire(m,random,kind,Vector3.zero,1);
                if(kind!=Stone.Boulder)
                {
                    int k=kind==Stone.Serac?2:random.Pick(3);
                    for(int i=0;i<k;i++)
                    {
                        var shift=new Vector3(i==0?-.72f:.86f,0,random.Range(-.32f,.24f));
                        Spire(m,random,kind,shift,random.Range(.37f,.84f));
                    }
                }
            }
            return m.Geometry(names[(int)kind]);
        }
        bool Deposit(Stone type,float x,float z,float size,float turn)
        {
            int k=(int)type;
            var mesh=outcrops[k,random.Pick(outcrops.GetLength(1))];
            var e=mesh.bounds;
            float r=Max(Abs(e.min.x),Abs(e.max.x)),s=Max(Abs(e.min.z),Abs(e.max.z));
            float radius=Sqrt(r*r+s*s)*size;
            var rotation=Quaternion.Euler(0,turn,0);
            // Embed loose blocks across the slope. A level lower face can
            // otherwise project well into the air over a steep cut.
            if(type==Stone.Granite || type==Stone.Boulder)
            {
                var normal=new Vector3(Marches.Height(x-1,z)-Marches.Height(x+1,z),2,
                    Marches.Height(x,z-1)-Marches.Height(x,z+1)).normalized;
                var slope=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),.71f);
                rotation=slope*rotation;
                float rise=Max(Abs(e.min.y),Abs(e.max.y));
                radius+=size*rise*Sin(Quaternion.Angle(Quaternion.identity,slope)*Deg2Rad);
            }
            if(Reserve(x,z,radius) || !Claim(x,z,Min(14,radius*.63f)))return false;
            SetRock(type,mesh,x,z,size,rotation);
            return true;
        }
        void SetRock(Stone type,Mesh mesh,float x,float z,float size,Quaternion rotation)
        {
            int k=(int)type;
            var go=Render(parent,names[k],mesh,finishes[k],14,true).gameObject;
            go.transform.SetPositionAndRotation(new(x,Marches.Height(x,z)-.064f*size,z),rotation);
            go.transform.localScale=Vector3.one*size;
            int strength=type==Stone.Cairn?2:Clamp(RoundToInt(1.72f*size),3,14);
            props.buildings.Register(go,strength,material:SpellLoad.Material.Rock);
        }

        // Three glacial erratics trail off into the water behind the bell.
        // Keep the shingle crossing and all the western steps uncovered.
        void BellIsle()
        {
            var dice=new Sequence(2309);
            var centres=new Vector2[]{new(14,-1047),new(24,-1070),new(4,-1083)};
            foreach(var p in centres)
            {
                var outward=(p-Glassmere.Island).normalized;
                var tangent=Vector2.Perpendicular(outward);
                for(int i=0;i<5;i++)
                {
                    var pos=i==0?p:p+tangent*(i%2==0?-1:1)*dice.Range(2.1f,3.78f)+
                        outward*(i>2?3.19f:.58f);
                    if(NearLine(pos,Glassmere.PierEnd,Glassmere.Island,12))continue;
                    float size=i==0?dice.Range(2.96f,3.47f):dice.Range(1.21f,2.29f);
                    var shape=outcrops[(int)Stone.Boulder,dice.Pick(outcrops.GetLength(1))];
                    SetRock(Stone.Boulder,shape,pos.x,pos.y,size,Quaternion.Euler(0,dice.Unit*360,0));
                }
            }
        }

        // A glacier splits into oblique combs. In the east, several close
        // limestone ribs echo the same contour in a very different material.
        void Comb(Stone kind,float x,float z,float yaw,float size,int count)
        {
            var axis=Radial(yaw*Deg2Rad);
            for(int i=0;i<count;i++)
            {
                float q=(i-(count-1)*.5f)*size*1.97f;
                var p=axis*q+Vector3.Cross(axis,Vector3.up)*random.Range(-size*.6f,size*.6f);
                float height=size*random.Range(.63f,1.22f)*(1-.3f*Abs(q)/(size*count));
                Deposit(kind,x+p.x,z+p.z,height,-yaw+random.Range(-16,16));
            }
        }
        internal void RockFields()
        {
            Material rock=FieldFinish("Bedrock");
            var ice=Resources.Load<Shader>("GlassmereIce");
            finishes[(int)Stone.Granite]=finishes[(int)Stone.Boulder]=finishes[(int)Stone.Cairn]=rock;
            finishes[(int)Stone.Serac]=new Material(ice?ice:Resources.Load<Shader>("Close")){name="Blue glacial ice"};
            if(ice)finishes[(int)Stone.Serac].SetFloat("_Fissure",.21f);
            finishes[(int)Stone.Chalk]=new Material(Resources.Load<Shader>("Close")){name="Veined chalk"};
            for(int kind=0;kind<5;kind++)
            for(int i=0;i<outcrops.GetLength(1);i++)outcrops[kind,i]=Crag((Stone)kind);
            BellIsle();

            Comb(Stone.Serac,-392,-1848,22,3.75f,8);
            Comb(Stone.Serac,-417,-1879,21,8.3f,11);
            Comb(Stone.Serac,-464,-1918,21,10.51f,13);
            Comb(Stone.Serac,-593,-1803,-33,6.8f,11);
            Comb(Stone.Serac,-668,-1904,58,6.94f,10);
            Comb(Stone.Serac,-800,-1803,29,8.37f,13);
            Comb(Stone.Serac,-882,-1733,-14,5.81f,10);
            Comb(Stone.Serac,-255,-1919,46,5.86f,10);
            Comb(Stone.Chalk,398,-1840,-23,5.8f,9);
            Comb(Stone.Chalk,455,-1870,-23,7.03f,13);
            Comb(Stone.Chalk,673,-1542,-29,3.66f,11);
            Comb(Stone.Chalk,643,-1578,-29,6.36f,9);
            Comb(Stone.Chalk,759,-1733,-63,7.89f,13);
            Comb(Stone.Chalk,884,-1795,-64,8.78f,9);
            Comb(Stone.Chalk,536,-1758,11,4.9f,13);
            Comb(Stone.Chalk,371,-1707,62,6.8f,11);

            // Weathered stacks mark the inside and outside of the longer
            // switchbacks. The road itself stays six metres clear.
            foreach(var road in Roads)
            for(int i=1;i<road.Length-1;i+=2)
            {
                var tangent=road[i+1]-road[i-1];
                var shoulder=Vector3.Cross(tangent,Vector3.up).normalized;
                for(int j=0;j<2;j++)
                {
                    var p=road[i]+shoulder*(j==0?9:-9);
                    if(Grade(p.x,p.z)>.47f)continue;
                    if(Deposit(Stone.Cairn,p.x,p.z,random.Range(.76f,1.26f),random.Range(0,360)))break;
                }
            }
            for(int i=-990;i<1000;i+=32)
            for(int j=-2007;j< -704;j+=32)
            {
                if(j> -1339 && Abs(i)>350)continue;
                float x=i+random.Range(-13,13),z=j+random.Range(-13,13);
                float slope=Grade(x,z),height=Marches.Height(x,z);
                if(random.Unit>.31f+Min(.5f,slope*.54f))continue;
                bool high=height>122;
                float size=random.Range(.78f,high?4.92f:2.47f);
                if(slope>1.27f)size*=1.48f;
                var kind=height<110 || slope<.35f?Stone.Boulder:Stone.Granite;
                if(z< -1710 && slope>.86f && random.Unit<.47f)
                    kind=x< -235?Stone.Serac:x>262?Stone.Chalk:Stone.Granite;
                Deposit(kind,x,z,size,random.Range(0,360));
            }
        }
    }
}
