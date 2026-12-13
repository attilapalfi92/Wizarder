using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Masonry
{
    // A tapered rib between arbitrary points, also used for tracery and branches.
    void Rib(Vector3 a,Vector3 b,float r,float tip,Color c,int sides=5)
    {
        Vector3 axis=(b-a).normalized;
        Vector3 x=Vector3.Cross(axis,Abs(axis.z)<.95f ? Vector3.forward:Vector3.up).normalized;
        Vector3 y=Vector3.Cross(x,axis);
        Vector3 Offset(float t) => x*Cos(t)+y*Sin(t);
        for(int i=0;i<sides;i++)
        {
            var u=Offset(2*PI*i/sides);
            var v=Offset(2*PI*(i+1)/sides);
            Polygon(new[]{a+r*u,a+r*v,b+tip*v,b+tip*u},(a+b)*.5f,c,c.r<.1f?-5:-2);
        }
    }

    void Cloister(Quaternion rotation)
    {
        Vector3 P(float x,float y,float z=10.4f)=>rotation*new Vector3(x,y,z);
        void Box(float x,float y,float z,float w,float h,float d,Color c,float taper=1)
            => Block(P(x,y,z),new(w,h,d),c,taper,4,rotation.eulerAngles.y);
        void Spire(float x,float y,float z,float w,float h)
        {
            Block(P(x,y,z),new(w,h,w),rock,.015f,8);
            Rib(P(x,y+h*.5f-.15f,z),P(x,y+h*.5f+.65f,z),.066f,.009f,iron);
            Rib(P(x-.15f,y+h*.5f+.28f,z),P(x+.15f,y+h*.5f+.28f,z),.025f,.025f,iron);
            for(int i=1;i<5;i++)
            {
                float r=w*(1-i*.18f);
                Block(P(x,y-h*.5f+h*i*.18f,z),new(r*1.22f,.105f,r*1.22f),rock,.8f,8);
            }
        }
        void Ring(float x,float y,float z,float r,float width,int steps)
        {
            Vector3 Point(float a)=>P(x+r*Cos(a),y+r*Sin(a),z);
            for(int i=0;i<steps;i++)
                Rib(Point(2*PI*i/steps),Point(2*PI*(i+1)/steps),width,width,rock,4);
        }
        void Lancet(float x,float y,float z,float half,float width,Color c)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 At(float a)=>P(x+side*half*(2*Cos(a)-1),y+2*half*Sin(a),z);
                for(int i=0;i<9;i++)
                    Rib(At(i*PI/27),At((i+1)*PI/27),width,width,c,6);
            }
        }
        for(int i=-2;i<=2;i++)
        {
            float x=i*5;
            float top=i==0 ? 4.35f:6.3f;
            Box(x,top*.5f,10.4f,.91f,top,1.42f,rock);
            for(int side=-1;side<=1;side+=2)
            {
                float u=x+.48f*side;
                Block(P(u,1.9f,9.95f),new(.29f,3.8f,.29f),rock,1,8);
                Block(P(u,1.9f,10.55f),new(.29f,3.8f,.29f),rock,1,8);
                Box(u,3.58f,10.28f,.52f,.22f,1.17f,rock,.82f);
            }
            foreach(float y in new[]{.32f,.76f,3.47f,3.74f,top})
                Box(x,y,10.38f,1.34f,.18f,1.82f,rock);
            Box(x,1.58f,9.35f,.74f,3.16f,1.2f,rock,.7f);
            Spire(x,3.79f,9.35f,.51f,1.25f);
            Spire(x,top+1.36f,10.4f,1.02f,2.7f);
            if(i==2) continue;
            x+=2.5f;
            Lancet(x,3.54f,10.38f,2.18f,.33f,rock);
            Lancet(x,3.54f,10.01f,2.06f,.13f,rock*1.36f);
            Lancet(x,3.54f,10.16f,1.85f,.11f,rock);
            Lancet(x,3.54f,10.43f,1.65f,.068f,iron);
            Ring(x,5.35f,10.23f,.67f,.083f,20);
            Block(P(x,1.69f,10.28f),new(.16f,3.38f,.16f),rock,1,8);
            Block(P(x,3.28f,10.28f),new(.29f,.17f,.29f),rock,.9f,8);
            for(int j=0;j<6;j++)
                Ring(x+.405f*Cos(j*PI/3),5.35f+.405f*Sin(j*PI/3),10.23f,.212f,.038f,10);
            foreach(int side in new[]{-1,1})
            {
                Lancet(x+side*.89f,3.31f,10.28f,.89f,.079f,rock);
                Rib(P(x+side*1.82f,3.53f,10.3f),P(x+side*.58f,5.49f,10.3f),.115f,.045f,rock);
            }
            Spire(x,7.83f,10.35f,.48f,1.1f);
            if(Abs(x)<3) continue;
            Box(x,3.3f,11.39f,5,6.6f,1,rock);
            for(int j=-2;j<=2;j++)
            {
                var p=P(x+j*.59f,2.06f,10.82f);
                Block(p,new(.37f,2.95f,.06f),j%2==0?fire*.26f:iron,1,4,rotation.eulerAngles.y);
                Block(p+Vector3.up*1.94f,new(.37f,.93f,.06f),j%2==0?fire*.26f:iron,.01f,4,rotation.eulerAngles.y);
                Box(x+j*.59f,2.1f,10.74f,.044f,3.52f,.07f,iron);
            }
            for(int j=1;j<9;j++) Box(x,j*.47f,10.73f,3.38f,.04f,.075f,iron);
        }
    }

    void Branch(Vector3 root,Vector3 trunk,float radius,int count)
    {
        var end=root+trunk;
        Vector3 knot=root+trunk*.46f+Vector3.Cross(trunk,Vector3.forward)*(.096f*Sin(root.y*17));
        Rib(root,knot+trunk*.014f,radius,radius*.81f,iron);
        Rib(knot,end,radius*.81f,radius*.66f,iron);
        if(count==0) return;
        Vector3 bend=Random.insideUnitSphere;
        Branch(end,(trunk+bend*trunk.magnitude*.53f).normalized*trunk.magnitude*.79f,radius*.71f,count-1);
        Vector3 fork=new Vector3(Random.value<.5f?-1:1,Random.Range(-.45f,.85f),Random.Range(-.6f,.6f));
        Branch(end,(trunk.normalized+fork*1.7f).normalized*trunk.magnitude*.7f,radius*.58f,count-1);
    }

    void Details()
    {
        Random.InitState(118);
        for(int i=0;i<4;i++)
        {
            Quaternion r=Quaternion.Euler(0,i*90,0);
            foreach(int side in new[]{-1,1})
            {
                Vector3 root=r*new Vector3(6.7f*side,0,7.55f);
                Branch(root,r*new Vector3(-side*.32f,2.35f,.1f),.26f,8);
                Branch(root+Vector3.up*1.23f,r*new Vector3(-side*.85f,.82f,.02f),.11f,6);
            }
            for(int j=0;j<56;j++)
            {
                float scale=Random.Range(.055f,.35f);
                Block(r*new Vector3(Random.Range(-7.5f,7.5f),.015f,Random.Range(6.4f,7.5f)),
                      new(scale,scale*.7f,scale*.82f),rock*.76f,.42f,5,Random.Range(0,180));
            }
        }
        foreach(var source in Lamps)
        {
            Vector3 root=new(source.x,0,source.z);
            for(int i=0;i<38;i++)
            {
                var pos=Random.insideUnitCircle*1.23f;
                float w=Random.Range(.024f,.139f);
                Block(root+new Vector3(pos.x,.005f,pos.y),new(w,w*.46f,w*.73f),rock*.83f,.57f,5,Random.value*180);
            }
            int first=vertices.Count;
            for(int k=0;k<8;k++)
            {
                float a=k*PI/4;
                Vector3 dir=new(Cos(a),0,Sin(a));
                Vector3 At(float y,float offset)=>root+Vector3.up*y+dir*offset;
                Rib(At(3.25f,.31f),At(3.72f,.064f),.029f,.012f,iron);
                Rib(At(2.16f,.061f),At(2.53f,.31f),.026f,.018f,iron);
                Rib(At(2.53f,.31f),At(2.81f,.235f),.018f,.026f,iron);
                Rib(At(2.52f,.31f),At(2.66f,.33f),.042f,.002f,iron);
                Rib(At(.31f,.22f),At(1.19f,.075f),.055f,.022f,iron);
            }
            foreach(float y in new[]{2.81f,3.19f,3.25f})
                Block(root+Vector3.up*y,new(.55f,.033f,.55f),iron,1,8);
            for(int j=first;j<vertices.Count;j++)
            {
                var d=vertices[j]-root;
                vertices[j]=root+new Vector3(.68f*d.x,d.y,.68f*d.z);
            }
        }
    }
}
