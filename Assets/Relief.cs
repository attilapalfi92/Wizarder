using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    const float Waterline=-1.25f;
    const int CoreSpan=(int)(CoreEast-CoreWest), CoreSamples=CoreSpan+1;
    internal static float WaterDepth(float x,float z) =>
        InFen(x,z)?Max(0,Waterline-Height(x,z)):
        x>CoreEast && z>=-1352?Eastreach.WaterDepth(x,z):
        Glassmere.WaterDepth(x,z);
    static bool InFen(float x,float z)=>x<-122 && x>-314 && z<-28 && z>-238;
    static float Fen(float x,float z)=>Blend(-122,-147,x)*Blend(-314,-289,x)*
        Blend(-28,-50,z)*Blend(-238,-211,z);

    // Bake the walkable surface just once. The controller, creatures, foliage
    // and chart share its one-metre lattice, including the triangle diagonal.
    // This also avoids repeating noise and route searches in every foot solve.
    static class Relief
    {
        internal static readonly float[] y=new float[CoreSamples*CoreSamples],road=new float[CoreSamples*CoreSamples];
        // The east road removes trees and rocks from a short stretch of
        // Firwood. Sample the uncut verge when choosing candidates so a
        // cleared stone cannot change the next valley's geology.
        internal static readonly float[] firs=new float[96*112],forestFloor=new float[96*112];
        static Relief()
        {
            System.Array.Fill(road,22*22);
            foreach(var line in Trails)
            {
                if(line==Rookery.GateRoad)
                    for(int z=-119;z<=-8;z++)
                    for(int x=103;x<199;x++)
                    {
                        int k=(z+119)*96+x-103;
                        firs[k]=Sqrt(road[Index(x,z)]);
                        forestFloor[k]=Elevation(x,z,firs[k]);
                    }
                for(int i=1;i<line.Length;i++)
                {
                    Vector2 a=line[i-1],b=line[i],dir=b-a;
                    float inv=1/dir.sqrMagnitude;
                    int minX=Max((int)CoreWest,FloorToInt(Min(a.x,b.x))-22);
                    int maxX=Min((int)CoreEast,CeilToInt(Max(a.x,b.x))+22);
                    int minZ=Max((int)CoreSouth,FloorToInt(Min(a.y,b.y))-22);
                    int maxZ=Min((int)North,CeilToInt(Max(a.y,b.y))+22);
                    for(int z=minZ;z<=maxZ;z++)
                    for(int x=minX;x<=maxX;x++)
                    {
                        float t=Clamp01(((x-a.x)*dir.x+(z-a.y)*dir.y)*inv);
                        float dx=x-a.x-t*dir.x,dz=z-a.y-t*dir.y;
                        int id=Index(x,z);
                        road[id]=Min(road[id],dx*dx+dz*dz);
                    }
                }
            }
            for(int z=(int)CoreSouth;z<=North;z++)
            for(int x=(int)CoreWest;x<=CoreEast;x++)
            {
                int i=Index(x,z);
                road[i]=Sqrt(road[i]);
                y[i]=Elevation(x,z,road[i]);
            }
            Clearing(new(234,-130),6.6f,true);
            Clearing(new(-244,-394),11.1f,true);
            Clearing(new(236,-393),7.9f,true);
            // Ease into the flat signal vaults over the length of the final
            // approach. A short transition made a steep lip on the west road.
            foreach(var station in Signals)Clearing(station,12,feather:30);
            foreach(var p in CourtHearths)Clearing(p,4.8f);
            for(int i=0;i<Glades.Length;i++)Clearing(Glades[i],i==5?16:10);
            // The rear of the arena and the front of the terrace overlap.
            // Set them on one foundation before adding the fine snow ripple.
            var arena=Glades[^1];
            Clearing(new(-12,-648),20,datum:y[Index((int)arena.x,(int)arena.y)]);
            OpenPasses(y,road);
            for(int z=-92;z<=-32;z++)
            for(int x=-297;x<=-197;x++)
            {
                int i=Index(x,z);
                y[i]=LanternKilns.Bed(x,z,y[i],road[i]);
            }
            for(int z=-56;z<=North;z++)
            for(int x=27;x<=142;x++)
            {
                int i=Index(x,z);
                y[i]=Rookery.Bed(x,z,y[i]);
                road[i]=Rookery.WornGround(x,z,road[i]);
            }
        }
        static void Clearing(Vector2 p,float radius,bool offPath=false,float feather=14,float? datum=null)
        {
            int range=CeilToInt(radius+feather);
            bool forest=p==CourtHearths[3];
            float centre=forest?forestFloor[((int)p.y+119)*96+(int)p.x-103]:0;
            float height=datum??y[Index((int)p.x,(int)p.y)];
            if(InFen(p.x,p.y))height=Max(height,Waterline+.44f);
            for(int j=-range;j<=range;j++)
            for(int k=-range;k<=range;k++)
            {
                int x=(int)p.x+k,z=(int)p.y+j;
                if(x<CoreWest || x>CoreEast || z<CoreSouth || z>North)continue;
                int i=Index(x,z);
                float d=Sqrt(j*j+k*k);
                float level=Blend(radius+feather,radius,d)*(offPath?Blend(3,7,road[i]):1);
                y[i]=Lerp(y[i],height+.13f*(PerlinNoise(x*.11f,z*.13f)-.5f),level);
                if(radius<5)road[i]=Min(road[i],d*.69f);
                if(forest)
                {
                    int cell=(z+119)*96+x-103;
                    forestFloor[cell]=Lerp(forestFloor[cell],centre+.13f*(PerlinNoise(x*.11f,z*.13f)-.5f),level);
                    firs[cell]=Min(firs[cell],d*.69f);
                }
            }
        }
    }
    static int Index(int x,int z)=>(z-(int)CoreSouth)*CoreSamples+x-(int)CoreWest;
    static float Read(float[] field,float x,float z)
    {
        float u=Clamp(x-CoreWest,0,CoreSpan),v=Clamp(z-CoreSouth,0,CoreSpan);
        int left=Min((int)u,CoreSpan-1),bottom=Min((int)v,CoreSpan-1);
        int i=bottom*CoreSamples+left;
        u-=left;v-=bottom;
        float a=field[i],d=field[i+CoreSamples+1];
        return u>=v ? a*(1-u)+field[i+1]*(u-v)+d*v : a*(1-v)+field[i+CoreSamples]*(v-u)+d*u;
    }
    public static float Height(float x,float z)=>z>North?0:InCourtlands(x,z)?Read(Relief.y,x,z):FarRead(Frontier.y,x,z);
    internal static float RoadDistance(float x,float z)=>InCourtlands(x,z)?Read(Relief.road,x,z):FarRead(Frontier.road,x,z);
    static bool InVerge(float x,float z)=>x>=103 && x<198 && z>=-119 && z<North;
    static float OriginalVerge(float[] f,float x,float z)
    {
        int i=FloorToInt(x),j=FloorToInt(z),k=(j+119)*96+i-103;
        float u=x-i,v=z-j;
        return u>=v?f[k]*(1-u)+f[k+1]*(u-v)+f[k+97]*v:f[k]*(1-v)+f[k+96]*(v-u)+f[k+97]*u;
    }
    static float PlantingRoad(float x,float z)=>InVerge(x,z)?OriginalVerge(Relief.firs,x,z):RoadDistance(x,z);
    static bool Reserved(float x,float z,float radius=0,bool includeRookery=true)
    {
        if(includeRookery && Rookery.Reserve(x,z,radius))return true;
        if(LanternKilns.Protect(x,z,radius))return true;
        var p=new Vector2(x,z);
        foreach(var site in CourtHearths)
            if((site-p).sqrMagnitude<(radius+4)*(radius+4))return true;
        foreach(var station in Signals)
            if((station-p).sqrMagnitude<(radius+12)*(radius+12))return true;
        for(int i=0;i<Glades.Length;i++)
        {
            float r=radius+(i==5?15:10);
            if((Glades[i]-p).sqrMagnitude<r*r)return true;
        }
        return (p-new Vector2(-12,-648)).sqrMagnitude<(radius+13)*(radius+13);
    }

    static float Elevation(float x,float z,float road)
    {
        float hills=Sin(x*.077f+z*.042f)*2+Cos(z*.096f)*1.6f+9*PerlinNoise(x*.022f+42,z*.022f+6)-4;
        float h=hills*(.38f+.62f*Blend(2,18,Path(x,z)))+.28f*PerlinNoise(x*.31f,z*.32f);
        float desert=Blend(-232,-278,z);
        float canyon=Sin(x*.16f+z*.031f)*2+6*PerlinNoise(x*.091f,z*.064f)-4;
        h=Lerp(h,canyon*Blend(6,38,Abs(x))*Blend(2,14,Abs(x-57)),desert)*Blend(-15,-48,z);
        float open=Blend(2,20,road);
        float side=Blend(105,150,Abs(x));
        float highland=Blend(-368,-425,z);
        float fine=PerlinNoise(.082f*x+28,.082f*z)-.5f;
        float ridge=PerlinNoise(.017f*x-4,.019f*z+28)-.5f;

        if(x<-100)
        {
            // Flood the hollows, keeping raised banks along the old towpaths.
            float creek=Abs(z+125+9*Sin(x*.059f)+12*ridge);
            float bank=Max(-.48f,.035f+2.37f*ridge+.84f*fine+.24f*Sin(z*.13f+x*.051f)-.58f*Blend(8,2,creek));
            float dx=x+188,dz=(z+117)*.79f;
            float basin=Min(dx*dx+dz*dz,(x+215)*(x+215)+(z+97)*(z+97));
            float inlet=Min(creek,Sqrt(basin)*.64f);
            bank=Lerp(bank,-.437f+.07f*fine,Blend(10,3,inlet+1.61f*fine));
            float bed=Waterline+Lerp(.54f,bank,Blend(1.8f,6,road));
            float fen=Fen(x,z);
            h=Lerp(h,Max(h,Waterline+.24f),Blend(-101,-122,x)*Blend(-261,-238,z));
            h=Lerp(h,bed,fen);
            // Prevailing wind cuts a rounded windward face and a narrow lee.
            float phase=x*.066f+z*.039f+1.6f*ridge+Sin(z*.091f)*.35f;
            float dune=Pow(.5f+.5f*Sin(phase-.7f*Cos(phase)),1.57f);
            float sand=2.8f+ridge*6+(-2+12*dune+.64f*fine)*(.18f+.82f*open);
            h=Lerp(h,sand,side*Blend(-220,-276,z));
        }
        if(x>105)
        {
            float meadow=Blend(-216,-349,z);
            float forest=3.1f+ridge*13+hills*.52f+fine*2;
            float pasture=13+ridge*16+5.4f*Sin(z*.029f+x*.021f)+hills*.48f;
            float east=Lerp(forest,pasture,meadow);
            h=Lerp(h,east*(.62f+.38f*open),side);
        }
        if(z<-368)
        {
            float t=Clamp01((-z-364)/246);
            float elevation=t*(57+22*t);
            float high=Blend(.22f,1,t);
            float warped=x+fine*5.4f+ridge*10.1f;
            float flank=Ridge(warped*.021f,z*.014f+8)*Ridge(z*.017f,warped*.026f);
            float fracture=Ridge((x+z*.66f)*.087f,.046f*z);
            float talus=Ridge(.213f*x-.077f*z,.126f*z+7.3f);
            float needles=Blend(62,192,Abs(x))*(.39f+.61f*high);
            float rock=(flank*flank*10.5f+3.61f*fracture+1.18f*talus)*(.29f+.83f*high);
            rock+=needles*Max(0,flank-.26f)*(.29f+fracture*.62f+talus*.16f)*26;
            float rib=Ridge(.019f*warped+.079f*z,-.081f*x);
            float exposure=Blend(5,21,road)*Blend(.41f,.81f,flank);
            rock+=exposure*(.39f+needles)*(.76f*talus+2.62f*rib-2.3f);
            float fold=3.4f*Sin(x*.028f+z*.019f)+1.2f*Sin(z*.053f)+3*ridge;
            float shelf=8*Blend(82,212,x)*(1-high);
            h=Lerp(h,elevation+fold+shelf+open*rock,highland);
            // A sight line from the last camp to the hovering instrument.
            // The shoulders stay steep, with the final flat arena below the
            // horizon of the path. The player can see the alignment from afar.
            float aisle=Abs(x+12-.22f*(z+643));
            float rise=Min(74.5f,68+.16f*(-565-z));
            float saddle=Blend(-520,-565,z)*Blend(52,12,aisle);
            h=Lerp(h,rise+.12f*fine,saddle);
        }
        // The map ends against traversable scree and then a steep rock face.
        // Leave the court's gate at the same level as the paving.
        float rim=Max(Abs(x)-291,Max(-z-638,(z+43)*Blend(14,37,Abs(x))));
        if(rim>0)
        {
            // The high shoulders break into ribs and scree, not a round lip.
            float slope=Clamp01((rim+8*ridge)/42);
            float rib=Ridge(x*.038f+z*.009f+ridge*.09f,z*.023f-4);
            float spur=Ridge(x*.106f+z*.08f,z*.063f);
            float crack=Ridge(x*.191f-z*.073f,z*.153f);
            float gap=Blend(-625,-677,z)*(1-Blend(18,66,Abs(x+12)));
            h+=slope*slope*(10+12*ridge+13*rib*rib+7*spur+5*crack)*(1-.77f*gap);
        }
        return h;
    }
}
