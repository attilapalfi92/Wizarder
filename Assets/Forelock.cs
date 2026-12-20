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
                    float ridge=258.7f-.0058f*(x-3)*(x-3)-.0022f*(z-4)*(z-4)+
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
                // Sparse silver strands at the temples follow the lay
                // of the surrounding locks without forming solid bands.
                float silver=SmoothStep(0,1,InverseLerp(926,1165,row));
                bool lit=R()<.084f*silver && start<.54f;
                Weave(lit?.79f+.119f*R():.084f+.576f*R(),width);
            }
        }
        // The cropped band behind the ears follows the actual back
        // of the head. Use the pigment coordinates for the edge of the
        // cut, and the posed mesh for roots and growth directions.
        void Nape()
        {
            var rest=new List<Vector3>();
            head.GetUVs(2,rest);
            if(rest.Count!=head.vertexCount)return;
            var pts=head.vertices;var axes=head.normals;var uv=head.uv2;var tris=head.triangles;
            path=new Vector3[near?4:3];
            for(int k=0;k<tris.Length;k+=3)
            {
                int a=tris[k],b=tris[k+1],c=tris[k+2];
                var q=rest[a];
                if(q.z>-.038f || q.y<.041f || q.y>.146f || uv[a].y<.184f)continue;
                float area=Vector3.Cross(pts[b]-pts[a],pts[c]-pts[a]).magnitude*.5f;
                int count=FloorToInt(area*(near?183000:35100)+R());
                for(int j=0;j<count;j++)
                {
                    float u=R(),v=R();
                    if(u+v>1){u=1-u;v=1-v;}
                    float w=1-u-v;
                    var bind=rest[a]*u+rest[b]*v+rest[c]*w;
                    float cut=.063f+.024f*SmoothStep(0,1,InverseLerp(.009f,.074f,Abs(bind.x)))+
                        .0018f*Sin(bind.x*128+.61f)+.0014f*Sin(bind.z*187);
                    float above=bind.y-cut;
                    float spread=SmoothStep(0,1,InverseLerp(-.012f,.02f,above));
                    float fade=SmoothStep(0,1,InverseLerp(.14f,.115f,bind.y))*
                        SmoothStep(0,1,InverseLerp(-.041f,-.071f,bind.z));
                    if(R()>=fade*spread)continue;
                    var root=pts[a]*u+pts[b]*v+pts[c]*w;
                    var normal=(axes[a]*u+axes[b]*v+axes[c]*w).normalized;
                    var flow=new Vector3(-.27f*Sign(bind.x)+.18f*S(),-1,-.31f+.16f*S());
                    var dir=Vector3.ProjectOnPlane(flow,normal).normalized;
                    if(dir.sqrMagnitude<.8f || dir.y>-.19f)continue;
                    float reach=(.0019f+.0053f*spread)*(.57f+.68f*R());
                    float lift=(.00056f+.00056f*R())*spread;
                    var side=Vector3.Cross(normal,dir)*(.00077f*S());
                    for(int h=0;h<path.Length;h++)
                    {
                        float t=h/(float)(path.Length-1);
                        path[h]=root+dir*(reach*t)+side*(t*t)+normal*(lift*Sin(2.43f*t)-.00012f);
                    }
                    Weave(.051f+.51f*R(),(near?.19f:.34f)*(.58f+.82f*R()));
                }
            }
        }
        Nape();
        // Grow out of the measured hairline and turn back towards
        // the whorl. An asymmetric part divides the short temple
        // sweep from the longer locks crossing the forehead.
        path=new Vector3[near?14:9];
        if(skull.Ready)for(int k=0;k<78;k++)
        {
            var guide=new System.Random(93379+3083*k);
            float F()=>(float)guide.NextDouble();
            float root=-.358f+.722f*F();
            float strength=1-SmoothStep(0,1,InverseLerp(.102f,.354f,Abs(root)));
            float turn=root<-.195f?-1:1;
            float fall=.0009f+.0048f*F();
            float peak=.019f+.024f*F()+.009f*strength;
            float curl=.005f+.011f*F()+.004f*strength;
            float span=turn*(.019f+.021f*F()+.031f*strength);
            float phase=F()*6.28f;
            float row=1022+41*strength+23*F();
            bool tuft=k%9==0;
            float liftEnd=tuft?.0081f+.0041f*F():0;
            for(int strand=0;strand<(near?21:6);strand++)
            {
                float drift=S(),lift=S(),spread=S();
                float tint=R()<(tuft?.104f:.024f)?.792f+.107f*R():.087f+.58f*R();
                float u=root+.016f*drift;
                var a=skull.Surface(u,row+7*spread,-.0016f);
                float outwards=curl+.0025f*spread;
                var b=a+new Vector3(span*.137f,liftEnd-fall,outwards*(tuft?1.95f:1.22f));
                var c=a+new Vector3(span*.876f+.006f*drift,peak+.006f*lift,outwards*1.22f);
                var d=skull.Surface(u+turn*(.069f+.137f*strength)+.028f*drift,
                    875+19*lift+35*spread,-.001f);
                for(int j=0;j<path.Length;j++)
                {
                    float t=j/(float)(path.Length-1);
                    float s=1-t;
                    var q=a*(s*s*s)+b*(3*t*s*s)+c*(3*t*t*s)+d*(t*t*t);
                    float ripple=Sin(PI*t);
                    q.y+=ripple*(.0071f*strength+.0036f*lift+.00177f*Sin(t*9+phase+.4f*drift));
                    q.z+=ripple*(.0023f*spread+.00138f*Sin(t*13+phase+.81f*lift));
                    q.x+=ripple*.0011f*Sin(t*8+phase+spread);
                    path[j]=q;
                }
                Weave(tint,(near?.315f:.572f)*(.57f+.75f*R()));
            }
        }
        // Real whiskers break the line of the jaw. Plant them on the
        // fitted skin so the underside and cheek meet in profile. Keep
        // the roots off the lip, throat island and moving collar.
        void Whiskers()
        {
            Vector3[] surface=head.vertices,axes=head.normals;
            var atlas=head.uv2;
            var faces=head.triangles;
            int fibres=0;
            path=new Vector3[near?7:4];
            for(int i=0;i<faces.Length;i+=3)
            {
                int a=faces[i],b=faces[i+1],c=faces[i+2];
                var q=surface[a];
                if(q.y>.072f || q.z<.001f || atlas[a].y<.184f || atlas[b].y<.184f || atlas[c].y<.184f)continue;
                float area=.5f*Vector3.Cross(surface[b]-q,surface[c]-q).magnitude;
                int n=FloorToInt(area*(near?197600:33100)+R());
                for(int j=0;j<n;j++)
                {
                    float u=R(),v=R();
                    if(u+v>1){u=1-u;v=1-v;}
                    float w=1-u-v;
                    var root=q*u+surface[b]*v+surface[c]*w;
                    float lateral=Abs(root.x);
                    float flank=SmoothStep(0,1,InverseLerp(.019f,.052f,lateral));
                    float end=.018f+.048f*flank+.0032f*Sin(215*root.x);
                    float fill=SmoothStep(0,1,InverseLerp(end+.003f,end-.016f,root.y));
                    fill*=SmoothStep(0,1,InverseLerp(.003f,.028f,root.z));
                    if(R()>fill)continue;
                    var normal=(axes[a]*u+axes[b]*v+axes[c]*w).normalized;
                    if(normal.y>.46f)continue;
                    float bottom=SmoothStep(0,1,InverseLerp(.024f,-.004f,root.y));
                    float side=Sign(root.x);
                    float clump=Sin(root.x*532+root.y*122+root.z*217);
                    var lay=new Vector3(-side*(.11f+flank*.24f)+.22f*S()+.186f*clump,
                        -1,.14f+flank*.41f+.24f*S()-.216f*clump);
                    var flow=Vector3.ProjectOnPlane(lay,normal);
                    flow=(flow+normal*(.24f+.32f*bottom)).normalized;
                    var across=Vector3.Cross(flow,normal).normalized;
                    float waviness=.00042f+.00055f*R(),phase=R()*2*PI;
                    float length=(.0064f+.0046f*bottom)*(.52f+.67f*R()+.119f*clump);
                    float drift=S()*.0021f;
                    float tint=R()<.067f?.817f+.137f*R():.125f+.598f*R();
                    for(int h=0;h<path.Length;h++)
                    {
                        float t=h/(float)(path.Length-1);
                        float wave=waviness*t*Sin(t*7.17f+phase);
                        path[h]=root+flow*(t*length)+across*(wave+drift*t*t)+
                            normal*(-.00028f+Sin(PI*t)*.00084f+wave*.47f);
                    }
                    Weave(1+tint,(near?.232f:.422f)*(.61f+.69f*R()));
                    if(++fibres>(near?3500:595))return;
                }
            }
        }
        Whiskers();
        if(p.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetUVs(1,dye);mesh.SetTriangles(triangles,0);
    }
}
