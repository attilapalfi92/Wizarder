using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The bundled head uses the same short silhouette as the fitted portrait.
// Roots on the actual skin mesh keep whiskers attached at the temples and
// under the chin without a separate beard shell intersecting the collar.
internal static partial class WizardArt
{
    static float Ramp(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    static float Hill(float x)=>Exp(-x*x);

    // Scalp and beard coverage are baked into the runtime copy once. The
    // same values colour the skin beneath both levels of strand detail.
    static Vector2 Follicles(Vector3 p)
    {
        float x=Abs(p.x),y=p.y,z=p.z;
        float temple=Ramp(.068f,.025f,z);
        float line=Lerp(.193f+.006f*Hill((p.x+.027f)/.022f),.152f,temple);
        line=Lerp(line,.072f,Ramp(-.041f,-.106f,z));
        line-=.044f*Hill((z-.022f)/.011f)*Ramp(.058f,.066f,x);
        float ear=Ramp(.071f,.079f,x)*Ramp(.151f,.129f,y);
        float hair=Ramp(line-.006f,line+.007f,y)*(1-ear);
        float edge=.044f-.0048f*Hill((x-.014f)/.011f)+.047f*Ramp(.013f,.07f,x);
        edge+=.0011f*Sin(231*x+70*z)+.001f*Cos(346*x-180*z);
        float jaw=Ramp(edge+.009f,edge-.011f,y)*Ramp(.002f,.014f,y);
        float chin=Lerp(.041f,.004f,Ramp(.004f,.061f,y));
        jaw*=Ramp(chin-.013f,chin+.004f,z);
        float curve=Pow(x/.034f,2);
        float upper=.079f-.014f*curve-.0015f*Hill(x/.004f);
        float lower=.068f-.009f*curve-.005f*Ramp(.02f,.03f,x);
        float lip=Ramp(upper+.004f,upper-.002f,y)*Ramp(lower-.003f,lower+.002f,y);
        lip*=Ramp(.039f,.028f,x)*Ramp(.058f,.077f,z)*Ramp(.1f,.094f,z);
        float sideburn=Ramp(.056f,.066f,x)*Hill((z-.022f)/.017f)*Ramp(.062f,.081f,y)*Ramp(.131f,.111f,y);
        return new Vector2(hair,Max(jaw,Max(lip,sideburn))*(1-ear));
    }

    internal static Mesh StockHead(Mesh source)
    {
        // Refine the relatively sparse rounds of the stock head before
        // giving its crown volume. Share midpoints, preserving UV seams.
        var p=new List<Vector3>(source.vertices);
        var n=new List<Vector3>(source.normals);
        var uv=new List<Vector2>(source.uv2);
        var edges=new Dictionary<(int,int),int>(p.Count*3);
        int Mid(int a,int b)
        {
            var key=a<b?(a,b):(b,a);
            if(edges.TryGetValue(key,out int found))return found;
            int index=p.Count;
            edges.Add(key,index);
            var normal=(n[a]+n[b]).normalized;
            var centre=(p[a]+p[b])*.5f;
            float rise=Clamp(Vector3.Dot(p[a]-p[b],n[a]-n[b])*.125f,0,.0018f);
            p.Add(centre+normal*(rise*Ramp(.13f,.17f,centre.y)));
            n.Add(normal);
            uv.Add((uv[a]+uv[b])*.5f);
            return index;
        }
        var original=source.triangles;
        var triangles=new List<int>(original.Length*4);
        void Tri(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
        for(int i=0;i<original.Length;i+=3)
        {
            int a=original[i],b=original[i+1],c=original[i+2];
            int x=Mid(a,b),y=Mid(b,c),z=Mid(c,a);
            Tri(a,x,z);Tri(b,y,x);Tri(c,z,y);Tri(x,y,z);
        }
        var growth=new Vector2[p.Count];
        for(int i=0;i<p.Count;i++)
        {
            var q=p[i];
            var g=growth[i]=Follicles(q);
            if(g.x<=0)continue;
            float top=Ramp(.14f,.228f,q.y);
            float forelock=top*Ramp(-.025f,.044f,q.z);
            float part=Hill((q.x+.023f+.17f*q.z)*134);
            float wave=Sin(q.z*194+q.x*84+1.8f*Sin(q.x*48));
            float lift=.0035f+top*(.007f+.0014f*wave)+.011f*forelock-.004f*part*top;
            var axis=new Vector3(q.x*1.41f,q.y-.134f,q.z+.023f).normalized;
            p[i]+=g.x*(axis*lift+Vector3.right*(.007f*forelock));
        }
        var mesh=new Mesh{name="Stock head with a swept crop"};
        mesh.SetVertices(p);
        mesh.SetNormals(n);
        mesh.SetUVs(1,uv);
        mesh.SetUVs(2,growth);
        mesh.SetTriangles(triangles,0);
        return mesh;
    }

    // Tapered camera-facing fibres, evenly scattered by triangle area. Only
    // their centre lines are stored. The shader filters each strand at the
    // current pixel footprint to avoid sparkling during movement.
    internal static Mesh Hair(Mesh skin,bool portrait,bool jawEdge=false)
    {
        var p=skin.vertices;
        var n=skin.normals;
        var mask=jawEdge?skin.uv2:skin.uv3;
        if(jawEdge)
        {
            // Scatter only on the head island. Its edge dips across the
            // chin, then rises to meet the existing whiskers on the cheeks.
            for(int i=0;i<p.Length;i++)
            {
                var q=p[i];
                float side=Ramp(.018f,.063f,Abs(q.x));
                float line=.006f+.024f*side;
                float growth=Ramp(line+.025f,line-.012f,q.y)*Ramp(.011f-.021f*side,.024f-.023f*side,q.z);
                mask[i]=new Vector2(0,mask[i].y<.184f?0:growth*Ramp(.092f,.076f,q.z));
            }
        }
        var triangles=skin.triangles;
        var points=new List<Vector3>();
        var normals=new List<Vector3>();
        var tangent=new List<Vector4>();
        var color=new List<Color>();
        var indices=new List<int>();
        var random=new System.Random(2309);
        float R()=>(float)random.NextDouble();
        float Signed()=>2*R()-1;

        void Strand(Vector3 root,Vector3 normal,bool beard)
        {
            float top=Ramp(.157f,.22f,root.y);
            float front=Ramp(-.06f,.048f,root.z);
            float side=Sign(root.x);
            float high=Ramp(.145f,.217f,root.y);
            float part=Sign(root.x+.023f+.17f*root.z);
            float arc=top*front;
            bool lip=beard && Abs(root.x)<.033f && root.y>.052f;
            var flow=Vector3.Lerp(new Vector3(-.24f*side,-1,-.69f),new Vector3(.81f*part,.71f,-.83f),high);
            if(beard)flow=lip?new Vector3(.95f*side,-.69f,.28f):new Vector3(-.17f*side,-1,.32f);
            flow+=new Vector3(Signed(),Signed(),Signed())*(beard?.27f:.12f);
            var axis=jawEdge?(flow+normal*.24f).normalized:Vector3.ProjectOnPlane(flow,normal).normalized;
            if(axis.sqrMagnitude<.5f)return;
            var cross=Vector3.Cross(axis,normal);
            float length=beard?(lip?.006f:.012f):.014f+.028f*top+.013f*arc;
            length*=.64f+.62f*R();
            float width=(portrait?.00033f:.00067f)*(.6f+.72f*R())*(beard?.67f:1);
            float bend=(beard?.0023f:.004f+.005f*arc)*(.4f+.9f*R());
            float drift=(beard?.0015f:.006f)*Signed();
            float phase=0,twist=0,group=0;
            if(jawEdge)
            {
                // Comb neighbouring fibres in small tufts. The shorter
                // growth returns behind the jaw. The longer chin whiskers
                // fall in front of it, curling independently at the ends.
                float chin=Ramp(.017f,.061f,root.z)*Ramp(.056f,.027f,Abs(root.x));
                float field=447*root.x+187*root.z+1.41f*Sin(496*root.z-29*root.y);
                group=Sin(field+.83f*Cos(root.y*468));
                float fold=Cos(field*.753f-root.y*319);
                length*=(.461f+chin*(.428f+.47f*R()))*(1+.179f*group);
                width*=.81f+.32f*R();
                bend*=.48f+.37f*chin+.12f*fold;
                drift*=.831f+.66f*chin;
                phase=field+Signed()*1.44f;
                twist=7.43f+3.96f*R();
                var lay=new Vector3(.285f*group-.08f*side,-.07f,.16f*fold-.23f*chin);
                axis=(axis+normal*(.09f+.146f*chin)+lay).normalized;
                cross=Vector3.Cross(axis,normal);
            }
            float tint=R();
            if(jawEdge)tint=tint>.957f?.901f+.098f*R():Clamp01(.069f+.847f*tint+.107f*group);
            int steps=jawEdge?8:portrait?(beard?4:7):(beard?2:3);
            float radius=jawEdge?.11f:beard?.041f:.093f;
            int first=points.Count;
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                float a=t*length/radius;
                float lift=radius*(Cos(a)-1)+bend*Sin(PI*t)+.0003f;
                // Give longer whiskers a small bend and return. Each root
                // keeps its normal, including the ones just under the chin.
                float curl=jawEdge?.563f*Sin(t*twist+phase)*t:0;
                if(jawEdge)lift+=.00059f*t*Sin(t*twist*.814f+phase);
                var pos=root+axis*(radius*Sin(a))+normal*lift+cross*(drift*(t*t+curl));
                var dir=axis*(length*Cos(a))+normal*(PI*bend*Cos(PI*t)-length*Sin(a))+cross*(2*drift*t);
                if(jawEdge)
                {
                    float u=t*twist;
                    dir+=cross*(drift*.563f*(Sin(u+phase)+u*Cos(u+phase)));
                    u*=.814f;
                    dir+=normal*(.00059f*(Sin(u+phase)+u*Cos(u+phase)));
                }
                dir.Normalize();
                for(int sideIndex=-1;sideIndex<=1;sideIndex+=2)
                {
                    points.Add(pos);
                    normals.Add(jawEdge?dir:normal);
                    if(!jawEdge)tangent.Add(new Vector4(dir.x,dir.y,dir.z,1));
                    color.Add(new Color(t,tint,sideIndex*width,beard?1:0));
                }
                if(j==0)continue;
                int k=first+2*j;
                indices.Add(k-2);indices.Add(k);indices.Add(k+1);
                indices.Add(k-2);indices.Add(k+1);indices.Add(k-1);
            }
        }
        for(int i=0;i<triangles.Length;i+=3)
        {
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            var density=(mask[a]+mask[b]+mask[c])/3;
            if(density.x+density.y<.04f)continue;
            float area=Vector3.Cross(p[b]-p[a],p[c]-p[a]).magnitude*.5f;
            float count=area*(density.x*71000+density.y*(jawEdge?394000:143000))*(portrait?1:.19f);
            int strands=FloorToInt(count+R());
            for(int j=0;j<strands;j++)
            {
                float u=R(),v=R();
                if(u+v>1){u=1-u;v=1-v;}
                float w=1-u-v;
                var g=mask[a]*u+mask[b]*v+mask[c]*w;
                if(Max(g.x,g.y)<.17f)continue;
                var normal=(n[a]*u+n[b]*v+n[c]*w).normalized;
                if(normal.sqrMagnitude>.9f)
                    Strand(p[a]*u+p[b]*v+p[c]*w,normal,g.y>g.x);
            }
        }
        var hair=new Mesh{name=jawEdge?"Jaw whiskers":"Swept crop and trimmed beard"};
        if(points.Count>65535)hair.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        hair.SetVertices(points);
        hair.SetNormals(normals);
        if(jawEdge)
        {
            // Match the fitted groom's packed ribbon format, including
            // screen-space filtering as the portrait turns.
            var dye=new Vector2[color.Count];
            for(int i=0;i<color.Count;i++)
            {
                var c=color[i];
                float diameter=1+Floor(Abs(c.b)/.00002775f);
                dye[i]=new Vector2(1.081f+.83f*c.g,Sign(c.b)*(diameter+.99f*c.r));
            }
            hair.SetUVs(1,dye);
        }
        else
        {
            hair.SetTangents(tangent);
            hair.SetColors(color);
        }
        hair.SetTriangles(indices,0);
        return hair;
    }
}
