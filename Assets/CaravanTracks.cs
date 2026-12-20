using UnityEngine;
using static UnityEngine.Mathf;

// The frontier's two-metre terrain triangles are wider than a cart.
// Interpolate the vector from the nearest point on the route instead
// of its absolute distance. This keeps the two narrow grooves separate
// as the track changes direction or crosses a terrain tile boundary.
internal static class CaravanTracks
{
    const int Left=327,Bottom=-1361,Width=691,Height=1370;
    const float Range=5;
    internal static void Lay()
    {
        var field=new Color32[Width*Height];
        int painted=0;
        static byte Byte(float v)=>(byte)RoundToInt(255*Clamp01(v));
        void Stroke(Vector2 a,Vector2 b,bool start,bool finish)
        {
            var step=b-a;
            if(step.sqrMagnitude<.01f)return;
            float inv=1/step.sqrMagnitude;
            float length=step.magnitude;
            int x0=Max(Left,CeilToInt(Min(a.x,b.x)-Range));
            int x1=Min(Left+Width-1,FloorToInt(Max(a.x,b.x)+Range));
            int z0=Max(Bottom,CeilToInt(Min(a.y,b.y)-Range));
            int z1=Min(Bottom+Height-1,FloorToInt(Max(a.y,b.y)+Range));
            for(int z=z0;z<=z1;z++)
            for(int x=x0;x<=x1;x++)
            {
                var d=new Vector2(x-a.x,z-a.y);
                float t=Clamp01(Vector2.Dot(step,d)*inv);
                d-=step*t;
                if(d.sqrMagnitude>=Range*Range)continue;
                int at=x-Left+Width*(z-Bottom);
                byte key=Byte(1-d.magnitude/Range);
                if(field[at].b>=key)continue;
                if(field[at].b==0)painted++;
                float fade=start?Min(1,t*length*.25f):1;
                if(finish)fade=Min(fade,(1-t)*length*.25f);
                field[at]=new Color32(Byte(.5f+.5f*d.x/Range),Byte(.5f+.5f*d.y/Range),key,Byte(fade));
            }
        }
        foreach(var road in Eastreach.Trails)
        {
            var prev=road[0];
            for(int j=1;j<road.Length;j++)
            {
                var b=road[j];
                if(j==road.Length-1){Stroke(prev,b,j==1,true);break;}
                var incoming=road[j-1]-b;
                var outgoing=road[j+1]-b;
                float arc=Min(5.2f,.21f*Min(incoming.magnitude,outgoing.magnitude));
                var near=b+incoming.normalized*arc;
                var far=b+outgoing.normalized*arc;
                Stroke(prev,near,j==1,false);
                prev=near;
                for(int k=1;k<=6;k++)
                {
                    float t=k/6f;
                    var sample=Vector2.Lerp(Vector2.Lerp(near,b,t),Vector2.Lerp(b,far,t),t);
                    Stroke(prev,sample,false,false);
                    prev=sample;
                }
            }
        }
        var texture=new Texture2D(Width,Height,TextureFormat.RGBA32,false,true){
            name="Caravan tracks",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        texture.SetPixels32(field);
        texture.Apply(false,true);
        Shader.SetGlobalTexture("_CaravanTracks",texture);
        Shader.SetGlobalVector("_CaravanSheet",new(.5f-Left,.5f-Bottom,1f/Width,1f/Height));
        Debug.Log($"Caravan tracks across {painted} m² on {Eastreach.Trails.Length} roads");
    }
}
