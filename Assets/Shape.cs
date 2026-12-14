using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// One material and one combined mesh per moving joint.
internal sealed class Shape
{
    internal readonly bool Reduced;
    internal Shape(bool reduced=false){Reduced=reduced;}
    readonly List<Vector3> v=new();
    internal int VertexCount=>v.Count;
    readonly List<Color> c=new();
    readonly List<int> tri=new();
    // Sample a continuous surface. The first parameter runs along the contour,
    // the second follows the length. Shared vertices keep highlights continuous.
    public void Surface(int cols,int rows,bool closed,System.Func<float,float,Vector3> sample,Color color,
                        System.Func<float,float,float> shade=null,bool flip=false,
                        System.Func<float,float,Color> attributes=null)
    {
        if(Reduced){cols=Max(3,(cols+1)/2);rows=Max(1,(rows+1)/2);}
        int width=closed?cols:cols+1, start=v.Count;
        for(int j=0;j<=rows;j++)
        for(int i=0;i<width;i++)
        {
            float u=i/(float)cols,t=j/(float)rows;
            v.Add(sample(u,t));
            float light=shade==null?1:shade(u,t);
            c.Add(attributes!=null?attributes(u,t):new Color(color.r*light,color.g*light,color.b*light,color.a));
            if(j==0||i==cols)continue;
            int b=start+(j-1)*width+i,d=start+(j-1)*width+(i+1)%width;
            if(flip)(b,d)=(d,b);
            tri.Add(b);tri.Add(b+width);tri.Add(d);tri.Add(d);tri.Add(b+width);tri.Add(d+width);
        }
    }

    // Each row describes height, lateral radius, front radius and forward offset.
    public static Vector4 Profile(Vector4[] rows,float t)
    {
        float f=Clamp01(t)*(rows.Length-1);
        int j=Min((int)f,rows.Length-2);
        float u=f-j;
        var a=rows[Max(0,j-1)];var b=rows[j];var d=rows[j+1];var e=rows[Min(rows.Length-1,j+2)];
        return b+.5f*u*((d-a)+u*(2*a-5*b+4*d-e+u*(3*(b-d)+e-a)));
    }
    public void Seam(System.Func<float,Vector3> path,int steps,float radius,Color color,int sides=5)
    {
        Vector3 normal=Vector3.zero;
        var ring=new (Vector3 p,Vector3 x,Vector3 y)[steps+1];
        for(int i=0;i<=steps;i++)
        {
            var tangent=(path(Min(1,(i+1f)/steps))-path(Max(0,(i-1f)/steps))).normalized;
            if(i==0)normal=Vector3.Cross(tangent,Abs(tangent.y)<.85f?Vector3.up:Vector3.forward);
            var binormal=Vector3.Cross(tangent,normal).normalized;
            normal=Vector3.Cross(binormal,tangent).normalized;
            ring[i]=(path(i/(float)steps),normal*radius,binormal*radius);
        }
        Surface(sides,steps,true,(u,t)=>{
            var a=ring[RoundToInt(t*steps)];
            return a.p+a.x*Cos(u*2*PI)+a.y*Sin(u*2*PI);
        },color,null,true);
    }
    public void Band(Color tint,int sides,float folds,params (float y,float x,float z,float back)[] rings)
    {
        int start=v.Count;
        for(int j=0;j<rings.Length;j++)
        {
            var ring=rings[j];
            for(int i=0;i<sides;i++)
            {
                float a=i*2*PI/sides;
                float s=1+folds*(.8f*Cos(a*14)+.32f*Cos(a*7));
                v.Add(new Vector3(ring.x*Cos(a)*s,ring.y,ring.z*Sin(a)*s+ring.back));
                c.Add(tint);
                if(j==0) continue;
                int b=start+(j-1)*sides+i,d=start+(j-1)*sides+(i+1)%sides;
                tri.AddRange(new[]{b,b+sides,d,d,b+sides,d+sides});
            }
        }
    }
    public void Spindle(Vector3 a,Vector3 b,float r,float tip,Color color,int sides=7)
    {
        var axis=(b-a).normalized;
        var side=Vector3.Cross(axis,Abs(axis.z)<.95f?Vector3.forward:Vector3.up).normalized;
        var up=Vector3.Cross(axis,side);
        for(int i=0;i<sides;i++)
        {
            float t=i*2*PI/sides;
            var d=side*Cos(t)+up*Sin(t);
            int n=v.Count;
            v.Add(a+r*d);v.Add(b+tip*d);c.Add(color);c.Add(color);
            int k=i==sides-1?n-2*i:n+2;
            tri.AddRange(new[]{n,k,n+1,n+1,k,k+1});
        }
    }
    public void Gem(Vector3 at,float size,Color color)
    {
        Spindle(at-Vector3.up*size,at,.001f,.59f*size,color,5);
        Spindle(at,at+Vector3.up*size,.59f*size,.001f,color,5);
    }
    public void Ball(Vector3 center,Vector3 radii,Color tint,int sides=14,Quaternion rotation=default)
    {
        if(Reduced)sides=Max(5,(sides+1)/2);
        if(rotation==default) rotation=Quaternion.identity;
        int start=v.Count,rows=Max(5,sides/2);
        for(int j=0;j<=rows;j++)
        {
            float b=PI*(j/(float)rows-.5f);
            for(int i=0;i<sides;i++)
            {
                float a=2*PI*i/sides;
                v.Add(center+rotation*Vector3.Scale(radii,new Vector3(Cos(b)*Cos(a),Sin(b),Cos(b)*Sin(a))));
                c.Add(tint);
                if(j==0) continue;
                int n=start+(j-1)*sides+i,k=start+(j-1)*sides+(i+1)%sides;
                tri.AddRange(new[]{n,n+sides,k,k,n+sides,k+sides});
            }
        }
    }

