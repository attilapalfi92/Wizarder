using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class Rookery
{
    internal const string Wall="Wall of the post",Rib="Letter vault",Column="Letter vault pillar",
        Shutter="Undelivered letters",Mail="Packet of letters",Slip="Counter of the lost";
    internal sealed partial class Works
    {
        // Shallow barrel vaults on a six metre rhythm. Two missing bays
        // put the north turn and the sealed room in daylight. The stone
        // piers support neighbouring vaults independently of the partitions.
        internal void Vaults()
        {
            var cols=new Part[6,3];
            for(int i=0;i<=5;i++)
            for(int j=0;j<=2;j++)
            {
                var post=new Masonry();
                Pier(post,default,2.789f,.418f);
                cols[i,j]=Place(post,Column,P(60+6*i,-17.6f-j*7.4f),3);
            }
            for(int i=0;i<5;i++)
            for(int j=0;j<2;j++)
            {
                if(j==0 && (i==0 || i==4))continue;
                var at=P(63+6*i,-21.3f-7.4f*j);
                var bay=Vault(at);
                props.buildings.CarryBetween(bay,3,cols[i,j],cols[i+1,j],cols[i,j+1],cols[i+1,j+1]);
                if(j==0 || i%2==0)
                    Pendant(at+U*4.612f,.506f,bay,i!=2 || j!=0,1.09f);
            }
            // North perimeter, the partitions around the strongroom and
            // the narrow wall dividing the east and west rows of letters.
            for(int i=0;i<5;i++)Partition(P(63+6*i,-17.6f),6);
            Partition(P(59.91f,-22.3f),9.56f,true);
            Partition(P(90.2f,-22.3f),9.56f,true);
            Partition(P(66,-27.97f),8.18f,true);
            Partition(P(74.99f,-24.25f),6.33f);
            Partition(P(78.09f,-20.86f),6.8f,true);
            Partition(P(84,-25.15f),5.492f,true);
            Partition(P(69,-32.258f),6);
            Partition(P(75,-32.258f),6);
            SealRoom();
            Counter(P(63.21f,-18.606f),180);
            Counter(P(75.14f,-31.32f),0);
            Counter(P(81.43f,-18.597f),180);
        }
        void Partition(Vector3 p,float length,bool along=false)
        {
            var m=new Masonry();
            m.Block(1.559f*U,new(length,6.717f,.676f),Stone);
            m.Block(.329f*U,new(length,.668f,.901f),Basalt);
            m.Block(.684f*U,new(length,.129f,.933f),Chalk);
            m.Block(2.636f*U,new(length,.231f,.848f),Smoke);
            m.Block(2.801f*U,new(length,.106f,.847f),Brass);
            m.Block(4.919f*U,new(length,.286f,.938f),Smoke);
            Place(m,Wall,p,4,yaw:along?90:0);
        }

        Part Vault(Vector3 at)
        {
            var shell=new Masonry();
            Vector3 Soffit(int i)=>N*(Cos(i*PI/16)*3.44f)+U*(2.764f+Sin(i*PI/16)*1.896f);
            for(int i=0;i<16;i++)
            {
                var a=Soffit(i);var b=Soffit(i+1);
                var left=new Vector3(0,Rise,a.z);
                var right=new Vector3(0,Rise,b.z);
                var half=E*2.999f;
                Solid(shell,i%3==0?Stone:Ashlar,half*2,a-half,b-half,right-half,left-half);
                // Dressed stone and alternating ribs between courses of
                // rough blocks. The soft blue inlay leads to the exit.
                foreach(float x in new[]{-2.861f,2.861f})
                {
                    Vector3 da=U*.189f+N*(.057f*a.z);
                    Vector3 db=U*.189f+N*(.057f*b.z);
                    var p=(x-.133f)*E;
                    Solid(shell,i%4==0?Chalk:Smoke,.266f*E,p+a,p+b,p+b-db,p+a-da);
                }
                Band(shell,a-.019f*U,b-.019f*U,.121f*E,.05f*U,Brass);
            }
            for(int s=-1;s<=1;s+=2)
            {
                shell.Block(3.974f*U+s*3.571f*N,new(5.999f,2.454f,.274f),Ashlar);
                shell.Block(2.756f*U+s*3.57f*N,new(6,.28f,.536f),Smoke);
                shell.Block(5.238f*U+s*3.39f*N,new(5.982f,.125f,.571f),Chalk);
            }
            // A slate surface hides the rubble backing above the curved
            // intrados. The brass channels drain towards the bronze lips.
            shell.Block((Rise-.012f)*U,new(5.996f,.084f,6.747f),new Color(.164f,.204f,.225f,.873f));
            for(int s=-1;s<=1;s+=2)
            {
                var gutter=(Rise+.047f)*U+s*2.974f*N;
                shell.Block(gutter,new(5.957f,.037f,.138f),Verdigris);
                shell.Block(gutter+.021f*U,new(5.973f,.015f,.033f),Brass);
            }
            return Place(shell,Rib,at,4);
        }

        void SealRoom()
        {
            const float x=73.122f;
            var m=new Masonry();
            foreach(int k in new[]{-1,1})
            {
                var p=2.249f*k*N;
                m.Block(p+2.099f*U,new(.837f,4.928f,1.999f),Ashlar);
                m.Block(p+U*.269f,new(1.134f,.57f,2.129f),Smoke);
                m.Block(p+U*3.931f,new(1.16f,1.785f,2.44f),Smoke);
            }
            m.Block(U*4.003f,new(.719f,1.324f,2.96f),Stone);
            Pointed(m,U*1.896f,N,2.41f,1.638f,.521f,1.088f,Chalk);
            Pointed(m,U*1.896f-.55f*E,N,2.44f,1.659f,.135f,.226f,Brass);
            var frame=Place(m,Shutter,P(x,-21),4);
            var screen=new Masonry();
            for(int j=-5;j<=5;j++)
            {
                float t=j/5f,h=3.55f-1.153f*Pow(Abs(t),1.4f);
                screen.Block((.5f*h-.1f)*U+.221f*j*N,new(.158f,h+.183f,.212f),j%2==0?Elm:Oak);
            }
            foreach(float y in new[]{.39f,2.049f})
            {
                screen.Block(y*U-E*.111f,new(.096f,.144f,2.531f),Iron);
                for(int i=-3;i<=3;i++)Rod(screen,y*U+.31f*i*N-.125f*E,y*U+.31f*i*N-.2f*E,.043f,.024f,Gold,6);
            }
            var centre=U*1.325f-E*.109f;
            screen.Block(centre,new(.066f,1.093f,1.596f),Paper);
            for(int s=-1;s<=1;s+=2)
            {
                Rod(screen,centre-.049f*E+.727f*s*N+.49f*U,centre-.079f*E-.133f*U,.043f,.043f,Brass,5);
                Rod(screen,centre-.049f*E+.727f*s*N-.49f*U,centre-.051f*E-.117f*U,.027f,.027f,Brass,5);
            }
            Rod(screen,centre-.096f*U,centre-.096f*U-.138f*E,.266f,.241f,Wax,12);
            Ring(screen,centre-.096f*U-.153f*E,N,U,.152f,.18f,.033f,Ruby,14);
            Place(screen,Seal,P(x,-21),1,frame,Mat.Wood);
        }
        void Counter(Vector3 at,float yaw)
        {
            var m=new Masonry();
            for(int i=-1;i<=1;i+=2)
            {
                var p=1.192f*i*E;
                m.Block(p+.461f*U,new(.23f,1.058f,.773f),Oak);
                m.Block(p+.083f*U,new(.319f,.21f,.915f),Iron);
            }
            m.Block(U*.456f-N*.322f,new(2.476f,.512f,.104f),Oak);
            m.Block(U*.969f,new(3.103f,.144f,1.141f),Elm);
            m.Block(U*.892f+N*.484f,new(3.126f,.051f,.095f),Brass);
            for(int i=-2;i<=2;i++)
            {
                var spot=.431f*i*E+1.028f*U+N*.441f;
                Rod(m,spot,spot+.023f*U,.057f,.034f,Gold,6);
            }
            var desk=Place(m,Slip,at,2,null,Mat.Wood,yaw);
            var packets=new Masonry();
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*.716f;
                var p=x*E+N*(.175f*Cos(3.6f*i));
                float h=.128f+.207f*Abs(Sin(1.5f+3.752f*i));
                for(int j=0;j<7;j++)
                {
                    float t=(j+.5f)/7;
                    var letter=p+E*(.029f*Cos(j*2.21f+i))+N*(.027f*Sin(j*.617f+i));
                    packets.Block(letter+h*t*U,new(.528f+.038f*Sin(j*3.74f),h*.139f,.383f+.053f*Cos(j*2.39f)),Paper);
                }
                packets.Block(p+h*.5f*U,new(.063f,h+.025f,.457f),Wax);
                packets.Block(p+h*.5f*U,new(.59f,h+.024f,.063f),Brass);
                packets.Block(p+(h+.034f)*U,new(.113f,.041f,.113f),Wax,1.07f,9);
            }
            Place(packets,Mail,at+1.047f*U,1,desk,Mat.Wood,yaw);
        }
    }
}
