using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    // The first page carries the old ash's ceremonial gold sprays. A shared
    // material keeps the live ash, its distant shape and every damaged crown
    // on the same atlas. The other pages carry smaller compound leaflets.
    internal const float AshPage=.25f;
    static Texture2D SprayAtlas(Color32[] oldAsh)
    {
        const int n=256,width=4*n;
        var pixels=new Color32[n*width];
        for(int y=0;y<n;y++)System.Array.Copy(oldAsh,y*n,pixels,y*width,n);
        var dice=new System.Random(3106);
        float Unit()=>(float)dice.NextDouble();
        for(int page=1;page<=3;page++)
        {
            void Dot(int x,int y,float light)
            {
                if(x<3 || x>=n-3 || y<0 || y>=n-3)return;
                pixels[y*width+page*n+x]=new Color(light,light*.979f,light*.861f,1);
            }
            // The centre vein splits a folded, lightly serrated blade.
            // Rasterise in the blade's local frame, independent of slope.
            void Blade(Vector2 start,Vector2 end,float radius,float light,float bend)
            {
                var delta=end-start;
                var right=new Vector2(delta.y,-delta.x).normalized;
                float len=delta.magnitude;
                int pad=CeilToInt(radius+Abs(bend));
                int bottom=FloorToInt(Min(start.y,end.y))-pad,top=CeilToInt(Max(start.y,end.y))+pad;
                int left=FloorToInt(Min(start.x,end.x))-pad,limit=CeilToInt(Max(start.x,end.x))+pad;
                for(int y=bottom;y<=top;y++)
                for(int x=left;x<=limit;x++)
                {
                    var d=new Vector2(x,y)-start;
                    float t=Vector2.Dot(d,delta)/(len*len);
                    if(t<0 || t>1)continue;
                    float arc=4*t*(1-t);
                    float side=Vector2.Dot(d,right)-bend*arc;
                    float rib=Repeat(t*6.417f-Abs(side)*.081f,1);
                    float w=radius*Pow(arc,.743f)*(1.246f-.526f*t)*(.932f+.068f*rib);
                    if(Abs(side)>w)continue;
                    float shade=side<0?.756f:.962f;
                    shade+=.09f*t+.254f*(1-Blend(.2f,1.06f,Abs(side)));
                    shade+=.129f*(1-Blend(.08f,.263f,Abs(rib-.5f)))-.173f*Abs(side)/Max(.1f,w);
                    Dot(x,y,light*shade);
                }
            }
            void Twig(Vector2 a,Vector2 b,float radius,float light)
            {
                int steps=CeilToInt(Vector2.Distance(a,b)*1.31f);
                for(int j=0;j<=steps;j++)
                {
                    float t=j/(float)steps;
                    var v=Vector2.Lerp(a,b,t);
                    float r=Max(.731f,radius*(1-.58f*t));
                    for(int x=FloorToInt(v.x-r);x<=CeilToInt(v.x+r);x++)
                    for(int y=FloorToInt(v.y-r);y<=CeilToInt(v.y+r);y++)
                        if((new Vector2(x,y)-v).sqrMagnitude<r*r)Dot(x,y,light);
                }
            }
            float lean=(page-2)*21.2f;
            Vector2 Axis(float t)=>new(128+t*lean+9*Sin(PI*t),t*208);
            for(int i=0;i<7;i++)Twig(Axis(i/7f),Axis((i+1)/7f),3-i*.162f,.483f);
            for(int j=0;j<8;j++)
            {
                float u=(j+.38f+Unit()*.46f)/9;
                float side=(j+page)%2==0?-1:1;
                var foot=Axis(u);
                var tip=foot+new Vector2(side*(83-38*u+13*Unit()),31+18*Unit()-u*6);
                Twig(foot,tip,1.98f,.524f);
                int count=page==1?5:page==2?6:7;
                float glow=.727f+.278f*Unit()+.13f*u;
                for(int i=0;i<count;i++)
                {
                    float t=(i+.216f+Unit()*.269f)/count;
                    var source=Vector2.Lerp(foot,tip,t);
                    float tilt=i%2==0?1:-1;
                    float forward=14+27*t+7*Unit();
                    var aim=source+new Vector2(side*(forward-tilt*11),tilt*(32-8*t+Unit()*9)+11);
                    Blade(source,aim,6.31f+3.48f*Unit(),glow*(.834f+.279f*Unit()),tilt*(2.1f+Unit()*4));
                }
                Blade(tip,tip+new Vector2(side*26,16+9*Unit()),7.711f,glow,side*3.56f);
            }
            Blade(Axis(.965f),Axis(1)+new Vector2(lean*.432f,41),10.87f,1.2f,3.66f);
        }
        var image=new Texture2D(width,n,TextureFormat.RGBA32,true,true)
        {
            name="Ash leaflets",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2
        };
        image.SetPixels32(pixels);
        image.Apply(true,true);
        return image;
    }

    static void SprayPage(Batch b,Vector3 p,Vector3 side,Vector3 tip,Color c,int page,bool mirror)
    {
        b.Blade(p,side,tip,c);
        for(int i=b.uv.Count-4;i<b.uv.Count;i++)
        {
            var q=b.uv[i];
            float t=mirror?1-q.x:q.x;
            b.uv[i]=new((page+.009f+.982f*t)*AshPage,q.y);
        }
    }

    // Join the two sides of a crook with the same ring of vertices.
    // Each face has a local direction for the grain even when almost
    // horizontal. Region coordinates and the random stream are untouched.
    static void Crook(Masonry m,Vector3 start,Vector3 knee,Vector3 tip,float baseR,float midR,
        float tipR,Color colour,int sides=6)
    {
        Vector3 along=(knee-start).normalized;
        var across=Vector3.Cross(along,Abs(along.z)<.83f?Vector3.forward:Vector3.up).normalized;
        var low=new Vector3[sides];var high=new Vector3[sides];
        float distance=0;
        Vector3 prev=start;
        for(int j=0;j<=4;j++)
        {
            var at=j switch
            {
                0=>start,1=>Vector3.Lerp(start,knee,.649f),
                2=>knee*.83f+(start+tip)*.085f,3=>Vector3.Lerp(knee,tip,.36f),_=>tip
            };
            float r=j switch
            {
                0=>baseR,1=>Lerp(baseR,midR,.61f),2=>midR,3=>Lerp(midR,tipR,.282f),_=>tipR
            };
            var axis=j<2?along:j==2?(tip-start).normalized:(tip-knee).normalized;
            var side=Vector3.Cross(across,axis).normalized;
            across=Vector3.Cross(axis,side);
            float edge=distance+(at-prev).magnitude;
            for(int k=0;k<sides;k++)
            {
                float a=2*PI*k/sides;
                high[k]=at+(across*Cos(a)+side*Sin(a))*r;
            }
            if(j>0)for(int k=0;k<sides;k++)
            {
                int l=(k+1)%sides;
                m.Furrow(low[k],low[l],high[l],high[k],(prev+at)*.5f,colour,k,sides,
                    Max(midR,.13f),distance,edge);
            }
            if(j==4)m.Polygon(high,prev,colour,-2);
            (low,high)=(high,low);
            distance=edge;
            prev=at;
        }
    }
}

internal sealed partial class Masonry
{
    // The trimmer needs separate polygons along a UV seam. Smooth only
    // the living sides of the tube, leaving sawn ends and knots crisp.
    internal void LivingStem(Mesh mesh)
    {
        SetFurrows(mesh);
        var normals=mesh.normals;
        var shared=new Dictionary<Vector3,Vector3>(vertices.Count/5);
        for(int i=0;i<vertices.Count;i++)
        {
            if(data[i].x!=-8.17f)continue;
            var key=vertices[i];
            shared.TryGetValue(key,out var normal);
            shared[key]=normal+normals[i];
        }
        for(int i=0;i<vertices.Count;i++)
            if(data[i].x==-8.17f)
                normals[i]=Vector3.Lerp(normals[i],shared[vertices[i]].normalized,.872f).normalized;
        mesh.normals=normals;
    }
}