    public void Curve(Vector3 a,Vector3 b,Vector3 end,float width,float tip,Color tint,int steps=7,int sides=6,float sway=0)
    {
        if(Reduced){steps=Max(3,(steps+1)/2);sides=Max(3,(sides+1)/2);}
        Vector3 axis=(end-a).normalized;
        Vector3 refAxis=Vector3.Cross(axis,Abs(axis.y)<.94f?Vector3.up:Vector3.forward).normalized;
        int start=v.Count;
        for(int j=0;j<=steps;j++)
        {
            float t=(float)j/steps;
            Vector3 p=Vector3.Lerp(Vector3.Lerp(a,b,t),Vector3.Lerp(b,end,t),t);
            Vector3 tangent=Vector3.Lerp(b-a,end-b,t).normalized;
            Vector3 y=Vector3.Cross(tangent,refAxis).normalized;
            Vector3 x=Vector3.Cross(y,tangent);
            for(int k=0;k<sides;k++)
            {
                float u=2*PI*k/sides;
                v.Add(p+(x*Cos(u)+y*Sin(u))*Lerp(width,tip,t));
                // On loose strands the alpha channel stores signed tip travel.
                c.Add(sway>0?new Color(tint.r,tint.g,tint.b,-sway*t*t):tint);
                if(j==0) continue;
                int h=start+(j-1)*sides+k,i=start+(j-1)*sides+(k+1)%sides;
                tri.AddRange(new[]{h,i,h+sides,i,i+sides,h+sides});
            }
        }
    }
    public void Ribbon(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color tint)
    {
        int n=v.Count;
        v.Add(a);v.Add(b);v.Add(d);v.Add(e);
        for(int k=0;k<4;k++)c.Add(tint);
        tri.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
    }
    // Continuous normals across each lock, including the curved tips.
    public void Strand(Vector3 root,Vector3 to,Vector3 bend,Vector3 kink,Vector3 width,Color colour,int steps)
    {
        for(int i=0;i<=steps;i++)
        {
            float t=i/(float)steps;
            var p=root+to*t+(bend+kink*Sin(t*7))*(4*t*(1-t));
            var r=width*(1-.99f*t);
            int n=v.Count;
            v.Add(p-r);v.Add(p+r);
            var shade=colour*(.22f+.94f*t);
            // Negative values below -1 encode flexible guard hair tips.
            shade.a=Reduced?.14f:-1-.031f*to.magnitude*t*t;
            c.Add(shade);c.Add(shade);
            if(i==0)continue;
            tri.Add(n-2);tri.Add(n-1);tri.Add(n);
            tri.Add(n);tri.Add(n-1);tri.Add(n+1);
        }
    }

