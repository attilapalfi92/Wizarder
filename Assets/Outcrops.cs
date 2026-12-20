using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

internal sealed partial class Marches
{
    // Split along a bedding plane, then chip the edges independently. The
    // large slabs share a collider per tile. Gravel has per-stone hit volumes.
    sealed partial class RockFace
    {
        readonly Batch rock=new(),grit=new();
        readonly System.Collections.Generic.List<Breakables.Pebble> pebbles=new();
        readonly System.Collections.Generic.List<Structures.Seam> deposits=new();
        readonly Vector3[] rim=new Vector3[10],course=new Vector3[27];
        float highest;
        internal void Deposit(float x,float z,float radius,float height,float yaw,bool sand,bool gravel=false)
        {
            if(x-radius<CoreWest || x+radius>CoreEast || z-radius<CoreSouth || z+radius>North)return;
            float clearance=gravel?1.42f:3.7f+radius*1.43f;
            if(Reserved(x,z,radius*1.26f,false) || PlantingRoad(x,z)<clearance)return;
            if(Abs(x+250)<14+radius && Abs(z+126)<20+radius || Abs(x-234)<11+radius && Abs(z+130)<12+radius ||
                Abs(x-236)<13+radius && Abs(z+397)<16+radius || Abs(x+244)<14+radius && Abs(z+394)<16+radius)return;
            float y=Height(x,z);
            if((InVerge(x,z)?OriginalVerge(Relief.forestFloor,x,z):y)<Waterline-.09f)return;
            bool omitted=Rookery.Reserve(x,z,radius*1.26f) || y<Waterline-.09f || RoadDistance(x,z)<clearance;
            Carve(x,y,z,radius,height,yaw,sand,gravel,omitted);
        }

