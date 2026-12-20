using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    // The four strips start at the outermost walkable vertices and run to
    // nearly two kilometres. Their angular spacing is fixed, giving the
    // nearer cirques many more vertices per square metre than the far range.
    static readonly Vector4[] summits={
        // Sandstone flanks beyond the salt plain rise to a glaciated horn.
        new(1301,-68,204,298),new(1188,-471,282,243),new(1449,-350,344,435),
        new(1382,-1019,481,581),new(1182,-1248,296,299),new(1616,-1450,597,534),
        new(1330,-1624,601,496),new(1161,-1852,494,364),new(1544,-2028,826,587),
        // Stagger the cirques to leave saddles between close and far peaks.
        new(987,-2286,607,406),new(708,-2527,832,672),new(341,-2284,585,499),
        new(-25,-2761,766,687),new(-234,-2321,542,418),new(-368,-2277,496,417),
        new(-658,-2510,851,675),new(-751,-2245,619,414),new(-966,-2544,713,567),
        new(-1162,-2077,629,423),new(-1451,-1835,825,584),new(-1277,-1526,572,419),
        new(-1198,-1119,458,317),new(-1457,-1016,604,577),new(-1261,-729,434,299),
        new(-1373,-551,384,377),new(-1168,-335,246,228),new(-1221,24,253,373),
        new(-809,246,302,274),new(-523,188,221,218),new(-232,283,137,255),
        new(131,243,122,212),new(402,174,174,233),new(867,222,226,315)
    };
    static float Ridge(float x,float z)=>1-Abs(2*PerlinNoise(x,z)-1);
    static float Mountain(float x,float z,float outward)
    {
        float inner=Height(Clamp(x,West,East),Clamp(z,South,North));
        // Keep every outlying mountain behind the city foundations.
        float court=Blend(84,33,Abs(x))*Blend(128,70,z)*Blend(-8,20,z);
        float a=x+107*(PerlinNoise(.0051f*x,.0038f*z)-.5f);
        float b=z+88*(PerlinNoise(.0042f*z,.0051f*x)-.5f);
        float h=0;
        foreach(var peak in summits)
        {
            float dx=a-peak.x,dz=b-peak.y;
            float q=(dx*dx+dz*dz)/(peak.w*peak.w);
            if(q>=1)continue;
            // A principal crest, with an offset secondary horn on its
            // shoulder. Carry that profile down into a concave glacial
            // apron. Small erosion detail stays below the skyline.
            float u=dx/peak.w,v=dz/peak.w;
            float tilt=Sin(.11f*peak.x);
            float rib=Max(.96f*Abs(u-.39f*tilt*v),Abs(v+.45f*tilt*u));
            float r=Sqrt(q);
            float flank=r+.32f*(rib-r)*(1-q);
            float rise=Max(0,1-flank);
            float horn=Max(0,.73f-1.08f*Abs(u-.32f*tilt)-.93f*Abs(v+.23f));
            rise=Max(rise,horn*Blend(1,.43f,r));
            float mass=peak.z*rise*(.73f+.27f*rise);
            // A soft maximum catches snow in the saddles between peaks.
            float seam=Max(0,1-Abs(mass-h)/32);
            h=Max(mass,h)+8*seam*seam;
        }
        float swell=Ridge(a*.0028f,b*.0028f);
        float crag=Ridge(a*.0101f,b*.0082f);
        float crack=Ridge(a*.022f,z*.016f);
        float detail=Ridge(x*.055f,z*.038f);
        float grain=crag*.59f+crack*.29f+detail*.12f;
        float far=Blend(322,960,outward);
        float grainScale=Min(109,h*.232f);
        float rock=.786f*h+grainScale*(grain-.54f)+46*swell+grain*42-24+
            (73+211*swell+103*crag)*far+58*Blend(-305,-685,z);
        if(z<South)
        {
            float eclipse=Blend(127,35,Abs(x-.24f*(-281-z)));
            rock=Lerp(rock,Min(rock,7+.187f*(-z-281)),eclipse);
            float disk=Blend(126,32,Abs(x+42+.36f*(-186-z)));
            rock=Lerp(rock,Min(rock,5+.396f*(-z-186)),disk);
        }
        float foot=Lerp(inner-1.2f,rock,Blend(0,42,outward));
        if(z>=North)foot=Lerp(foot,-3,Blend(77,53,Abs(x))*Blend(97,63,z));
        if(z<South)
        {
            // The glacier below the terrace cuts through the first ridge.
            // Leave the opposing wall far enough away to see into the valley.
            float mouth=Blend(67,19,Abs(x+12+8*(grain-.5f)+.14f*outward));
            float hollow=mouth*Blend(0,13,outward)*Blend(96,39,outward);
            foot=Lerp(foot,Min(foot,inner-27-23*grain-9*swell),hollow);
        }
        return Lerp(foot,-4,court);
    }

    static Vector2 RimPoint(int side,float t,float extent)
    {
        float x=side switch {0=>extent,1=>t,2=>-extent,_=>-t};
        float z=side switch {0=>t,1=>-extent,2=>-t,_=>extent};
        return new(x,z+(North+South)*.5f);
    }

    // The close faces start on the exact last row of Downland. Keep both
    // contours intact where the metre grid meets the coarser mountain mesh.
    // The outer slope of the summit falls away behind a broken cornice.
    static void Escarpment(int side,Transform root,Material rock,Vector3[] range,int across)
    {
        var bank=new Batch();
        void Vertex(Vector3 p,float light)
        {
            float sand=Blend(-221,-276,p.z)*Blend(-435,-364,p.z)*Blend(-101,-156,p.x);
            float east=Blend(94,158,p.x);
            float snow=Max(Blend(-330,-417,p.z),east*Blend(-198,-283,p.z))*Blend(27,53,p.y);
            float damp=Max(Fen(p.x,p.z),east*Blend(-406,-269,p.z)*.74f);
            bank.v.Add(p);
            bank.c.Add(new(light,sand,damp*(1-.77f*snow),snow));
        }
        // At a change in resolution, advance the side whose next vertex
        // falls earlier around the perimeter. Every edge is shared exactly.
        void Join(int start,int inner,int outer)
        {
            int row=start+inner+1;
            for(int a=0,b=0;a<inner || b<outer;)
            {
                bank.tris.Add(start+a);
                if((a+1)*outer<=(b+1)*inner && a<inner)
                {
                    a++;
                    bank.tris.Add(start+a);bank.tris.Add(row+b);
                }
                else
                {
                    bank.tris.Add(row+b+1);bank.tris.Add(row+b);
                    b++;
                }
            }
        }
        foreach(float depth in new[]{0,.39f,1.29f,2.64f,4.45f,6.84f})
        {
            int start=bank.v.Count;
            for(int u=0;u<=Span;u++)
            {
                float t=u-East;
                var edge=RimPoint(side,t,East);
                float h=Height(edge.x,edge.y);
                if(depth==0){Vertex(new(edge.x,h,edge.y),.81f);continue;}
                float split=Ridge(edge.x*.226f+depth*.137f,edge.y*.213f+depth*.095f);
                // The outermost row meets much longer triangles. Keep it
                // convex so the coarse edge cannot fold back over a notch.
                float d=depth*(1+.24f*(split-.56f)*Blend(6.83f,4.4f,depth));
                var p=RimPoint(side,t/East*(East+d),East+d);
                // The foot catches every notch in the ground. Wider courses
                // above it bridge the cuts, leaving the skyline less jagged.
                float Terrace(float along)
                {
                    var at=RimPoint(side,t+along,East);
                    return Height(at.x,at.y);
                }
                float course=(2*h+Terrace(-1)+Terrace(1)+Terrace(-2)+Terrace(2))/6;
                h=Lerp(h,course,Blend(.27f,1.81f,d)*Blend(0,4,East-Abs(t)));
                float fold=Ridge(p.x*.044f+p.y*.031f,p.y*.056f-p.x*.037f);
                float chip=Ridge(p.x*.45f,p.y*.37f);
                float face=2.97f+6.21f*fold*fold+2.85f*split+1.53f*chip;
                if(side==3)
                {
                    // Leave the central gate and the original cloister clear.
                    float width=Abs(edge.x);
                    face*=Blend(17,24,width)*Lerp(.34f,1,Blend(23,61,width));
                }
                if(side==1)
                {
                    float drop=Blend(47,16,Abs(edge.x+12));
                    face=Lerp(face,Lerp(1.43f*chip,-7-4*split,Blend(.41f,3.72f,d)),drop);
                }
                float foot=Lerp(h,Mountain(p.x,p.y,d),Blend(.62f,7.52f,d));
                if(side==3 && Abs(edge.x)<=18.5f)foot=Min(foot,-.24f);
                float lift=face*Min(1,Sqrt(d)*.56f)*Blend(9.56f,4.16f,d);
                Vertex(new(p.x,foot+lift,p.y),.66f+.23f*split+.17f*chip);
            }
            if(start>0)Join(start-Samples,Span,Span);
        }
        int last=bank.v.Count-Samples;
        for(int u=0;u<=across;u++)Vertex(range[u],.68f);
        Join(last,Span,across);
        var cliff=bank.Build("Escarpment",rock,0);
        cliff.transform.SetParent(root,false);
    }

    // Continue the iron screen of the court across the two blind passages
    // beside the cloisters. The bars sit on the original boundary plane.
    void ChoirScreens(Transform parent)
    {
        var footing=new Masonry();
        var iron=new Color(.056f,.058f,.061f);
        var bronze=new Color(.098f,.069f,.039f);
        var slate=new Color(.196f,.181f,.17f);
        foreach(int sign in new[]{1,-1})
        {
            var screen=new Masonry();
            void Block(float x,float y,float w,float h,float d,Color colour,float taper=1)
            {
                // Seat the bars inside the sill. Each rail has a different
                // depth so the ironwork has no coplanar front faces.
                float z=North+(d<.24f?.167f:d<.5f?.281f:d*.5f);
                screen.Block(new(x*sign,y,z),new(w,h,d),colour,taper);
            }
            footing.Block(new(sign*13.22f,-.29f,North+10),new(10.42f,.43f,20),slate);
            Block(13.22f,.24f,10.42f,.55f,.46f,slate);
            Block(13.22f,.545f,10.42f,.095f,.57f,slate*1.24f);
            foreach(float h in new[]{.78f,.96f,1.81f,1.99f})
                Block(13.22f,h,10.42f,.049f,.093f,iron);
            for(int k=0;k<=4;k++)
            {
                float start=8.1f+2.56f*k;
                Block(start,1.38f,.139f,2.26f,.147f,iron);
                foreach(float h in new[]{.71f,1.93f,2.38f,2.54f})Block(start,h,.207f,.077f,.21f,bronze);
                Block(start,2.74f,.181f,.34f,.181f,iron,.04f);
                if(k==4)continue;
                for(int j=1;j<12;j++)
                {
                    float x=start+2.56f*j/12;
                    float h=2.13f+.28f*Pow(Cos(j*PI/12),2);
                    Block(x,(h+.5f)*.5f,.036f,h-.5f,.06f,iron);
                    Block(x,h,.076f,.055f,.081f,bronze);
                    Block(x,h+.108f,.105f,.19f,.113f,iron,.03f);
                }
                for(int j=0;j<3;j++)
                {
                    float x=start+2.56f*(j+.5f)/3;
                    Vector3 Seal(float a)=>new(sign*x+Cos(a)*.414f,1.385f+Sin(a)*.414f,North+.145f);
                    for(int a=0;a<20;a++)screen.Rib(Seal(a*PI/10),Seal((a+1)*PI/10),.023f,.023f,bronze,4);
                    for(int a=1;a<4;a+=2)screen.Rib(Seal(a*PI/4),Seal((a+4)*PI/4),.022f,.022f,iron,4);
                }
            }
            var grilles=screen.Build("Choir screens",stone);
            grilles.transform.SetParent(parent,false);
            props.buildings.Register(grilles,5);
        }
        // These buried slabs sit on the court's permanent foundation.
        var bed=footing.Build("Court foundation",stone);
        bed.transform.SetParent(parent,false);
        bed.layer=14;
    }

    void Ranges(Material rock)
    {
        var finish=new Material(Resources.Load<Shader>("Ranges"));
        finish.SetTexture("_Lichen",Resources.Load<Texture2D>("Library/lichen_rock"));
        finish.SetTexture("_Talus",Resources.Load<Texture2D>("Stonework/stony_dirt_path_nor_gl_2k"));
        const int across=456,first=4,depth=140-first,stride=across+1;
        var indices=new int[across*depth*6];
        for(int v=0;v<depth;v++)
        for(int u=0;u<across;u++)
        {
            int n=v*stride+u,i=(v*across+u)*6;
            indices[i]=n;indices[i+1]=n+1;indices[i+2]=n+stride+1;
            indices[i+3]=n;indices[i+4]=n+stride+1;indices[i+5]=n+stride;
        }
        var parent=new GameObject("The Crown Range").transform;
        ChoirScreens(parent);
        for(int side=0;side<4;side++)
        {
            var points=new Vector3[stride*(depth+1)];
            var colors=new Color32[points.Length];
            for(int v=0;v<=depth;v++)
            {
                float distance=(v+first)*(2.12f+.068f*(v+first));
                float extent=East+distance;
                for(int u=0;u<=across;u++)
                {
                    float t=(2f*u/across-1)*extent;
                    var p=RimPoint(side,t,extent);
                    points[v*stride+u]=new(p.x,Mountain(p.x,p.y,distance),p.y);
                }
            }
            Escarpment(side,parent,rock,points,across);
            // Local slope curvature darkens the ravines independently of the
            // screen-space occlusion pass, which has little reach this far out.
            for(int v=0;v<=depth;v++)
            for(int u=0;u<=across;u++)
            {
                int i=v*stride+u;
                int x=Min(3,Min(u,across-u)),y=Min(2,Min(v,depth-v))*stride;
                float h=points[i].y;
                float curvature=4*h-points[i+x].y-points[i-x].y-points[i+y].y-points[i-y].y;
                colors[i]=new Color(Clamp01(.68f+curvature*.011f),Blend(0,8,v+first),Blend(88,140,v+first));
            }
            var mesh=new Mesh{name="Crystalline ridges",vertices=points,colors32=colors,triangles=indices};
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            var go=new GameObject("Cirques");
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=finish;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
    }
}
