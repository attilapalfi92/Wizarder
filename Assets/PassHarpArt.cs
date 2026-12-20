using UnityEngine;
using static UnityEngine.Mathf;

// Forge once for the whole ascent. Every piece has its own closed
// surfaces so a cut can leave sound metal on either side of the kerf.
internal static partial class PassHarp
{
    static readonly Color Basalt=new(.163f,.178f,.20f),Frost=new(.542f,.556f,.57f),
        Bronze=new(.432f,.23f,.065f),Gold=new(.846f,.515f,.119f),
        Enamel=new(.113f,.163f,.222f),Patina=new(.067f,.119f,.098f),
        Amber=new(3.14f,1.26f,.188f),Sun=new(4.17f,2.31f,.653f);
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    internal const float Beam=2.463f,Eye=1.969f;
    const float Arrow=1.49f;

    static void Rod(Masonry m,Vector3 a,Vector3 b,float width,float tip,Color c,int sides=6)
    {
        var d=(b-a).normalized;
        var x=Vector3.Cross(d,Abs(d.z)>.93f?Y:Z).normalized;
        var z=Vector3.Cross(d,x);
        var lower=new Vector3[sides];
        var upper=new Vector3[sides];
        var centre=(a+b)*.5f;
        for(int j=0;j<sides;j++)
        {
            float t=2*PI*j/sides;
            var u=x*Cos(t)+z*Sin(t);
            lower[j]=a+u*width;
            upper[j]=b+u*tip;
        }
        float tag=c.r>1?-3:c.r<.1f?-5:-2;
        m.Polygon(lower,centre,c,tag);
        m.Polygon(upper,centre,c,tag);
        for(int j=0;j<sides;j++)
        {
            int k=(j+1)%sides;
            m.Polygon(new[]{lower[j],lower[k],upper[k],upper[j]},centre,c,tag);
        }
    }

    static Mesh Foot()
    {
        var m=new Masonry();
        void Layer(float y,float width,float depth,float top,Color c)
            =>m.Block(Y*y,new(width,depth,width),c,top,8);
        Layer(-.079f,.815f,.702f,.84f,Basalt);
        Layer(.246f,.754f,.094f,.91f,Frost);
        Layer(.326f,.676f,.107f,.87f,Bronze);
        m.Block(Y*.736f,new(.524f,.739f,.47f),Basalt);
        foreach(int face in new[]{-1,1})
            StairRelief.Add(m,Y*.746f+Z*(face*.235f),Z*face,Y,.534f,true);
        for(int j=0;j<4;j++)
        {
            float a=PI*(.25f+.5f*j);
            var corner=new Vector3(.347f*Cos(a),0,.297f*Sin(a));
            Rod(m,corner+Y*.378f,corner+Y*1.126f,.045f,.032f,Patina);
        }
        Layer(1.109f,.668f,.102f,1.14f,Frost);
        Layer(1.184f,.777f,.093f,.895f,Gold);
        Layer(1.261f,.69f,.129f,.756f,Enamel);
        Layer(1.313f,.59f,.054f,.929f,Bronze);
        return m.Geometry(Plinth);
    }

