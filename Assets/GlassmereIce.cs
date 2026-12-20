using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Glassmere
{
    // A closed, tilted plate with a bevelled rim. The keel projects into
    // the shallow bed so an ice tooth never balances on a single edge.
    static void Ice(Masonry m,Vector3 offset,float seed,float width,float height,bool tooth)
    {
        int n=tooth?9:10;
        var root=new Vector3[n];
        var side=new Vector3[n];
        var shelf=new Vector3[n];
        var top=new Vector3[n];
        var wind=RingPoint(seed)*width;
        var lean=wind*(tooth?.42f+.183f*Sin(seed*4.17f):.068f);
        float bevel=tooth?.271f+.096f*Sin(seed*3.1f):.867f;
        var normal=U+RingPoint(seed+1.33f)*(tooth?Min(.396f+.143f*Sin(seed),.39f*height/width):.034f);
        var crest=offset+lean+U*height;
        var under=offset-U*(tooth?1.493f:.68f);
        var middle=(crest+under)*.5f;
        for(int i=0;i<n;i++)
        {
            var axis=RingPoint((i+.155f*Sin(i*21+seed))*2*PI/n);
            axis.z*=.717f;
            float weather=Sin(axis.x*4+seed);
            var d=axis*(width*(.89f+.123f*weather));
            root[i]=under+d*.877f;
            side[i]=offset+d+U*(tooth?height*(.287f+.169f*axis.x):.036f);
            float cut=.687f+.101f*Sin(i*4.43f+seed)+.047f*axis.x;
            shelf[i]=offset+lean*(cut-.083f)+d*(.678f+.163f*Cos(i*3.26f+seed))+U*(height*cut);
            top[i]=crest+(d-U*Vector3.Dot(d,normal))*bevel;
        }
        Color white=Color.white,blue=new(.571f,.722f,.951f);
        m.Polygon(root,middle,blue,-2);
        m.Polygon(top,middle,white,-2);
        for(int i=0;i<n;i++)
        {
            int j=(i+1)%n;
            m.Polygon(new[]{root[i],side[i],side[j],root[j]},middle,blue,-2);
            if(!tooth)m.Polygon(new[]{side[i],top[i],top[j],side[j]},middle,white,-2);
            else
            {
                var tint=Color.Lerp(blue,white,.571f+.29f*Cos(i*2.61f+seed));
                m.Polygon(new[]{side[i],shelf[i],shelf[j]},middle,tint,-2);
                m.Polygon(new[]{side[i],shelf[j],side[j]},middle,tint,-2);
                m.Polygon(new[]{shelf[i],top[i],top[j],shelf[j]},middle,white,-2);
            }
        }
    }

    static partial void Floes(Breakables props,Transform parent)
    {
        var ice=new Material(Resources.Load<Shader>("GlassmereIce"));
        ice.SetFloat("_Windward",1);
        var rng=new System.Random(1511);
        float Range(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
        var occupied=new List<Vector3>();
        bool Float(Vector2 p,float width,bool tooth)
        {
            if(FarSouth.Lake(p.x,p.y)>1.013f || Marches.Height(p.x,p.y)>Level+.047f)return false;
            if((p-Island).magnitude<width+28 || Distance(p,Pier,PierEnd)<width+6 ||
                Distance(p,PierEnd,Island)<width+12)return false;
            foreach(var b in occupied)
            {
                var d=p-new Vector2(b.x,b.y);
                if(d.sqrMagnitude<(b.z+width)*(b.z+width)*.81f)return false;
            }
            occupied.Add(new(p.x,p.y,width));
            var chunk=new Masonry();
            var point=World(p,Level);
            float angle=Range(0,2*PI);
            float height=tooth?width*Range(1.41f,2.71f):Range(.116f,.403f);
            Ice(chunk,Vector3.zero,angle,width,height,tooth);
            if(tooth)
            {
                for(int sign=-1;sign<=1;sign+=2)
                    Ice(chunk,R*sign*width*.714f,angle+sign*1.61f,width*.626f,height*Range(.33f,.77f),true);
                // Overlapping shelves of recompressed floes around the
                // old keel. Use no extra draws from the placement seed.
                for(int j=0;j<5;j++)
                {
                    float a=angle+2*PI*j/5;
                    float r=width*(.46f+.117f*Sin(a+height));
                    float tilt=Sin(a*7+angle);
                    var skirt=RingPoint(a)*width*(.733f+.057f*tilt);
                    Ice(chunk,skirt,a+.53f,r,.147f+width*(.144f+.107f*tilt),false);
                    if(j%2==0)
                        Ice(chunk,skirt*.86f,a-.66f,r*.647f,height*(.142f+.055f*tilt),true);
                }
            }
            Place(chunk,tooth?"Pressure ridge":"Broken floe",ice,parent,props,point,
                Turn(Range(0,360)),tooth?4:2,null,SpellLoad.Material.Ice);
            return true;
        }
        Float(new(-34,-1097),2.16f,true);
        Float(new(-57,-1056),2.33f,false);
        foreach(var shoal in new Vector2[]{new(-53,-1096),new(4,-1136),new(57,-1111),
            new(78,-1044),new(37,-987),new(-26,-991)})
        {
            for(int j=0;j<23;j++)
            {
                var d=Range(0,2*PI);
                var p=shoal+new Vector2(Cos(d),Sin(d))*Range(1,26);
                Float(p,j<4?Range(2.13f,4.63f):Range(.42f,2.69f),j<4);
            }
        }
    }
}
