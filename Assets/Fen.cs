using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed partial class Marches
{
    // The bed can change while the wizard is here. As on Glassmere,
    // keep a continuous horizontal surface and clip against the rendered
    // floor. A new crater fills to the same level as the adjacent pool.
    void FenPools()
    {
        const int startX=-314,startZ=-238,width=13,length=15;
        var points=new Vector3[width*length];
        var triangles=new List<int>((width-1)*(length-1)*6);
        var marsh=new GameObject("Lanternglass Fen").transform;
        for(int z=0;z<length;z++)
        for(int x=0;x<width;x++)
        {
            int i=x+z*width;
            points[i]=new(startX+16*x,Waterline,startZ+15*z);
            if(z*x==0)continue;
            triangles.Add(i-width-1);triangles.Add(i-1);triangles.Add(i);
            triangles.Add(i-width-1);triangles.Add(i);triangles.Add(i-width);
        }
        var mesh=new Mesh{name="Pools",vertices=points,triangles=triangles.ToArray()};
        mesh.UploadMeshData(true);
        var water=new GameObject("Black water"){layer=14};
        water.transform.SetParent(marsh,false);
        water.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=water.AddComponent<MeshRenderer>();
        r.sharedMaterial=new Material(Resources.Load<Shader>("Fen"));
        r.shadowCastingMode=ShadowCastingMode.Off;
    }
}
