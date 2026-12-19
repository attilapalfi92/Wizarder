using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

internal sealed partial class Marches
{
    // Follow the exact diagonal and metre grid of the ground mesh. Signed
    // depth lets a pool end partway across a triangle without a vertical lip.
    void FenPools()
    {
        const int startX=-314,startZ=-238,width=193,length=211;
        var points=new Vector3[width*length];
        var depth=new Vector2[points.Length];
        var triangles=new List<int>();
        var saved=state;
        InitState(30028);
        var marsh=new GameObject("Lanternglass Fen").transform;
        for(int z=0;z<length;z++)
        for(int x=0;x<width;x++)
        {
            int i=x+z*width;
            var p=new Vector3(x+startX,Waterline,z+startZ);
            points[i]=p;
            depth[i]=new(Waterline-Height(p.x,p.z),0);
            if(z*x==0)continue;
            if(depth[i].x>0 || depth[i-width-1].x>0 || depth[i-1].x>0 || depth[i-width].x>0)
            {
                triangles.Add(i-width-1);triangles.Add(i-1);triangles.Add(i);
                triangles.Add(i-width-1);triangles.Add(i);triangles.Add(i-width);
            }
        }
        var mesh=new Mesh{name="Pools",vertices=points,uv=depth,triangles=triangles.ToArray()};
        mesh.UploadMeshData(true);
        var water=new GameObject("Black water"){layer=14};
        water.transform.SetParent(marsh,false);
        water.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=water.AddComponent<MeshRenderer>();
        r.sharedMaterial=new Material(Resources.Load<Shader>("Fen"));
        r.shadowCastingMode=ShadowCastingMode.Off;
        state=saved;
    }
}
