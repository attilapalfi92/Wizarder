using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Eastreach
{
    sealed partial class Builder
    {
        partial void Caravan()
        {
            EmberGate();
            Window();
            Bazaar();
            Waystones();
        }

        // The two tall gatehouses bear the same graduated marks as the
        // water towers farther along the caravan road.
        void EmberGate()
        {
            var origin=Site(0);
            var turn=Turn(-86);
            var towers=new Section[2];
            for(int j=0;j<2;j++)
            {
                float sign=2*j-1,h=j==0?19.4f:16.3f;
                var at=origin+turn*R*(sign*8.21f);
                var body=new Masonry();
                body.Block(U*(h*.5f-.81f),new(6.43f,h+1.62f,5.43f),Ochre,.745f);
                for(int k=0;k<4;k++)
                    body.Block(U*(.24f+k*.53f),new(7.26f-.22f*k,.56f,6.21f-.17f*k),
                        k==2?Lapis:Clay,.97f);
                for(int k=0;k<3;k++)
                    body.Block(U*(h-.49f+k*.33f),new(4.974f+k*.383f,.338f,4.33f+k*.276f),
                        k==1?Turquoise:Bone,1.074f);
                foreach(int face in new[]{-1,1})
                {
                    Vector3 Surface(float y)=>new(0,y,face*(2.75f-.69f*y/h));
                    for(int i=0;i<15;i++)
                    {
                        float y=2.31f+.603f*i;
                        var q=Surface(y)+R*(1.38f*sign);
                        body.Block(q,new(i%4==0?1.52f:.63f,.154f,.264f),i%4==0?Bone:Lapis);
                        body.Block(q-R*sign*.379f,new(.11f,.64f,.318f),Turquoise);
                    }
                    var head=Surface(h-3.43f);
                    Ring(body,head,1.63f,.453f,.65f,Brick,22);
                    Sun(body,head+F*(face*.4f),1.62f,j==0?Ember:Brass);
                    for(int k=0;k<3;k++)
                    {
                        float x=sign*(-1.72f+.32f*k);
                        var a=Surface(2.02f)+R*x;
                        var b=Surface(h-6.3f)+R*(x*.87f);
                        body.Rib(a,b,.152f,.09f,k==1?Lapis:Bone,6);
                    }
                }
                towers[j]=Install(body,"Wash gatehouse",at,turn,9);
                var tip=new Masonry();
                for(int i=0;i<5-j*2;i++)
                {
                    var tooth=R*((i-2)*1.07f);
                    tip.Block(tooth+U*.63f,new(.692f,.952f,3.73f),Ochre,.87f);
                    tip.Block(tooth+U*1.3f,new(.57f,.43f,2.97f),Clay,.02f);
                }
                var crown=new LanternGlass();
                var centre=U*.81f+F*.41f;
                Drum(tip,centre+U*2.51f,1.09f,5.68f,Bone,.48f,6);
                Drum(tip,centre+U*5.54f,1.21f,.67f,Brass,.87f);
                Drum(tip,centre+U*6.98f,.99f,2.22f,Ember,.027f,8);
                crown.Add(centre+U*6.71f,6.24f,Ember*.61f,LanternGlass.Kind.Lens);
                Install(tip,"Ember finial",at+U*h,turn,3,towers[j],lamps:crown);
            }
            var lintel=new Masonry();
            lintel.Block(Vector3.zero,new(12.02f,1.23f,3.89f),Lapis);
            lintel.Block(U*.85f,new(12.48f,.51f,4.12f),Clay,1.06f);
            lintel.Block(U*1.15f,new(13.07f,.28f,4.23f),Bone);
            var glow=new LanternGlass();
            foreach(int face in new[]{-1,1})
            {
                var medallion=F*(face*2.23f);
                Sun(lintel,medallion,2.05f,Ember);
                glow.Add(medallion+F*face*.33f,4.7f,Ember*.47f,LanternGlass.Kind.Halo);
                for(int j=0;j<9;j++)
                foreach(int s in new[]{-1,1})
                {
                    float x=s*(1.65f+.44f*j);
                    var q=medallion+R*x;
                    Prism(lintel,new[]{q+U*.56f,q+R*s*.35f+U*.58f,q+R*s*.56f-U*(1.47f-.139f*j),
                        q+R*s*.21f-U*(1.59f-.139f*j)},F*.23f,j%3==0?Brass:Turquoise);
                }
            }
            var sun=Install(lintel,"Winged lintel",origin+U*10.86f,turn,5,towers[0],lamps:glow);
            towers[1].above.Add(sun);
        }

        void Window()
        {
            var origin=Site(1);
            var turn=Turn(-111);
            var supports=new Section[2];
            for(int i=0;i<2;i++)
            {
                float sign=2*i-1;
                var rock=new Masonry();
                for(int j=0;j<6;j++)
                {
                    float w=10.48f-j*.76f+.62f*Cos(j*2.11f);
                    rock.Block(new(sign*.315f*Sin(j),j*1.089f-.421f,.288f*Cos(j*2.08f)),
                        new(w,1.69f,w*1.21f),j%3==1?Brick:Ochre,.872f+.23f*Sin(j*.94f),8,j*2.7f);
                }
                supports[i]=Install(rock,"Sirocco abutment",origin+turn*R*sign*10.26f,turn,8,material:Fabric.Rock);
            }
            var arch=new Masonry();
            // Several offset strata meet around a clear opening. Each band
            // has its own broken outer edge and wind-scoured inner face.
            for(int j=0;j<6;j++)
            {
                const int count=23;
                var mid=U*(4.3f+.27f*j)+F*(j-2.5f)*1.41f+R*(.47f*Cos(j));
                for(int k=0;k<count;k++)
                {
                    Vector3 Point(int n,float shell)
                    {
                        float a=n*PI/count;
                        var dir=Dial(a);
                        dir.y*=1.26f;
                        float inside=6.47f+.42f*Sin(6*a+j)+.53f*Cos(j*1.23f);
                        float outside=10.92f+1.67f*Sin(2.43f*a+j*.41f)+1.29f*Cos(7*a)+.28f*Sin(n*16.1f+j);
                        return mid+dir*Lerp(inside,outside,shell);
                    }
                    var color=Color.Lerp(Brick,Clay,.41f+.23f*Sin(k*1.91f)+.24f*Sin(j*1.78f));
                    Prism(arch,new[]{Point(k,0),Point(k+1,0),Point(k+1,1),Point(k,1)},F*1.88f,color);
                }
            }
            var top=Install(arch,"Sirocco window",origin,turn,10,supports[0],Fabric.Rock);
            supports[1].above.Add(top);
            var chain=new Masonry();
            for(int i=-3;i<=3;i++)
            {
                float x=1.21f*i,y=7.7f+.47f*Abs(i);
                var p=new Vector3(x,y,.56f);
                chain.Rib(p,p+U*6,.036f,.043f,Copper);
                Drum(chain,p-U*.144f,.32f,.469f,Brass,1.34f,6);
                Drum(chain,p-U*.557f,.44f,.42f,Turquoise,.986f,6);
                Drum(chain,p-U*1.054f,.032f,.58f,Source,12.1f,6);
            }
            Install(chain,"Rain chimes",origin,turn,2,top,Fabric.Iron);
        }

        // Reuse this sealed ceramic profile around the market, the spring
        // and the record room. Each jar can be cut or smashed separately.
        Mesh vessel;
        void Jar(Vector3 point,float yaw,float scale)
        {
            if(!vessel)
            {
                var pottery=new Masonry();
                float[] heights={0,.11f,.66f,.93f,1.114f,1.28f,1.34f};
                float[] width={.44f,.489f,.812f,.786f,.34f,.286f,.393f};
                for(int i=1;i<width.Length;i++)
                    Drum(pottery,U*((heights[i]+heights[i-1])*.5f),width[i-1],heights[i]-heights[i-1]+.002f,
                        i==3?Turquoise:i==6?Brass:Clay,width[i]/width[i-1],12);
                foreach(int sign in new[]{-1,1})
                {
                    var elbow=R*sign*.498f+U*1.21f;
                    pottery.Rib(R*sign*.137f+U*1.253f,elbow,.048f,.053f,Brick);
                    pottery.Rib(elbow,R*sign*.362f+U*.93f,.054f,.032f,Brick);
                }
                vessel=pottery.Geometry("Water jar");
            }
            var r=Show(parent,vessel.name,vessel,stone);
            r.transform.SetPositionAndRotation(point,Turn(yaw));
            r.transform.localScale=Vector3.one*scale;
            props.Add(r.gameObject,material:Fabric.Glass);
        }
        void Bazaar()
        {
            var at=Site(3);
            var turn=Turn(24);
            var pillars=new Section[2,4];
            for(int j=0;j<2;j++)
            for(int i=0;i<4;i++)
            {
                var pos=at+turn*new Vector3((i-1.5f)*6.23f,0,(j-.5f)*8.37f);
                var pier=new Masonry();
                bool broken=i==3 && j==1;
                if(broken)Drum(pier,U*.57f,1.51f,1.64f,Brick,.81f,9);
                else Column(pier,Vector3.zero,4.87f,1.51f,Clay);
                pillars[j,i]=Install(pier,"Basin arcade",pos,turn,4);
            }
            for(int k=0;k<3;k++)
            {
                var center=at+turn*R*((k-1)*6.23f);
                var arch=new Masonry();
                var origin=U*4.87f;
                Ring(arch,origin,2.62f,.57f,8.91f,Ochre,21,.014f,PI-.028f);
                foreach(int sign in new[]{-1,1})
                {
                    var rim=origin+F*sign*4.46f;
                    Ring(arch,rim,2.45f,.211f,.621f,Turquoise,21,0,PI);
                    Ring(arch,rim,2.69f,.433f,.42f,Bone,21,0,PI);
                }
                var vault=Install(arch,"Market vault",center,turn,5,pillars[0,k]);
                pillars[0,k+1].above.Add(vault);
                pillars[1,k].above.Add(vault);
                if(k<2)pillars[1,k+1].above.Add(vault);
                else continue;
                var post=new Masonry();
                foreach(int sign in new[]{-1,1})
                {
                    var basePoint=R*sign*2.71f+F*9.45f;
                    post.Rib(basePoint-U*.11f,basePoint+U*3.78f,.092f,.068f,Timber,8);
                    post.Rib(basePoint+U*3.37f,new Vector3(sign*2.71f,4.72f,4.21f),.087f,.082f,Timber);
                    Drum(post,basePoint+U*3.91f,.31f,.372f,Brass,.041f,6);
                }
                for(int i=0;i<13;i++)
                {
                    float x=(i-6)*.431f;
                    var tint=i%3==1?Bone:k==0?Brick:Turquoise;
                    Vector3 Cloth(float t)=>new(x,Lerp(4.82f,3.54f,t)-.46f*Sin(t*PI)-.086f*Cos(i*2.82f),
                        Lerp(4.15f,9.58f,t));
                    for(int j=0;j<5;j++)
                    {
                        var a=Cloth(j*.2f);var b=Cloth((j+1)*.2f);
                        var step=R*.231f;
                        Prism(post,new[]{a-step,a+step,b+step,b-step},U*.072f,tint);
                    }
                    var hem=Cloth(1);
                    Prism(post,new[]{hem-R*.228f,hem+R*.228f,hem-U*(.43f+.195f*Sin(i))},F*.069f,tint);
                }
                Install(post,"Caravan awning",center,turn,2,vault,Fabric.Wood);
                for(int j=0;j<6;j++)
                {
                    var p=center+turn*new Vector3(-2.1f+j*.811f,0,6.11f+Cos(j*1.2f));
                    Jar(p,35*j,.74f+.24f*Sin(7*j));
                }
            }
        }
        void Waystones()
        {
            // Faces point along the next leg of the journey. A small line
            // of gilded stones still marks the rim paths after a collapse.
            var marker=new Masonry();
            Drum(marker,U*.064f,1.62f,2.34f,Brick,.718f,7);
            Drum(marker,U*1.31f,1.39f,.42f,Bone,.94f,7);
            Drum(marker,U*1.82f,1.11f,.69f,Turquoise,.903f,7);
            Drum(marker,U*3.18f,.93f,2.15f,Clay,.36f,7);
            Drum(marker,U*4.52f,.37f,.67f,Brass,.017f,7);
            foreach(int s in new[]{-1,1})
                marker.Block(new(0,1.78f,s*.491f),new(.25f,.32f,.169f),Source,.72f);
            var mesh=marker.Geometry("Flood gauge");
            var roots=new System.Collections.Generic.List<Vector3>();
            for(int i=0;i<Trails.Length;i++)
            {
                var line=Trails[i];
                for(int k=1;k<line.Length-1;k+=2)
                {
                    var flow=(line[k+1]-line[k-1]).normalized;
                    var start=line[k]+new Vector2(-flow.y,flow.x)*((i+k)%2==0?6.54f:-6.54f);
                    if(!Clear(start.x,start.y,1.1f))continue;
                    var point=Ground(start);
                    bool omit=false;
                    foreach(var placed in roots)if((placed-point).sqrMagnitude<46*46){omit=true;break;}
                    if(omit)continue;
                    roots.Add(point);
                    var markerObject=Show(parent,mesh.name,mesh,stone);
                    markerObject.transform.SetPositionAndRotation(point,Quaternion.LookRotation(new Vector3(flow.x,0,flow.y)));
                    props.buildings.Register(markerObject.gameObject,3,material:Fabric.Stone);
                }
            }
        }
    }
}
