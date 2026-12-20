using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;

// All geometry uses the same logical units for paint and hit testing.
// Desktop fonts are resolved locally. No font files are redistributed.
internal sealed partial class InkUI
{
    internal static readonly Color Gold=new(.94f,.764f,.46f),Paper=new(.97f,.933f,.834f),
        Muted=new(.678f,.742f,.764f),Copper=new(.64f,.49f,.31f),Ash=new(.43f,.488f,.51f),
        Night=new(.031f,.056f,.074f),Void=new(.016f,.025f,.041f),Glow=new(.56f,.866f,.855f),
        Rust=new(1,.505f,.35f);
    internal readonly Insignia pen=new();
    readonly GUIStyle text;
    readonly GUIContent measure=new();
    // GUI.Label's string overload appends a zero-width space on every
    // draw. Reuse the content for both shadow and face, including on the
    // next repaint. Long journal passages never enter the short-label cache.
    const int ShortLabel=116,LabelSlots=128;
    readonly GUIContent[] recent=new GUIContent[LabelSlots];
    readonly System.Collections.Generic.Dictionary<string,GUIContent> captions=new(LabelSlots,System.StringComparer.Ordinal);
    int oldest;
    GUIContent Caption(string s)
    {
        if(s.Length>ShortLabel)return null;
        if(captions.TryGetValue(s,out var content))return content;
        content=recent[oldest];
        if(content==null)recent[oldest]=content=new GUIContent();
        else captions.Remove(content.text);
        oldest=(oldest+1)%LabelSlots;
        content.text=s;
        captions.Add(s,content);
        return content;
    }
    readonly Font heading,body;
    internal Vector2 pointer;
    internal InkUI()
    {
        heading=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Constantia","Times New Roman"},32);
        body=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},18);
        text=new GUIStyle(GUI.skin.label){alignment=MiddleCenter,clipping=TextClipping.Clip,richText=false};
        text.normal.textColor=Color.white;
        text.padding=new RectOffset(0,0,0,0);
    }
    // The first damage numbers, mark forecast and chain title can all
    // arrive on one hit. Let TextCore resolve their glyphs in small
    // batches during existing arrival frames. No hidden draw or wait.
    int prepared;
    internal void PrepareFieldText()
    {
        if(prepared>=10)return;
        const string digits="0123456789";
        const string letters="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        const string reactions="Scald Whiteout Undertow Firestorm Red Star Upheaval";
        int size=13+prepared++;
        text.font=size<=16?body:heading;
        text.fontSize=size==22?24:size;
        text.wordWrap=false;
        measure.text=size switch {
            13=>digits+" / HP · Next +% "+reactions,
            14=>digits+" + XP",
            15 or 16=>digits+" / · "+letters,
            17=>letters+" /",
            18 or 21=>digits+" ◆ "+letters,
            19=>reactions+" ×34",
            _=>digits
        };
        text.CalcSize(measure);
    }
    internal static Color A(Color color,float alpha){color.a=alpha;return color;}
    internal static Rect Around(Vector2 p,float d)=>new(p.x-d*.5f,p.y-d*.5f,d,d);
    internal static void Image(Rect r,Texture2D texture,Color ink)
    {
        if(r.width<=0 || r.height<=0 || ink.a<=.0005f)return;
        GUI.color=ink;
        GUI.DrawTexture(r,texture);
    }
    internal static void Box(float x,float y,float w,float h,Color c)=>Image(new(x,y,w,h),Texture2D.whiteTexture,c);
    internal static void Frame(Rect r,Color ink,float weight=1)
    {
        Box(r.x,r.y,r.width,weight,ink);Box(r.x,r.yMax-weight,r.width,weight,ink);
        Box(r.x,r.y,weight,r.height,ink);Box(r.xMax-weight,r.y,weight,r.height,ink);
    }
    internal static void Line(Vector2 a,Vector2 b,Color c,float thick=1)
    {
        var dir=b-a;
        if(dir.sqrMagnitude<.05f)return;
        var old=GUI.matrix;
        // Rotate in page coordinates. The IMGUI pivot helper interprets the
        // pivot in screen pixels, so its result drifts with resolution.
        GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Atan2(dir.y,dir.x)*Rad2Deg),Vector3.one);
        Box(0,-thick*.5f,dir.magnitude,thick,c);
        GUI.matrix=old;
    }
    internal static void Diamond(Vector2 p,float size,Color colour)
    {
        var old=GUI.matrix;
        GUI.matrix=old*Matrix4x4.TRS(p,Quaternion.Euler(0,0,45),Vector3.one);
        Image(Around(Vector2.zero,size),Texture2D.whiteTexture,colour);
        GUI.matrix=old;
    }
    internal void Say(Rect r,string s,int size,Color ink,TextAnchor alignment=MiddleCenter,bool serif=false,bool wrap=false,bool shadow=false)
    {
        if(string.IsNullOrEmpty(s) || ink.a<=.002f)return;
        var content=Caption(s);
        text.font=serif?heading:body;text.fontSize=size;
        text.alignment=alignment;text.wordWrap=wrap;
        if(shadow)
        {
            GUI.color=new Color(.005f,.008f,.02f,ink.a*.96f);
            var lower=r;lower.y+=1.2f;lower.x+=.86f;
            if(content!=null)GUI.Label(lower,content,text);else GUI.Label(lower,s,text);
        }
        GUI.color=QualitySettings.activeColorSpace==ColorSpace.Linear?ink.gamma:ink;
        if(content!=null)GUI.Label(r,content,text);else GUI.Label(r,s,text);
    }
    internal float TitleWidth(string title,int size)
    {
        text.font=heading;text.fontSize=size;text.wordWrap=false;
        measure.text=title;
        return Ceil(text.CalcSize(measure).x);
    }
    internal void Type(float x,float y,float w,string s,int size,Color ink,TextAnchor alignment=MiddleLeft,bool serif=false,bool shadow=false)
        =>Say(new(x,y,w,size+9),s,size,ink,alignment,serif,false,shadow);
    internal void Icon(Vector2 p,float size,int id,Color tint)=>Image(Around(p,size),pen.glyphs[id],tint);
    internal void Ring(Vector2 p,float size,Color color)=>Image(Around(p,size),size>=178?pen.engraved:pen.outline,color);
    internal void Disc(Vector2 p,float size,Color color)=>Image(Around(p,size),pen.disc,color);
    internal void Halo(Vector2 p,float size,Color color)=>Image(Around(p,size),pen.glow,color);
    internal void Badge(Vector2 p,float size,int id,Color c,bool active=false,bool known=true)
    {
        if(active)Halo(p,size*1.94f,A(c,.26f));
        Disc(p,size+2,A(Void,.95f));
        Disc(p,size-2,A(c,active?.17f:known?.072f:.024f));
        Ring(p,size,active?Gold:A(c,known?.66f:.34f));
        if(active)
        {
            Ring(p,size+6,A(Gold,.49f));
            for(int i=0;i<4;i++)
                Diamond(p+new Vector2(Cos(PI*i/2),Sin(PI*i/2))*(size*.53f),size*.074f,Gold);
        }
        if(id>=0)Icon(p,size*.7f,id,A(c,known?1:.48f));
    }
    internal void Button(Rect r,string title,bool active=false,bool enabled=true,Color? tint=null,int size=16)
    {
        var ink=tint??Gold;
        bool hover=r.Contains(pointer) && enabled;
        Image(r,Texture2D.whiteTexture,enabled?A(ink,hover?.238f:active?.14f:.054f):A(Ash,.062f));
        Frame(r,enabled?A(ink,hover || active?.9f:.36f):A(Ash,.25f));
        if(active || hover)
        {
            Diamond(new(r.x,r.center.y),5,ink);Diamond(new(r.xMax,r.center.y),5,ink);
        }
        Say(r,title,size,enabled?active || hover?Paper:ink:Ash);
    }
    internal void Sheet(Rect r)
    {
        Image(r,Texture2D.whiteTexture,A(Void,.945f));
        Image(r,pen.back,A(Night,.86f));
        Frame(r,A(Copper,.77f));
        Frame(new(r.x+6,r.y+6,r.width-12,r.height-12),A(Copper,.27f));
        for(int i=0;i<4;i++)
        {
            float dx=i%2==0?1:-1,dy=i<2?1:-1;
            Vector2 p=new((i%2==0?r.x:r.xMax)+dx*6,(i<2?r.y:r.yMax)+dy*6);
            Line(p+Vector2.right*(dx*24),p+Vector2.up*(dy*24),Copper);
            Diamond(p,5,Gold);
        }
    }
    internal void Rule(Vector2 at,float span,Color c)
    {
        Box(at.x-span*.5f,at.y,span,1,A(c,c.a*.44f));
        Diamond(at,5,c);
        Diamond(at+Vector2.right*10,2.61f,c);Diamond(at-Vector2.right*10,2.61f,c);
    }
}