    static Mesh Horn(int side)
    {
        var m=new Masonry();
        // Follow the belly and returning tip of the great lyre, leaning
        // the neck forward over the wires. The two horns can fall separately.
        Vector3 Bend(float t)=>new(side*(.183f+.475f*Sin(PI*t)+.211f*t*t),
            1.268f+1.925f*t,.073f*t*t);
        for(int i=0;i<12;i++)
        {
            var a=Bend(i/12f);
            var b=Bend((i+1)/12f);
            var axis=(b-a).normalized;
            float r=.125f-.0058f*i;
            Rod(m,a-axis*.014f,b+axis*.014f,r,r-.0058f,i%4==0?Patina:Bronze,8);
            for(int j=-1;j<=1;j+=2)
            {
                var face=Z*j;
                Rod(m,a+face*(r*.926f)-axis*.007f,b+face*((r-.0058f)*.926f)+axis*.007f,
                    r*.226f,r*.212f,Gold,5);
            }
            if(i is 2 or 6 or 10)
            {
                Rod(m,a-axis*.028f,a+axis*.027f,r*1.136f,r*1.136f,Gold,8);
                if(i!=6)
                {
                    var spur=Y*.255f+X*(side*(i==2?.20f:.17f));
                    Rod(m,a+X*(side*r*.686f),a+spur,.047f,.009f,Bronze);
                    Rod(m,a+spur*.868f+X*(.007f*side),a+spur*1.16f,.019f,.002f,Gold);
                }
            }
        }
        var head=Bend(1);
        Rod(m,head-Y*.032f,head+Y*.205f-X*(side*.063f),.071f,.006f,Gold,8);
        Rod(m,head-Y*.013f,head+Y*.057f,.088f,.065f,Enamel,8);

        // Anchor each wire in the lower sweep of its own sounding board.
        // Their turned brass keys sit just below the crossbar.
        for(int i=0;i<3;i++)
        {
            var foot=Bend(.033f+i*.047f);
            var key=new Vector3(side*(.292f+.103f*i),Beam-.032f,0);
            Rod(m,foot,key,.013f,.010f,i==1?Frost:Gold,5);
            Rod(m,key-Y*.094f,key,.027f,.039f,Bronze);
            Rod(m,key-Y*.112f,key-Y*.077f,.031f,.025f,Gold);
        }
        return m.Geometry(Bow);
    }

    static Mesh Pointer()
    {
        var m=new Masonry();
        var hub=Y*Beam;
        m.Block(hub+X*.074f,new(1.924f,.148f,.131f),Enamel);
        // A solid tang runs beyond the lacquered shaft into the point.
        Rod(m,hub+X*.99f,hub+X*Arrow,.063f,.046f,Bronze,8);
        for(int k=-1;k<=1;k+=2)
        {
            m.Block(hub+X*.074f+Y*(k*.072f),new(1.924f,.032f,.162f),Gold);
            var key=hub+X*(k*.722f);
            Rod(m,key-Z*.163f,key+Z*.209f,.064f,.064f,Bronze,8);
            for(int f=-1;f<=1;f+=2)
            {
                var pin=key+Z*(f>0?.202f:-.156f);
                Rod(m,pin,pin+Z*(.037f*f),.072f,.022f,Gold);
            }
            // The fletching and head are sharply different in size, so
            // the sign remains legible in silhouette against bright snow.
            Rod(m,hub-X*.682f,hub-X*.948f+Y*(k*.178f),.059f,.015f,Bronze);
            Rod(m,hub+X*.855f+Y*(k*.329f),hub+X*Arrow,.063f,.069f,Bronze);
            Rod(m,hub+X*.942f+Y*(k*.165f),hub+X*1.27f,.046f,.038f,Gold);
        }
        foreach(int face in new[]{-1,1})
        {
            var ink=hub+Z*(face*.063f);
            m.Block(ink+X*.029f,new(1.701f,.024f,.012f),Gold);
            for(int k=-1;k<=1;k+=2)
            {
                Rod(m,ink+X*.883f+Y*(.314f*k),ink+X*Arrow,.019f,.025f,Gold);
                Rod(m,ink+X*.95f+Y*(.274f*k),ink+X*1.412f,.011f,.015f,Amber,5);
            }
        }
        Rod(m,hub+X*1.42f,hub+X*(Arrow+.142f),.093f,.002f,Gold);
        return m.Geometry(Vane);
    }

    static Mesh Chime()
    {
        var m=new Masonry();
        var centre=Y*Eye;
        Rod(m,Y*(Beam-.03f),centre+Y*.298f,.038f,.022f,Bronze);
        for(int side=-1;side<=1;side+=2)
        {
            var end=centre+Y*(.236f*side);
            Rod(m,centre,end,.155f,.086f,side==1?Sun:Amber,8);
            Rod(m,end,end+Y*(.107f*side),.16f,.04f,Bronze,8);
            Rod(m,end-Y*(.007f*side),end+Y*(side*.022f),.163f,.167f,Gold,8);
            for(int i=0;i<6;i++)
            {
                float a=i*PI/3;
                var rib=new Vector3(Cos(a),0,Sin(a));
                Rod(m,end+rib*.146f,centre+rib*.212f,.012f,.019f,Patina,5);
            }
        }
        Rod(m,centre-Y*.328f,centre-Y*.433f,.048f,.003f,Gold);
        return m.Geometry(Lamp);
    }
}