        void Carve(float x,float y,float z,float radius,float height,float yaw,bool sand,bool gravel,bool omitted=false)
        {
            var at=new Vector3(x,y,z);
            float damp=Max(Fen(x,z),Blend(94,158,x)*Blend(-472,-346,z));
            float winter=Min(Blend(-330,-417,z),Blend(27,53,y+.44f*height));
            float width=radius*Range(.56f,.88f);
            float rake=sand?Range(-.28f,.28f):Range(-.63f,.63f);
            int n=gravel?5:Range(6,10);
            var mesh=gravel?grit:rock;
            int start=mesh.v.Count,first=mesh.tris.Count;
            if(mesh.v.Count>64000)return;
            var offset=new Vector3(Cos(yaw),0,Sin(yaw));
            var across=Vector3.Cross(offset,Vector3.up);
            var tilt=offset*rake*radius;
            float baseDepth=Max(radius*.76f,.34f*height);
            for(int j=0;j<n;j++)
            {
                float a=(j+Range(-.24f,.24f))*2*PI/n;
                rim[j]=(offset*(radius*Cos(a))+across*(width*Sin(a)))*Range(.83f,1.13f);
            }
            float light=Range(.76f,1.15f);
            float reach=sand?.57f+.16f*Sin(x):Range(.148f,.57f);
            // Consume a candidate's own contour samples before culling.
            // Distant beds still use exactly the same seeded sequence.
            if(omitted)return;
            // Only broad, exposed blocks need fractured corners. Sharing the
            // vertices between courses leaves room for extra contour samples
            // without changing the size of the tile or its collision source.
            float span=Max(radius,height);
            int faces=gravel?1:span>2.6f?3:span>1.24f?2:1;
            int count=n*faces;
            int cuts=gravel?1:faces==3?9:faces==2?6:4;
            float phase=x*.716f+z*.214f;
            for(int j=0;j<count;j++)
            {
                int a=j/faces;
                float f=j%faces==0?0:j%faces/(float)faces+.092f*Sin(j*2.74f+phase);
                course[j]=Vector3.Lerp(rim[a],rim[(a+1)%n],f);
            }
            void Add(Vector3 p,float exposure,float t)
            {
                mesh.v.Add(p);
                float frost=winter*Blend(24,51,p.y+9);
                mesh.c.Add(new(light*exposure,sand?1:0,damp*(1-.77f*frost)*(1-.52f*t),frost));
            }
            void Triangle(int a,int b,int c)
            {
                mesh.tris.Add(a);mesh.tris.Add(b);mesh.tris.Add(c);
            }
            for(int k=0;k<=cuts;k++)
            {
                int row=mesh.v.Count;
                float t=gravel?k:(k-1f)/(cuts-1);
                for(int j=0;j<count;j++)
                {
                    var side=course[j];
                    if(k==0)
                    {
                        var foot=at+side*(sand?1.13f:1.28f);
                        foot.y-=baseDepth;
                        if(!gravel)foot.y=Min(foot.y,Height(foot.x,foot.z)-.29f);
                        Add(foot,.43f,0);
                        continue;
                    }
                    float angle=j*(2*PI/count);
                    float vein=Sin(angle*4+phase+1.27f*t);
                    float split=Sin(j*4.61f+k*2.48f+z);
                    float ridge=Cos(angle*3.1f+2*phase-4.73f*t);
                    float chip=Sin(k*4.26f+angle*6.13f+x);
                    float joint=Pow(Max(0,vein),6);
                    float shelf=Sin(t*12.8f+phase+.65f*ridge+.24f*split);
                    float taper=Lerp(1.14f,reach,sand?t*t:t);
                    float recess=sand?.097f*(1-shelf):.205f*joint;
                    float wear=(.056f*chip+.069f*split+.093f*ridge-.031f*shelf-recess)*(1-.56f*t);
                    var radiusAt=side*Max(.115f,taper+wear);
                    float variation=(.29f*split+.12f*chip)*(sand?.4f:1);
                    float bed=Vector3.Dot(offset,side)*rake*(sand?.23f:.42f);
                    var centre=at+tilt*t+across*(.112f*radius*Sin(t*4.18f+phase)*Sin(t*PI));
                    var p=centre+radiusAt+Vector3.up*(height*(t+variation/cuts)+bed);
                    float exposure=Lerp(.69f,1.098f,t)+.067f*ridge+.072f*chip-.174f*joint;
                    Add(p,exposure,t);
                    int a=row+j,b=row+(j+1)%count;
                    if((k+j)%2==0)
                    {
                        Triangle(a-count,a,b);Triangle(a-count,b,b-count);
                    }
                    else
                    {
                        Triangle(a-count,a,b-count);Triangle(a,b,b-count);
                    }
                }
            }
            int top=mesh.v.Count;
            var cap=at+tilt+(offset*Cos(phase)+across*Sin(phase))*(radius*reach*.19f);
            Add(cap+Vector3.up*(height*(1.021f+.044f*Sin(x))),1.11f,1);
            for(int j=0;j<count;j++)Triangle(top-count+j,top,top-count+(j+1)%count);
            // A buried foot can become an exposed underside during a
            // crater or a fracture. Close it with the existing rim so
            // collision, clipping and visible rock all have the same sole.
            if(!gravel)
            {
                int bottom=mesh.v.Count;
                Add(at-Vector3.up*baseDepth,.39f,0);
                for(int j=0;j<count;j++)Triangle(start+j,start+(j+1)%count,bottom);
            }
            highest=Max(highest,height);
            if(gravel)pebbles.Add(new(at,radius,height,grit.tris.Count));
            else deposits.Add(new(mesh.v,start,first,mesh.tris.Count));
        }

        internal void Finish(Transform root,Material material,Breakables world=null)
        {
            if(rock.v.Count>0)
            {
                var ledge=rock.Build("Bedrock",material,highest>5?15:14);
                ledge.transform.SetParent(root,false);
                var surface=ledge.GetComponent<MeshRenderer>();
                surface.shadowCastingMode=ShadowCastingMode.On;
                world?.buildings.RegisterBed(ledge,deposits);
                if(world!=null)IndexBedrock(surface,highest);
            }
            if(grit.v.Count>0)
            {
                var chips=grit.Build("Scree",material,9);
                chips.transform.SetParent(root,false);
                world?.Gravel(chips.GetComponent<MeshFilter>().sharedMesh,pebbles,grit.tris);
            }
        }
    }

