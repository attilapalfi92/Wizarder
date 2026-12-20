using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class KiteStair
{
    sealed partial class Perch
    {
        // Folded glass panels held apart by six beaten ribs. The tail pin
        // is a visible join to the sconce on the rear face of a lantern.
        static void Lantern(Masonry m,Vector3 p,Color glass,float size=1)
        {
            var y=Y*size;
            Round(m,p-y*.398f,.542f*size,.148f*size,Bronze,.74f,6);
            Round(m,p-y*.294f,.631f*size,.093f*size,Gold,.932f,6);
            Round(m,p-y*.537f,.044f*size,.241f*size,Patina,5.32f,6);
            Round(m,p+y*.016f,.399f*size,.638f*size,glass,.843f,6);
            Round(m,p+y*.336f,.589f*size,.107f*size,Bronze,1.171f,6);
            Round(m,p+y*.467f,.727f*size,.218f*size,Patina,.282f,6);
            Round(m,p+y*.611f,.148f*size,.236f*size,Gold,.082f,6);
            for(int i=0;i<6;i++)
            {
                float a=i*PI/3;
                var spoke=size*(X*Cos(a)+Z*Sin(a));
                Bar(m,p+spoke*.255f-y*.289f,p+spoke*.204f+y*.312f,.044f*size,.056f*size,Bronze);
            }
        }

        static void VaultRib(Masonry m,float z)
        {
            Vector3 At(float a)=>new(3.044f*Cos(a),2.377f+2.399f*Sin(a),z);
            foreach(int sign in Both)
            {
                var p=X*(3.044f*sign)+Z*z;
                Round(m,p+Y*1.132f,.506f,2.748f,Slate,.888f);
                Round(m,p+Y*.234f,.711f,.418f,Chalk,.84f);
                Round(m,p+Y*2.232f,.571f,.213f,Brass,1.115f);
                Round(m,p+Y*2.433f,.771f,.224f,Stone,1.112f);
            }
            for(int j=0;j<14;j++)
            {
                var a=At(PI*j/14);
                var b=At(PI*(j+1)/14);
                Bar(m,a,b,.382f,.412f,j%2==0?Slate:Stone);
                Bar(m,a+Z*.193f,b+Z*.193f,.132f,.156f,j==6 || j==7?Gold:Bronze);
            }
        }

        static void VaultFinish(Masonry m)
        {
            // The sky may settle on the lip of the entrance, but the
            // recessed floor and diadem behind the star are polished blue.
            const float h=.049f;
            m.Block(new(0,-.113f,-2.513f),new(7.921f,.324f,7.451f),Onyx);
            m.Block(new(0,-.118f,1.244f),new(4.22f,.32f,.396f),Brass);
            foreach(int s in Both)
            {
                var edge=X*(1.618f*s)+Y*h;
                Stitch(m,edge+Z*1.087f,edge-Z*5.59f,.151f,.012f,Copper);
                for(int i=0;i<4;i++)
                    Jewel(m,edge+Z*(.94f-1.681f*i),X*.287f,Z*.59f);
                var shoulder=X*(2.618f*s)+Y*h;
                Stitch(m,shoulder+Z*.27f,shoulder-Z*5.134f,.087f,.012f,Brass);
            }
            var tile=Y*h-Z*3.605f;
            Jewel(m,tile,X*1.39f,Z*1.738f);
            // Long low rays fade out over the ceiling of the chamber.
            var centre=Y*1.921f-Z*5.679f;
            Bar(m,centre-Z*.13f,centre+Z*.084f,3.521f,3.521f,Onyx,1,24,Y);
            Halo(m,centre+Z*.107f,1.668f,.119f,Bronze,n:28);
            Halo(m,centre+Z*.13f,1.521f,.053f,Brass,n:28);
            for(int i=0;i<17;i++)
            {
                float a=i*PI/16;
                var ray=X*Cos(a)+Y*Sin(a);
                var length=i%2==0?2.202f+.423f*Sin(a):1.852f;
                Feather(m,centre+ray*1.598f+Z*.09f,centre+ray*length+Z*.058f,
                    i%2==0?.279f:.106f,Z,i%4==0?Bronze:Enamel,Gold);
            }
            foreach(float z in new[]{-5.226f,-2.038f})VaultRib(m,z);
            foreach(int s in Both)
            {
                var outside=X*(s*4.098f);
                foreach(float z in new[]{-1.041f,-5.647f})
                {
                    var pillar=outside+Z*z;
                    m.Block(pillar+Y*2.139f,new(.808f,5.276f,.859f),Slate,.727f);
                    m.Block(pillar+Y*.446f,new(1.116f,1.094f,1.181f),Chalk,.727f);
                    m.Block(pillar+Y*4.656f,new(.782f,.738f,.832f),Chalk,1.248f);
                    m.Block(pillar+Y*4.382f,new(.941f,.162f,.914f),Bronze);
                }
                var peak=Y*6.759f-X*(s*.018f)-Z*3.021f;
                var eave=X*(s*4.346f)+Y*5.56f-Z*3.021f;
                Bar(m,eave,peak,.421f,7.556f,Blue);
                for(int k=0;k<6;k++)
                {
                    var shift=Y*.223f+Z*(3.544f-1.415f*k);
                    Bar(m,eave+shift,peak+shift,.122f,.127f,k==0?Brass:Patina);
                }
                Bar(m,eave+Z*3.751f,peak+Z*3.751f,.317f,.252f,Bronze);
                Bar(m,eave+Z*3.81f,peak+Z*3.81f,.112f,.232f,Gold);
            }
            var ridge=Y*6.891f;
            Bar(m,ridge+Z*1.127f,ridge-Z*7.17f,.439f,.392f,Brass,1,7);
            foreach(int sign in Both)
            {
                float z=sign>0?.606f:-6.361f;
                var a=new Vector3(-4.312f,5.515f,z);
                var b=new Vector3(4.312f,5.515f,z);
                var tip=new Vector3(0,6.764f,z);
                var back=Z*.424f;
                Solid(m,new[]{a,b,tip},new[]{a-back,b-back,tip-back},Enamel);
            }
        }
    }
}
