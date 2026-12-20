using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class KiteStair
{
    internal const string Fork="Falcon waypost",Upper="Gallery pointer",Lower="Terrace pointer";
    internal static Vector3 Socket(bool west)
    {
        float x=west?-200.675f:-139.63f,z=west?-1202.77f:-1223.75f;
        return new(x,Marches.Height(x,z),z);
    }
    internal static Vector3 Bearing(bool west,bool high)
    {
        var way=high?High:Low;
        var d=(west?way[4]-way[3]:way[^4]-way[^3]).normalized;
        return new(d.x,0,d.y);
    }

    sealed partial class Perch
    {
        // Two independent arrows pick up the familiar staircase signs.
        // Their plinths sit between the tracks, so neither the landing nor
        // the low route loses its guide if the gallery comes down.
        void Waypost(bool west)
        {
            var m=new Masonry();
            var at=Socket(west);
            Round(m,Y*.044f,.746f,1.174f,Slate,.744f);
            Round(m,Y*.478f,.663f,.187f,Brass,.847f);
            Round(m,Y*1.516f,.38f,2.048f,Bronze,.778f);
            Round(m,Y*2.648f,.466f,.37f,Gold,.156f);
            var hub=Set(m,Fork,at,2);
            Arrow(hub,at,west,true);
            Arrow(hub,at,west,false);
        }

        void Arrow(Section hub,Vector3 at,bool west,bool high)
        {
            var m=new Masonry();
            var d=Bearing(west,high);
            var n=Vector3.Cross(d,Y);
            var point=Y*(high?2.084f:1.285f);
            var accent=high?Gold:new Color(.162f,.721f,.697f);
            var edge=high?Bronze:new Color(.102f,.31f,.338f);
            Vector3 P(float x,float y=0)=>point+d*x+Y*y;
            Bar(m,P(-.206f),P(1.359f),.394f,.16f,Coal,face:n);
            foreach(int side in Both)
            {
                Bar(m,P(-.115f,.169f*side),P(1.42f,.169f*side),.058f,.207f,edge,face:n);
                Bar(m,P(1.149f,.359f*side),P(1.818f),.172f,.197f,accent,.744f,face:n);
                StairRelief.Add(m,P(.639f)+n*(side*.083f),n*side,Y,.664f,high);
            }
            Round(m,point,.457f,.588f,edge,.934f);
            Set(m,high?Upper:Lower,at,1,hub,Fabric.Iron);
        }
    }
}
