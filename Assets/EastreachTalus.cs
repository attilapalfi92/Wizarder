using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Eastreach
{
    // Blocks shed from the sandstone rim collect on the apron of the
    // talus. Retain a separate seam and footing per boulder, but submit
    // each group as one render mesh and one collision mesh.
    sealed class Talus
    {
        readonly Seed stone=new(251817),site=new(71924);
        readonly List<Vector3> points=new();
        readonly List<Color> colours=new();
        readonly List<int> indices=new();
        readonly List<Structures.Seam> seams=new();
        readonly Vector3[] outline=new Vector3[11];
        static readonly float[] course={0,.052f,.287f,.427f,.504f,.793f,.967f};
        static readonly float[] width={1.164f,1.05f,.992f,.827f,.879f,.707f,.507f};
        const int Sides=11;

        void Vertex(Vector3 p,float value)
        {
            points.Add(p);colours.Add(new(value,1,0,0));
        }
        void Face(int a,int b,int c)
        {
            indices.Add(a);indices.Add(b);indices.Add(c);
        }
        void Block(Vector2 position,Vector2 up,float radius,float height)
        {
            if(!Clear(position.x,position.y,radius*1.54f))return;
            var at=Ground(position);
            float turn=stone.Range(-.48f,.48f);
            var back=Quaternion.Euler(0,turn*Rad2Deg,0)*new Vector3(up.x,0,up.y);
            var along=Vector3.Cross(Vector3.up,back);
            float slim=stone.Range(.58f,.89f);
            float phase=stone.Angle,foot=at.y-radius*.49f;
            for(int i=0;i<Sides;i++)
            {
                float a=(i+stone.Range(-.173f,.173f))*2*PI/Sides+phase;
                var direction=along*Cos(a)+back*(slim*Sin(a));
                outline[i]=direction*radius*stone.Range(.82f,1.092f);
                var p=at+outline[i]*width[0];
                foot=Min(foot,Marches.Height(p.x,p.z)-.162f);
            }
            if(foot<at.y-radius*1.65f)return;
            float offset=stone.Range(-.337f,.263f);
            float pitch=stone.Range(-.153f,.137f);
            float tint=stone.Range(.579f,.948f);
            int start=points.Count,first=indices.Count;
            for(int j=0;j<course.Length;j++)
            {
                float t=course[j];
                int row=points.Count;
                for(int i=0;i<Sides;i++)
                {
                    var rim=outline[i];
                    float joint=Max(0,Sin(i*1.746f+phase+t*.6f));
                    joint=joint*joint*joint;
                    float wear=.071f*Sin(4.27f*i+5.94f*t+phase)+.046f*Sin(i*3.29f+t*9);
                    var lip=rim*(j==0?width[0]:width[j]-.183f*joint+wear);
                    float slope=Vector3.Dot(rim,along)*pitch+Vector3.Dot(rim,back)*.274f;
                    var shift=(along*offset+back*.258f)*(t*radius);
                    var p=at+shift+lip;
                    p.y=j==0?foot:at.y+t*height+slope+.042f*height*Sin(i*3.687f+phase+1.72f*t);
                    Vertex(p,tint*(.64f+.489f*t+wear-.16f*joint));
                    if(j==0)continue;
                    int a=row+i,b=row+(i+1)%Sides;
                    Face(a-Sides,a,b);Face(a-Sides,b,b-Sides);
                }
            }
            int top=points.Count;
            Vertex(at+(along*offset+back*.258f)*radius+Vector3.up*height,tint*1.09f);
            Vertex(new(at.x,foot,at.z),.35f);
            for(int i=0;i<Sides;i++)
            {
                int next=(i+1)%Sides;
                Face(top-Sides+i,top,top-Sides+next);
                Face(start+i,start+next,top+1);
            }
            seams.Add(new(points,start,first,indices.Count));
        }

        void Fan(Vector2 start,Vector2 toward)
        {
            var cross=new Vector2(-toward.y,toward.x);
            float radius=site.Range(2.18f,5.24f);
            Vector2 centre=default;
            float best=.36f;
            // Stop where the cliff steepens above the outer road verge.
            // Reject both flat sand and unsupported pieces high on a wall.
            for(float d=8;d<=41;d+=1.35f)
            {
                var p=start+toward*d;
                if(!Clear(p.x,p.y,radius*1.54f))continue;
                float fall=Ground(p+toward*2).y-Ground(p-toward*2).y;
                float score=1-Abs(fall*.25f-.79f);
                if(score<=best)continue;
                centre=p;best=score;
            }
            if(centre==default)return;
            Block(centre,toward,radius,site.Range(1.1f,2.96f)*radius);
            for(int i=0;i<7;i++)
            {
                float size=radius*site.Range(.178f,.677f);
                var offset=cross*site.Range(-1.55f,1.55f)-toward*site.Range(.11f,1.47f);
                Block(centre+offset*radius,toward,size,size*site.Range(.69f,1.54f));
            }
        }
        void Finish(Transform parent,Breakables props,Material surface)
        {
            if(seams.Count==0)return;
            var mesh=new Mesh{name="Jade talus"};
            mesh.SetVertices(points);mesh.SetColors(colours);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            var bed=Show(parent,"Bedrock",mesh,surface);
            props.buildings.RegisterBed(bed.gameObject,new(seams));
            points.Clear();colours.Clear();indices.Clear();seams.Clear();
        }
        internal void Place(Breakables props,Transform parent)
        {
            var template=props.buildings.Find("Bedrock");
            if(template==null)return;
            var surface=template.obj.GetComponent<MeshRenderer>().sharedMaterial;
            var road=Trails[1];
            for(int i=10;i<13;i++)
            {
                var outward=(road[i+1]-road[i]).normalized;
                outward=new(-outward.y,outward.x);
                for(int j=0;j<6;j++)
                {
                    if(site.Value<.24f)continue;
                    Fan(Vector2.Lerp(road[i],road[i+1],(j+site.Value)/6),outward);
                }
                Finish(parent,props,surface);
            }
            for(int i=0;i<14;i++)
            {
                if(site.Value<.19f)continue;
                Fan(new(774+(i+site.Value)*9.34f,-265),Vector2.up);
                if(i==6)Finish(parent,props,surface);
            }
            Finish(parent,props,surface);
        }
    }
}
