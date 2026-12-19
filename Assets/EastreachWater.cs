using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

internal static partial class Eastreach
{
    static Vector3 At(float x,float z,float offset=0)=>new(x,Marches.Height(x,z)+offset,z);
    static Vector3 Ground(Vector2 point,float offset=0)=>At(point.x,point.y,offset);
    static Vector3 Radial(float a)=>new(Cos(a),0,Sin(a));

    // The outer shoreline follows the same lattice as the spring bed.
    // Opaque depth resolves the waterline after a meteor excavates rock.
    static partial void Water(Transform parent)
    {
        var surface=new Material(Resources.Load<Shader>("EastreachWater"));
        foreach(var pool in pools)
        {
            int nx=CeilToInt(pool.rx*1.24f),nz=CeilToInt(pool.rz*1.44f),stride=nx+1;
            int x0=RoundToInt((pool.x-nx)/2)*2,z0=RoundToInt((pool.z-nz)/2)*2;
            var positions=new Vector3[(nx+1)*(nz+1)];
            var shore=new Vector2[positions.Length];
            var triangles=new int[nx*nz*6];
            int n=0;
            for(int j=0;j<=nz;j++)
            for(int i=0;i<=nx;i++)
            {
                int x=x0+2*i,z=z0+2*j,k=j*stride+i;
                positions[k]=new(x,pool.level,z);
                shore[k]=new(pool.Shore(x,z),0);
                if(i==0 || j==0)continue;
                triangles[n++]=k-stride-1;triangles[n++]=k-1;triangles[n++]=k;
                triangles[n++]=k-stride-1;triangles[n++]=k;triangles[n++]=k-stride;
            }
            var mesh=new Mesh{name="Spring water",vertices=positions,uv=shore,triangles=triangles};
            var go=new GameObject("Mineral spring");
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var water=go.AddComponent<MeshRenderer>();
            water.sharedMaterial=surface;
            water.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
