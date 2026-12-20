using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The high canal and the road in its shadow cross at different elevations.
// Map the continuous valley floor, then build the canal as a separate set
// of destructible arches. Both outer rim roads survive the loss of the deck.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static partial class Eastreach
{
    internal static readonly Vector2 Gate=new(728,-1112);
    internal static readonly Vector2 BridgeFrom=new(800,-718),BridgeTo=new(736,-806);
    internal static readonly Vector2[] Overlooks={new(728,-1076),new(735,-1040),new(612,-1090)};
    static readonly float[] lookoutLevel={118,140,126};
    internal static readonly Vector2[] Fires={
        new(513,-202),new(792,-342),new(590,-569),new(820,-681),new(665,-1030)
    };
    internal static readonly string[] Names={
        "Ember Wash","Jade Wells","The Salt Gardens","Glasswind Rift","The Last Canal"
    };
    internal static readonly Vector2[] Landmarks={
        new(404,-150),new(652,-129),new(883,-319),new(445,-401),
        new(527,-571),new(867,-526),BridgeFrom,new(692,-728),
        new(930,-884),new(577,-1017),new(493,-1212),new(894,-1195)
    };
    static readonly float[] fireLevel={18,22,40,72,107};
    static readonly float[] siteLevel={10,30,23,22,40,57,72,21,69,94,92,106};
    static readonly float[] siteSize={12,16,14,15,16,20,0,15,18,14,17,14};
    static float Blend(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    static float Palace(float x,float z)=>Max(Abs(x-728)-90,Abs(z+1197)-85);
    internal static string Region(float x,float z)
    {
        if(Palace(x,z)<=2)return "The Sunken Crown";
        if(z< -908+31*Cos(x*.022f))return Names[4];
        if(z< -626+23*Sin(x*.018f))return Names[3];
        if(z< -417+37*Sin(x*.015f))return Names[2];
        return Names[x>674+39*Cos(z*.026f) || z< -306+28*Sin(x*.027f)?1:0];
    }

    // Heights follow the old trade routes. The eastern branch passes the
    // three lifts. The western branch follows the exposed beds of the river.
    static Vector3[][] Roads()
    {
        Vector3 P(float x,float z,float h)=>new(x,h,z);
        var wash=P(514,-207,18);
        var fork=P(626,-296,22);
        var spring=P(790,-348,22);
        var caravan=P(467,-386,22);
        var terrace=P(620,-453,32);
        var garden=P(590,-575,40);
        var bench=P(844,-532,57);
        var lift=P(814,-682,72);
        var west=P(554,-732,32);
        var east=P(936,-788,69);
        var ford=P(731,-835,72);
        var south=P(717,-912,78);
        var quay=P(581,-981,92);
        var last=P(660,-1034,107);
        var gate=P(728,-1076,118);
        var watch=P(904,-970,86);
        return new[]{
            new[]{P(336,-142,5),P(369,-151,8),P(404,-150,10),P(443,-143,12),
                P(477,-169,15),wash},
            new[]{wash,P(564,-198,20),P(588,-162,24),P(629,-143,29),P(652,-129,30),
                P(711,-112,36),P(745,-131,41),P(790,-123,43),P(841,-160,39),
                P(899,-165,37),P(939,-203,34),P(920,-247,29),P(914,-297,25),
                P(891,-337,23),P(848,-355,22),spring},
            new[]{wash,P(558,-243,17),P(602,-254,20),fork,P(679,-286,23),
                P(710,-252,28),P(754,-259,25),P(769,-310,22),spring},
            new[]{P(336,-376,16),P(381,-365,18),P(417,-373,21),caravan,
                P(503,-350,23),P(560,-332,25),fork},
            new[]{wash,P(477,-247,22),P(438,-282,24),P(455,-325,21),caravan},
            new[]{caravan,P(490,-421,25),P(551,-433,29),P(594,-461,33),terrace,
                P(655,-414,32),P(712,-404,27),P(744,-366,25),spring},
            new[]{P(336,-526,42),P(380,-511,47),P(421,-530,50),P(450,-564,47),
                P(491,-586,42),P(538,-593,40),garden},
            new[]{terrace,P(599,-496,36),P(608,-533,39),garden},
            new[]{spring,P(817,-399,33),P(880,-413,39),P(921,-451,46),
                P(873,-477,52),bench},
            new[]{garden,P(637,-595,44),P(692,-577,47),P(733,-542,53),
                P(786,-556,55),bench,P(868,-582,62),P(853,-613,67),
                P(808,-641,71),lift,P(800,-701,72),P(BridgeFrom.x,BridgeFrom.y,72)},
            new[]{lift,P(871,-690,73),P(926,-722,79),east},
            new[]{garden,P(549,-608,41),P(536,-643,39),P(572,-683,36),west,
                P(532,-777,32),P(550,-810,41),P(601,-850,54),P(663,-871,67),
                P(702,-853,72),ford,P(BridgeTo.x,BridgeTo.y,72)},
            // The middle of this track passes through the open central arch.
            new[]{west,P(603,-742,24),P(649,-703,21),P(700,-701,21),P(733,-736,20),
                P(768,-762,18),P(807,-790,23),P(854,-806,31),P(882,-844,42),
                P(923,-843,55),east},
            new[]{ford,P(756,-876,75),south,P(663,-920,81),P(624,-953,87),quay},
            new[]{east,P(966,-828,70),P(954,-896,72),P(936,-937,78),watch,
                P(863,-988,87),P(826,-956,85),P(808,-914,81),P(770,-916,80),south},
            new[]{P(336,-982,82),P(395,-1006,84),P(438,-964,80),P(506,-949,87),quay},
            new[]{quay,P(617,-1010,100),last,P(692,-1062,114),gate,P(Gate.x,Gate.y,118)},
            new[]{watch,P(863,-1014,95),P(823,-1013,101),P(785,-1056,111),gate},
            new[]{P(785,-1056,111),P(777,-1018,121),P(749,-984,131),P(727,-1005,137),P(735,-1040,140)},
            new[]{last,P(615,-1040,116),P(584,-1063,122),P(612,-1090,126)},
            new[]{quay,P(547,-1028,92),P(527,-1081,95),P(473,-1102,90),
                P(453,-1156,86),P(465,-1204,91),P(516,-1246,96),P(533,-1291,94),P(514,-1352,90)},
            new[]{watch,P(935,-1023,92),P(918,-1083,99),P(883,-1124,107),
                P(867,-1178,108),P(884,-1235,105),P(930,-1262,100),P(947,-1317,104),P(918,-1352,106)}
        };
    }

    internal static readonly Vector2[][] Trails;
    // Only nearby segments affect a height sample. Blend grades at a turn
    // and across junctions instead of stepping between the two road heights.
    const int Cell=52,Columns=15,Rows=28;
    const float Verge=36;
    static readonly List<(Vector3 a,Vector3 span,float inv)>[] segments=new List<(Vector3,Vector3,float)>[Columns*Rows];
    static int Col(float x)=>Clamp(FloorToInt((x-336)/Cell),0,Columns-1);
    static int Row(float z)=>Clamp(FloorToInt(-z/Cell),0,Rows-1);
    static Eastreach()
    {
        var lines=Roads();
        Trails=new Vector2[lines.Length][];
        for(int i=0;i<lines.Length;i++)
        {
            var path=lines[i];
            var points=Trails[i]=new Vector2[path.Length];
            for(int j=0;j<path.Length;j++)
            {
                var a=path[j];
                points[j]=new(a.x,a.z);
                if(j==0)continue;
                var b=path[j-1];var d=b-a;
                float inv=1/(d.x*d.x+d.z*d.z);
                for(int c=Col(Min(a.x,b.x)-Verge);c<=Col(Max(a.x,b.x)+Verge);c++)
                for(int r=Row(Max(a.z,b.z)+Verge);r<=Row(Min(a.z,b.z)-Verge);r++)
                    (segments[r*Columns+c]??=new()).Add((a,d,inv));
            }
        }
    }
    static float Grade(float x,float z,float terrain)
    {
        var lines=segments[Row(z)*Columns+Col(x)];
        if(lines==null)return terrain;
        float nearest=Verge*Verge,mass=0,total=0;
        foreach(var (a,d,inv) in lines)
        {
            float dx=x-a.x,dz=z-a.z;
            float t=Clamp01((dx*d.x+dz*d.z)*inv);
            dx-=d.x*t;dz-=d.z*t;
            float ds=dx*dx+dz*dz;
            if(ds>=Verge*Verge)continue;
            nearest=Min(nearest,ds);
            float w=(1-ds/(Verge*Verge))/(14+ds);
            mass+=w*w;
            total+=(a.y+t*d.y)*w*w;
        }
        return mass==0?terrain:Lerp(total/mass,terrain,Blend(5,Verge,Sqrt(nearest)));
    }

    // Erosion leaves a broad apron, a harder sandstone lip and the narrow
    // flat caps. The same wind field cuts alcoves in both sides of a wash.
    readonly struct Mesa
    {
        readonly float x,z,rx,rz,rise,lean;
        internal Mesa(float x,float z,float width,float depth,float height,float lean=0)
        {
            this.x=x;this.z=z;rx=1/width;rz=1/depth;rise=height;this.lean=lean;
        }
        internal float Uplift(float u,float v,float bed)
        {
            v-=z;if(Abs(v)*rz>=1)return 0;
            u=(u-x-v*lean)*rx;if(Abs(u)>=1)return 0;
            v*=rz;
            float d=u*u+v*v;
            if(d>=1)return 0;
            float wall=Blend(.96f,.42f,d)*.22f+Blend(.49f,.30f,d)*.31f
                +Blend(.33f,.235f,d)*.16f+Blend(.20f,.096f,d)*.31f;
            return rise*wall*(.972f+.028f*bed);
        }
    }
    static readonly Mesa[] mesas={
        new(408,-64,72,79,86,.2f),new(602,-55,131,63,71,-.48f),new(907,-77,110,73,111,.32f),
        new(407,-214,61,76,63,-.12f),new(553,-136,48,69,52,.29f),new(669,-213,88,62,92,.48f),
        new(855,-208,90,53,58,-.62f),new(970,-286,69,111,137,.09f),new(530,-293,79,57,69,-.44f),
        new(377,-445,65,79,74,-.21f),new(631,-356,97,61,82,-.57f),new(818,-469,76,45,59,.28f),
        new(736,-464,60,95,113,.27f),new(987,-500,67,151,163,-.17f),new(398,-629,84,75,118,.69f),
        new(662,-655,98,51,68,.38f),new(774,-598,53,56,89,-.68f),new(937,-626,115,61,121,-.27f),
        new(415,-784,117,123,152,.35f),new(609,-801,65,49,87,-.43f),new(988,-756,53,75,96,.14f),
        new(840,-859,47,59,81,-.38f),new(490,-885,95,63,112,-.73f),new(738,-997,72,67,144,.19f),
        new(404,-1071,72,92,121,.08f),new(578,-1137,65,94,87,-.24f),new(976,-1142,91,85,138,.45f),
        new(402,-1278,113,104,154,.18f),new(609,-1313,71,78,77,.28f),new(837,-1325,98,63,117,-.27f)
    };
    readonly struct Spring
    {
        internal readonly float x,z,rx,rz,level;
        internal Spring(float x,float z,float rx,float rz,float level)
        {this.x=x;this.z=z;this.rx=rx;this.rz=rz;this.level=level;}
        internal float Shore(float u,float v)
        {
            u=(u-x)/rx;v=(v-z)/rz;
            if(Abs(u)>1.7f || Abs(v)>1.7f)return 3;
            float bend=v+.12f*Sin(4*u+.6f)+.045f*Sin(11*u-v*3);
            return Sqrt(u*u+bend*bend)+.054f*Sin(6*v+u*2);
        }
        internal float Bed(float u,float v,float h)
        {
            float d=Shore(u,v);
            if(d>=1.55f)return h;
            float levelHere=level-1.12f+1.12f*Blend(.12f,1,d)+2.18f*Blend(.88f,1.32f,d);
            return Lerp(levelHere,h,Blend(1.04f,1.55f,d));
        }
    }
    static readonly Spring[] pools={
        new(839,-291,43,29,19.5f),new(516,-531,34,23,37.5f),new(887,-918,24,18,75)
    };
    // Dimensionless distance for the ambient sound mix. Shore() returns
    // three outside a pool's neighbourhood, one at its bank.
    internal static float ShoreDistance(float x,float z)
    {
        float distance=3;
        foreach(var pool in pools)distance=Min(distance,pool.Shore(x,z));
        return distance;
    }
    internal static float WaterDepth(float x,float z)
    {
        foreach(var pool in pools)
            if(pool.Shore(x,z)<1.14f)return Max(0,pool.level-Marches.Height(x,z));
        return 0;
    }
    internal static float ExcavationFloor(int x,int z,float start)
    {
        if(x>458 && x<932 && z> -957 && z< -241)
            foreach(var pool in pools)
                if(pool.Shore(x,z)<1.14f)return Clamp(pool.level-1.28f,start-4.8f,start);
        return start-4.8f;
    }
    static float Platform(float h,float x,float z,Vector2 center,float level,float radius)
    {
        float dx=x-center.x,dz=z-center.y,d=dx*dx+dz*dz;
        if(d>=(radius+12)*(radius+12))return h;
        return Lerp(level,h,Blend(radius,radius+12,Sqrt(d)));
    }
    static float Canal(float x,float z,out float t)
    {
        var p=new Vector2(x,z)-BridgeFrom;
        var d=BridgeTo-BridgeFrom;
        t=Clamp01(Vector2.Dot(p,d)/d.sqrMagnitude);
        return (p-t*d).magnitude;
    }
    static float Gallery(float x,float z,int n,out float level)
    {
        var start=Overlooks[n];
        var p=new Vector2(x,z)-start;
        var d=Gate-start;
        float t=Clamp01(Vector2.Dot(p,d)/d.sqrMagnitude);
        level=Lerp(lookoutLevel[n],118,t);
        return (p-t*d).sqrMagnitude;
    }
    // Rain channels running down the mesa above the windcatcher. Keep
    // these well back from the road cuts and below the Nyquist limit of
    // the distant terrain, with the same height map for the player.
    static float JadeCrags(float x,float z,float h,float road,float wind,float wash)
    {
        if(x<718 || x>995 || z< -412 || z> -83 || h<=45 || road<=19)return h;
        float mask=Blend(718,762,x)*Blend(995,976,x)*Blend(-412,-381,z)*Blend(-83,-128,z)
            *Blend(45,78,h)*Blend(19,31,road);
        float u=x+wash*9,v=z+wind*13;
        float Bluff(float x0,float z0,float rx,float rz,float shear)
        {
            float dv=v-z0,dx=(u-x0+shear*dv)/rx;
            dv/=rz;
            return Blend(1,.11f,dx*dx+dv*dv);
        }
        float spine=22*Bluff(956,-256,22,39,.22f)+14*Bluff(966,-332,28,36,-.23f)
            +17*Bluff(873,-210,29,16,.65f)+24*Bluff(948,-315,22,28,-.45f)
            +16*Bluff(804,-228,24,31,.58f);
        float cleft=31*Bluff(969,-294,56,19,.14f)+18*Bluff(852,-197,19,34,.58f)
            +22*Bluff(949,-273,32,17,-.29f)+16*Bluff(967,-226,26,29,.36f);
        float bed=PerlinNoise(17+u*.036f,53+v*.032f);
        float channel=PerlinNoise(47+u*.031f+v*.017f,52+v*.055f-wind*.75f);
        float fluting=Blend(.39f,.79f,channel);
        return h+mask*(spine-cleft+17*(bed-.39f)-13*fluting*fluting);
    }
    internal static float Elevation(float x,float z,float road)
    {
        float floor=9+25*Blend(-50,-494,z)+21*Blend(-493,-713,z)+41*Blend(-816,-1130,z);
        float wind=PerlinNoise(91+x*.009f,75+z*.011f)-.5f;
        float wash=PerlinNoise(89+x*.021f,80+z*.018f)-.5f;
        float sand=Sin(.086f*x+.048f*z+wind*3.1f+1.6f*Sin(.019f*z+.013f*x));
        float ribs=1-Abs(Sin(.196f*x-.044f*z+wash*2));
        float shape=0;
        foreach(var mesa in mesas)shape=Max(shape,mesa.Uplift(x+wind*23+wash*9,z+wash*17,ribs));
        float h=floor+wind*21+wash*8+shape+Blend(4,22,road)*(3.4f*sand+.6f*ribs);
        h+=Blend(-75,-9,z)*(31+19*wind)+Blend(951,1008,x)*(35+23*wash);
        h=JadeCrags(x,z,h,road,wind,wash);

        float gap=Canal(x,z,out float t);
        float cut=Blend(178,48,gap)*Blend(-.08f,.31f,t)*Blend(1.08f,.68f,t);
        h=Grade(x,z,Lerp(h,19+wind*8+wash*9,cut));
        foreach(var pool in pools)h=pool.Bed(x,z,h);
        for(int i=0;i<Landmarks.Length;i++)
            if(siteSize[i]>0)h=Platform(h,x,z,Landmarks[i],siteLevel[i],siteSize[i]);
        for(int i=0;i<Fires.Length;i++)h=Platform(h,x,z,Fires[i],fireLevel[i],6);
        if(gap<13)
        {
            float drop=Blend(0,.23f,t)*Blend(1,.77f,t);
            h=Lerp(h,Min(h,72-49*drop),Blend(13,5,gap));
        }
        if(z< -997 && z> -1140 && x>580 && x<772)
            for(int i=0;i<Overlooks.Length;i++)
            {
                float d=Gallery(x,z,i,out float line);
                h=Lerp(Min(h,line),h,Blend(81,576,d));
                h=Platform(h,x,z,Overlooks[i],lookoutLevel[i],7);
            }
        return Lerp(118,h,Blend(2,25,Palace(x,z)));
    }
    internal static bool Reserved(float x,float z,float radius=0)
    {
        if(Palace(x,z)<10+radius || Canal(x,z,out _)<8+radius)return true;
        for(int i=0;i<Overlooks.Length;i++)
            if(Gallery(x,z,i,out _)<(radius+11)*(radius+11))return true;
        var p=new Vector2(x,z);
        foreach(var pool in pools)if(pool.Shore(x,z)<1.04f+radius/pool.rz)return true;
        foreach(var fire in Fires)if((p-fire).sqrMagnitude<(radius+10)*(radius+10))return true;
        for(int i=0;i<Landmarks.Length;i++)
        {
            float r=radius+Max(11,siteSize[i]+3);
            if((p-Landmarks[i]).sqrMagnitude<r*r)return true;
        }
        return false;
    }

    static partial void Water(Transform parent);
    static partial void Plant(Breakables props,Transform parent);
    static partial void Stone(Breakables props,Transform parent);
    static partial void Works(Breakables props,Transform parent);
    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        int initial=props.Originals.Count,count=props.buildings.Count;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        Water(parent);timer.Stop();
        yield return "Jade Wells";
        timer.Start();Plant(props,parent);timer.Stop();
        yield return "Glasswind Rift";
        timer.Start();Stone(props,parent);timer.Stop();
        yield return "The Last Canal";
        timer.Start();Works(props,parent);timer.Stop();
        Debug.Log($"Eastreach built {props.Originals.Count-initial} breakables and {props.buildings.Count-count} stone sections in {timer.ElapsedMilliseconds} ms");
    }
}
