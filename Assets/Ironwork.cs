using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Masonry
{
    static readonly Color bronze=new(.087f,.066f,.041f);
    void Railing(Quaternion rot,bool gate,int half=0,int panel=-1)
    {
        Vector3 P(float x,float y,float z=8)=>rot*new Vector3(x,y,z);
        void Rail(float x,float y,float w,float h,float d,Color c,float taper=1)
            =>Block(P(x,y),new(w,h,d),c,taper,4,rot.eulerAngles.y);
        foreach(int sign in new[]{-1,1})
        {
            if(half!=0 && sign!=half)continue;
            float start=gate?1.8f:0;
            int bays=gate?3:4;
            float width=(8-start)/bays;
            float span=8-start;
            if(panel>=0)span=width;
            float mid=sign*(start+Max(0,panel)*width+span*.5f);
            Rail(mid,.31f,span,.62f,.59f,rock);
            Rail(mid,.09f,span,.18f,.78f,rock);
            Rail(mid,.6f,span,.09f,.74f,rock);
            Rail(mid,.7f,span,.12f,.68f,rock,.99f);
            foreach(float y in new[]{.81f,1.01f,1.65f,1.85f})
                Rail(mid,y,span,.035f,.087f,iron);
            for(int bay=0;bay<bays;bay++)
            {
                if(panel>=0 && panel!=bay)continue;
                float x0=start+bay*width;
                float step=width/10;
                for(int j=0;j<10;j++)
                {
                    float x=sign*(x0+j*step);
                    float h=1.94f+.24f*Pow(Cos(j*PI/10),2);
                    Rail(x,(.74f+h)*.5f,.026f,h-.74f,.034f,iron);
                    Rail(x,h,.067f,.054f,.067f,bronze);
                    Rail(x,h+.098f,.082f,.16f,.041f,iron,.03f);
                    if(j%2==0)
                    {
                        // Forged opposing scrolls between the uprights.
                        foreach(int dir in new[]{-1,1})
                        {
                            Vector3 Point(float t)
                            {
                                float a=t*PI*1.67f;
                                return P(x+sign*step*(1+Cos(a)*(1-t*.54f)),
                                    1.33f+dir*(.26f*Sin(a)*(1-t*.57f)),7.99f);
                            }
                            for(int k=0;k<12;k++) Rib(Point(k/12f),Point((k+1)/12f),.014f,.014f,iron,4);
                        }
                    }
                    Vector3 Ring(float a)=>P(x+sign*step*.5f+Cos(a)*.084f,1.75f+Sin(a)*.085f);
                    for(int k=0;k<10;k++) Rib(Ring(k*PI/5),Ring((k+1)*PI/5),.011f,.011f,bronze,4);
                }
                if(x0==0 && sign<0) continue;
                float post=x0*sign;
                Rail(post,1.14f,.112f,2.24f,.13f,iron);
                foreach(float y in new[]{.84f,1.78f,2.16f,2.24f}) Rail(post,y,.163f,.054f,.17f,bronze);
                Block(P(post,2.38f),new(.15f,.25f,.15f),iron,.025f,8);
            }
        }
    }

    void Gaslight(Material mat,Breakables props,int index)
    {
        // Turned cast iron, fluted shaft and six individual leaded panes.
        void Turn(float y0,float y1,float r0,float r1,Color c)
            =>Block(Vector3.up*((y0+y1)*.5f),new(r0*2,y1-y0,r0*2),c,r1/r0,16);
        Turn(0,.08f,.247f,.242f,rock);
        Turn(.08f,.15f,.216f,.178f,iron);
        Turn(.15f,.58f,.158f,.126f,iron);
        Turn(.58f,.83f,.13f,.062f,iron);
        Turn(.83f,2.49f,.065f,.043f,iron);
        foreach(float y in new[]{.14f,.21f,.55f,.61f,.81f,.89f,2.27f,2.41f,2.49f})
        {
            float r=y<.6f?.174f:y<.8f?.145f:.087f;
            Turn(y,y+.028f,r,r*.94f,bronze);
            Turn(y+.028f,y+.051f,r*.94f,r*.76f,iron);
        }
        Turn(2.51f,2.64f,.052f,.141f,bronze);
        Turn(2.64f,2.7f,.141f,.103f,iron);
        Turn(2.7f,2.75f,.14f,.176f,bronze);
        Turn(3.23f,3.27f,.24f,.256f,bronze);
        Turn(3.27f,3.32f,.27f,.208f,iron);
        Turn(3.32f,3.45f,.208f,.091f,iron);
        Turn(3.45f,3.53f,.091f,.037f,bronze);
        Turn(3.53f,3.59f,.052f,.056f,iron);
        Turn(3.59f,3.77f,.056f,.003f,bronze);
        for(int k=0;k<6;k++)
        {
            Vector3 Dir(int j)=>Quaternion.Euler(0,j*60+30,0)*Vector3.forward;
            Vector3 A(float y,float r)=>Vector3.up*y+Dir(k)*r;
            Vector3 B(float y,float r)=>Vector3.up*y+Dir(k+1)*r;
            Polygon(new[]{A(2.75f,.16f),B(2.75f,.16f),B(3.24f,.235f),A(3.24f,.235f)},Vector3.up*3,iron,-8);
            Rib(A(2.735f,.16f),A(3.28f,.241f),.014f,.017f,iron);
            Rib(A(3.28f,.245f),A(3.48f,.069f),.014f,.008f,bronze);
            Rib(A(.19f,.155f),A(.55f,.125f),.017f,.012f,bronze);
            Rib(A(.92f,.064f),A(2.29f,.045f),.009f,.005f,bronze);
            var prev=A(2.22f,.04f);
            for(int j=1;j<=18;j++)
            {
                float t=j/18f;
                var next=A(2.22f+.44f*t+.09f*Sin(t*PI*2),.06f+.136f*Sin(t*PI));
                Rib(prev,next,.012f,.012f,iron);
                prev=next;
            }
            foreach(float y in new[]{2.825f,3.155f,3.19f})
            {
                float r=.166f+(y-2.75f)*.157f;
                Rib(A(y,r),B(y,r),.006f,.006f,bronze);
            }
        }
        var go=Build("Gaslight",mat);
        go.transform.position=(Vector3)Lamps[index]-Vector3.up*3;
        props.Add(go,null,index);
    }
}
