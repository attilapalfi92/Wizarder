using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The western approach climbs from a mossy valley, winds around two bare
// ridges and reaches the abbey by either bank of the ravine. The hanging
// bridge is a shortcut. Losing it never strands a traveller on either bank.
// The spatial index contains only the immutable surveyed roads.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static partial class Westreach
{
    internal static readonly Vector2 Gate=new(-778,-1116);
    internal static readonly Vector2 BridgeFrom=new(-806,-868),BridgeTo=new(-863,-948);
    internal static readonly Vector2[] Secrets={new(-903.07f,-322.21f),new(-521.28f,-811.98f)};
    internal static readonly string[] SecretDoors={"Lodge shutters","Chapel seal"};
    internal static readonly Vector2[] Fires={
        new(-537,-172),new(-873,-321),new(-697,-572),new(-744,-729),new(-674,-1037)
    };
    internal static readonly string[] Names={
        "Hartwood","Stag's Rise","High Timber","The White Stair","Riven Gorge"
    };
    internal static readonly Vector2[] Landmarks={
        new(-405,-138),new(-637,-193),new(-897,-318),new(-476,-457),new(-737,-544),
        new(-869,-692),new(-525,-806),BridgeFrom,new(-554,-1213)
    };
    internal static string Region(float x,float z)
    {
        if(x>=-870 && x<=-686 && z<=-1110 && z>=-1288)return "The Hanging Abbey";
        if(x>=-770 && x<=-672 && z<=-399 && z>=-514)return "The Heartwood Barrow";
        if(z< -842+18*Cos(x*.031f))return Names[4];
        if(z< -594+14*Sin(x*.025f))return Names[3];
        if(z< -363+29*Cos(x*.018f))return Names[2];
        return Names[x< -714+28*Sin(z*.037f)?1:0];
    }

    // A single plan supplies the map polylines, the longitudinal grades,
    // and the protected corridor for cliffs, cover and encounters.
    static Vector3[][] Roads()
    {
        Vector3 P(float x,float z,float y)=>new(x,y,z);
        Vector3 hart=P(-536,-178,18),fork=P(-560,-265,24),dale=P(-809,-434,34),
            quarry=P(-430,-361,17),works=P(-425,-460,29),timber=P(-690,-573,51),
            ice=P(-766,-916,119),spur=P(-551,-940,89),bend=P(-658,-990,105),
            gate=P(-778,-1080,136),watch=P(-932,-1042,110),westBank=P(-912,-993,108);
        return new[]{
            new[]{P(-336,-148,4),P(-374,-153,7),P(-405,-138,10),P(-437,-143,11),
                P(-475,-168,15),hart,P(-563,-160,23),P(-625,-133,20),P(-675,-150,25),
                P(-739,-138,27),P(-780,-157,32),P(-811,-156,36),P(-860,-187,39),
                P(-907,-197,43),P(-932,-246,49),P(-901,-278,57),P(-866,-322,58),
                P(-849,-359,51),P(-857,-401,39),dale},
            new[]{hart,P(-522,-229,17),fork,P(-531,-316,30),P(-482,-330,26),quarry,
                P(-399,-384,16),P(-336,-390,14)},
            new[]{fork,P(-612,-278,30),P(-652,-315,38),P(-661,-354,48),
                P(-708,-375,42),P(-770,-396,40),dale},
            new[]{quarry,P(-437,-408,24),works,P(-463,-493,35),P(-515,-524,37),
                P(-571,-552,42),P(-642,-541,44),timber},
            new[]{P(-336,-508,38),P(-384,-499,37),works},
            new[]{dale,P(-832,-489,36),P(-808,-526,42),P(-759,-530,47),
                P(-737,-544,49),timber},
            new[]{timber,P(-720,-605,58),P(-709,-651,65),P(-748,-679,74),
                P(-800,-665,80),P(-841,-692,90),P(-803,-728,99),P(-751,-734,107),
                P(-729,-776,117),P(-767,-810,123),P(-813,-843,128),P(-796,-868,125),
                P(-786,-891,122),ice,P(-689,-949,109),bend},
            new[]{timber,P(-648,-607,63),P(-626,-669,74),P(-657,-710,86),
                P(-609,-752,95),P(-550,-785,89),P(-568,-834,82),P(-521,-886,82),
                spur,P(-613,-972,99),bend},
            new[]{P(-336,-1000,88),P(-396,-1027,91),P(-439,-992,86),P(-486,-946,87),spur},
            new[]{bend,P(-680,-1031,112),P(-734,-1047,124),gate,P(Gate.x,Gate.y,136)},
            new[]{bend,P(-618,-1031,104),P(-571,-1062,100),P(-526,-1111,94),
                P(-545,-1179,98),P(-601,-1227,110),P(-633,-1275,117),P(-596,-1326,112),
                P(-554,-1352,110)},
            new[]{ice,P(-810,-955,110),P(-863,-958,100),westBank,watch,
                P(-918,-1087,114),P(-945,-1147,127),P(-914,-1191,136),
                P(-929,-1260,141),P(-893,-1307,136),P(-893,-1352,132)},
            new[]{gate,P(-826,-1070,133),P(-854,-1052,128),P(-891,-1051,119),watch},
            new[]{P(-796,-868,125),P(BridgeFrom.x,BridgeFrom.y,125)},
            new[]{P(-863,-958,100),P(BridgeTo.x,BridgeTo.y,100)},
            // A rescue path on the floor of the ravine. Never project the
            // suspended deck onto this trail or its underlying heightfield.
            new[]{P(-822,-917,46),P(-835,-908,44),P(-873,-891,50),P(-909,-870,61),
                P(-951,-890,72),P(-960,-942,84),P(-946,-973,96),westBank},
            // Both spurs terminate at real gate stones. The ring walks are
            // separate structures, never embossed on the ground beneath.
            new[]{P(-708,-375,42),P(-717,-387,41),P(-720,-402,40)},
            new[]{P(-642,-541,44),P(-661,-533,43),P(-679,-521,40),P(-692,-510,40)}
        };
    }
    internal static readonly Vector2[][] Trails;
    const int Columns=18,Rows=32,Cell=48;
    const float Shoulder=40;
    static readonly List<Leg>[] grid=new List<Leg>[Columns*Rows];
    readonly struct Leg
    {
        readonly Vector3 a,d;
        readonly float inverse;
        public Leg(Vector3 start,Vector3 end)
        {
            a=start;d=end-start;inverse=1/(d.x*d.x+d.z*d.z);
        }
        public float DistanceSquared(float x,float z,out float y)
        {
            x-=a.x;z-=a.z;
            float t=Clamp01((x*d.x+z*d.z)*inverse);
            x-=d.x*t;z-=d.z*t;y=a.y+d.y*t;
            return x*x+z*z;
        }
    }
    static int Column(float x)=>Clamp((int)((x+1056)/Cell),0,Columns-1);
    static int Row(float z)=>Clamp((int)(-z/Cell),0,Rows-1);
    static Westreach()
    {
        var paths=Roads();
        Trails=new Vector2[paths.Length][];
        for(int i=0;i<paths.Length;i++)
        {
            var p=paths[i];
            var trail=Trails[i]=new Vector2[p.Length];
            for(int j=0;j<p.Length;j++)
            {
                var a=p[j];trail[j]=new(a.x,a.z);
                if(j==0)continue;
                var b=p[j-1];
                var leg=new Leg(a,b);
                for(int col=Column(Min(a.x,b.x)-Shoulder);col<=Column(Max(a.x,b.x)+Shoulder);col++)
                for(int row=Row(Max(a.z,b.z)+Shoulder);row<=Row(Min(a.z,b.z)-Shoulder);row++)
                    (grid[row*Columns+col]??=new()).Add(leg);
            }
        }
    }
    static float Blend(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float Grade(float x,float z,float h)
    {
        // Blend the profiles at switchbacks. Choosing only the closest leg
        // creates a small vertical step on the inside of every tight bend.
        var legs=grid[Row(z)*Columns+Column(x)];
        if(legs==null)return h;
        float sum=0,weight=0,nearest=Shoulder*Shoulder;
        foreach(var line in legs)
        {
            float d=line.DistanceSquared(x,z,out float y);
            if(d>=Shoulder*Shoulder)continue;
            nearest=Min(nearest,d);
            float f=(1-d/(Shoulder*Shoulder))/(12+d);
            sum+=f*f*y;weight+=f*f;
        }
        if(weight==0)return h;
        return Lerp(sum/weight,h,Blend(4.3f,Shoulder,Sqrt(nearest)));
    }

    // x, z, rise above the local valley and radius. Peaks once visible
    // beyond the western edge of Orra now have walkable approaches.
    static readonly Vector4[] peaks={
        new(-500,-66,81,96),new(-719,-257,138,117),new(-951,-132,85,97),
        new(-965,-449,106,121),new(-550,-424,138,113),new(-860,-593,103,111),
        new(-472,-666,242,179),new(-951,-778,208,154),new(-701,-765,118,99),
        new(-642,-867,151,113),new(-416,-875,126,117),new(-949,-942,186,118),
        new(-432,-1156,221,161),new(-644,-1167,131,96),new(-964,-1133,181,116),
        // The final court overlooks a V-shaped pass between the two horns.
        new(-837,-1347,121,62),new(-674,-1343,164,81),new(-806,-1327,37,26)
    };
    static readonly float[] fireHeight={18,58,51,107,112};
    static readonly float[] siteHeight={10,31,59,31,49,100,93,125,104};
    static readonly float[] siteRadius={9,17,14,16,0,8,13,0,8};
    static float Shelf(float x,float z,float h,Vector2 centre,float floor,float radius,float edge)
    {
        x-=centre.x;z-=centre.y;
        float d=x*x+z*z;
        if(d>(radius+edge)*(radius+edge))return h;
        return Lerp(floor,h,Blend(radius,radius+edge,Sqrt(d)));
    }
    static float BridgeGap(float x,float z,out float t)
    {
        float dx=BridgeTo.x-BridgeFrom.x,dz=BridgeTo.y-BridgeFrom.y;
        x-=BridgeFrom.x;z-=BridgeFrom.y;
        t=Clamp01((x*dx+z*dz)/(dx*dx+dz*dz));
        x-=dx*t;z-=dz*t;
        return Sqrt(x*x+z*z);
    }
    internal static float Elevation(float x,float z,float road)
    {
        float floor=6+28*Blend(-35,-440,z)+46*Blend(-433,-810,z)+38*Blend(-815,-1250,z);
        float warp=PerlinNoise(x*.009f+72,z*.012f+192)-.5f;
        float spine=PerlinNoise(x*.019f+76,z*.024f+64)-.5f;
        float stone=1-Abs(2*PerlinNoise(.049f*x+.014f*z,.034f*z+47)-1);
        float crags=0;
        foreach(var p in peaks)
        {
            float a=x-p.x+warp*29,b=z-p.y+spine*23;
            float r=(a*a+b*b)/(p.w*p.w);
            if(r<1)crags=Max(crags,p.z*(1-Sqrt(r)));
        }
        float h=floor+warp*29+spine*9+3.4f*Sin(.031f*x+.014f*z);
        h+=crags*(.71f+.24f*stone+.42f*spine);
        h+=Blend(3,20,road)*(1.34f+Blend(-450,-760,z)*5)*(stone-.5f);
        h+=Blend(-54,-8,z)*(22+20*stone);
        float gap=BridgeGap(x,z,out float t);
        float chasm=Blend(66,11,gap)*Blend(0,.19f,t)*Blend(1,.78f,t);
        h=Lerp(h,37+9*stone+warp*14,chasm);
        h=Grade(x,z,h);
        if(gap<83 && road>5)
        {
            // Fold the valley walls across rough horizontal bedding planes.
            // Keep both banks, the footpath below and the upper trails level.
            float noise=PerlinNoise(x*.124f+411,z*.093f+135)-.5f;
            float strata=Sin(h*.267f+x*.048f+z*.031f+warp*1.8f);
            h+=Blend(83,31,gap)*Blend(5,15,road)*(15.4f*noise+2.48f*strata);
        }
        for(int i=0;i<Landmarks.Length;i++)
            if(siteRadius[i]>0)h=Shelf(x,z,h,Landmarks[i],siteHeight[i],siteRadius[i],i==0?5:11);
        for(int i=0;i<Fires.Length;i++)
            h=Shelf(x,z,h,Fires[i],fireHeight[i],4.9f,10);
        if(x< -648 && x> -798 && z< -379 && z> -533)
            h=HeartwoodBarrow.Bed(x,z,h);
        // The stone heads of the suspended bridge sit on real banks. Between
        // them there is open air beneath the planks, down to a playable gorge.
        if(gap<12)
        {
            float drop=Blend(0,.23f,t)*Blend(1,.77f,t);
            float lip=Lerp(125,100,t)-48*drop;
            h=Lerp(h,Min(h,lip),Blend(12,5,gap));
        }
        float abbey=Max(Abs(x+778)-92,Abs(z+1199)-89);
        if(abbey>76)return h;
        // The north wall sits on an uneven lip of rock. Three long spurs
        // show through the drift above the bend from Riven Gorge. Restrict
        // the fluting to the open escarpment, clear of both road shoulders.
        float cornice=0;
        if(x> -772 && x< -682 && z> -1110 && z< -1067 && road>7)
        {
            float belt=Blend(-772,-756,x)*Blend(-682,-704,x)*Blend(-1110,-1102,z)*
                Blend(-1067,-1082,z)*Blend(7,17,road);
            float ridge=.5f+.5f*Cos((x+748)*.277f+(z+1096)*.043f+5.3f*spine);
            float spur=ridge*ridge;
            float chips=PerlinNoise(x*.093f+101,z*.086f+318)-.5f;
            cornice=belt*Blend(-1081,-1097,z)*(2.91f*spur+2.18f*chips-.67f);
            abbey-=belt*(1.3f+9.71f*spur+2.43f*chips);
        }
        // A broken shelf rolls out from beneath the nave. Blend over a
        // longer distance behind the choir, allowing a sightline through
        // the saddle. Keep the diversion around the western flank intact.
        float span=34+23*Blend(-1220,-1300,z)+17*warp+12*spine;
        float apron=Blend(2,span,abbey);
        if(abbey>8)apron=Lerp(apron,1,Blend(8,17,abbey)*Blend(19,4.5f,road));
        float y=Lerp(136+cornice,h,apron);
        if(abbey<=3 || road<5)return y;
        float ribs=PerlinNoise(x*.087f+21,z*.06f+73)-.5f;
        float step=Sin(y*.25f+x*.081f+z*.054f+spine*3);
        float rough=Blend(3,27,abbey)*Blend(76,49,abbey)*Blend(5,16,road);
        return y+rough*(16.3f*ribs+1.48f*step);
    }
    internal static bool Reserved(float x,float z,float radius=0)
    {
        if(HeartwoodBarrow.Protect(x,z,radius))return true;
        if(Abs(x+778)<101+radius && Abs(z+1199)<99+radius)return true;
        if(BridgeGap(x,z,out _)<8+radius)return true;
        var p=new Vector2(x,z);
        foreach(var fire in Fires)
            if((p-fire).sqrMagnitude<(radius+9)*(radius+9))return true;
        for(int i=0;i<Landmarks.Length;i++)
        {
            float r=radius+Max(12,siteRadius[i]+3);
            if((p-Landmarks[i]).sqrMagnitude<r*r)return true;
        }
        return false;
    }
    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        yield return "Hartwood";
        int originalParts=props.Originals.Count,originalSections=props.buildings.Count;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        Forest(props,parent);
        timer.Stop();
        yield return "Stag's Rise";
        int start=parent.childCount;
        timer.Start();
        GroundCover(parent,props);
        Grass(parent,-1008,-680,672,69,Swept);
        timer.Stop();
        int beds=parent.childCount-start;
        yield return "The White Stair";
        timer.Start();
        Talus(props,parent);
        timer.Stop();
        int outcrops=props.buildings.Count-originalSections;
        yield return "Riven Gorge";
        timer.Start();
        BuildSites(props,parent);
        timer.Stop();
        Debug.Log($"Westreach built {props.Originals.Count-originalParts} trees, {beds} understory tiles, "+
            $"{outcrops} outcrops and {props.buildings.Count-originalSections-outcrops} landmark sections in {timer.ElapsedMilliseconds} ms");
        foreach(string stage in HeartwoodBarrow.Populate(props,parent))yield return stage;
    }
}
