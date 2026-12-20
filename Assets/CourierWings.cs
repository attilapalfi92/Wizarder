using UnityEngine;
using static UnityEngine.Mathf;

// The post house cannot get new birds. Its clockwork couriers are made
// from brass and lacquered quills tied to the same seal as the loft.
internal static partial class Rookery
{
    internal const string Messenger="Clockwork courier";
    internal sealed partial class Works
    {
        static void Plume(Shape m,Vector3 start,Vector3 bend,Vector3 end,
            Vector3 across,float width,Color colour,bool gold=false)
        {
            // A narrow domed vane with a dark outer edge and a fine rachis.
            Vector3 Path(float t)=>Vector3.Lerp(Vector3.Lerp(start,bend,t),Vector3.Lerp(bend,end,t),t);
            var axis=(end-start).normalized;
            var w=Vector3.ProjectOnPlane(across,axis).normalized;
            var h=Vector3.Cross(w,axis);
            m.Surface(6,6,true,(f,t)=>{
                float l=.028f+.683f*Sin(t*PI)+.48f*(1-t);
                return Path(t)+width*l*(Cos(f*Tau)*w+.275f*Sin(f*Tau)*h);
            },colour,(f,t)=>.84f+.25f*t,flip:false);
            if(gold)m.Curve(start,bend,end,.0038f,.0013f,Gold,5,4);
        }

        internal static Mesh MessengerBody()
        {
            var m=new Shape();
            var lapis=new Color(.028f,.053f,.088f,.60f);
            m.Ball(default,new(.082f,.088f,.152f),lapis,18,Quaternion.Euler(-13,0,0));
            m.Ball(new(0,.066f,.104f),new(.066f,.087f,.061f),Iron,14,Quaternion.Euler(19,0,0));
            m.Ball(new(0,.126f,.122f),new(.068f,.067f,.079f),lapis,15);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 B(float x,float y,float z)=>new(s*x,y,z);
                m.Ball(B(.057f,.137f,.146f),new(.015f,.019f,.021f),Gold,10);
                m.Ball(B(.066f,.137f,.15f),new(.011f,.012f,.011f),Blue,8);
                m.Curve(B(.044f,.156f,.111f),B(.075f,.169f,.14f),B(.041f,.148f,.188f),.007f,.001f,Brass,4,5);
                for(int j=0;j<6;j++)
                {
                    float f=j/5f;
                    Plume(m,B(.045f+f*.033f,.068f-.062f*f,.058f),
                        B(.088f,.077f-.099f*f,-.089f),B(.048f+.023f*f,.017f-.086f*f,-.217f+.049f*f),
                        new(0,1,0),.019f,j%2==0?lapis:Ink,j%3==0);
                }
                m.Spindle(B(.041f,-.036f,-.009f),B(.045f,-.107f,-.028f),.016f,.011f,Iron);
                m.Spindle(B(.045f,-.107f,-.028f),B(.045f,-.158f,.002f),.011f,.007f,Brass);
                m.Spindle(B(.045f,-.114f,-.025f),B(.045f,-.125f,-.018f),.016f,.016f,Gold);
                for(int i=-1;i<=1;i++)
                    m.Curve(B(.045f,-.155f,.001f),B(.045f+i*.014f,-.151f,.035f),
                        B(.045f+i*.021f,-.164f,.058f-.012f*Abs(i)),.006f,.0014f,Gold,4,5);
                m.Spindle(B(.045f,-.154f,.003f),B(.045f,-.164f,-.042f),.005f,.002f,Brass);
            }
            for(int j=-4;j<=4;j++)
            {
                float x=j/4f;
                Plume(m,new(.02f*x,-.014f,-.082f),new(.079f*x,-.042f,-.173f),
                    new(.068f*x,-.075f,-.289f+.037f*Abs(x)),E,.021f,j%2==0?lapis:Ink,j%4==0);
            }
            m.Curve(new(0,.133f,.174f),new(0,.134f,.224f),new(0,.108f,.276f),.033f,.0015f,Gold,6,7);
            m.Curve(new(0,.105f,.172f),new(0,.108f,.214f),new(0,.109f,.257f),.018f,.002f,Brass,4,6);
            m.Ball(new(0,.035f,.15f),new(.031f,.03f,.013f),Wax,12);
            m.Gem(new(0,.035f,.164f),.014f,Amber);
            return m.Bake(Messenger);
        }

        internal static readonly Vector3 Shoulder=new(.049f,.039f,.056f);
        internal static readonly Vector3 Wrist=new(.203f,.046f,.007f);
        internal static Mesh WingMesh(int side,bool outer)
        {
            var m=new Shape();
            var lapis=new Color(.024f,.069f,.104f,.6f);
            Vector3 V(float x,float y,float z)=>new(side*x,y,z);
            var joint=V(0,0,0);
            var end=outer?V(.178f,-.024f,-.018f):V(Wrist.x,Wrist.y,Wrist.z);
            var mid=outer?V(.094f,.008f,.022f):V(.108f,.036f,-.059f);
            var down=outer?Iron:lapis;
            m.Ball(joint,new(.023f,.023f,.028f),Brass,8);
            m.Curve(joint,mid,end,.028f,.015f,down,6,7);
            m.Curve(joint+U*.018f,mid+U*.018f,end+U*.014f,.005f,.003f,Gold,5,5);
            for(int j=0;j<=10;j++)
            {
                float f=j/10f;
                var rise=Vector3.Lerp(joint,end,f);
                var tip=outer?V(.061f+.286f*Sin(f*1.48f),-.092f+.047f*f,-.211f+.196f*Pow(f,1.72f)):
                    V(.054f+.227f*f,-.029f-.026f*f,-.146f-.038f*Sin(f*PI*.641f));
                var bow=Vector3.Lerp(rise,tip,.57f)+U*.023f;
                Plume(m,rise,bow,tip,outer?V(1-f,0,f):E,
                    outer?.027f:.021f,j%2==0?Ink:lapis,j%3==1);
                Plume(m,rise+U*.009f,bow+U*.017f,Vector3.Lerp(bow,tip,.163f),
                    outer?V(1-f,0,f):E,.024f,j%3==1?Iron:lapis);
            }
            return m.Bake(outer?"Primaries":"Coverts");
        }
    }
}
