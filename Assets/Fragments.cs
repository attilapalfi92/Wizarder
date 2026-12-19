using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    internal static Mesh[] Fragments(Species kind)
    {
        var meshes=new Mesh[4];
        for(int i=0;i<meshes.Length;i++)
        {
            Shape m=new();
            if(kind==Species.Pilgrim)
            {
                if(i==0)
                {
                    m.Ball(Vector3.zero,new(.039f,.027f,.043f),chalk,9);
                    m.Spindle(Vector3.zero,new(0,-.029f,-.084f),.017f,.006f,chalk);
                    m.Spindle(new(-.067f,.004f,0),new(.067f,.004f,0),.013f,.011f,chalk);
                }
                else
                {
                    float r=.11f+.019f*i;
                    m.Curve(new(-r,-.018f,0),new(0,.089f,r*1.8f),new(r,-.045f,.051f),
                        .014f,.008f,Dye(chalk,.76f+.08f*i),10);
                    m.Ball(new(-r,-.017f,0),new(.019f,.016f,.027f),chalk,8);
                }
            }
            else if(kind==Species.Forester)
            {
                var a=new Vector3(0,-.16f,.03f);
                var b=new Vector3(.01f,.11f,.07f);
                m.Curve(a,new(-.07f,0,0),b,.028f,.012f,wood,9);
                for(int j=-1;j<=1;j+=2)
                {
                    var c=new Vector3(.094f*j,.067f*Sin(i*j),.049f);
                    m.Curve(new(-.026f,0,.027f),c*.74f,c,.015f,.003f,straw,6);
                    Leaf(m,c,new Vector3(.047f*j,.13f,-.073f),.041f,i==1?ochre:leaf,j*.76f);
                }
            }
            else if(kind==Species.Warden)
            {
                var metal=new Color(.391f,.222f,.067f,.86f);
                Vector3 Cog(float t)=>new(.231f*Sin(t-.5f),.231f*(Cos(t-.5f)-1),0);
                m.Seam(Cog,12,.022f,metal,8);
                for(int j=0;j<i+3;j++)
                {
                    var p=Cog((j+.5f)/(i+3));
                    m.Spindle(p,p+new Vector3(p.x*.34f,.081f,0),.013f,.009f,metal,4);
                }
                m.Gem(Cog(.5f)+Vector3.forward*.022f,.014f,new Color(2.165f,.927f,.107f,.64f));
            }
            else
            {
                for(int j=0;j<=i%3;j++)
                    Splinter(m,new(.018f*j,-.041f,0),new(.056f*Sin(j*2),.119f+.095f*Grain(8*i+j),.036f*Cos(j)),
                        .026f+.008f*i,kind==Species.Ram?quartz:glass,37*i+j);
            }
            meshes[i]=m.Bake(kind+" fragment");
        }
        return meshes;
    }
}
