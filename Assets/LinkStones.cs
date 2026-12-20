using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    // Paired stones echo the open ring of the Last Lens. Keep the whole
    // casting in a single section so a severed cap cannot leave a halo.
    internal const string Meridian="Meridian cairn";
    void PassStones(Transform parent)
    {
        var m=new Masonry();
        Color basalt=new(.137f,.159f,.18f),grey=new(.249f,.263f,.276f),
            gilt=new(.672f,.421f,.142f),bronze=new(.087f,.058f,.036f),
            glow=new(1.13f,4.66f,5.2f);
        void Slab(float y,float height,float width,Color c,float taper=1,float yaw=0)=>
            m.Block(Vector3.up*y,new(width,height,width*.867f),c,taper,8,yaw);
        Slab(-.176f,.923f,1.28f,basalt,.85f,8);
        Slab(.302f,.22f,1.14f,grey,.82f,-6);
        Slab(.488f,.206f,.931f,basalt,.935f,3);
        Slab(.61f,.094f,.892f,bronze,.94f);
        Slab(.659f,.053f,.872f,gilt);
        Slab(.991f,.632f,.754f,grey,.69f);
        Slab(1.325f,.116f,.643f,basalt,.918f);
        Slab(1.398f,.098f,.58f,gilt,.86f);
        Slab(1.49f,.147f,.44f,bronze,.73f);
        var centre=Vector3.up*1.96f;

        // Curved jaws, with solid end faces at the top and bottom of
        // every segment. The two little lens stones are set back to back.
        const int steps=12;
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 P(int n,float inner,float face)
            {
                float angle=n*2.65f/steps;
                float r=.475f-inner*(.144f-.093f*n/steps);
                return centre+new Vector3(side*r*Sin(angle),-r*Cos(angle),face*.062f);
            }
            for(int j=0;j<steps;j++)
            {
                Vector3[] End(int n)=>new[]{P(n,0,-1),P(n,1,-1),P(n,1,1),P(n,0,1)};
                var a=End(j);var b=End(j+1);
                var middle=(a[0]+a[2]+b[0]+b[2])*.25f;
                m.Polygon(a,middle,gilt,-5);
                m.Polygon(b,middle,gilt,-5);
                for(int k=0;k<4;k++)
                {
                    int next=(k+1)%4;
                    m.Polygon(new[]{a[k],b[k],b[next],a[next]},middle,
                        k==3?bronze:k==1 && j%3==0?glow:gilt,-5);
                }
            }
            m.Block(centre+Vector3.right*(side*.212f),new(.421f,.032f,.039f),gilt);
            m.Block(centre+Vector3.up*(side*.096f),new(side>0?.227f:.036f,.192f,side>0?.227f:.036f),
                glow,side>0?.16f:6.31f,6);
        }
        var mesh=m.Geometry(Meridian);
        var alloy=new Material(Resources.Load<Shader>("Abbey"));
        var light=new Material(Resources.Load<Shader>("LanternGlass"));
        void Place(Vector2 spot,Vector2 facing)
        {
            var go=new GameObject(Meridian);
            go.transform.SetParent(parent,false);
            var turn=Quaternion.LookRotation(new Vector3(facing.x,0,facing.y));
            go.transform.SetPositionAndRotation(At(spot.x,spot.y),turn);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=alloy;
            var stone=props.buildings.Register(go,2,material:SpellLoad.Material.Stone);
            var lamp=new LanternGlass();
            lamp.Add(centre,1.16f,new(.092f,.774f,.974f),LanternGlass.Kind.Halo);
            lamp.Attach(light,stone.obj.transform,stone.obj.layer);
        }
        void Pair(Vector2 at,Vector2 toward)
        {
            Vector2 normal=(toward-at).normalized;
            Vector2 lateral=new(-normal.y,normal.x);
            Place(at+lateral*5.68f,normal);
            Place(at-lateral*5.68f,normal);
        }
        Pair(Passes[8][^2],Passes[8][^3]);
        Pair(Vector2.Lerp(Passes[6][0],Passes[6][1],.542f),Passes[6][0]);
    }
}
