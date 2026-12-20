using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class FarSouth
{
    sealed partial class Highlands
    {
        // Each of the five shared shapes has a single render and collision
        // surface. Break long planes into shorter ledges without changing
        // the footprint used for road clearance, or consuming random picks.
        static Mesh WeatherRock(Mesh mesh,Stone kind)
        {
            if(kind==Stone.Cairn)return mesh;
            var original=mesh.vertices;
            var source=mesh.triangles;
            var pigment=mesh.colors;
            var bounds=mesh.bounds;
            var corners=new Dictionary<Vector3,int>();
            var points=new List<Vector3>();
            var normals=new List<Vector3>();
            var colour=new List<Color>();
            var counts=new List<int>();
            var indices=new List<int>();
            int Corner(Vector3 p,Color c)
            {
                if(!corners.TryGetValue(p,out int index))
                {
                    corners[p]=index=points.Count;
                    points.Add(p);normals.Add(Vector3.zero);
                    colour.Add(c);counts.Add(1);
                }
                else {colour[index]+=c;counts[index]++;}
                return index;
            }
            void Face(int a,int b,int c)
            {
                var raw=Vector3.Cross(points[b]-points[a],points[c]-points[a]);
                if(raw.sqrMagnitude<1e-13f)return;
                var axis=raw.normalized;
                normals[a]+=axis;normals[b]+=axis;normals[c]+=axis;
                indices.Add(a);indices.Add(b);indices.Add(c);
            }
            int Split(int a,int b)
            {
                var q=(original[a]+original[b])*.5f;
                float span=(original[a]-original[b]).magnitude;
                float dip=Sin(6.32f*q.x+8.47f*q.z+7.5f*q.y);
                float carve=Cos(5.66f*q.x-12.65f*q.z+9.12f*q.y);
                float slide=Sin(13.56f*q.x+8.44f*q.z-4.12f*q.y);
                float amount=kind==Stone.Granite?.108f:kind==Stone.Serac?.079f:.064f;
                // The same edge always produces the same point, including
                // the diagonals of the cap and copies on adjacent faces.
                q+=new Vector3(dip,.56f*carve,slide)*(Min(.69f,span)*amount);
                return Corner(bounds.ClosestPoint(q),(pigment[a]+pigment[b])*.5f);
            }
            for(int k=0;k<source.Length;k+=3)
            {
                int a=source[k],b=source[k+1],c=source[k+2];
                int i=Corner(original[a],pigment[a]);
                int j=Corner(original[b],pigment[b]);
                int l=Corner(original[c],pigment[c]);
                if(kind==Stone.Boulder){Face(i,j,l);continue;}
                int ab=Split(a,b),bc=Split(b,c),ca=Split(c,a);
                Face(i,ab,ca);Face(ab,j,bc);Face(ca,bc,l);Face(ab,bc,ca);
            }
            for(int i=0;i<points.Count;i++)
            {
                normals[i]=normals[i].normalized;
                var c=colour[i]/counts[i];
                if(kind==Stone.Granite)c.a=Max(c.a,.42f+.41f*Clamp01(points[i].y));
                colour[i]=c;
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colour);
            var data=new Vector2[points.Count];
            for(int i=0;i<data.Length;i++)data[i]=new(-2,0);
            mesh.uv=data;
            mesh.SetTriangles(indices,0);
            return mesh;
        }
    }
}
