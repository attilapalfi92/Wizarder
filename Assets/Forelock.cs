using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Cluster long strands around swept guides. The lower face, fade and
// shorter hair still come from the local portrait pack. The waves carry
// across the seam of the original loft, including on the field mesh.
internal static class Forelock
{
    internal static void Comb(Mesh mesh,bool near)
    {
        var p=new List<Vector3>(mesh.vertices);
        var n=new List<Vector3>(mesh.normals);
        var dye=new List<Vector2>(mesh.uv2);
        var triangles=new List<int>(mesh.triangles);
        var rng=new System.Random(2741);
        float R()=>(float)rng.NextDouble();
        float S()=>2*R()-1;
        var path=new Vector3[near?17:10];
        void Weave(float tint,float width)
        {
            int first=p.Count;
            for(int j=0;j<path.Length;j++)
            {
                var tangent=(path[Min(path.Length-1,j+1)]-path[Max(0,j-1)]).normalized;
                float w=1+Floor(width*36)+.99f*j/(path.Length-1);
                int i=first+2*j;
                p.Add(path[j]);p.Add(path[j]);
                n.Add(tangent);n.Add(tangent);
                dye.Add(new(tint,-w));dye.Add(new(tint,w));
                if(j==0)continue;
                triangles.Add(i-2);triangles.Add(i-1);triangles.Add(i);
                triangles.Add(i);triangles.Add(i-1);triangles.Add(i+1);
            }
        }
        for(int k=0;k<84;k++)
        {
            var guides=new System.Random(k*317+492);
            float F()=>(float)guides.NextDouble();
            float start=F();
            float side=k%6==0?-1:1;
            float wave=F()*6.28f,part=side<0?-.57f-.49f*start:-.65f+1.46f*start;
            float span=1.11f+.74f*F();
            float crown=F();
            float lift=4+F()*6;
            for(int strand=0;strand<(near?25:7);strand++)
            {
                float split=S(),shift=S(),fluff=R(),curl=R();
                float tint=R()<.017f?.82f:R()*.64f;
                float width=(near?.37f:.73f)*(.62f+.68f*R());
                for(int j=0;j<path.Length;j++)
                {
                    float t=j/(float)(path.Length-1);
                    float u=Clamp01(t*(1+.09f*split));
                    float bend=Sin(PI*u);
                    float a=part+.075f*shift+side*(span*u*u+.47f*u+.08f*Sin(7*u+wave));
                    float b=.56f+.035f*split+(.21f+.49f*crown)*Sin(u*3.64f)+.39f*u;
                    b+=.047f*Sin(6*u+wave)+.027f*Sin(9*u+curl);
                    float plume=1-SmoothStep(0,1,InverseLerp(.25f,1,start));
                    float r=lift*(.61f+.55f*fluff)*bend-17*Pow(1-u,12)-13*Pow(u,6);
                    r+=1.42f*Sin(16*u+wave+shift)+1.8f*shift;
                    float x=3+Sin(a)*Cos(b)*(88+r)+side*5*crown*bend;
                    float y=157+Sin(b)*(98+r)+plume*bend*(3+shift*2);
                    float z=-18+Cos(a)*Cos(b)*(118+r)+plume*(9+curl*4)*Sin(PI*Min(1,u*2.35f));
                    // Comb the high fibres across the crown. Without a
                    // guide there the bunches converge into two spikes.
                    float ridge=254.1f-.0056f*(x-3)*(x-3)-.0026f*(z-4)*(z-4)+
                        1.55f*Sin(.087f*x+.031f*z)+1.4f*fluff;
                    float curve=y-ridge;
                    y-=.5f*(curve+Sqrt(curve*curve+6));
                    path[j]=new Vector3(x,y,z)*.001f;
                }
                Weave(tint,width);
            }
        }
        if(p.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetUVs(1,dye);mesh.SetTriangles(triangles,0);
    }
}
