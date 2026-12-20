using UnityEngine;
using static UnityEngine.Mathf;
using static InkUI;

// A single relief map covers the whole world. Scrolling and panning only
// change its UV rectangle. Roads use the coordinates of the walked routes.
public sealed partial class Courtyard
{
    const float mapSpan=2280,mapWest=-1140,mapNorth=124;
    static Texture2D MakeChart()
    {
        const int n=1520;
        const float sample=mapSpan/n;
        var map=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Orra / relief",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        var pixels=new Color32[n*n];
        var h=new float[n*n];
        float floor=mapNorth-mapSpan;
        // The landscape is complete before the chart is drawn. Each worker
        // samples read-only relief and writes its own rows. Finish the
        // height grid before looking up neighbours for the contour lines.
        var rows=new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=4};
        System.Threading.Tasks.Parallel.For(0,n,rows,j=>{
            for(int i=0;i<n;i++)h[i+j*n]=Marches.Height(sample*i+mapWest,sample*j+floor);
        });
        Color32 Shade(int i,int j)
        {
            int k=i+j*n;
            float x=i*sample+mapWest,z=j*sample+floor,y=h[k];
            float west=h[j*n+Max(0,i-1)],east=h[j*n+Min(n-1,i+1)];
            float north=h[Min(n-1,j+1)*n+i],south=h[Max(0,j-1)*n+i];
            float dx=(east-west)/sample,dz=(north-south)/sample;
            float slope=(dx-dz)*.5f;
            float norm=Sqrt(1+.25f*(dx*dx+dz*dz));
            float brightness=Clamp((1+.52f*slope)/norm,.31f,1.44f);
            float grain=PerlinNoise((x+940)*.071f,(z+821)*.071f);
            float variance=(grain-.5f)*32;
            float woods=variance+74*(PerlinNoise((x+1510)*.009f,(z+2385)*.009f)-.5f);
            float heart=1-SmoothStep(0,1,InverseLerp(292,418,Abs(x)+woods));
            float snow=SmoothStep(0,1,InverseLerp(-424,-618,z+variance));
            float dusk=SmoothStep(0,1,InverseLerp(-218,-288,z+variance));
            float dry=SmoothStep(0,1,InverseLerp(74,-179,x+variance))*dusk;
            float forest=SmoothStep(0,1,InverseLerp(88,191,x+variance));
            float fen=SmoothStep(0,1,InverseLerp(-86,-153,x+variance))*(1-dusk);
            var fields=Color.Lerp(new Color(.284f,.345f,.265f),new(.104f,.259f,.21f),forest);
            fields=Color.Lerp(fields,new(.116f,.269f,.264f),fen);
            fields=Color.Lerp(fields,new(.55f,.363f,.205f),dry);
            fields=Color.Lerp(fields,new(.318f,.391f,.452f),snow);
            float core=heart*(1-SmoothStep(0,1,InverseLerp(661,821,-z+woods)));
            float desert=SmoothStep(0,1,InverseLerp(296,423,x+woods))*(1-SmoothStep(0,1,InverseLerp(1302,1451,-z+woods)));
            float divide=Eastreach.GlacierSaddle(x,z,y);
            desert*=1-divide;
            float alpine=SmoothStep(0,1,InverseLerp(57,130,y+variance));
            var pines=Color.Lerp(new Color(.132f,.284f,.202f),new(.307f,.361f,.243f),InverseLerp(37,77,y+variance));
            var mountain=Color.Lerp(pines,new(.324f,.424f,.482f),alpine);
            var desertFloor=Color.Lerp(new Color(.405f,.222f,.15f),new(.63f,.473f,.286f),InverseLerp(0,94,y+variance));
            fields=Color.Lerp(Color.Lerp(mountain,desertFloor,desert),fields,core);
            snow=Max(divide,Lerp(alpine*(1-desert),snow,core));
            var stone=Color.Lerp(new Color(.363f,.32f,.28f),new(.59f,.655f,.67f),snow);
            stone=Color.Lerp(stone,new(.52f,.307f,.175f),desert);
            Color top=Color.Lerp(fields,stone,Clamp01((norm-1)*1.7f));
            top=Color.Lerp(top,new(.79f,.84f,.81f),snow*InverseLerp(92,190,y));
            float depth=Marches.WaterDepth(x,z);
            if(depth>.015f)top=Color.Lerp(new Color(.095f,.361f,.381f),new(.06f,.206f,.302f),depth*.71f);
            float contour=Lerp(10,5,core);
            if(FloorToInt(y/contour)!=FloorToInt(north/contour) || FloorToInt(y/contour)!=FloorToInt(east/contour))
                brightness*=Lerp(.76f,.86f,desert);
            // A little reflected light in the deep sandstone cuts keeps
            // adjacent terraces distinct on the reduced world chart.
            brightness=Lerp(brightness,.214f+.818f*brightness,desert*Clamp01(norm-1));
            // Decorrelate neighbouring rows. Low bits of the raw index
            // repeat in visible vertical bands over level snow and sand.
            uint fleck=unchecked((uint)k*2654435761u);
            fleck=unchecked((fleck^(fleck>>16))*2246822519u);
            brightness*=.91f+.21f*grain+((fleck>>24)-127.5f)*.00032f;
            float border=Min(Min(x-Marches.West,Marches.East-x),Min(z-Marches.South,Marches.North-z));
            top=Color.Lerp(Night,top*brightness,SmoothStep(0,1,InverseLerp(0,36,border)));
            top.a=1;
            return top;
        }
        System.Threading.Tasks.Parallel.For(0,n,rows,j=>{
            for(int i=0;i<n;i++)pixels[i+j*n]=Shade(i,j);
        });
        // Keep the ink width constant at bends. A distance mask blends
        // each pixel once even at a junction of three or four trails.
        var coverage=new float[pixels.Length];
        System.Array.Fill(coverage,16);
        void Ink(Vector2 a,Vector2 b)
        {
            Vector2 v=b-a;
            float inv=1/Max(.001f,v.sqrMagnitude);
            int left=FloorToInt((Min(a.x,b.x)-mapWest-4)/sample);
            int right=CeilToInt((Max(a.x,b.x)-mapWest+4)/sample);
            int bottom=FloorToInt((Min(a.y,b.y)-floor-4)/sample);
            int top=CeilToInt((Max(a.y,b.y)-floor+4)/sample);
            for(int j=Max(0,bottom);j<=Min(n-1,top);j++)
            for(int i=Max(0,left);i<=Min(n-1,right);i++)
            {
                int k=i+j*n;
                Vector2 d=new Vector2(mapWest+i*sample,floor+j*sample)-a;
                coverage[k]=Min(coverage[k],(d-v*Clamp01(Vector2.Dot(d,v)*inv)).sqrMagnitude);
            }
        }
        foreach(var path in Marches.AllTrails())
            for(int j=1;j<path.Length;j++)Ink(path[j-1],path[j]);
        Ink(Westreach.BridgeFrom,Westreach.BridgeTo);
        Ink(Eastreach.BridgeFrom,Eastreach.BridgeTo);
        Ink(Glassmere.Pier,Glassmere.PierEnd);
        Ink(Glassmere.PierEnd,Glassmere.Island);
        for(int i=0;i<FarSouth.Landmarks.Length;i++)Ink(FarSouth.Approaches[i],FarSouth.Landmarks[i]);
        for(int k=0;k<coverage.Length;k++)
        {
            if(coverage[k]>=13)continue;
            float d=Sqrt(coverage[k]);
            Color c=Color.Lerp(pixels[k],Void,InverseLerp(3.6f,2.26f,d)*.6f);
            pixels[k]=Color.Lerp(c,Gold,.77f*InverseLerp(2.42f,.97f,d));
        }
        map.SetPixels32(pixels);map.Apply(true,true);
        return map;
    }
}
