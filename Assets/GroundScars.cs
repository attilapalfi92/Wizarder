using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using static UnityEngine.Mathf;

// A two-sample-per-metre field shared by grass, leaf cards, scree and
// terrain. Keep CPU copies only of changed 32 m patches, and upload only
// those patches. Casting in the same place never restores earlier damage.
internal sealed class GroundScars
{
    const int Side=4096,Block=64,Across=Side/Block;
    const float West=Marches.West,South=Marches.South,Span=Marches.Span,Ticks=Side/Span;
    readonly Dictionary<int,byte[]> dirty=new();
    readonly HashSet<int> pending=new();
    readonly List<float> levels=new(2560);
    readonly Texture2D brush=new(Block,Block,TextureFormat.R8,false,true);
    readonly RenderTexture mask;
    internal int Count=>dirty.Count;

    internal GroundScars()
    {
        mask=new RenderTexture(Side,Side,0,GraphicsFormat.R8_UNorm){
            name="Scorched earth",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        mask.Create();
        Clear();
        Shader.SetGlobalTexture("_Scars",mask);
    }
    internal void Clear()
    {
        dirty.Clear();pending.Clear();
        var saved=RenderTexture.active;
        RenderTexture.active=mask;
        GL.Clear(false,true,Color.clear);
        RenderTexture.active=saved;
        Shader.SetGlobalVector("_ScarDomain",Vector4.zero);
    }
    // Match the bilinear GPU lookup at a whole plant's shared root.
    internal float Density(Vector3 p)
    {
        float x=Clamp((p.x-West)*Ticks-.5f,0,Side-1);
        float z=Clamp((p.z-South)*Ticks-.5f,0,Side-1);
        int i=FloorToInt(x),j=FloorToInt(z);
        int u=Min(i+1,Side-1),v=Min(j+1,Side-1);
        float At(int a,int b)=>dirty.TryGetValue(a/Block+(b/Block)*Across,out var pixels)
            ?pixels[a%Block+(b%Block)*Block]*(1f/255):0;
        return Lerp(Lerp(At(i,j),At(u,j),x-i),Lerp(At(i,v),At(u,v),x-i),z-j);
    }
    byte[] Patch(int key)
    {
        if(dirty.TryGetValue(key,out var pixels))return pixels;
        if(dirty.Count==0)Shader.SetGlobalVector("_ScarDomain",new Vector4(-West,-South,1/Span,1));
        return dirty[key]=new byte[Block*Block];
    }

    // Most grass draws at the original elevation. Measure the real hole
    // including the interpolated skirts of two-metre terrain triangles.
    // A one-texel guard keeps bilinear filtering from leaving hanging tips.
    internal void SurveyCut(Vector3 p,float radius,bool after)
    {
        float extent=radius+2.85f;
        int x0=Max(0,FloorToInt((p.x-West-extent)*Ticks-.5f));
        int z0=Max(0,FloorToInt((p.z-South-extent)*Ticks-.5f));
        int x1=Min(Side-1,CeilToInt((p.x-West+extent)*Ticks-.5f));
        int z1=Min(Side-1,CeilToInt((p.z-South+extent)*Ticks-.5f));
        if(!after)levels.Clear();
        int index=0;
        for(int j=z0;j<=z1;j++)
        for(int i=x0;i<=x1;i++)
        {
            float ground=Marches.Height(West+(i+.5f)/Ticks,South+(j+.5f)/Ticks);
            if(!after){levels.Add(ground);continue;}
            if(levels[index++]-ground<.023f)continue;
            for(int b=Max(0,j-1);b<=Min(Side-1,j+1);b++)
            for(int a=Max(0,i-1);a<=Min(Side-1,i+1);a++)
            {
                int key=a/Block+(b/Block)*Across;
                var pixels=Patch(key);
                int k=a%Block+(b%Block)*Block;
                if(pixels[k]>=166)continue;
                pixels[k]=166;
                pending.Add(key);
            }
        }
    }

    internal void Mark(Vector3 p,float radius,SpellLoad load,bool defer=false)
    {
        if(load.energy<13 || radius<=0)return;
        bool burning=load.Burning;
        float level=burning?1:.56f+.255f*Clamp01(load.energy/140);
        float u=(p.x-West)*Ticks-.5f,v=(p.z-South)*Ticks-.5f;
        float r=Max(1.72f,radius*Ticks);
        float lobes=InverseLerp(2.7f,6.28f,r);
        float turn=Sin(p.x*.711f-p.z*.937f)*PI;
        int x0=Max(0,FloorToInt(u-r)),x1=Min(Side-1,CeilToInt(u+r));
        int y0=Max(0,FloorToInt(v-r)),y1=Min(Side-1,CeilToInt(v+r));
        if(x0>x1 || y0>y1)return;
        for(int j=y0/Block;j<=y1/Block;j++)
        for(int i=x0/Block;i<=x1/Block;i++)
        {
            int key=i+Across*j;
            var pixels=Patch(key);
            bool changed=false;
            int x=i*Block,y=j*Block;
            for(int b=Max(y,y0);b<=Min(y1,y+Block-1);b++)
            for(int a=Max(x,x0);a<=Min(x1,x+Block-1);a++)
            {
                float dx=(a-u)/r,dz=(b-v)/r;
                float d=dx*dx+dz*dz;
                if(d>=1)continue;
                float grain=PerlinNoise(a*.313f,b*.313f);
                float fringe=.53f+.48f*grain+.071f*Sin(a*24.8f+b*13.76f);
                float core=.34f,intensity=level;
                if(lobes>0)
                {
                    // Break the circular outline into short radial jets.
                    // Preserve the full centre of narrow projectile cuts.
                    float angle=Atan2(dz,dx)+turn;
                    float streak=.113f*Sin(angle*7+grain*3)+.078f*Sin(angle*13+turn);
                    fringe=Clamp(fringe+lobes*streak,.41f,1);
                    core=Lerp(core,.094f+.16f*grain+streak*.28f,lobes);
                    // Reserve the upper range for scorched soil. The
                    // terrain shader reads the same field as clipped roots.
                    if(burning)intensity=1-.145f*lobes*Clamp01(1.39f-grain*1.81f+streak);
                }
                byte density=(byte)(255*intensity*SmoothStep(0,1,InverseLerp(fringe,core,d)));
                int k=a-x+(b-y)*Block;
                if(density<=pixels[k])continue;
                pixels[k]=density;
                changed=true;
            }
            if(changed)pending.Add(key);
        }
        if(!defer)Upload();
    }
    // Multiple stems can be struck along a single flying bolt. Only
    // upload a touched patch once for that sweep, even in a dense bed.
    internal void Upload()
    {
        foreach(int key in pending)
        {
            brush.SetPixelData(dirty[key],0);
            brush.Apply(false,false);
            Graphics.CopyTexture(brush,0,0,0,0,Block,Block,mask,0,0,key%Across*Block,key/Across*Block);
        }
        pending.Clear();
    }
}
