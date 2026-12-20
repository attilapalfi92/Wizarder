using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Cluster long strands around swept guides. The lower face, fade and
// shorter hair still come from the local portrait pack. The waves carry
// across the seam of the original loft, including on the field mesh.
internal static class Forelock
{
    // Work on the actual fitted surface. The atlas has denser rings at
    // the hairline, so walking a fixed number of rows would change the
    // shape of the locks as the camera switches level of detail.
    sealed class Crown
    {
        readonly Vector2[] uv;
        readonly Vector3[] points,normals;
        readonly List<int> grid=new();
        readonly int width,rows;
        internal bool Ready=>width>32 && rows>10 && grid.Count==width*rows;

        internal Crown(Mesh head)
        {
            uv=head.uv2;points=head.vertices;normals=head.normals;
            for(int i=0;i<uv.Length;i++)if(uv[i].y>.59f)grid.Add(i);
            grid.Sort((a,b)=>uv[a].y==uv[b].y?uv[a].x.CompareTo(uv[b].x):uv[b].y.CompareTo(uv[a].y));
            if(grid.Count==0)return;
            while(width<grid.Count && uv[grid[width]].y==uv[grid[0]].y)width++;
            rows=grid.Count/width;
        }
        internal Vector3 Surface(float across,float line,float lift)
        {
            float u=Repeat(across+1,2)*.5f*(width-1);
            float v=1-(12+(line-840)*1.3f)/2048;
            int lo=0,hi=rows-1;
            while(hi-lo>1)
            {
                int mid=(hi+lo)>>1;
                if(uv[grid[mid*width]].y>v)lo=mid;else hi=mid;
            }
            int x=Min(width-2,(int)u);
            float fx=u-x,fy=InverseLerp(uv[grid[lo*width]].y,uv[grid[hi*width]].y,v);
            Vector3 At(int k)=>points[grid[k]]+normals[grid[k]]*lift;
            Vector3 Row(int r)=>Vector3.LerpUnclamped(At(r*width+x),At(r*width+x+1),fx);
            return Vector3.LerpUnclamped(Row(lo),Row(hi),fy);
        }
    }

    internal static void Comb(Mesh mesh,Mesh head,bool near)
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
        // Shorter groups carry the long sweep over the temples towards
        // the whorl. Embed both ends and vary the wisp between the two.
        var skull=new Crown(head);
        if(skull.Ready)for(int k=0;k<128;k++)
        {
            var guide=new System.Random(k*3271+518111);
            float F()=>(float)guide.NextDouble();
            float start=.24f+.71f*F();
            float side=k%2==0?1:-1;
            float row=859+F()*(250*SmoothStep(0,1,InverseLerp(.17f,.6f,start))+69);
            float fall=73+148*F();
            float sweep=.113f+F()*.143f;
            float tilt=F()*PI*2;
            float arch=.0021f+.0021f*F();
            for(int strand=0;strand<(near?13:3);strand++)
            {
                float drift=S(),bend=S(),gain=R(),tip=R();
                float width=(near?.284f:.54f)*(.65f+.61f*R());
                for(int j=0;j<path.Length;j++)
                {
                    float t=j/(float)(path.Length-1);
                    float s=t*(.865f+.27f*tip);
                    float x=start+.029f*drift+sweep*s+.012f*Sin(tilt+s*5+.67f*bend);
                    float y=row+drift*15+bend*12+fall*s*s-31*Sin(s*PI)+8*Sin(tilt+8*s);
                    float lift=-.00091f+arch*(.58f+.48f*gain)*Sin(PI*t)+.00029f*Sin(12*s+tilt);
                    path[j]=skull.Surface(side*x,Clamp(y,856,1392),lift);
                }
                Weave(.084f+.576f*R(),width);
            }
        }
        if(p.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetUVs(1,dye);mesh.SetTriangles(triangles,0);
    }
}
