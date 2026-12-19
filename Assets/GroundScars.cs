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
        dirty.Clear();
        var saved=RenderTexture.active;
        RenderTexture.active=mask;
        GL.Clear(false,true,Color.clear);
        RenderTexture.active=saved;
        Shader.SetGlobalVector("_ScarDomain",Vector4.zero);
    }
    internal void Mark(Vector3 p,float radius,SpellLoad load)
    {
        if(load.energy<13 || radius<=0)return;
        float level=load.Burning?1:.56f+.255f*Clamp01(load.energy/140);
        float u=(p.x-West)*Ticks-.5f,v=(p.z-South)*Ticks-.5f;
        float r=Max(1.72f,radius*Ticks);
        int x0=Max(0,FloorToInt(u-r)),x1=Min(Side-1,CeilToInt(u+r));
        int y0=Max(0,FloorToInt(v-r)),y1=Min(Side-1,CeilToInt(v+r));
        if(x0>x1 || y0>y1)return;
        if(dirty.Count==0)Shader.SetGlobalVector("_ScarDomain",new Vector4(-West,-South,1/Span,1));
        for(int j=y0/Block;j<=y1/Block;j++)
        for(int i=x0/Block;i<=x1/Block;i++)
        {
            int key=i+Across*j;
            if(!dirty.TryGetValue(key,out var pixels))dirty[key]=pixels=new byte[Block*Block];
            bool changed=false;
            int x=i*Block,y=j*Block;
            for(int b=Max(y,y0);b<=Min(y1,y+Block-1);b++)
            for(int a=Max(x,x0);a<=Min(x1,x+Block-1);a++)
            {
                float dx=(a-u)/r,dz=(b-v)/r;
                float d=dx*dx+dz*dz;
                if(d>=1)continue;
                float fringe=.53f+.48f*PerlinNoise(a*.313f,b*.313f)+.071f*Sin(a*24.8f+b*13.76f);
                byte density=(byte)(255*level*SmoothStep(0,1,InverseLerp(fringe,.34f,d)));
                int k=a-x+(b-y)*Block;
                if(density<=pixels[k])continue;
                pixels[k]=density;
                changed=true;
            }
            if(!changed)continue;
            brush.SetPixelData(pixels,0);
            brush.Apply(false,false);
            Graphics.CopyTexture(brush,0,0,0,0,Block,Block,mask,0,0,x,y);
        }
    }
}
