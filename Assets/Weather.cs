using UnityEngine;
using static UnityEngine.Random;

internal sealed partial class Marches
{
    // A small patch above the listener gives a soft edge when the
    // wizard walks out from under an eave. Probe intact structures so
    // opening the roof admits weather even without moving the player.
    static readonly int shelter=Shader.PropertyToID("_WeatherCover");
    internal static MeshRenderer Atmosphere {get;private set;}
    static int nextWeatherProbe;
    static Vector3 probeAt;
    static float coverAmount;
    internal static float SkyCover(Vector3 feet)
    {
        int sum=0;
        void Probe(float x,float z,int weight)
        {
            if(Physics.Raycast(feet+new Vector3(x,1.47f,z),Vector3.up,31,1<<11,
                QueryTriggerInteraction.Ignore))sum+=weight;
        }
        Probe(0,0,4);
        Probe(1.94f,0,1);Probe(-1.94f,0,1);
        Probe(0,1.94f,1);Probe(0,-1.94f,1);
        return sum/8f;
    }
    static void Exposure(Vector3 feet)
    {
        if(!Atmosphere)return;
        if(Time.frameCount>=nextWeatherProbe || (feet-probeAt).sqrMagnitude>1)
        {
            bool moved=(feet-probeAt).sqrMagnitude>49;
            probeAt=feet;
            nextWeatherProbe=Time.frameCount+8;
            coverAmount=feet.z>North?0:SkyCover(feet);
            if(moved)Shader.SetGlobalFloat(shelter,coverAmount);
        }
        float current=Shader.GetGlobalFloat(shelter);
        if(current!=coverAmount)Shader.SetGlobalFloat(shelter,
            Mathf.MoveTowards(current,coverAmount,Time.deltaTime*3.6f));
    }

    // Near particles wrap in the shader. The larger banks follow the
    // elevation grid and are excluded from the clearings used for combat.
    static void Weather()
    {
        var saved=state;
        InitState(61428);
        var air=new Batch();
        void Wisp(Vector3 anchor,float kind)
        {
            int n=air.v.Count;
            var tint=new Color(value,value,value,kind);
            for(int j=0;j<4;j++)
            {
                air.v.Add(anchor);
                air.c.Add(tint);
                air.uv.Add(new(j==1 || j==2?1:-1,j<2?-1:1));
            }
            air.tris.Add(n);air.tris.Add(n+1);air.tris.Add(n+2);
            air.tris.Add(n);air.tris.Add(n+2);air.tris.Add(n+3);
        }
        for(int i=0;i<896;i++)Wisp(new(value,value,value),0);
        for(int u=-311;u<=308;u+=23)
        for(int v=-651;v<=-33;v+=23)
        {
            float x=u+value*17,z=v+value*17;
            if(Reserved(x,z,3) || Mathf.Abs(x)<117 && z>-420)continue;
            bool inlet=Fen(x,z)>.61f;
            if(value<(inlet?.17f:.38f))continue;
            Wisp(At(x,z,inlet?.76f:1.04f+value*.77f),1);
        }
        for(int i=0;i<623;i++)Wisp(new(value,value,value),.21f);
        for(int i=0;i<256;i++)Wisp(new(value,value,value),.41f);
        // Low streamers hug the banks beside the upper switchbacks.
        // Choose anchors on actual snow, outside the route and hearths.
        int drifts=0,peaks=0;
        foreach(var path in FarSouth.Roads)
        for(int j=0;j+1<path.Length;j++)
        {
            var start=path[j];var end=path[j+1];
            var side=Vector3.Cross(Vector3.up,end-start).normalized;
            int count=Mathf.CeilToInt((end-start).magnitude/17);
            for(int k=0;k<count;k++)
            {
                var p=Vector3.Lerp(start,end,(k+.15f+value*.7f)/count);
                if(p.y<WorldAudio.SnowLevel(p.x,p.z)+4 || p.z< -1897 && Mathf.Abs(p.x)<117)continue;
                p+=side*((value>.5f?1:-1)*(5.6f+value*11.1f));
                if(RoadDistance(p.x,p.z)<4 || Mathf.Abs(p.y-Height(p.x,p.z))>11)continue;
                bool avoid=false;
                foreach(var fire in FarSouth.Fires)
                    if((fire-new Vector2(p.x,p.z)).sqrMagnitude<12*12){avoid=true;break;}
                if(avoid)continue;
                Wisp(At(p.x,p.z,.48f+value*.67f),.61f);
                drifts++;
            }
        }
        // Find the highest exposed point on each massif after the
        // erosion and road passes. A second torn plume shares its crest.
        foreach(var peak in FarSouth.Peaks)
        {
            var top=At(peak.x,peak.y);
            for(int x=-32;x<=32;x+=2)
            for(int z=-32;z<=32;z+=2)
            {
                if(peak.y+z<=South)continue;
                var probe=At(peak.x+x,peak.y+z);
                if(probe.y>top.y)top=probe;
            }
            if(top.y<159)continue;
            Wisp(top,.81f);
            Wisp(top+new Vector3(14,-2,4),.81f);
            peaks++;
        }
        Debug.Log($"Weather on {peaks} summits and {drifts} snowy banks");
        var go=air.Build("Pollen, spindrift and ground mist",new Material(Resources.Load<Shader>("Weather")),0);
        Atmosphere=go.GetComponent<MeshRenderer>();
        nextWeatherProbe=0;coverAmount=0;
        Shader.SetGlobalFloat(shelter,0);
        var mesh=go.GetComponent<MeshFilter>().sharedMesh;
        // The first three populations wrap around the eye, even when
        // the camera is facing away from the original central province.
        mesh.bounds=new Bounds(new(0,224,-1016),new(Span+176,704,Span+176));
        mesh.UploadMeshData(true);
        state=saved;
    }
}
