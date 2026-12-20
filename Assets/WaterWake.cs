using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// A moving bolt can cross the surface, hit the bed, and start Scald on
// the same frame. These observations feed one growing wave. A stronger
// impact can enlarge it without resetting its outward travel.
internal sealed class WaterWake
{
    const int Slots=5;
    readonly Vector4[] waves=new Vector4[Slots],profiles=new Vector4[Slots];
    readonly MeshRenderer[] spray=new MeshRenderer[Slots];
    Material material;
    MaterialPropertyBlock parameters;
    Mesh crown;
    int next;
    float expires;
    internal bool Emit(WaterContact hit,float strength,float radius)
    {
        var p=hit.point;
        float power=Clamp(strength*(.36f+.74f*Sqrt(Clamp01(hit.depth))),.09f,3.74f);
        float width=Clamp(.051f+.148f*Sqrt(radius)+.092f*power,.085f,.793f);
        float now=Time.time;
        int index=-1;
        for(int k=0;k<Slots;k++)
        {
            int slot=(next+Slots-1-k)%Slots;
            var w=waves[slot];
            if(w.w<=0 || now-w.z>.115f || Abs(profiles[slot].x-p.y)>.04f)continue;
            float dx=p.x-w.x,dz=p.z-w.y;
            if(dx*dx+dz*dz>1.54f)continue;
            if(w.w>=power-.014f)return false;
            index=slot;break;
        }
        bool start=index<0;
        if(start)
        {
            index=next;
            next=(next+1)%Slots;
            waves[index]=new(p.x,p.z,now,power);
        }
        else
        {
            waves[index].w=power;
            width=Max(width,profiles[index].z);
        }
        var wave=waves[index];
        profiles[index]=new(p.y,hit.depth,width,.79f*index+Sin(wave.x+wave.y*.31f));
        Shader.SetGlobalVectorArray("_ReedStep",waves);
        Shader.SetGlobalVectorArray("_WaterRing",profiles);
        if(!spray[index])Create(index);
        var draw=spray[index];
        draw.transform.position=new(wave.x,p.y,wave.y);
        parameters.SetFloat("_WaterSlot",index);
        draw.SetPropertyBlock(parameters);
        draw.enabled=true;
        expires=now+2.1f;
        return start;
    }
    internal void Tick()
    {
        if(expires==0)return;
        float now=Time.time;
        for(int i=0;i<Slots;i++)
            if(waves[i].w>0 && now>waves[i].z+.51f+.425f*waves[i].w && spray[i].enabled)
                spray[i].enabled=false;
        if(now>expires)expires=0;
    }
    internal void Clear()
    {
        next=0;expires=0;
        for(int i=0;i<Slots;i++)
        {
            if(spray[i])spray[i].enabled=false;
            waves[i]=profiles[i]=Vector4.zero;
        }
        Shader.SetGlobalVectorArray("_ReedStep",waves);
        Shader.SetGlobalVectorArray("_WaterRing",profiles);
    }
    void Create(int i)
    {
        if(!crown)
        {
            crown=Brush();
            material=new Material(Resources.Load<Shader>("WaterSpray"));
            parameters=new();
        }
        var go=new GameObject("Breaking water"){layer=10};
        go.AddComponent<MeshFilter>().sharedMesh=crown;
        var r=spray[i]=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=material;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
    }

    // Two continuous surfaces form the ejected rim and the returning
    // central jet. Droplet quads have separate launch angles, speeds
    // and phases. The shader integrates the trajectories in world space.
    static Mesh Brush()
    {
        const int slices=152,rows=8,drops=239;
        var v=new List<Vector3>();
        var uv=new List<Vector4>();
        var tris=new List<int>();
        void Quad(int a,int b,int c,int d)
        {
            tris.Add(a);tris.Add(b);tris.Add(c);
            tris.Add(a);tris.Add(c);tris.Add(d);
        }
        for(int layer=0;layer<2;layer++)
        for(int k=0;k<=slices;k++)
        {
            float theta=(k%slices)*2*PI/slices;
            float ridge=.59f+.18f*Sin(theta*7+layer)+.164f*Cos(theta*12)+.067f*Sin(theta*29);
            for(int j=0;j<rows;j++)
            {
                int index=v.Count;
                v.Add(new(Cos(theta),layer,Sin(theta)));
                uv.Add(new((float)k/slices,(float)j/(rows-1),ridge,.5f+.5f*Cos(theta*13)));
                if(j>0 && k>0)Quad(index-rows-1,index-rows,index,index-1);
            }
        }
        var rng=new System.Random(15673);
        for(int j=0;j<drops;j++)
        {
            float theta=j*2.3999632f;
            float seed=(float)rng.NextDouble(),reach=(float)rng.NextDouble();
            int index=v.Count;
            for(int k=0;k<4;k++)
            {
                v.Add(new(Cos(theta),2,Sin(theta)));
                uv.Add(new(k<2?-1:1,k==0 || k==3?-1:1,seed,reach));
            }
            Quad(index,index+1,index+2,index+3);
        }
        var mesh=new Mesh{name="Water curtain and beads"};
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
        mesh.bounds=new Bounds(Vector3.up*4,new Vector3(25,11,25));
        mesh.UploadMeshData(true);
        return mesh;
    }
}
