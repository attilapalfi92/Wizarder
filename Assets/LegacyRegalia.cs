using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    // One rigid socket per outfit. F8 and F12 can clone a single shared
    // mesh, and the normal wound, frost and death passes still apply.
    internal static Renderer LegacyRegalia(Mob m,int id)
    {
        var gear=new Shape();
        Vestment.Dress(gear,id);
        if(gear.VertexCount==0)return null;
        var socket=id is 1 or Kiln or Barrow?m.head:m.root.Find("Body");
        var material=socket.GetComponent<Renderer>().sharedMaterial;
        gear.ShadeFolds();
        return gear.Mount(socket,Vector3.zero,material,"Regalia").GetComponent<Renderer>();
    }

    static partial class Vestment
    {
        const float Tau=2*PI;
        static readonly Vector3 U=Vector3.up,F=Vector3.forward,R=Vector3.right;
        static readonly Color WhiteGold=new(.796f,.645f,.392f,.81f),
            Bronze=new(.391f,.187f,.049f,.864f),Ink=new(.017f,.024f,.039f,.61f),
            Pale=new(.78f,.716f,.593f,.48f),Wine=new(.313f,.029f,.043f,.307f),
            Sun=new(6.38f,2.31f,.344f,.82f),Cyan=new(1.98f,6.91f,9.97f,.67f);
        static Color Tone(Color c,float value)=>new(c.r*value,c.g*value,c.b*value,c.a);
        static Color Loose(Color c,float sway)=>new(c.r,c.g,c.b,-sway);
        static float Noise(int index)=>Repeat(Sin(7.347f*index+.13f)*349.731f,1);
        static Vector3 Dial(float u)=>new(Sin(u*Tau),Cos(u*Tau),0);
        static Vector3 Wheel(float u)=>new(Sin(u*Tau),0,Cos(u*Tau));
        static void Drop(Shape m,Vector3 root,Vector3 tip,float width,Color colour)
        {
            Vector3 ridge=Vector3.Lerp(root,tip,.661f);
            m.Spindle(root,ridge,.004f,width,colour,7);
            m.Spindle(ridge,tip,width,.001f,colour,7);
        }
        // An applied braid follows the very same displacement field as
        // the cloth. Negative alpha stores tip travel in Bestiary.
        static void Braid(Shape m,System.Func<float,float,Vector3> surface,float a,float b,
            Color colour,float sway,int steps=27)
        {
            m.Surface(2,steps,false,(u,t)=>surface(Lerp(a,b,u),t),colour,
                attributes:(u,t)=>Loose(Tone(colour,u>.1f && u<.9f?1.15f:.89f),sway*t*t));
        }
        internal static void Dress(Shape m,int id)
        {
            switch(id)
            {
                case 0:Cantor(m);break;
                case 1:Oracle(m);break;
                case 2:Harp(m);break;
                case Kiln:Glassblower(m);break;
                case Barrow:Stag(m);break;
                case Measures:Weigher(m);break;
                case Rook:Postmaster(m);break;
            }
        }
    }
}
