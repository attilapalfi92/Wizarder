using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;

// A set of original pen drawings for the grimoire, quickbar and spell wheel.
// Rasterise only once. Each glyph lives in a 32-unit square, with Y up.
internal sealed class Insignia
{
    internal const int Key=25,Camp=26,Skull=27,Heart=28,Might=29,Swift=30,Compass=31,Point=32,Lock=33,Lantern=34;
    internal readonly Texture2D[] glyphs=new Texture2D[Lantern+1];
    internal readonly Texture2D disc,outline,glow,band,shade,back;
    internal readonly Texture2D engraved;
    // Rasterise just the outer annulus before play. The first held right
    // click should be as quick as every other opening of the wheel.
    static Texture2D InlaidRing()
    {
        const int size=896;
        var px=new Color32[size*size];
        for(int y=0;y<size;y++)
        {
            float v=(y+.5f)*2/size-1;
            int end=Min(size/2,CeilToInt((1-Sqrt(Max(0,.982f*.982f-v*v)))*size/2)+1);
            int start=Max(0,FloorToInt((1-Sqrt(Max(0,.992f*.992f-v*v)))*size/2)-1);
            for(int x=start;x<end;x++)
            {
                float u=(x+.5f)*2/size-1;
                float alpha=Clamp01(1.41f-Abs(Sqrt(u*u+v*v)-.987f)*418);
                px[y*size+x]=px[y*size+size-1-x]=new Color(1,1,1,alpha);
            }
        }
        return Texture(size,size,px,"Inlaid circle");
    }
    const int Size=96;
    readonly Color32[] pixels=new Color32[Size*Size];
    static Texture2D Texture(int width,int height,Color32[] data,string name)
    {
        var result=new Texture2D(width,height,TextureFormat.RGBA32,true){name=name,wrapMode=TextureWrapMode.Clamp,
            filterMode=FilterMode.Trilinear,anisoLevel=0};
        result.SetPixels32(data);result.Apply(true,true);return result;
    }
    static Texture2D Mask(string name,System.Func<float,float,float> fn,int w=160,int h=160)
    {
        var px=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            px[y*w+x]=new Color(1,1,1,Clamp01(fn((x+.5f)*2/w-1,(y+.5f)*2/h-1)));
        return Texture(w,h,px,name);
    }
    internal Insignia()
    {
        engraved=InlaidRing();
        disc=Mask("Ivory roundel",(x,y)=>(.98f-Sqrt(x*x+y*y))*66+.5f);
        outline=Mask("Brass rim",(x,y)=>1.46f-Abs(Sqrt(x*x+y*y)-.958f)*58);
        glow=Mask("Reflected light",(x,y)=>Pow(Clamp01(1-x*x-y*y),3));
        float Feather(float q,float onset)=>1-SmoothStep(0,1,InverseLerp(onset,1,Abs(q)));
        band=Mask("Soft edge",(x,y)=>Feather(x,.25f)*Feather(y,.62f),192,64);
        // A single reversible vignette anchors the small status lines
        // to the screen edges. Keep the feather beyond the final digit
        // of the health and casting values even against a bright sky.
        shade=Mask("Corner shadow",(x,y)=>
        {
            float u=(x+1)*.5f,v=(1-y)*.5f;
            return Feather(u,.602f)*Feather(v,.594f)*(1-.13f*(u*u+v*v));
        },144,68);
        back=Mask("Night vellum",(x,y)=>.88f+.12f*PerlinNoise(x*87+100,y*65+100)+.01f*Cos(y*371),384,256);
        for(int id=0;id<glyphs.Length;id++)
        {
            System.Array.Clear(pixels,0,pixels.Length);
            Draw(id);
            glyphs[id]=Texture(Size,Size,pixels,"Ink "+id);
        }
    }
    void Line(Vector2 p,Vector2 q,float width=1.64f)
    {
        p=(p+Vector2.one*16)*3;q=(q+Vector2.one*16)*3;
        width=width*1.5f+.52f;
        int x0=Max(0,FloorToInt(Min(p.x,q.x)-width)),x1=Min(Size-1,CeilToInt(Max(p.x,q.x)+width));
        int y0=Max(0,FloorToInt(Min(p.y,q.y)-width)),y1=Min(Size-1,CeilToInt(Max(p.y,q.y)+width));
        var delta=q-p;
        float r=1/Max(.001f,delta.sqrMagnitude);
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
        {
            var d=new Vector2(x+.5f,y+.5f)-p;
            float u=Clamp01(Vector2.Dot(d,delta)*r);
            int i=y*Size+x;
            byte a=(byte)(255*Clamp01(width-(d-delta*u).magnitude));
            if(a>pixels[i].a)pixels[i]=new Color32(255,255,255,a);
        }
    }
    void Path(params float[] xy)
    {
        for(int i=2;i<xy.Length;i+=2)Line(new(xy[i-2],xy[i-1]),new(xy[i],xy[i+1]));
    }
    void Bezier(float x,float y,float cx,float cy,float xx,float yy,float w=1.6f)
    {
        var a=new Vector2(x,y);var b=new Vector2(cx,cy);var c=new Vector2(xx,yy);
        var last=a;
        for(int i=1;i<=18;i++)
        {
            float t=i/18f;
            var v=Vector2.Lerp(Vector2.Lerp(a,b,t),Vector2.Lerp(b,c,t),t);
            Line(last,v,w);last=v;
        }
    }
    static Vector2 R(float a)=>new(Cos(a),Sin(a));
    void Oval(float x,float y,float w,float h,float angle=0,float width=1.61f)
    {
        var axis=R(angle);var other=Vector2.Perpendicular(axis);
        var p=new Vector2(x,y);
        var last=p+axis*w;
        for(int j=1;j<=44;j++)
        {
            float a=2*PI*j/44;
            var v=p+axis*(Cos(a)*w)+other*(Sin(a)*h);
            Line(last,v,width);last=v;
        }
    }
    void Dot(float x,float y,float w=3)=>Line(new(x,y),new(x,y),w);
    void Star(float x,float y,float r)
    {
        Path(x-r,y,x-r*.2f,y+r*.2f,x,y+r*1.38f,x+r*.2f,y+r*.2f,x+r,y,x+r*.2f,y-r*.2f,x,y-r*1.38f,x-r*.2f,y-r*.2f,x-r,y);
    }
    void Draw(int id)
    {
        switch(id)
        {
            case Spring:
                Bezier(0,13,-2,8,-8,-1);Bezier(0,13,2,8,8,-1);
                Bezier(-8,-1,-11,-12,0,-12);Bezier(8,-1,11,-12,0,-12);
                Bezier(-5,-3,-5,-8,0,-8,2);Dot(4,0,2);break;
            case Rime:
                for(int i=0;i<6;i++)
                {
                    var v=R(i*PI/3+.52f);var p=Vector2.Perpendicular(v);
                    Line(v*2,v*13);Line(v*6,v*9+p*3);Line(v*6,v*9-p*3);
                }
                Oval(0,0,3,3);break;
            case Jet:
                Bezier(-13,-7,-5,16,8,9);Bezier(8,9,12,6,13,3);
                Bezier(13,3,6,9,4,1);Bezier(4,1,5,-6,13,-5);
                Bezier(-13,-7,-6,-12,12,-9);Bezier(-6,-3,-2,4,0,4);
                Dot(-2,12,2);Dot(10,-1,2.7f);break;
            case Rain:
                Bezier(-11,5,-12,11,-4,9);Bezier(-4,9,3,16,7,8);Bezier(7,8,13,9,12,4);
                for(int i=-1;i<=1;i++){Path(i*7+3,4,i*7-1,-6);Dot(i*7-3,-10,2.34f);}
                break;
            case Wake:
                Path(-13,-8,-11,4,-5,-5,-2,13,3,1,11,8,8,-6,13,-4,9,-10,-9,-10);
                Path(-2,5,0,-7,5,0);break;
            case Bell:
                Oval(0,0,12.5f,12.5f,0,1.16f);Bezier(-7,-4,-5,-2,-5,4);
                Bezier(7,-4,5,-2,5,4);Bezier(-5,4,0,11,5,4);Path(-7,-4,7,-4);Dot(0,-7,3);break;
            case Lance:
                Path(-11,-12,-1,4,1,1,12,12,9,2,4,-1,5,-3,-11,-12);
                Path(-10,-6,-10,0,-3,7);Path(-6,-12,4,-10,9,-5);break;
            case Halo:
                Oval(0,0,11,8,.45f);Oval(0,0,6.75f,4.5f,.45f);
                Path(-9,-6,-13,0,-11,7);Path(9,6,13,0,11,-7);Path(-1,9,4,13,4,10);break;
            case Brand:
                Path(-10,-1,0,12,10,-1,0,-12,-10,-1);Star(0,0,4);Path(-13,-6,-9,-10);Path(13,-6,9,-10);break;
            case Magma:
                Path(-13,-10,-6,-2,-5,3,0,0,5,3,7,-3,13,-10);Path(-8,-9,-3,-5,-1,-9,3,-4,7,-9);
                Bezier(0,4,-3,14,-9,11);Bezier(2,5,5,10,10,8);Dot(-10,6,2);Dot(4,12,2);break;
            case Moths:
                for(int i=-1;i<=1;i+=2)
                {
                    Path(0,1,8*i,8,13*i,9,11*i,1,6*i,-2,9*i,-5,5*i,-10,0,-4);
                    Path(0,4,3*i,11);Dot(7*i,3,3);
                }
                Path(0,6,0,-7);break;
            case Crown:
                Path(-13,7,-9,-8,9,-8,13,7,6,0,0,11,-6,0,-13,7);
                Path(-8,-12,8,-12);Star(0,-2,2.7f);break;
            case Razor:
                Bezier(-12,0,-1,4,8,12);Bezier(8,12,0,1,-12,0);
                Bezier(-7,-5,6,-1,12,5);Bezier(-3,-10,6,-9,10,-4);break;
            case Shear:
                Bezier(-12,7,8,-12,12,7);Bezier(12,7,12,13,5,10);
                Bezier(-12,-6,4,6,10,-5);Bezier(10,-5,8,-14,0,-10);break;
            case Sky:
                Path(5,13,-10,-1,-2,-1,-6,-13,9,3,1,3,5,13);Path(-7,9,-13,3);Path(7,-8,13,-2);break;
            case Echo:
                for(int j=0;j<3;j++)
                    for(int s=-1;s<=1;s+=2)Bezier((2+j*3)*s,3+j*4,(5+j*5)*s,0,(2+j*3)*s,-3-j*4);
                Dot(0,0,3.2f);break;
            case Thunder:
                Path(-12,-9,-3,10,2,1,7,10,13,-9,7,-4,0,-12,-5,-3,-12,-9);
                Path(-9,3,-13,9);Path(0,9,0,14);break;
            case Funnel:
                Oval(0,8,12,4);Bezier(-10,2,2,-1,10,4);
                Bezier(-7,-2,1,-5,8,0);Bezier(-5,-7,-1,-9,6,-4);Path(0,-9,-4,-13);break;
            case Orbit:
                Oval(0,0,13,5,.74f);Oval(0,0,13,5,-.74f);Dot(0,0,5);Dot(0,12,2.6f);break;
            case Fracture:
                Path(-12,-12,-3,1,1,2,12,13,5,1,0,-1,-12,-12);
                Path(-13,-3,-8,7,1,11);Path(-2,-11,9,-8,13,2);break;
            case Reverse:
                Path(-6,-10,-6,10,-11,5);Path(-6,10,-1,5);
                Path(6,10,6,-10,1,-5);Path(6,-10,11,-5);break;
            case Hole:
                Oval(0,0,8,8);Oval(0,0,14,3,.27f);Bezier(-10,4,-8,12,2,12);Bezier(11,-4,9,-12,-2,-12);break;
            case Crush:
                Path(-11,11,0,6,11,11);Path(-11,5,0,0,11,5);Path(-11,-2,0,-7,11,-2);
                Path(-10,-11,10,-11);break;
            case Meteor:
                Oval(-4,-4,7.8f,7.8f);Path(-11,0,1,12);Path(-4,3,10,12);Path(3,-4,12,6);
                Bezier(-8,-4,-7,-9,-2,-8);Dot(9,-6,2);break;
            case Blade:
                Path(-5,-1,4,9,12,12,9,4,-1,-5,-5,-1);Path(-9,0,0,-9);Path(-11,-11,-5,-5);Dot(-11,-11,4);break;
            case Key:
                Oval(0,0,10,10);Star(0,0,6);break;
            case Camp:
                Path(-11,-8,11,-8,-1,-11,-11,-8);Bezier(-4,-4,-10,1,2,12);
                Bezier(2,12,1,6,7,5);Bezier(7,5,9,-1,3,-4);Path(0,-4,2,2);break;
            case Skull:
                Path(-5,-11,5,-11,6,-6,11,-3,11,5,6,10,0,12,-6,10,-11,5,-11,-3,-6,-6,-5,-11);
                Dot(-5,1,5);Dot(5,1,5);Path(0,-2,0,-5);break;
            case Might:
                Star(0,1,8);Path(6,10,11,5);Path(-6,10,-11,5);
                Path(-11,-4,-7,-9);Path(7,-9,11,-4);break;
            case Swift:
                Path(-9,10,9,10,6,5,-6,-5,-9,-10,9,-10,6,-5,-6,5,-9,10);
                Path(-5,6,5,6);Path(-4,-6,4,-6);break;
            case Compass:
                Path(0,14,10,-10,0,-5,-10,-10,0,14);Line(new(0,10),new(0,-4),3);break;
            case Lock:
                Path(-8,0,8,0,8,-10,-8,-10,-8,0);Bezier(-5,1,-5,17,4,8);Path(4,8,5,1);Dot(0,-5,2);break;
            case Lantern:
                Path(-9,6,0,13,9,6,-9,6);Path(-7,6,-6,-5,6,-5,7,6);
                Path(-8,-12,-5,-5,5,-5,8,-12);Dot(0,.5f,5);Path(-12,2,-10,1);Path(12,2,10,1);break;
            case Heart:
                Bezier(0,4,-11,16,-12,4);Bezier(-12,4,-12,-2,0,-12);
                Bezier(0,4,11,16,12,4);Bezier(12,4,12,-2,0,-12);break;
            default:Star(0,0,9);break;
        }
    }
}
