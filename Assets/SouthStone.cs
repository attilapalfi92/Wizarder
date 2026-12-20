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
        // bedding planes. A glacial shoulder steps back at the main fault
        // and flattens into a chipped, snow-bearing cap above it.
        static void Spire(Masonry m,Sequence rand,Stone type,Vector3 at,float size)
        {
            bool ice=type==Stone.Serac,pale=type==Stone.Chalk,rounded=type==Stone.Boulder;
            float height=rounded?.89f:ice?2.83f:pale?3.79f:1.41f;
            height*=rand.Range(.81f,1.18f);
            float rake=rand.Range(.17f,.69f);
            float strike=rand.Unit*PI*2;
            var dip=Radial(strike);
            int n=ice?7:pale?11:9;
            var spokes=new Vector3[n];
            for(int i=0;i<n;i++)
            {
                var arm=Radial(i*2*PI/n+rand.Range(-.11f,.11f))*rand.Range(.82f,1.17f);
                arm.z*=ice?.638f:pale?.783f:.91f;
                spokes[i]=arm;
            }
            int layers=ice?7:pale?8:6;
            var lower=new Vector3[n];
            var previous=at;
            for(int row=0;row<=layers;row++)
            {
                float t=(row-1f)/(layers-1);
                float width=ice?Lerp(1.09f,.331f,t*t):pale?Lerp(.843f,.31f,t)+.084f*Cos(row*3.1f):
                    rounded?Sqrt(Max(.08f,1-t*t)):Lerp(1.19f,.474f,t*t)+.067f*Cos(3.11f*row);
                if(ice && row==4)width*=.815f;
                if(row==0)width=1.12f;
                float bed=size<.99f?-2.64f:-1.89f;
                float slip=ice && row>=4?.18f:0;
                var centre=at+size*(dip*(rake*t+slip)+Vector3.up*(row==0?bed:height*t));
                var ring=new Vector3[n];
                for(int i=0;i<n;i++)
                {
                    var arm=spokes[i]*width;
                    arm.y=(ice?.506f:.31f)*Vector3.Dot(arm,dip)+rand.Range(-.068f,.068f);
                    ring[i]=centre+size*arm;
                }
                float grain=rand.Range(.82f,1.06f);
                var tint=ice?Color.Lerp(new(.161f,.3f,.479f),Color.white,t)*grain:
                    pale?new Color(grain*Lerp(.79f,1,t),0,.047f,.57f+.28f*Clamp01(t)):
                    new Color(grain,0,rounded?.49f:.09f,rounded?.04f:.79f*Blend(.55f,1,t));
                if(row==0)m.Polygon(ring,at,tint,-2);
                else
                {
                    var inside=(centre+previous)*.5f;
                    for(int i=0;i<n;i++)
                    {
                        int k=(i+1)%n;
                        m.Polygon(new[]{lower[i],lower[k],ring[k]},inside,tint,-2);
                        m.Polygon(new[]{lower[i],ring[k],ring[i]},inside,tint,-2);
                    }
                }
                if(row==layers)m.Polygon(ring,at+dip*(rake*size),tint,-2);
                lower=ring;previous=centre;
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
                    int k=kind==Stone.Serac?2:1+random.Pick(2);
                    for(int i=0;i<k;i++)
                    {
                        var shift=new Vector3(i==0?-.77f:.8f,0,random.Range(-.42f,.44f));
                        Spire(m,random,kind,shift,random.Range(.42f,.8f));
                    }
                }
            }
            return WeatherRock(m.Geometry(names[(int)kind]),kind);
        }
        bool Deposit(Stone type,float x,float z,float size,float turn,bool bank=false)
        {
            int k=(int)type;
            var mesh=outcrops[k,random.Pick(outcrops.GetLength(1))];
            if(Seat(type,mesh,x,z,size,turn))return true;
            if(!bank)return false;
            // A break in the ice line usually marks a steep lip. Look for
            // a smaller socket on the lower slope on either side of it.
            var across=Radial(turn*Deg2Rad)*size*.82f;
            return Seat(type,mesh,x+across.x,z+across.z,size*.57f,turn+19) ||
                Seat(type,mesh,x-across.x,z-across.z,size*.61f,turn-11);
        }
        bool Seat(Stone type,Mesh mesh,float x,float z,float size,float turn)
        {
            var e=mesh.bounds;
            float r=Max(Abs(e.min.x),Abs(e.max.x)),s=Max(Abs(e.min.z),Abs(e.max.z));
            float radius=Sqrt(r*r+s*s)*size;
            var rotation=Quaternion.Euler(0,turn,0);
            if(type!=Stone.Cairn)
            {
                bool upright=type==Stone.Serac || type==Stone.Chalk;
                if(Grade(x,z)>(upright?1.15f:1.53f))return false;
                // Sample under the whole root, not only its centre. A
                // single point on a ridge may be level while either edge
                // would project dozens of metres over empty space.
                float reach=Max(.76f,size*1.18f);
                float h=Marches.Height(x,z);
                var slopeVector=new Vector3();
                float worst=0;
                for(int i=0;i<8;i++)
                {
                    var d=Radial(i*PI/4);
                    float drop=(h-Marches.Height(x+d.x*reach,z+d.z*reach))/reach;
                    if(drop>(upright?1.04f:1.26f) || drop< -1.83f)return false;
                    worst=Max(worst,drop);
                    slopeVector+=d*(drop*.25f);
                }
                if(slopeVector.magnitude>(upright?.857f:1.124f))return false;
                var normal=(slopeVector+Vector3.up).normalized;
                var slope=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),
                    upright?.245f:.56f);
                rotation=slope*rotation;
                float rise=Max(Abs(e.min.y),Abs(e.max.y));
                radius+=size*rise*Sin(Quaternion.Angle(Quaternion.identity,slope)*Deg2Rad);
                if(worst>.82f && size>3)size*=.81f;
            }
            if(Reserve(x,z,radius) || !Claim(x,z,Min(14,radius*.63f)))return false;
            SetRock(type,mesh,x,z,size,rotation);
            return true;
        }
        void SetRock(Stone type,Mesh mesh,float x,float z,float size,Quaternion rotation)
        {
            int k=(int)type;
            var go=Render(parent,names[k],mesh,finishes[k],14,true).gameObject;
            // On a sharp slope bury the bottom course into the rock face
            // as well as tipping it. The outlying slabs then read as ribs
            // of the mountain, even seen across the lake from a low angle.
            float sink=.064f;
            if(type!=Stone.Cairn)
            {
                float steep=Blend(.24f,1.44f,Grade(x,z));
                sink+=type==Stone.Granite?.1f+steep*.364f:type==Stone.Boulder?steep*.221f:.21f+steep*.57f;
            }
            go.transform.SetPositionAndRotation(new(x,Marches.Height(x,z)-sink*size,z),rotation);
            go.transform.localScale=Vector3.one*size;
            int strength=type==Stone.Cairn?2:Clamp(RoundToInt(1.72f*size),3,14);
            props.buildings.Register(go,strength,material:type==Stone.Serac?SpellLoad.Material.Ice:SpellLoad.Material.Rock);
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
                Deposit(kind,x+p.x,z+p.z,height,-yaw+random.Range(-16,16),true);
            }
        }
        internal void RockFields()
        {
            Material rock=FieldFinish("Bedrock");
            var ice=Resources.Load<Shader>("Glacier");
            finishes[(int)Stone.Granite]=finishes[(int)Stone.Boulder]=finishes[(int)Stone.Cairn]=rock;
            finishes[(int)Stone.Serac]=new Material(ice?ice:Resources.Load<Shader>("Close")){name="Blue glacial ice"};
            finishes[(int)Stone.Chalk]=new Material(rock){name="Veined chalk"};
            finishes[(int)Stone.Chalk].SetFloat("_Chalk",1);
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
                if(slope>.73f)size*=.81f;
                var kind=height<110 || slope<.35f?Stone.Boulder:Stone.Granite;
                if(z< -1710 && slope>.23f && slope<.85f && random.Unit<.43f)
                    kind=x< -235?Stone.Serac:x>262?Stone.Chalk:Stone.Granite;
                Deposit(kind,x,z,size,random.Range(0,360));
            }
        }
    }
}
