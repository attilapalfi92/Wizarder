using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Westreach;

internal static partial class FarSouth
{
    sealed partial class Highlands
    {
        // A forked orchard tree with a splintered trunk and a crown of
        // broken branches. Its low trunk is a real wood-cutting target.
        static Mesh Scorched(Sequence rand)
        {
            var m=new Masonry();
            var bark=new Color(.046f,.035f,.033f);
            var cut=new Color(.246f,.122f,.061f);
            var ash=new Color(.118f,.113f,.108f);
            var up=Vector3.up;
            var fork=up*rand.Range(2.4f,3.21f)+Radial(rand.Unit*6.28f)*.22f;
            var shoulder=fork*.47f+Vector3.left*.16f;
            m.Rib(-up*.63f,shoulder,.48f,.39f,bark,9);
            m.Rib(shoulder-up*.07f,fork,.41f,.34f,bark,9);
            for(int i=0;i<7;i++)
            {
                var foot=Radial(i*.8976f+rand.Unit*.24f);
                var knee=foot*rand.Range(.34f,.62f)+up*.29f;
                m.Rib(shoulder*.63f,knee,.195f,.152f,bark,6);
                m.Rib(knee,foot*rand.Range(.87f,1.46f)-up*.38f,.16f,.043f,ash,5);
            }
            int limbs=5+rand.Pick(3);
            for(int i=0;i<limbs;i++)
            {
                var d=Radial(i*2.4f+rand.Unit*.39f);
                var across=Vector3.Cross(d,up);
                var elbow=fork+up*rand.Range(.88f,1.87f)+d*rand.Range(.58f,1.46f);
                var wrist=elbow+d*rand.Range(.23f,1.22f)+up*rand.Range(.31f,1.88f);
                var tip=wrist+up*rand.Range(.38f,1.73f)+across*rand.Range(-.5f,.5f);
                m.Rib(fork-up*.17f,elbow,.21f,.123f,bark,7);
                m.Rib(elbow,wrist,.134f,.09f,bark,6);
                m.Rib(wrist,tip,.096f,.041f,i%3==1?ash:bark,5);
                for(int j=0;j<3;j++)
                {
                    var p=Vector3.Lerp(elbow,wrist,.23f+.381f*j);
                    var toe=p+across*(j==1?-.55f:.48f)+up*rand.Range(.09f,.82f);
                    m.Rib(p,toe,.055f,.036f,bark,4);
                    m.Rib(toe,toe+d*.16f+up*rand.Range(.14f,.52f),.036f,.012f,j==1?cut:ash,4);
                }
            }
            for(int i=0;i<9;i++)
            {
                var splinter=fork+Radial(i*.69813f)*.19f;
                m.Rib(splinter-up*.17f,splinter+up*rand.Range(.27f,.84f),.083f,.009f,i%2==0?ash:cut,4);
            }
            return m.Geometry("Orchard husk");
        }

