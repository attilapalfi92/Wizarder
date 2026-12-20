using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The realtime cascades stop at 28 m. Keep the shadow of a mountain on
// the valley opposite, and the shade of distant stands of trees, without
// submitting the whole map to the main light every frame.
internal sealed partial class Marches
{
    internal static ValleyLight daylight;
    internal sealed partial class ValleyLight
    {
        const int Size=2048,Block=64,Across=Size/Block;
        readonly Texture2D ridges,woods,patch;
        readonly ushort[] tally=new ushort[Size*Size];
        readonly byte[] chunk=new byte[Block*Block];
        readonly HashSet<int> dirty=new();
        readonly Dictionary<Breakables.Part,Shade> crowns=new();
        readonly HashSet<Breakables.Part> removed=new();
        readonly Dictionary<Breakables.Part,float> pruned=new();
        internal int Count=>crowns.Count;
        internal int Missing=>removed.Count;
        internal int Blocks=>dirty.Count;
        internal int Changed{get; private set;}
        internal Texture2D Woods=>woods;

        // Sweep two horizons north to south. The second sun comes from
        // the northwest over the Alps. Store absolute heights, so the
        // actual crater floor also receives shade below the old surface.
        static Texture2D Horizon()
        {
            int n=OuterCount;
            var output=new ushort[2*n*n];
            var strip=new float[n];
            var next=new float[n];
            var elevations=Frontier.y;
            for(int light=0;light<2;light++)
            {
                float ratio=light==0?.38f:-.69f/.47f;
                int shift=FloorToInt(ratio);
                float blend=ratio-shift,fall=Pitch*(light==0?.77f:.55f/.47f);
                System.Array.Fill(strip,-1000);
                for(int z=n-1;z>=0;z--)
                {
                    int start=z*n;
                    for(int x=0;x<n;x++)
                    {
                        int a=x+shift;
                        float h=a<0 || a>=n-1?-1000:
                            strip[a]+(strip[a+1]-strip[a])*blend-fall;
                        float y=elevations[start+x];
                        next[x]=Max(y,h);
                        output[(start+x)*2+light]=FloatToHalf(Max(y-.85f,h));
                    }
                    (strip,next)=(next,strip);
                }
            }
            var map=Texture(n,TextureFormat.RGHalf,"Highland horizons");
            map.SetPixelData(output,0);map.Apply(false,true);
            return map;
        }
        static Texture2D Texture(int n,TextureFormat format,string name)=>
            new(n,n,format,false,true){name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        internal ValleyLight(Breakables props)
        {
            ridges=Horizon();
            woods=Texture(Size,TextureFormat.R8,"Woodland shade");
            patch=Texture(Block,TextureFormat.R8,"Clearing");
            foreach(var p in props.Originals)
            {
                if(!p.tree || !p.obj || !p.obj.activeInHierarchy)continue;
                Vector3 at=p.obj.transform.position;
                if(at.z>North || at.z<South || at.x<West || at.x>East)continue;
                var leaf=p.leaves?p.leaves:p.obj;
                var renderer=leaf.GetComponent<Renderer>();
                if(!renderer)continue;
                var b=renderer.bounds;
                float height=b.max.y-at.y;
                if(height<2 || height>76)continue;
                float width=Clamp((b.extents.x+b.extents.z)*.408f,.76f,height*.48f);
                float high=Max(Blend(370,466,-at.z),Blend(85,174,at.x)*Blend(191,283,-at.z));
                high=Lerp(high,Blend(415,679,-at.z),Blend(309,421,-at.x));
                high*=1-Blend(313,403,at.x)*(1-Blend(1320,1458,-at.z));
                Vector3 sun=Vector3.Lerp(new(.38f,.77f,1),new(-.69f,.55f,.47f),high);
                var direction=-new Vector2(sun.x,sun.z)/sun.y;
                float top=p.leaves?b.center.y:at.y+.63f*height;
                Vector2 centre=new(b.center.x,b.center.z);
                float d=Clamp(top-Height(centre.x,centre.y),0,height);
                // A downhill crown reaches a little farther. Stop an
                // isolated tree from bridging an entire ravine.
                var foot=centre+direction*d;
                d=Lerp(d,Clamp(top-Height(foot.x,foot.y),0,height*1.44f),.68f);
                var shade=new Shade(centre+direction*d,direction.normalized,width,
                    width*.72f+direction.magnitude*Min(height*.36f,b.extents.y)*.65f,
                    p.leaves?1:p.ashSize==0?.45f:.72f);
                crowns.Add(p,shade);Stamp(shade,1);
            }
            GroundContacts(props.buildings);
            var initial=new byte[tally.Length];
            for(int i=0;i<tally.Length;i++)initial[i]=(byte)Min(255,tally[i]);
            woods.SetPixelData(initial,0);woods.Apply(false,true);
            dirty.Clear();
            Shader.SetGlobalTexture("_ValleyHorizon",ridges);
            Shader.SetGlobalTexture("_ValleyCrown",woods);
            Shader.SetGlobalVector("_ValleyGrid",new(-West,-South,1f/(OuterCount*Pitch),1f/Size));
        }
        internal void Release()
        {
            Object.Destroy(ridges);Object.Destroy(woods);Object.Destroy(patch);
        }

        readonly struct Shade
        {
            internal readonly Vector2 at,axis;
            internal readonly float width,length,density;
            internal Shade(Vector2 p,Vector2 axis,float width,float length,float density)
            {
                at=p-new Vector2(West,South)+Vector2.one*15.5f;
                this.axis=axis;this.width=width;this.length=length;this.density=density;
            }
        }
        void Stamp(Shade s,int sign,float fraction=1)
        {
            float span=Max(s.width,s.length)*1.22f;
            int x0=Max(0,FloorToInt(s.at.x-span)),x1=Min(Size-1,CeilToInt(s.at.x+span));
            int z0=Max(0,FloorToInt(s.at.y-span)),z1=Min(Size-1,CeilToInt(s.at.y+span));
            for(int z=z0;z<=z1;z++)
            for(int x=x0;x<=x1;x++)
            {
                float dx=x-s.at.x,dz=z-s.at.y;
                float u=(dx*s.axis.x+dz*s.axis.y)/s.length;
                float v=(dz*s.axis.x-dx*s.axis.y)/s.width;
                float r=u*u+v*v;
                if(r>1.29f)continue;
                float grain=.61f*Sin(x*1.73f-z*2.67f)+.39f*Cos(z*3.1f+x*.83f);
                float feather=Clamp01((1.08f-r+.183f*grain)*1.94f);
                int depth=RoundToInt((172+35*grain)*s.density*feather*fraction);
                if(depth<=0)continue;
                int id=x+z*Size;
                tally[id]=(ushort)(tally[id]+depth*sign);
                dirty.Add(x/Block+z/Block*Across);
            }
        }
        internal void Fell(Breakables.Part part)
        {
            if(!crowns.TryGetValue(part,out var s) || !removed.Add(part))return;
            Stamp(s,-1,pruned.Remove(part,out var old)?old:1);
        }
        internal float LeafCover(Breakables.Part part)=>removed.Contains(part)?0:
            pruned.TryGetValue(part,out var cover)?cover:1;

        // Subtract the exact rounded stamp already in the atlas. Repeated
        // hits and subsequent felling cannot eat into a neighbour's shade.
        internal void Thin(Breakables.Part part,float fraction)
        {
            if(!crowns.TryGetValue(part,out var s) || removed.Contains(part))return;
            float previous=LeafCover(part);
            if(fraction>=previous)return;
            Stamp(s,-1,previous);
            pruned[part]=fraction;
            Stamp(s,1,fraction);
        }
        internal void Restore()
        {
            foreach(var p in removed)Stamp(crowns[p],1);
            removed.Clear();
            foreach(var pair in pruned)
            {
                var shade=crowns[pair.Key];
                Stamp(shade,-1,pair.Value);
                Stamp(shade,1);
            }
            pruned.Clear();
        }
        // A single fell normally touches one 4 KiB block. Sum overlapping
        // crowns, so removing a tree never clears its neighbours' shadows.
        internal void Flush()
        {
            RefreshContacts();
            if(dirty.Count==0)return;
            foreach(int block in dirty)
            {
                int left=block%Across*Block,bottom=block/Across*Block;
                for(int j=0;j<Block;j++)
                {
                    int from=(j+bottom)*Size+left;
                    for(int k=0;k<Block;k++)chunk[j*Block+k]=(byte)Min(255,tally[from+k]);
                }
                patch.SetPixelData(chunk,0);patch.Apply(false,false);
                Graphics.CopyTexture(patch,0,0,0,0,Block,Block,woods,0,0,left,bottom);
                Changed++;
            }
            dirty.Clear();
        }
    }
}
