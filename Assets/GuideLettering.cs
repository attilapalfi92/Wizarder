using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// A small set of chisel capitals cut to the same gauge as the luminous
// enamel on the road fingers. One shared, mipmapped sheet survives mesh
// cuts and has no dependency on installed fonts or a live UI canvas.
internal sealed class GuideLettering
{
    const int Width=1024,Line=64;
    readonly Dictionary<string,Rect> names=new();
    readonly byte[] ink;
    readonly int height;
    internal readonly Texture2D Sheet;
    internal Rect this[string name]=>names[name];

    internal GuideLettering(IEnumerable<string> words)
    {
        var unique=new List<string>();
        foreach(var word in words)if(!unique.Contains(word))unique.Add(word);
        height=NextPowerOfTwo(unique.Count*Line);
        ink=new byte[Width*height];
        for(int row=0;row<unique.Count;row++)Title(unique[row],row);
        Sheet=new Texture2D(Width,height,TextureFormat.R8,true,true){
            name="The surveyor's alphabet",wrapMode=TextureWrapMode.Clamp,
            // RoadGuide integrates the oblique footprint on both axes.
            // A second hardware sharpening pass makes narrow stems shimmer.
            filterMode=FilterMode.Trilinear,anisoLevel=0
        };
        Sheet.SetPixelData(ink,0);
        Sheet.Apply(true,true);
    }
    static string Paths(char c)=>c switch {
        'A'=>"003860 1353 0020 4060",
        'B'=>"00084867654404 4463614000",
        'C'=>"6758180701105061",
        'D'=>"00084867614000",
        'E'=>"6768080060 0454 6061",
        'F'=>"00086867 0454 0020",
        'G'=>"67581807011050616343",
        'H'=>"0008 6068 0464",
        'I'=>"1810 0828 0020",
        'J'=>"1868 4841301001",
        'K'=>"0008 0368 2460",
        'L'=>"08006061 0818",
        'M'=>"0008438880",
        'N'=>"00086068",
        'O'=>"105061675818070110",
        'P'=>"00084867654404 0020",
        'Q'=>"105061675818070110 3260",
        'R'=>"00084867654404 3460 0020",
        'S'=>"675818070514536361501001",
        'T'=>"07086867 3830 2040",
        'U'=>"080110506168",
        'V'=>"083068",
        'W'=>"0820456088",
        'X'=>"0860 0068",
        'Y'=>"083468 3430 2040",
        'Z'=>"08680060",
        '\''=>"1816",
        _=>throw new System.ArgumentException($"Unknown inscription letter {c}")
    };

    void Title(string name,int row)
    {
        int offset=row*Line;
        float x=11;
        foreach(char c in name.ToUpperInvariant())
        {
            if(c==' '){x+=22;continue;}
            float width=0;
            foreach(var stroke in Paths(c).Split(' '))
            {
                Vector2 previous=default;
                for(int i=0;i<stroke.Length;i+=2)
                {
                    float u=(stroke[i]-'0')*5.8f;
                    var point=new Vector2(x+u,offset+9+(stroke[i+1]-'0')*5.7f);
                    if(i!=0)Cut(previous,point);
                    width=Max(width,u);
                    previous=point;
                }
            }
            x+=width+13.5f;
        }
        names.Add(name,new(0,(float)offset/height,(x-3)/Width,(float)Line/height));
    }
    void Cut(Vector2 a,Vector2 b)
    {
        var line=b-a;
        if(line.sqrMagnitude==0)return;
        float inv=1/line.sqrMagnitude;
        float radius=2.54f+.94f*Abs(line.y)*Sqrt(inv);
        int bottom=(int)(Min(a.y,b.y)-5),top=(int)(Max(a.y,b.y)+5);
        int left=(int)(Min(a.x,b.x)-5),right=(int)(Max(a.x,b.x)+5);
        for(int y=bottom;y<=top;y++)
        for(int x=left;x<=right;x++)
        {
            Vector2 d=new Vector2(x,y)-a;
            float t=Clamp01(Vector2.Dot(d,line)*inv);
            float weight=Clamp01(radius+.53f-(d-line*t).magnitude);
            int index=x+y*Width;
            ink[index]=(byte)Max(ink[index],RoundToInt(255*weight));
        }
    }
}

internal sealed partial class Masonry
{
    // Make the name part of the plank face. Reverse the layout on its
    // far side so a traveller sees real lettering from either approach.
    internal void GuideFace(float start,float finish,float half,Rect letters,Color colour)
    {
        foreach(int side in new[]{-1,1})
        {
            int first=vertices.Count;
            float left=side<0?start:finish,right=side<0?finish:start;
            void Corner(float x,float y,float u,float v)
            {
                vertices.Add(new(x,y,side*half));
                colors.Add(colour);
                data.Add(new(2+u,v));
            }
            Corner(left,-.181f,letters.xMin,letters.yMin);
            Corner(left,.181f,letters.xMin,letters.yMax);
            Corner(right,.181f,letters.xMax,letters.yMax);
            Corner(right,-.181f,letters.xMax,letters.yMin);
            indices.Add(first);indices.Add(first+1);indices.Add(first+2);
            indices.Add(first);indices.Add(first+2);indices.Add(first+3);
        }
    }
}