    // Weld nearby samples on the tiny reliefs. Each impression stays in
    // the host body mesh so the shrine pays no extra draw per face.
    public void Impression(Mesh mesh,System.Func<Vector3,Vector3> sample,System.Func<Vector3,Color> tint,bool small)
    {
        var points=mesh.vertices;
        var indices=mesh.triangles;
        int[] remap=new int[points.Length];
        var cells=new Dictionary<Vector3Int,int>();
        float scale=Reduced?47:small?88:9000;
        int Index(int i)
        {
            if(remap[i]!=0)return remap[i]-1;
            var p=points[i];
            var key=Vector3Int.RoundToInt(p*scale);
            if(!cells.TryGetValue(key,out int k))
            {
                k=v.Count;cells.Add(key,k);
                v.Add(sample(p));c.Add(tint(p));
            }
            remap[i]=k+1;
            return k;
        }
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=indices[i],b=indices[i+1],d=indices[i+2];
            if(points[a].y<.005f||points[b].y<.005f||points[d].y<.005f)continue;
            if(points[a].z<-.053f && points[b].z<-.053f && points[d].z<-.053f)continue;
            a=Index(a);b=Index(b);d=Index(d);
            if(a==b||a==d||b==d)continue;
            tri.Add(a);tri.Add(b);tri.Add(d);
        }
    }

    // Estimate how much surface crowds the space around each vertex.
    // Splat triangle areas onto a 5 cm grid then integrate a 3x3x3 box.
    // A single flat sheet contributes about one. Only the excess darkens
    // joints, tangled hair and crevices. Bake into the shared vertex colour.
    public void ShadeFolds()
    {
        if(v.Count<80)return;
        const float frequency=20;
        Bounds bounds=new(v[0],Vector3.zero);
        for(int k=1;k<v.Count;k++)bounds.Encapsulate(v[k]);
        Vector3 corner=bounds.min*frequency-Vector3.one*3;
        var n=Vector3Int.CeilToInt(bounds.size*frequency)+Vector3Int.one*7;
        int row=n.x,plane=row*n.y;
        var sums=new float[plane*n.z];
        for(int k=0;k<tri.Count;k+=3)
        {
            Vector3 a=v[tri[k]],b=v[tri[k+1]],d=v[tri[k+2]];
            Vector3 p=(a+b+d)*(frequency/3)-corner;
            int center=RoundToInt(p.x)+RoundToInt(p.y)*row+RoundToInt(p.z)*plane;
            sums[center]+=Min(.43f,Vector3.Cross(b-a,d-a).magnitude*(frequency*frequency/18));
        }
        // Separable three-tap sum. A three-cell border isolates neighbouring rows.
        void Spread(int step)
        {
            for(int h=0;h<step;h++)
            {
                float left=0;
                for(int i=h;i<sums.Length-step;i+=step)
                {
                    float here=sums[i];
                    sums[i]=left+here+sums[i+step];
                    left=here;
                }
            }
        }
        Spread(1);Spread(row);Spread(plane);
        for(int k=0;k<v.Count;k++)
        {
            Vector3 p=v[k]*frequency-corner;
            int x=(int)p.x,y=(int)p.y,z=(int)p.z;
            float u=p.x-x,t=p.y-y;
            float Layer(int i)=>LerpUnclamped(LerpUnclamped(sums[i],sums[i+1],u),
                LerpUnclamped(sums[i+row],sums[i+row+1],u),t);
            int at=x+row*y+plane*z;
            float area=LerpUnclamped(Layer(at),Layer(at+plane),p.z-z);
            float f=.43f+.57f/(1+.54f*Max(0,area-1.22f));
            var tint=c[k];
            if(tint.r<1.5f)c[k]=new(tint.r*f,tint.g*f,tint.b*f,tint.a);
        }
    }

    public Mesh Bake(string id)
    {
        var mesh=new Mesh{name=id};
        if(v.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(tri,0);
        mesh.RecalculateNormals();
        return mesh;
    }
    public Transform Mount(Transform parent,Vector3 offset,Material mat,string id)
    {
        var go=new GameObject(id);
        go.transform.SetParent(parent,false);
        go.transform.localPosition=offset;
        go.AddComponent<MeshFilter>().sharedMesh=Bake(id);
        go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return go.transform;
    }
}
