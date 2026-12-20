using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    // Both grids use 48x48 quads per patch. Keep the full perimeter even
    // in the distant mesh so a near patch always meets its neighbours.
    const int Stride=TileSize+1;
    sealed class LandTile
    {
        internal readonly int x,z,step;
        internal readonly MeshFilter filter;
        internal readonly MeshCollider collider;
        internal readonly Mesh full,far;
        internal LandTile(int x,int z,int step,GameObject obj,Mesh distant)
        {
            this.x=x;this.z=z;this.step=step;
            filter=obj.GetComponent<MeshFilter>();
            collider=obj.GetComponent<MeshCollider>();
            full=filter.sharedMesh;far=distant;
        }
        internal bool Touches(float left,float bottom,float right,float top)=>
            x<=right && x+TileSize*step>=left && z<=top && z+TileSize*step>=bottom;
    }
    static readonly List<LandTile> groundTiles=new();
    static Vector2 viewpoint=new(-9000,0);
    internal static void GroundView(Vector3 where)
    {
        daylight?.Flush();
        Exposure(where);
        var here=new Vector2(where.x,where.z);
        if((here-viewpoint).sqrMagnitude<24*24)return;
        viewpoint=here;
        ShowScenery(here);
        foreach(var tile in groundTiles)
        {
            float half=tile.step*TileSize*.5f;
            bool near=(here-new Vector2(tile.x+half,tile.z+half)).sqrMagnitude<(212+half)*(212+half);
            var mesh=near?tile.full:tile.far;
            if(tile.filter.sharedMesh!=mesh)tile.filter.sharedMesh=mesh;
        }
    }

    static int[] DistantIndices()
    {
        var faces=new List<int>(2500);
        const int interval=4;
        for(int z=0;z<TileSize;z+=interval)
        for(int x=0;x<TileSize;x+=interval)
        {
            int a=x+z*Stride,b=a+interval*Stride,c=b+interval,d=a+interval;
            int middle=a+interval/2*(Stride+1);
            void Fan(int from,int to,int dir,bool edge)
            {
                if(!edge){faces.Add(middle);faces.Add(from);faces.Add(to);return;}
                for(int i=from;i!=to;i+=dir){faces.Add(middle);faces.Add(i);faces.Add(i+dir);}
            }
            Fan(a,b,Stride,x==0);
            Fan(b,c,1,z==TileSize-interval);
            Fan(c,d,-Stride,x==TileSize-interval);
            Fan(d,a,-1,z==0);
        }
        return faces.ToArray();
    }
    static readonly int[] lowFaces=DistantIndices();

    void AddPatch(int x,int z,int step,GameObject go,Mesh mesh)
    {
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=ground;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        go.AddComponent<MeshCollider>().sharedMesh=mesh;
        var low=Object.Instantiate(mesh);
        low.name="Upland vista";low.triangles=lowFaces;
        groundTiles.Add(new LandTile(x,z,step,go,low));
    }
    static int[] allFaces;
    // The core has twice the edge samples of its neighbours. Interpolate
    // attributes on the long edge at that extra vertex, including after a
    // crater. Otherwise a row of alternating dark triangles catches light.
    static void MatchVerge(int x,int z,Vector3[] normals,Color32[] masks=null)
    {
        void Midpoints(int start,int stride)
        {
            for(int k=1;k<TileSize;k+=2)
            {
                int i=start+k*stride;
                normals[i]=(normals[i-stride]+normals[i+stride])*.5f;
                if(masks!=null)masks[i]=Color32.Lerp(masks[i-stride],masks[i+stride],.5f);
            }
        }
        if(x==CoreWest)Midpoints(0,Stride);
        if(x+TileSize==CoreEast)Midpoints(TileSize,Stride);
        if(z==CoreSouth)Midpoints(0,1);
    }
    static Vector3 NormalAt(int a,int b,int step)
    {
        // At every shared support use both sides of the same two-metre
        // stencil. Boundary heights can change on either side of an impact.
        if(Max(Abs(a)-CoreEast,CoreSouth-b)==0)step=Pitch;
        return new Vector3(Height(a-step,b)-Height(a+step,b),2*step,
            Height(a,Max((int)South,b-step))-Height(a,Min((int)North,b+step))).normalized;
    }
    IEnumerable<string> LayFrontier()
    {
        const int size=Stride*Stride,width=TileSize*Pitch;
        var land=new GameObject("The outer ranges").transform;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var v=new Vector3[size];
        var n=new Vector3[size];
        var masks=new Color32[size];
        int count=0;
        for(int z=(int)South;z<North;z+=width)
        {
            if((z-(int)South)%(width*2)==0)yield return "Across the outer ranges";
            for(int x=(int)West;x<East;x+=width)
            {
                if(x>=CoreWest && x<CoreEast && z>=CoreSouth)continue;
                int k=0;
                for(int dz=0;dz<=width;dz+=Pitch)
                for(int dx=0;dx<=width;dx+=Pitch)
                {
                    int a=x+dx,b=z+dz;
                    int i=FarIndex(a,b);
                    float h=Frontier.y[i];
                    float l=Frontier.y[a==West?i:i-1],r=Frontier.y[a==East?i:i+1];
                    float s=Frontier.y[b==South?i:i-OuterCount],t=Frontier.y[b==North?i:i+OuterCount];
                    v[k]=new Vector3(a,h,b);
                    n[k]=new Vector3(l-r,4,s-t).normalized;
                    float verge=Max(Abs(a)-CoreEast,CoreSouth-b);
                    masks[k]=new Color(Clamp01(Frontier.road[i]/(8+SmoothStep(0,1,verge/16))),PerlinNoise(a*.13f,b*.13f),0,
                        Clamp01(.71f-.22f*(l+r+t+s-4*h)));
                    if(verge==0)
                    {
                        // Same normal and occlusion as the adjoining metre
                        // grid, including its one-sided boundary stencil.
                        int j=Index(a,b);
                        l=Relief.y[a==CoreWest?j:j-1];r=Relief.y[a==CoreEast?j:j+1];
                        t=Relief.y[b==North?j:j+CoreSamples];s=Relief.y[b==CoreSouth?j:j-CoreSamples];
                        n[k]=NormalAt(a,b,Pitch);
                        masks[k]=new Color(Clamp01(Relief.road[j]/8),PerlinNoise(a*.13f,b*.13f),Fen(a,b),
                            Clamp01(.71f-(l+r+t+s-4*h)*.65f));
                    }
                    k++;
                }
                var mesh=new Mesh{name="Mountain ways",vertices=v,normals=n,colors32=masks,triangles=allFaces};
                var tile=new GameObject("Mountain ways");
                tile.transform.SetParent(land,false);
                AddPatch(x,z,Pitch,tile,mesh);
                count++;
            }
        }
        CaravanTracks.Lay();
        viewpoint=new(-9900,0);
        GroundView(Vector3.zero);
        props.onEarthImpact=Excavate;
        Debug.Log($"Ground {groundTiles.Count} patches ({count} outer) {Span} x {Span} m. Frontier in {clock.ElapsedMilliseconds} ms");
    }

    // Terrain deformation updates the same samples used for body placement,
    // surface queries and the collision mesh. Several blows in one rendered
    // frame rebuild a tile only once. Save only vertices actually displaced.
    static readonly Dictionary<int,float> originalSoil=new();
    static readonly HashSet<LandTile> excavated=new(),rebuild=new();
    // The procedural samples survive a scene reload when domain reload is
    // disabled. Undo the old scene's edits before the first new ground query.
    // Its Unity objects may already be destroyed, so don't recook them.
    static void BeginLandscape()
    {
        daylight?.Release();
        daylight=null;
        RestoreSoil();
        rebuild.Clear();
        excavated.Clear();
        groundTiles.Clear();
        groups.Clear();
        viewpoint=new(-9900,0);
        allFaces=null;
    }
    static void RestoreSoil()
    {
        foreach(var record in originalSoil)
            GroundSample(record.Key%Samples+(int)West,record.Key/Samples+(int)South,record.Value);
        originalSoil.Clear();
    }
    static int SoilKey(int x,int z)=>(z-(int)South)*Samples+(x-(int)West);
    static void GroundSample(int x,int z,float h)
    {
        if(InCourtlands(x,z))Relief.y[Index(x,z)]=h;
        if((x&1)==0 && (z&1)==0)Frontier.y[FarIndex(x,z)]=h;
    }
    internal static float ExcavationRadius(float radius,float force)=>Clamp(radius*1.35f+force*.002f,2.65f,8.75f);
    static void Excavate(Vector3 p,float radius,float force)
    {
        float size=ExcavationRadius(radius,force);
        float depth=Clamp(.34f+(force-102)*.0042f,.34f,size*.4f);
        int fromX=Max((int)West+2,FloorToInt(p.x-size));
        int fromZ=Max((int)South+2,FloorToInt(p.z-size));
        int toX=Min((int)East-2,CeilToInt(p.x+size));
        int toZ=Min((int)North-2,CeilToInt(p.z+size));
        for(int z=fromZ;z<=toZ;z++)
        for(int x=fromX;x<=toX;x++)
        {
            if(!InCourtlands(x,z) && ((x|z)&1)!=0)continue;
            float dx=x-p.x,dz=z-p.z;
            float r=Sqrt(dx*dx+dz*dz)/size;
            if(r>=1)continue;
            int key=SoilKey(x,z);
            float h=Height(x,z);
            if(!originalSoil.TryGetValue(key,out float start))originalSoil[key]=start=h;
            float wall=Blend(1,.12f,r);
            float groove=.91f+.18f*PerlinNoise(x*.7f,z*.8f);
            float limit=x>CoreEast?Eastreach.ExcavationFloor(x,z,start):Glassmere.ExcavationFloor(x,z,start);
            if(InFen(x,z) && start<=Waterline+2)limit=Max(limit,Min(start,Waterline-1.28f));
            GroundSample(x,z,Max(limit,h-depth*wall*groove));
        }
        // The shared boundary has a midpoint only on the one-metre side.
        void Join(int x,int z,int u,int v)
        {
            int key=SoilKey(x,z);
            if(!originalSoil.ContainsKey(key))originalSoil.Add(key,Height(x,z));
            GroundSample(x,z,(Height(x-u,z-v)+Height(x+u,z+v))*.5f);
        }
        if(fromZ<=CoreSouth && toZ>=CoreSouth)
            for(int x=fromX-1;x<=toX+1;x++)
                if((x&1)!=0 && Abs(x)<CoreEast)Join(x,(int)CoreSouth,1,0);
        if(Max(Abs(fromX),Abs(toX))>=CoreEast)
            for(int z=fromZ-1;z<=toZ+1;z++)
                if((z&1)!=0 && z>CoreSouth && z<North && fromX*toX>0 &&
                    Min(Abs(fromX),Abs(toX))<=CoreEast)Join((int)(Sign(p.x)*CoreEast),z,0,1);
        foreach(var tile in groundTiles)
            if(tile.Touches(fromX-3,fromZ-3,toX+3,toZ+3)){rebuild.Add(tile);excavated.Add(tile);}
    }

    static readonly Vector3[] newGround=new Vector3[Stride*Stride],newNormals=new Vector3[Stride*Stride];
    internal static void ApplyCraters(bool restore=false)
    {
        if(restore)
        {
            RestoreSoil();
            rebuild.UnionWith(excavated);
            excavated.Clear();
        }
        if(rebuild.Count==0)return;
        foreach(var patch in rebuild)
        {
            int i=0;
            for(int v=0;v<=TileSize;v++)
            for(int u=0;u<=TileSize;u++)
            {
                int x=patch.x+u*patch.step,z=patch.z+v*patch.step;
                newGround[i]=new Vector3(x,Height(x,z),z);
                newNormals[i++]=NormalAt(x,z,patch.step);
            }
            if(patch.step==1)MatchVerge(patch.x,patch.z,newNormals);
            void Apply(Mesh mesh)
            {
                mesh.vertices=newGround;
                mesh.normals=newNormals;
                mesh.RecalculateBounds();
            }
            Apply(patch.full);Apply(patch.far);
            patch.collider.sharedMesh=patch.full;
        }
        rebuild.Clear();
        Physics.SyncTransforms();
    }
}
