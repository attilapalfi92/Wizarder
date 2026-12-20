using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        readonly Material cloth=new(Resources.Load<Shader>("CrownBanner"));
        // Give the cloth real folds, edges and thickness. Its material
        // handles wind, while straight cuts use the resting cloth surface.
        void Banner(Section under,Vector3 at,float turn,bool indigo)
        {
            var m=new Masonry();
            var dye=indigo?new Color(.086f,.149f,.364f):new Color(.606f,.058f,.024f);
            m.Block(Vector3.zero,new(3.949f,.183f,.184f),Bronze);
            foreach(int s in Sides)
            {
                m.Block(R*(s*1.88f),new(.221f,.294f,.281f),Gold,.811f,8);
                m.Block(R*(s*1.598f)-F*.531f,new(.134f,.151f,1.177f),Bronze);
                m.Block(R*(s*1.598f)-F*1.098f,new(.429f,.633f,.151f),Gold,.756f);
            }
            const int across=18,down=11;
            float phase=at.x*1.16f+at.z*.74f;
            Vector3 Warp(int i,int j)
            {
                float x=2*i/(float)across-1;
                float t=j/(float)down;
                float y=6.237f-Abs(x)*.827f-.26f*Abs(Sin(21*x+phase));
                if(i==3 || i==11 || i==14)y-=.613f+.317f*Sin(i*4.17f+phase);
                float hem=Lerp(5.946f,Max(y,4.912f),Pow(t,5));
                float ripple=(.076f+.08f*t)*Sin(8.229f*x+.63f*t)+.057f*Sin(16.122f*x-1.8f*t);
                return new(1.442f*x,-t*hem,ripple);
            }
            var d=.027f*F;
            for(int i=0;i<across;i++)
            for(int j=0;j<down;j++)
            {
                var a=Warp(i,j);
                var b=Warp(i+1,j);
                var c=Warp(i+1,j+1);
                var e=Warp(i,j+1);
                var p=(a+b+c+e)*.25f;
                m.Polygon(new[]{a+d,b+d,c+d,e+d},p-F*.3f,dye,-8);
                m.Polygon(new[]{a-d,b-d,c-d,e-d},p+F*.3f,dye,-8);
                void Edge(Vector3 u,Vector3 v)=>m.Polygon(new[]{u+d,u-d,v-d,v+d},p,dye,-8);
                if(j==0)Edge(a,b);
                if(i==0)Edge(e,a);
                if(j==down-1)Edge(c,e);
                if(i==across-1)Edge(b,c);
            }
            var go=m.Build("Banner of two currents",cloth);
            go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,turn,0));
            props.buildings.Register(go,2,under,SpellLoad.Material.Wood).kgPerMetre=1.97f;
        }
    }
}
