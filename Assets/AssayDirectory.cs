using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// One coarse lookup for the entire yard. Each texel holds the centre,
// scale and number of a nearby inlay. Fine lines and digits are drawn in
// the paver's own UVs, so no extra geometry sits beneath a creature's feet.
internal sealed class AssayDirectory
{
    const int Pitch=2,West=-48,South=-58,Width=-2*West*Pitch;
    readonly Dictionary<Transform,int> objects=new();
    readonly Vector2[] centres;
    readonly float[] scales;
    internal readonly Material finish;
    internal int Marked{get;private set;}=-1;

    internal AssayDirectory(ReviewObjects exhibits,Hunt hunt,float north,float origin)
    {
        int height=CeilToInt((north-South+2)*Pitch);
        var pixels=new Color[Width*height];
        void Ink(Vector2 p,float size,float id,float extent)
        {
            int x0=FloorToInt((p.x-West-extent)*Pitch),x1=CeilToInt((p.x-West+extent)*Pitch);
            int y0=FloorToInt((p.y-South-extent)*Pitch),y1=CeilToInt((p.y-South+extent)*Pitch);
            for(int y=Max(0,y0);y<Min(height,y1);y++)
            for(int x=Max(0,x0);x<Min(Width,x1);x++)
            {
                int i=y*Width+x;
                var old=pixels[i];
                if(old.a!=0)
                {
                    var here=new Vector2(West+(x+.5f)/Pitch,South+(y+.5f)/Pitch);
                    if((here-new Vector2(old.r,old.g)).sqrMagnitude<=(here-p).sqrMagnitude)continue;
                }
                pixels[i]=new(p.x,p.y,size,id);
            }
        }
        for(int i=0;i<hunt.Count;i++)
        {
            var mob=hunt.At(i);
            var at=mob.home;
            Ink(new(at.x,at.z-origin),mob.Elite?2.512f:2.146f,mob.Elite?-2:-1,2.804f);
        }
        centres=new Vector2[exhibits.Count];
        scales=new float[centres.Length];
        for(int i=0;i<centres.Length;i++)
        {
            var spot=exhibits.Stand(i);
            var centre=exhibits.Centre(i);
            float distance=Clamp((centre.z-spot.z)*.364f,.713f,1.197f);
            // With the camera over the right shoulder the wizard's staff
            // can cross the left numeral. Offset the engraving toward the
            // open side while keeping the longitudinal aisle clear.
            float shift=spot.x<0?Min(.481f,Max(0,-spot.x-4.127f)):.481f;
            centres[i]=new(spot.x+shift,spot.z-origin+distance);
            foreach(var piece in exhibits.Pieces(i))objects[piece.transform]=i;
        }
        var settled=new bool[centres.Length];
        var group=new List<int>();
        for(int i=0;i<centres.Length;i++)
        {
            if(settled[i])continue;
            // A statue, plinth and relief can share one viewing position.
            // Give each part a separate number in directory order.
            var p=centres[i];
            group.Clear();
            for(int j=i;j<centres.Length;j++)
                if(!settled[j] && Abs(p.x-centres[j].x)<1.26f && Abs(p.y-centres[j].y)<1.32f)
                {
                    group.Add(j);
                    settled[j]=true;
                }
            float scale=group.Count==1?1:group.Count==2?.78f:.648f;
            for(int n=0;n<group.Count;n++)
            {
                int id=group[n];
                centres[id]=p+Vector2.right*(1.735f*scale*(n-(group.Count-1)*.5f));
                scales[id]=scale;
                Ink(centres[id],scale,id+1,1.128f);
            }
        }
        var map=new Texture2D(Width,height,TextureFormat.RGBAFloat,false,true)
        {
            name="Assay stations",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
        };
        map.SetPixelData(pixels,0);
        map.Apply(false,true);
        finish=new Material(Resources.Load<Shader>("Assay")){name="Assay court inlay"};
        finish.SetTexture("_Stations",map);
        finish.SetTexture("_Numerals",Numbers());
        finish.SetVector("_Grid",new Vector4(West,South,Pitch,origin));
    }
    internal const int Paver=-2;
    internal void AddPaver(Transform tile)=>objects[tile]=Paver;
    internal Vector2 Plate(int index)=>centres[index];
    internal int AtPlate(Vector2 at)
    {
        for(int i=0;i<centres.Length;i++)
            if(Abs(centres[i].x-at.x)<.731f*scales[i] && Abs(centres[i].y-at.y)<.517f*scales[i])return i;
        return -1;
    }
    internal int Identify(Transform item)
    {
        while(item)
        {
            if(objects.TryGetValue(item,out int id))return id;
            item=item.parent;
        }
        return -1;
    }
    internal void Mark(int index)
    {
        if(Marked==index)return;
        Marked=index;
        finish.SetFloat("_Marked",index+1);
    }

    // A compact cut-stone numeral sheet. The long top serifs are legible
    // at the shallow angle of the normal over-the-shoulder camera.
    static Texture2D Numbers()
    {
        const int width=48,h=68;
        // Each path is a sequence of two-digit points on a 6 x 8 grid.
        // Use separate strokes for crossbars and serif feet.
        var paths=new[]{
            "105061675818070110","16273830 1050","06185867651301006061",
            "071858676554 24546361501001","5058 580363","680804546361501001",
            "573817060110506163541404","07086820","145465675818070514 1403011050616354",
            "113050616758180705145464"
        };
        var pixels=new byte[width*10*h];
        for(int n=0;n<paths.Length;n++)
        foreach(string line in paths[n].Split(' '))
        {
            Vector2 previous=default;
            for(int k=0;k<line.Length;k+=2)
            {
                var next=new Vector2(8+(line[k]-'0')*5.16f,7+(line[k+1]-'0')*6.74f);
                var d=next-previous;
                if(k>0)for(int y=0;y<h;y++)for(int x=0;x<width;x++)
                {
                    var v=new Vector2(x,y)-previous;
                    float r=(v-d*Clamp01(Vector2.Dot(v,d)/d.sqrMagnitude)).magnitude;
                    int id=y*width*10+x+n*width;
                    pixels[id]=(byte)Max(pixels[id],RoundToInt(255*Clamp01(3.71f-r)));
                }
                previous=next;
            }
        }
        var result=new Texture2D(10*width,h,TextureFormat.R8,true,true)
        {
            name="Court numerals",filterMode=FilterMode.Trilinear,anisoLevel=4,wrapMode=TextureWrapMode.Clamp
        };
        result.SetPixelData(pixels,0);
        result.Apply(true,true);
        return result;
    }
}
