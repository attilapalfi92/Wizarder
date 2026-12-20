using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class Rookery
{
    internal sealed partial class Works
    {
        // A chased relief in the roundel. Quills, beak, bill tip and tail
        // stay separate in silhouette when seen from the road below.
        static void Rook(Masonry m,Vector3 centre,float size,bool carrying)
        {
            Vector3 Q(float z,float y,float x=0)=>centre+new Vector3(x,y,z)*size;
            void Spine(Vector3 a,Vector3 b,float r,float end,Color colour,int sides=9)=>
                Rod(m,a,b,size*r,size*end,colour,sides);
            Spine(Q(0,-.425f),Q(0,-.17f),.136f,.256f,Iron);
            Spine(Q(0,-.17f),Q(0,.147f),.255f,.221f,Ink);
            Spine(Q(0,.147f),Q(.093f,.293f),.234f,.161f,Iron);
            Spine(Q(.093f,.293f),Q(.147f,.477f),.156f,.21f,Ink);
            Spine(Q(.147f,.477f),Q(.157f,.608f),.21f,.084f,Iron);
            Spine(Q(.278f,.443f),Q(.563f,.403f,-.019f),.085f,.007f,Brass,6);
            Spine(Q(.278f,.484f),Q(.581f,.428f,-.019f),.081f,.012f,Gold,6);
            for(int s=-1;s<=1;s+=2)
            {
                Spine(Q(.223f,.505f,s*.158f),Q(.223f,.505f,s*.192f),.052f,.051f,Gold);
                Spine(Q(.223f,.505f,s*.187f),Q(.223f,.505f,s*.21f),.03f,.022f,Blue);
                Vector3 a=Q(.065f*s,.142f),b=Q(s*.586f,.671f),c=Q(.992f*s,.74f);
                Spine(a,b,.125f,.064f,Brass,7);
                Spine(b,c,.067f,.029f,Gold,6);
                for(int j=0;j<11;j++)
                {
                    float f=j/10f;
                    var anchor=Vector3.Lerp(b,a,f);
                    var tip=Q(s*Lerp(1.683f,.249f,Pow(f,1.46f)),.962f-1.44f*f-.147f*Sin(f*PI),.038f);
                    var mid=Vector3.Lerp(anchor,tip,.47f)-U*.037f*size;
                    var feather=(.106f-.038f*f)*size*U;
                    var d=E*(size*.073f);
                    Solid(m,j%2==0?Ink:Iron,d,anchor-feather,mid-feather,tip,mid+feather,anchor+feather);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var edge=E*((side+1)*.0365f*size);
                        Spine(anchor+edge,mid+edge,.023f,.016f,j%3==0?Gold:Verdigris,4);
                        Spine(mid+edge,tip+edge,.018f,.005f,j%3==0?Gold:Verdigris,4);
                    }
                }
            }
            for(int j=-3;j<=3;j++)
            {
                float f=j/3f;
                var root=Q(f*.086f,-.32f);
                var tip=Q(f*.459f,-1.12f+.19f*Abs(f),.083f);
                Spine(root,tip,.071f,.063f,j%2==0?Ink:Iron,6);
                Spine(tip,tip-U*size*.124f,.062f,.01f,Brass,6);
            }
            if(!carrying)return;
            Vector3 mail=Q(0,-.486f,-.249f);
            Band(m,mail-N*(size*.386f),mail+N*(size*.386f),U*(size*.345f),E*(size*.086f),Paper);
            for(int k=-1;k<=1;k+=2)
            {
                Spine(mail+Q(.376f*k,.16f,-.044f)-centre,mail+Q(0,-.049f,-.044f)-centre,.013f,.014f,Brass,5);
                Spine(Q(k*.138f,-.314f,-.136f),Q(k*.175f,-.369f,-.342f),.034f,.029f,Gold,5);
                Spine(Q(k*.175f,-.369f,-.342f),Q(k*.19f,-.445f,-.306f),.028f,.008f,Gold,5);
            }
            Spine(mail-E*(size*.047f),mail-E*(size*.082f),.09f,.091f,Wax,9);
        }

        void Pendant(Vector3 at,float chain,Part hook,bool warm,float scale=1)
        {
            var m=new Masonry();
            var drop=-U*chain;
            var colour=warm?Amber:Blue;
            Rod(m,default,drop,.029f*scale,.022f*scale,Iron,5);
            void Tier(float y,float top,float start,float end,Color tint,int n=6)=>
                m.Block(drop+U*(scale*(y+top)*.5f),new(2*start*scale,scale*(top-y),2*start*scale),tint,end/start,n);
            Tier(-.141f,0,.207f,.034f,Brass);
            Tier(-.219f,-.141f,.217f,.211f,Gold);
            Tier(-.757f,-.219f,.146f,.185f,colour);
            Tier(-.834f,-.757f,.167f,.19f,Brass);
            Tier(-1.063f,-.834f,.019f,.157f,Gold);
            for(int i=0;i<6;i++)
            {
                var spoke=(E*Cos((i+.5f)*Tau/6)+N*Sin((i+.5f)*Tau/6))*scale;
                Rod(m,drop+spoke*.176f-U*.791f*scale,drop+spoke*.221f-U*.167f*scale,.018f*scale,.022f*scale,Iron,5);
            }
            Part light=Place(m,Lantern,at,1,hook,Mat.Glass);
            var glass=new LanternGlass();
            var centre=drop-.49f*U*scale;
            glass.Add(centre,.822f*scale,.49f*colour,LanternGlass.Kind.Halo);
            glass.Attach(glow,light.obj.transform,11);
            lamps.Add(light,centre,(warm?2.289f:-2.13f)*scale);
        }
        void Sconce(Vector3 p,Vector3 outward,Part support,bool warm)
        {
            var m=new Masonry();
            Rod(m,default,outward*1.006f,.082f,.061f,Iron,6);
            Rod(m,-U*.611f,outward*.737f,.062f,.028f,Brass,6);
            Rod(m,outward*.954f-U*.078f,outward*.954f+U*.224f,.075f,.025f,Gold,6);
            var bracket=Place(m,Arm,p,2,support,Mat.Iron);
            Pendant(p+outward*.912f,.245f,bracket,warm);
        }
    }
}