    static Material OutcropFinish()
    {
        var stonework=new Material(Resources.Load<Shader>("Outcrop"));
        stonework.SetTexture("_Sandstone",Resources.Load<Texture2D>("Library/mossy_sandstone"));
        stonework.SetTexture("_Lichen",Resources.Load<Texture2D>("Library/lichen_rock"));
        return stonework;
    }
    void Outcrops(Material stonework)
    {
        var saved=state;
        InitState(48119);
        var root=new GameObject("Faults and scree").transform;
        for(int u=(int)CoreWest;u<CoreEast;u+=TileSize)
        for(int v=(int)CoreSouth;v<North;v+=TileSize)
        {
            bool core=u>=-144 && u<144 && v>=-392;
            if(core)continue;
            bool high=v<-392;
            bool sand=v<=-248 && v>=-440 && u<-96;
            bool wood=v>=-248;
            var bed=new RockFace();
            for(int k=0;k<(high?9:wood?3:5);k++)
            {
                float x=u+value*TileSize,z=v+value*TileSize;
                float road=PlantingRoad(x,z);
                if(road<2.17f)continue;
                float height=Height(x,z);
                float slope=Abs(Height(x,z-1)-height)+Abs(Height(x+1,z)-height);
                float density=PerlinNoise(.041f*x,.05f*z);
                bool bluff=high && slope>.76f || sand && x<-261 && density>.5f;
                float r=Range(.52f,1.92f)*(bluff?2.72f:1);
                float size=bluff?Range(.79f,1.62f):Range(.23f,1.03f);
                if(wood){r*=.71f;size*=.75f;}
                float yaw=Range(.33f,.93f)+.38f*Sin(x*.057f);
                for(int j=0;j<(bluff?4:2);j++)
                {
                    float a=x+Sin(j*2.2f)*j*.77f*r,b=z+Cos(j*2.2f)*j*.76f*r;
                    float flake=r*(1-.18f*j);
                    bed.Deposit(a,b,flake,flake*size*Range(.6f,1.12f),yaw+Range(-.19f,.19f),sand);
                }
                for(int j=0;j<(wood?7:17);j++)
                {
                    float a=x+Range(-3.68f,3.68f)*r,b=z+Range(-3.68f,3.68f)*r;
                    float w=Range(.059f,.27f);
                    bed.Deposit(a,b,w,w*Range(.4f,.94f),yaw+Range(-.74f,.44f),sand,true);
                }
            }
            bed.Finish(root,stonework,props);
        }
        // Exposed shoulders above the deer track and the south face, plus
        // the red sandstone palisade beyond the buried procession.
        foreach(var site in new Vector4[]{
            new(251,-388,6.3f,8.6f),new(205,-413,5.2f,7.3f),new(145,-486,6.8f,10.3f),
            new(139,-506,4.3f,6.8f),new(91,-501,4.2f,7.5f),new(123,-542,6.6f,11.7f),
            new(29,-609,6.6f,12.4f),new(-47,-598,6.2f,14.7f),new(-55,-663,7.4f,9.5f),
            new(-296,-293,10.4f,20.2f),new(-271,-341,7.6f,14.5f),new(-304,-355,13.7f,31.6f),
            new(-287,-407,11.6f,23.2f),new(-252,-424,9.3f,16.3f),new(-184,-390,6.3f,8.7f)
        })
        {
            var cliff=new RockFace();
            bool red=site.x<-140;
            for(int j=-5;j<=5;j++)
            {
                float scale=1-.112f*Abs(j);
                float x=site.x+site.z*j*(red?.32f:.64f)+Range(-1f,1f);
                float z=site.y+site.z*j*(red?.75f:.19f)+Range(-1.5f,1.5f);
                float r=site.z*Range(.6f,1f)*scale;
                float height=site.w*Range(.65f,red?1.16f:1.04f)*scale;
                float yaw=Range(.57f,1.77f);
                cliff.Deposit(x,z,r,height,yaw,red);
                for(int k=0;k<4;k++)
                {
                    float a=k*2.4f+site.x+j*1.13f;
                    float width=r*(.34f+.16f*Cos(a));
                    cliff.Deposit(x+Cos(a)*r*.96f,z+Sin(a)*r*.96f,width,
                        height*(.32f+.14f*Sin(a)),yaw+.34f*Cos(a),red);
                }
            }
            cliff.Finish(root,stonework,props);
        }
        state=saved;
    }
}
