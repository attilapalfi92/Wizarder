using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Abyss
{
    // Chips lofted by the pressure front. Pieces keep their broken edges,
    // grain and spin axis for the entire trajectory. Large debris is physical.
    sealed class Rubble
    {
        readonly Vector3[][] forms=new Vector3[32][];
        readonly Mesh mesh=new Mesh{name="Split shale"};
        readonly MeshRenderer renderer;
        readonly List<Vector3> vertices=new(4096),grain=new(4096);
        readonly List<Color> colors=new(4096);
        readonly List<int> indices=new(20480);
        public Rubble()
        {
            for(int j=0;j<forms.Length;j++)
            {
                int seed=5137+j*103;
                int sides=5+j%4;
                var points=forms[j]=new Vector3[3*sides];
                float depth=.47f+.49f*Noise(seed+43);
                float thickness=.28f+.61f*Noise(seed+44);
                float shift=(Noise(seed+45)-.5f)*.48f;
                for(int i=0;i<sides;i++)
                {
                    int k=seed+8*i;
                    float angle=(i+.38f*Noise(k+1))*2*PI/sides;
                    var arm=Radial(angle)*(.69f+.43f*Noise(k+2));
                    arm.z*=depth;
                    points[i]=arm*(.52f+.47f*Noise(k+3))-Up*(thickness*(.68f+.38f*Noise(k+4)));
                    points[sides+i]=arm+Up*(thickness*(Noise(k+5)-.5f)*.7f);
                    points[2*sides+i]=arm*(.47f+.51f*Noise(k+6))+Vector3.right*shift
                        +Up*(thickness*(.73f+.33f*Noise(k+7)));
                }
            }
            var o=new GameObject(mesh.name);
            mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.MarkDynamic();
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=o.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial=new Material(Resources.Load<Shader>("AbyssShale"));
            renderer.enabled=false;
        }
        void Triangle(int a,int b,int c)
        {
            indices.Add(a);indices.Add(b);indices.Add(c);
        }
        public void Add(Vector3 center,float radius,int seed,float age,bool reversal)
        {
            if(radius<.003f)return;
            var shape=forms[seed&31];
            var axis=Radial(Noise(seed+11)*2*PI)+Up*(Noise(seed+12)*2-1);
            float speed=(79+Noise(seed+13)*313)*(seed%2==0?1:-1);
            var tumble=Quaternion.AngleAxis(age*speed,axis)*Quaternion.Euler(Noise(seed)*180,Noise(seed+1)*360,Noise(seed+3)*180);
            var color=reversal?new Color(.19f,.68f,.63f,-2):new Color(.64f,.43f,1,-2);
            int start=vertices.Count,n=shape.Length/3;
            for(int i=0;i<shape.Length;i++)
            {
                vertices.Add(center+tumble*(shape[i]*radius));
                grain.Add(shape[i]*2.63f+Up*(seed%47));
                colors.Add(color);
            }
            for(int i=0;i<2*n;i++)
            {
                int a=start+i,b=(i+1)%n==0?a+1-n:a+1;
                Triangle(a,b,a+n);
                Triangle(b,b+n,a+n);
            }
            int top=start+2*n;
            for(int i=1;i<n-1;i++)
            {
                Triangle(start,start+i+1,start+i);
                Triangle(top,top+i,top+i+1);
            }
        }
        public void Flush()
        {
            if(!renderer)return;
            renderer.enabled=vertices.Count>0;
            if(vertices.Count==0)return;
            mesh.Clear();
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,grain);mesh.SetTriangles(indices,0);
            vertices.Clear();grain.Clear();colors.Clear();indices.Clear();
        }
    }
}
