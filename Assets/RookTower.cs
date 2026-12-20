using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class Rookery
{
    internal const string Drum="Courier tower",LoftName="Pigeon loft",SpireName="Fishscale spire",
        Portal="Arch of the post",Roundel="Crown of letters",Bird="Bronze rook",
        Rose="Wheel of the rook",Lantern="Letter lamp",Arm="Letter bracket";
    internal sealed partial class Works
    {
        // The two roosts are built up from street level. Their eaves are
        // open. Light between the posts reveals the depth of the loft.
        internal void Portals()
        {
            var left=Turret(Gate+N*5.74f,11.4f,10.7f);
            var right=Turret(Gate-N*5.74f,9.65f,6.49f);
            var span=new Masonry();
            foreach(float s in new[]{-1f,1})
            {
                var toe=3.37f*s*N;
                Pier(span,toe,4.12f,.42f);
                var corner=3.642f*s*N;
                span.Block(corner+2.1f*U,new(1.88f,4.29f,.586f),Ashlar);
                for(int i=0;i<5;i++)
                    span.Block(corner+U*(4.41f+i*.717f)-s*i*.21f*N,new(1.73f,.724f,1.27f+.466f*i),Stone);
            }
            var spring=4.04f*U;
            Pointed(span,spring,N,5.82f,3.91f,.88f,1.92f,Smoke);
            for(int j=-1;j<=1;j+=2)
            {
                var foot=spring+.976f*E*j;
                Pointed(span,foot,N,5.69f,3.82f,.196f,.32f,Chalk);
                Pointed(span,foot,N,6.22f,4.1f,.117f,.29f,Gold);
                Pointed(span,foot,N,6.5f,4.26f,.288f,.43f,Chalk);
            }
            span.Block(U*8.29f,new(1.991f,.78f,7.42f),Ashlar);
            span.Block(U*8.845f,new(2.414f,.33f,7.67f),Chalk);
            span.Block(U*9.079f,new(2.485f,.128f,7.75f),Gold);
            var arch=Place(span,Portal,Gate,4);
            // The arch has two stone feet of its own. One roost can
            // brace it while the other falls away from the gateway.
            props.buildings.CarryBetween(arch,1,left,right);
            var motif=new Masonry();
            Ring(motif,default,N,U,1.66f,2.067f,.77f,Smoke,36);
            Ring(motif,default,N,U,1.764f,1.98f,.939f,Chalk,36);
            Ring(motif,default,N,U,1.612f,1.697f,.931f,Brass,36);
            for(int i=0;i<24;i++)
            {
                float angle=i*Tau/24;
                var radial=N*Cos(angle)+U*Sin(angle);
                Rod(motif,2*radial,(i%3==0?2.39f:2.196f)*radial,.086f,.021f,Gold,5);
            }
            foreach(int side in new[]{-1,1})
            {
                var baseP=side*2.49f*N;
                Band(motif,baseP-2.054f*U,side*1.75f*N-U*.952f,.48f*N,.742f*E,Chalk);
                Band(motif,baseP-2.054f*U,side*3.54f*N-U*.575f,.408f*N,.742f*E,Chalk);
            }
            var ringPoint=Gate+11.169f*U;
            var frame=Place(motif,Roundel,ringPoint,3,arch);
            var bird=new Masonry();
            Rook(bird,default,1.16f,true);
            Place(bird,Bird,ringPoint-E*.381f,2,frame,Mat.Iron);
            foreach(int side in new[]{-1,1})
            {
                var pole=Gate-.99f*E+3.389f*side*N+U*2.94f;
                Sconce(pole,-E,arch,true);
            }
        }

        Part Turret(Vector3 at,float height,float top)
        {
            var body=new Masonry();
            void Tier(Masonry m,float y,float depth,float dia,float end,Color tint)=>
                m.Block((y+.5f*depth)*U,new(dia,depth,dia),tint,end/dia,8,22.5f);
            // A broad shallow apron spreads the load onto a buried,
            // tapered footing. Both are part of the contact mesh.
            Tier(body,-.97f,.755f,2.49f,4.91f,Basalt);
            Tier(body,-.215f,.565f,5.71f,5.66f,Basalt);
            Tier(body,.35f,.29f,5.68f,5.23f,Chalk);
            Tier(body,.64f,.18f,5.24f,5.16f,Smoke);
            Tier(body,.82f,height-.82f,5.01f,4.54f,Ashlar);
            Tier(body,4.053f,.227f,5.08f,5.11f,Chalk);
            Tier(body,4.28f,.102f,5.022f,5.01f,Brass);
            Tier(body,height-.826f,.271f,4.79f,5.12f,Chalk);
            Tier(body,height-.555f,.159f,5.11f,5.17f,Brass);
            Tier(body,height-.396f,.396f,5.21f,5.94f,Smoke);
            for(int i=0;i<8;i++)
            {
                var outward=E*Cos(i*PI/4)+N*Sin(i*PI/4);
                var dir=Vector3.Cross(outward,U);
                var rib=2.56f*(outward*.924f+dir*.383f);
                Rod(body,rib+U*.51f,.92f*rib+U*(height-.52f),.148f,.108f,Chalk);
                // A recessed lancet and the little triangular shelves
                // above each of the dark nesting holes.
                var p=2.591f*outward+U*4.9f;
                Band(body,p,p+U*2.4f,dir*.912f,outward*.096f,Ink);
                Solid(body,Ink,outward*.108f,p+2.39f*U-.46f*dir,p+2.39f*U+.46f*dir,p+3.06f*U);
                for(int s=-1;s<=1;s+=2)
                {
                    var edge=p+dir*(.525f*s);
                    Rod(body,edge,edge+2.372f*U,.098f,.082f,Chalk,5);
                }
                Pointed(body,p+U*2.357f,dir,.923f,.719f,.151f,.293f,Chalk,5);
                for(int j=-1;j<=1;j++)
                {
                    Vector3 start=p+j*.232f*dir+outward*.061f;
                    Band(body,start,start+U*(j==0?2.713f:2.38f),dir*.177f,outward*.084f,j==0?Amber:Brass);
                }
                var lower=outward*2.696f;
                for(int j=0;j<2;j++)
                {
                    var hole=lower+U*(1.67f+j*1.153f);
                    Band(body,hole,hole+.546f*U,.547f*dir,.099f*outward,Ink);
                    Band(body,hole-.079f*U-.48f*dir,hole-.079f*U+.48f*dir,.146f*U,.623f*outward,Smoke);
                    for(int s=-1;s<=1;s+=2)
                        Rod(body,hole+U*.599f+s*.49f*dir,hole+U*.932f,.086f,.075f,Chalk,4);
                }
            }
            var trunk=Place(body,Drum,at,9);
            var perch=new Masonry();
            Tier(perch,0,.32f,6.09f,6.12f,Chalk);
            Tier(perch,.32f,.18f,6.0f,5.61f,Basalt);
            for(int i=0;i<8;i++)
            {
                var arm=N*Cos(i*PI/4)+E*Sin(i*PI/4);
                var point=2.317f*arm;
                Pier(perch,point+U*.46f,3.62f,.207f);
                for(int j=0;j<3;j++)
                {
                    float r=2.83f-.031f*j;
                    Rod(perch,r*arm+U*(.57f+.12f*j),arm*(r+.038f)+U*(.8f+.442f*j),.083f,.096f,Brass,5);
                }
                Rod(perch,2.81f*arm+U*1.66f,2.81f*arm+U*2.246f,.082f,.013f,Gold,5);
            }
            Tier(perch,4,.183f,5.51f,5.71f,Smoke);
            Tier(perch,4.183f,.184f,5.741f,5.841f,Brass);
            Tier(perch,4.367f,.158f,5.93f,6.36f,Chalk);
            var loft=Place(perch,LoftName,at+U*height,3,trunk);
            var ceiling=at+(height+4.525f)*U;
            Pendant(ceiling,1.526f,loft,false,1.47f);
            var hat=new Masonry();
            Tier(hat,0,.165f,6.61f,6.589f,Iron);
            Tier(hat,.165f,.15f,6.589f,6.01f,Gold);
            Tier(hat,.315f,top*.211f,6.01f,3.626f,Slate);
            Tier(hat,.315f+top*.211f,top*.65f,3.626f,.329f,Slate);
            for(int i=0;i<8;i++)
            {
                var arm=N*Cos(i*PI/4)+E*Sin(i*PI/4);
                var joint=1.985f*arm+U*(.315f+top*.211f);
                Rod(hat,arm*3.28f+U*.315f,joint,.092f,.079f,Verdigris,6);
                Rod(hat,joint,.189f*arm+U*(.315f+top*.861f),.078f,.035f,Brass,5);
            }
            float peak=.315f+top*.861f;
            Tier(hat,peak-.356f,.62f,.681f,.34f,Gold);
            Tier(hat,peak+.264f,.942f,.281f,.076f,Iron);
            Ring(hat,(peak+1.576f)*U,N,U,.338f,.419f,.113f,Gold,18);
            Tier(hat,peak+1.98f,.682f,.172f,.019f,Gold);
            Place(hat,SpireName,ceiling,3,loft);
            return trunk;
        }
    }
}
