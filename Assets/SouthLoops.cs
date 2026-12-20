using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class FarSouth
{
    // Trace a different circuit around each building. The pilgrimage
    // stones take the route between the piers, not through their bases.
    static Vector2[][] MakeCircuits()
    {
        Vector2[] Walk(int id,params Vector2[] path)
        {
            var rotation=Quaternion.Euler(0,Facing(id),0);
            for(int i=0;i<path.Length;i++)
            {
                var step=rotation*new Vector3(path[i].x,0,path[i].y);
                path[i]=Landmarks[id]+new Vector2(step.x,step.z);
            }
            return path;
        }
        return new[]{
            Walk(0,new(0f,0f),new(0f,-9.6f),new(-7.7f,-8.9f),new(-8.75f,0f),new(-8.77f,8f),new(-2.7f,9.6f),new(0f,0f)),
            Walk(1,new(0f,0f),new(0f,-3.6f),new(4.17f,-5.3f),new(9.94f,-5.35f),new(9.86f,2.33f),new(6.55f,2.33f),new(3.31f,1.07f),new(0f,0f)),
            Walk(2,new(0f,0f),new(0f,-3f),new(3.5f,-4.14f),new(3.7f,-10.72f),new(0f,-11.77f),new(-3.74f,-10.71f),new(-3.5f,-3.89f),new(0f,0f)),
            Walk(3,new(0f,0f),new(0f,-4f),new(3.53f,-4.66f),new(3.82f,-8f),new(7.9f,-8f),new(11.81f,-5.44f),new(11.81f,2.94f),new(8.63f,5.4f),new(4.2f,5.33f),new(0f,0f)),
            Walk(4,new(0f,0f),new(0f,8.85f),new(9.65f,8.85f),new(10.66f,5.3f),new(10.82f,-3.6f),new(9.41f,-7.8f),new(3.1f,-7.78f),new(0f,-5f),new(0f,0f)),
            Walk(5,new(0f,0f),new(3.82f,-2.1f),new(7.12f,-1.84f),new(9.32f,1f),new(9.07f,5.48f),new(5.77f,7.63f),new(0f,6.8f),new(0f,0f)),
            Walk(6,new(0f,0f),new(0f,-5f),new(2.83f,-6.4f),new(3.01f,-11.18f),new(0f,-13.43f),new(-3.01f,-11.25f),new(-2.75f,-6.4f),new(0f,0f)),
            Walk(7,new(0f,0f),new(5.4f,-1.18f),new(5.75f,-7.98f),new(0f,-8.98f),new(-5.75f,-7.98f),new(-5.41f,-1.18f),new(0f,0f)),
            Walk(8,new(0f,0f),new(2.43f,-6.66f),new(6.41f,-9.14f),new(9.16f,-6.32f),new(10.32f,0f),new(9.35f,6.98f),new(6.43f,9.19f),new(2.21f,7.61f),new(0f,0f))
        };
    }

    sealed partial class Highworks
    {
        void Pilgrimage()
        {
            var path=Circuits[id];
            var local=Quaternion.Inverse(facing);
            var stone=new Masonry();
            int count=0;
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];
                var d=(b-a).normalized;
                float yaw=Atan2(d.x,d.y)*Rad2Deg-Facing(id);
                int steps=Max(1,RoundToInt((b-a).magnitude/.97f));
                for(int j=0;j<steps;j++)
                {
                    int k=count++;
                    if(k%11==7 || k%23==14)continue;
                    var side=Vector2.Perpendicular(d);
                    var p=Vector2.Lerp(a,b,(j+.5f)/steps)+side*(.167f*Sin(k*1.94f));
                    var ground=new Vector3(p.x,Marches.Height(p.x,p.y)-.093f+.009f*Sin(k*2.51f),p.y);
                    var centre=local*(ground-site);
                    float w=1.32f+.33f*Sin(k*2.4f);
                    var c=k%3==1?Smoke:k%3==2?Basalt:Lime;
                    stone.Block(centre,new(w,.225f,.75f+.17f*Sin(k*.92f)),c,.95f,4+k%4,yaw+11*Sin(k));
                    if(k%5==0)
                        stone.Block(centre+Y*.116f,new(.29f,.021f,.29f),Bronze,.83f,4,yaw+45);
                    if(k%3==1 || k%7==2)continue;
                    var toe=p+side*((k%2==1?1:-1)*(.52f*w+.24f));
                    var q=new Vector3(toe.x,Marches.Height(toe.x,toe.y)-.092f,toe.y);
                    if(Abs(q.y-ground.y)>.085f)continue;
                    stone.Block(local*(q-site),new(.385f,.21f,.46f+.213f*Sin(k*1.83f)),Basalt,.82f,5,yaw-24*Sin(k));
                }
            }
            Set(stone,parts.Length-1,default,5);
        }
    }
}
