using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal sealed partial class HighPass
{
    internal const string Boards="Larch flooring",Settle="Woodkeeper’s bench";
    void Decking()
    {
        // The astrolabe's luminous circle is 54 mm above the snow.
        // This lower rose belongs to the timber. Each strip takes its
        // inlays and ironwork with it when it breaks away.
        for(int i=0;i<8;i++)
        {
            var m=new Masonry();
            float z=i-3.5f;
            m.Block(-Y*.095f,new(8.31f,.191f,1),Pine(1,.79f,.43f));
            for(int j=-1;j<=1;j++)
            {
                var p=Z*(j/3f);
                m.Block(p-Y*.024f,new(8.38f,.094f,.329f),Pine(i*3+j,.79f,1.22f),.984f);
                foreach(int side in Both)
                {
                    m.Block(p+X*(3.762f*side)+Y*.024f,new(.061f,.012f,.061f),Iron,.79f,6);
                    m.Block(p+X*(3.02f*side)+Y*.023f,new(.051f,.012f,.327f),Pale);
                    m.Block(p+X*(3.153f*side)+Y*.023f,new(.137f,.011f,.327f),Green);
                }
            }
            // Clip each segment to this strip before making the solid.
            void Inlay(Vector3 a,Vector3 b,float width,Color colour,float taper=1)
            {
                float lo=z-.5f,hi=z+.5f;
                // The two lateral rays run exactly along a joint. Snap
                // their tiny rotation error so only the north board owns them.
                if(Abs(a.z)<.00001f)a.z=0;
                if(Abs(b.z)<.00001f)b.z=0;
                if(Max(a.z,b.z)<lo || Min(a.z,b.z)>=hi)return;
                float start=0,end=1;
                if(Abs(a.z-b.z)>.0001f)
                {
                    start=InverseLerp(a.z,b.z,a.z<b.z?lo:hi);
                    end=InverseLerp(a.z,b.z,a.z<b.z?hi:lo);
                }
                if((end-start)*(b-a).magnitude<.01f)return;
                var move=Y*(colour==Green?.026f:.029f)-Z*z;
                var cross=Vector3.Cross(Y,b-a);
                float w=Lerp(1,taper,start);
                m.Board(move+Vector3.Lerp(a,b,start),move+Vector3.Lerp(a,b,end),cross,
                    width*w,.011f,colour,Lerp(1,taper,end)/w);
            }
            if(Abs(z)<3)
            {
                for(int j=0;j<64;j++)
                {
                    var a=Turn(j*5.625f)*Z;
                    var b=Turn((j+1)*5.625f)*Z;
                    Inlay(a*1.245f,b*1.245f,.043f,Gold);
                    Inlay(a*1.43f,b*1.43f,.171f,Green);
                    if(j%2==0)Inlay(a*1.534f,a*1.71f,.068f,Pale,.26f);
                    if(j%4!=0)continue;
                    float reach=j%16==0?2.86f:j%8==0?2.41f:2.01f;
                    var start=a*1.775f;
                    var point=a*reach;
                    Inlay(start,point,j%8==0?.32f:.179f,j%8==0?Gold:Pale,.034f);
                    if(j%8!=0)continue;
                    foreach(int d in Both)
                        Inlay(Turn(d*9.75f)*a*1.82f,point,.092f,Green,.186f);
                }
            }
            Place(m,Boards,Z*z,2,Fabric.Wood);
        }
        // A low seat above split billets under the eastern shutter.
        var bench=new Masonry();
        foreach(int k in Both)
        {
            bench.Block(Z*(k*.813f)+Y*.243f,new(.48f,.554f,.17f),Pine(k+2),.84f);
            bench.Block(X*(k*.142f)+Y*.534f,new(.274f,.098f,2.38f),Pine(k+7,.61f,1.31f));
            bench.Block(Z*(k*1.078f)+Y*.531f,new(.568f,.112f,.083f),Iron);
        }
        bench.Block(Y*.127f,new(.409f,.089f,1.69f),Pine(1,.61f));
        for(int j=0;j<13;j++)
        {
            var p=Y*(j<7?.249f:.39f)+Z*((j<7?j-3:j-9.5f)*.194f);
            bench.Board(p-X*(.236f+.093f*Sin(j*1.936f)),p+X*.172f,Y,.14f,.16f,Pine(j,.79f,1.51f),.837f);
        }
        Place(bench,Settle,new(3.66f,0,-1.91f),2,Fabric.Wood);
    }
}
