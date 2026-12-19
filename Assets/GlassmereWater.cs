using UnityEngine;
using UnityEngine.Rendering;

internal static partial class Glassmere
{
    static partial void Surface(Transform parent)
    {
        // The shelf can be excavated. Use live scene depth for shallows
        // and hole edges, and the original shoreline only at the far rim.
        const int nx=144,nz=144,stride=nx+1;
        var v=new Vector3[stride*(nz+1)];
        var uv=new Vector2[v.Length];
        var triangles=new int[nx*nz*6];
        int n=0;
        for(int j=0;j<=nz;j++)
        for(int i=0;i<=nx;i++)
        {
            int x=-134+i*2,z=-1202+j*2,k=j*stride+i;
            v[k]=new(x,Level,z);
            uv[k]=new(FarSouth.Lake(x,z),0);
            if(i==0 || j==0)continue;
            triangles[n++]=k-stride-1;triangles[n++]=k-1;triangles[n++]=k;
            triangles[n++]=k-stride-1;triangles[n++]=k;triangles[n++]=k-stride;
        }
        var mesh=new Mesh{name="Meltwater",vertices=v,uv=uv,triangles=triangles};
        var go=new GameObject("Glassmere");
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var water=go.AddComponent<MeshRenderer>();
        water.sharedMaterial=new Material(Resources.Load<Shader>("GlassmereWater"));
        water.shadowCastingMode=ShadowCastingMode.Off;
    }
}