        internal void Treeline()
        {
            var burned=new Mesh[5];
            for(int i=0;i<burned.Length;i++)burned[i]=Scorched(random);
            var soot=new Material(Resources.Load<Shader>("Close")){name="Burnt pear wood"};
            var fir=new List<Stand>();
            var unique=new HashSet<Mesh>();
            foreach(var p in props.Originals)
            {
                if(p.obj.name!="Silver fir" || !p.leaves || !unique.Add(p.mesh))continue;
                fir.Add(new Stand(p,p.leaves.GetComponent<MeshRenderer>().sharedMaterial,0));
                if(fir.Count==5)break;
            }
            // Broken rows still follow the old contours in the orchard.
            for(int i=-27;i<=27;i++)
            for(int j=-15;j<=15;j++)
            {
                float x=-649+8.48f*i+2.31f*j+random.Range(-1.71f,1.71f);
                float z=-1515+7.57f*j-1.69f*i+random.Range(-1.11f,1.11f);
                float height=Marches.Height(x,z);
                if(height>117 || z> -1360 || Grade(x,z)>.91f || random.Unit>.57f+.15f*Cos(i*.37f))continue;
                float scale=random.Range(.73f,1.66f);
                if(Reserve(x,z,3.36f*scale) || !Claim(x,z,1.7f*scale))continue;
                var go=Render(parent,"Orchard husk",burned[random.Pick(burned.Length)],soot,14,true).gameObject;
                go.transform.SetPositionAndRotation(new(x,height-.15f*scale,z),
                    Quaternion.Euler(0,random.Range(0,360),random.Range(-8,8)));
                go.transform.localScale=Vector3.one*scale;
                props.Add(go,ashSize:1,material:SpellLoad.Material.Wood);
            }
            // The last two rows of the orchard survived the climb. Broken
            // trunks frame the ruined press on either side of the old fence.
            var windfall=new Sequence(4381);
            for(int j=-2;j<=2;j++)
            for(int side=-1;side<=1;side+=2)
            {
                var p=SitePoint(2,side*windfall.Range(10.57f,12.42f),0,j*4.74f+windfall.Range(-.61f,.68f));
                float scale=windfall.Range(.88f,1.4f);
                if(Grade(p.x,p.z)>1.14f || !Claim(p.x,p.z,1.43f*scale))continue;
                p.y=Marches.Height(p.x,p.z)-.23f*scale;
                var go=Render(parent,"Orchard husk",burned[windfall.Pick(burned.Length)],soot,14,true).gameObject;
                go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,windfall.Range(0,360),windfall.Range(-11,11)));
                go.transform.localScale=Vector3.one*scale;
                props.Add(go,ashSize:1,material:SpellLoad.Material.Wood);
            }
            if(fir.Count==0)return;
            for(int row=-2000;row< -706;row+=38)
            for(int col=-986;col<990;col+=38)
            {
                float u=col+random.Range(-16,16),v=row+random.Range(-16,16);
                if(v> -1381 && Abs(u)>365 || v< -1710 || (v< -1368 && u< -347))continue;
                float density=PerlinNoise(u*.013f+31,v*.012f+7);
                int count=RoundToInt(16*Blend(.22f,.83f,density))+1;
                for(int i=0;i<count;i++)
                {
                    var d=Radial(i*2.39996f);
                    float r=Sqrt(i)*random.Range(4,9);
                    float x=u+d.x*r,z=v+d.z*r,y=Marches.Height(x,z);
                    if(y>131 || random.Unit>Blend(132,79,y) || Grade(x,z)>.81f)continue;
                    float size=Lerp(1,.46f,Blend(61,120,y))*random.Range(1.11f,2.19f);
                    if(Reserve(x,z,2.8f*size) || !Claim(x,z,1.55f*size))continue;
                    fir[random.Pick(fir.Count)].Plant(props,parent,x,z,size,random.Range(0,360));
                }
            }
            AlpineTrail(fir);
        }

        internal void Margin()
        {
            var material=FieldFinish("Ground cover");
            if(!material)return;
            var plants=new Sprays();
            // Paint short ribbons of sedge in the shallows. Lily pads rest
            // just above the lake plane, independent of the sloping bottom.
            for(int x0=-135;x0<153;x0+=48)
            for(int z0=-1201;z0< -913;z0+=48)
            {
                var origin=new Vector3(x0+24,Glassmere.Level,z0+24);
                for(int j=0;j<1109;j++)
                {
                    float x=x0+48*random.Unit,z=z0+48*random.Unit;
                    float depth=Marches.WaterDepth(x,z);
                    if(depth<.05f || depth>.46f || Reserve(x,z,.39f,true))continue;
                    if(NearLine(new(x,z),Glassmere.PierEnd,Glassmere.Island,10) && random.Unit<.7f)continue;
                    float pocket=PerlinNoise(x*.132f,z*.097f);
                    if(pocket<.34f || random.Unit>.36f+.74f*pocket)continue;
                    bool lily=depth>.23f && random.Unit<.21f;
                    var anchor=new Vector3(x,Glassmere.Level+(lily?.019f:-depth-.06f),z)-origin;
                    int page=lily?(random.Unit<.19f?12:11):8+random.Pick(3);
                    int blades=lily?1:3;
                    float h=random.Range(.77f,1.37f)+depth;
                    for(int k=0;k<blades;k++)
                    {
                        var d=Radial(2.39996f*j+1.0472f*k);
                        var side=Vector3.Cross(d,Vector3.up)*(lily?.224f:.29f*h);
                        var reach=lily?d*.448f+Vector3.up*(page==12?.096f:.014f):
                            h*(Vector3.up+d*random.Range(-.22f,.22f));
                        plants.Leaf(page,anchor,side,anchor+reach,random.Range(.88f,1.51f));
                    }
                }
                plants.Finish(parent,material,origin,props);
            }
        }
    }
}
