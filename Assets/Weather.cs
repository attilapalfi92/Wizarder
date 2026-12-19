using UnityEngine;
using static UnityEngine.Random;

internal sealed partial class Marches
{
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
        var go=air.Build("Pollen, spindrift and ground mist",new Material(Resources.Load<Shader>("Weather")),0);
        var mesh=go.GetComponent<MeshFilter>().sharedMesh;
        mesh.bounds=new Bounds(new(0,96,-344),new(756,380,756));
        mesh.UploadMeshData(true);
        state=saved;
    }
}
