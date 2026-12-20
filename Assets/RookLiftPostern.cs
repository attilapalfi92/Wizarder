using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;
using LiftKit=RookLift;

internal static partial class Rookery
{
    internal sealed partial class Works
    {
        internal void Lift()
        {
            var bearings=new Part[4];
            for(int j=0;j<4;j++)
            {
                int s=j<2?-1:1;
                float x=j%2==0?69.326f:71.38f;
                var leg=new Masonry();
                Pier(leg,default,3.87f,.336f);
                leg.Block(U*3.962f,new(.878f,.188f,.94f),Stone);
                leg.Block(U*4.089f,new(.921f,.066f,.988f),Brass);
                bearings[j]=Place(leg,LiftKit.Jamb,P(x,-38+s*3.014f),4);
            }

            // The track runs behind the bolt and clears the crossbeam
            // beneath the raised road. Both leaves slide in the open slot.
            var m=new Masonry();
            m.Block(default,new(.474f,.287f,9.82f),Basalt);
            m.Block(U*.17f,new(.553f,.07f,9.91f),Gold);
            m.Block(-E*.245f,new(.031f,.094f,9.847f),Brass);
            for(int s=-1;s<=1;s+=2)
            {
                m.Block(-E*.022f+N*(3.014f*s)+U*.177f,new(2.36f,.21f,.61f),Iron);
                m.Block(-E*.022f+N*(3.014f*s)+U*.306f,new(2.41f,.054f,.648f),Chalk);
                for(int j=0;j<8;j++)
                {
                    float p=(.18f+j*.615f)*s;
                    Rod(m,N*p-E*.257f,N*p-E*.288f,.048f,.04f,j==0?Amber:Gold,6);
                }
            }
            var track=Place(m,LiftKit.Guide,P(70.4f,-38,-.513f),4,null,Mat.Iron);
            props.buildings.CarryBetween(track,2,bearings);

            // A side bolt pivots against the south jamb. Its seal remains
            // reachable even if a leaf has been knocked out separately.
            m=new Masonry();
            m.Block(E*.08f+N*1.381f,new(.099f,.178f,2.782f),Iron);
            m.Block(E*.021f+N*1.38f,new(.032f,.049f,2.55f),Gold);
            for(int j=1;j<=5;j++)
                m.Block(N*(j*.431f)+E*.039f,new(.155f,.239f,.059f),Brass);
            Rod(m,-E*.72f,E*.106f,.142f,.142f,Iron,12);
            Rod(m,-E*.66f,-E*.235f,.267f,.183f,Brass,10);
            Rod(m,-E*.729f,-E*.815f,.112f,.086f,Amber,8);
            var tumbler=N*2.723f;
            Rod(m,tumbler+E*.027f,tumbler+E*.12f,.488f,.41f,Brass,16);
            Rod(m,tumbler+E*.003f,tumbler+E*.029f,.395f,.41f,Iron,16);
            Ring(m,tumbler,N,U,.256f,.274f,.014f,Verdigris,16);
            for(int j=0;j<16;j++)
            {
                float angle=(j+.5f)*PI/8;
                var spoke=N*Cos(angle)+U*Sin(angle);
                var pin=tumbler+spoke*.449f;
                Rod(m,pin+E*.038f,pin+E*.005f,.023f,.018f,j%2==0?Gold:Iron,6);
                if(j%2==0)Rod(m,tumbler+spoke*.127f,tumbler+spoke*.238f,.026f,.011f,Brass,5);
            }
            Rod(m,tumbler+E*.01f,tumbler-E*.01f,.116f,.083f,Brass,8);
            Rod(m,tumbler-E*.007f,tumbler-E*.017f,.058f,.047f,Ink,6);
            var bolt=Place(m,LiftKit.Pawl,LiftKit.BoltPivot,3,bearings[0],Mat.Iron);
            var wax=Place(StampFace(),LiftKit.Wax,LiftKit.Stamp,1,bolt,Mat.Glass);

            var span=Place(BridgeLeaf(),LiftKit.Board,LiftKit.Pivot,5,null,Mat.Wood);
            var pair=new LiftKit.Side[2];
            var towers=new Part[2];
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                var parts=new LiftKit.Side();
                pair[i]=parts;
                parts.door=Place(ShutterLeaf(s),LiftKit.Leaf,LiftKit.LeafAt(s),4,track,Mat.Wood);
                parts.rail=Place(BridgeCheek(s),LiftKit.Edge,LiftKit.Pivot,2,span,Mat.Iron);
                towers[i]=LiftTower(s,parts);
            }
            props.buildings.CarryBetween(span,1,towers);
            Drawbridge=LiftKit.Install(props,span,bolt,wax,pair);
        }

        // Faceted vermilion wax with a hot point of light in the signet.
        // A wing engraved here recurs on the back of the raised road.
        static Masonry StampFace()
        {
            var m=new Masonry();
            Rod(m,E*.036f,-E*.082f,.421f,.409f,Wax,19);
            Ring(m,-E*.074f,N,U,.364f,.427f,.084f,Wax,19);
            for(int i=0;i<4;i++)
            {
                float t=i*PI*.5f;
                Ring(m,-E*.099f,N,U,.307f,.331f,.051f,Ruby,8,t+.119f,PI*.5f-.238f);
                var pin=(N*Cos(t)+U*Sin(t))*.322f;
                Rod(m,pin-E*.079f,pin-E*.127f,.035f,.026f,Gold,4);
            }
            for(int i=-2;i<=2;i++)
            {
                float n=i*.122f;
                var start=N*n-U*.303f;
                var end=start-E*.045f-U*(i%2==0?.137f:.244f+i*.046f);
                Rod(m,start,end,.064f,.021f,Wax,6);
                Rod(m,end+U*.039f,end-U*.011f,.021f,.032f,Wax,7);
            }
            LetterWings(m,-E*.103f,N,U,-E,.293f);
            Rod(m,-E*.098f,-E*.142f,.089f,.063f,Ruby,8);
            return m;
        }

        static void LetterWings(Masonry m,Vector3 p,Vector3 right,Vector3 up,Vector3 face,float r)
        {
            var d=face*r*.083f;
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 Mark(float x,float y)=>p+(right*(side*x)+up*y)*r;
                for(int j=0;j<3;j++)
                {
                    float x=1-j*.171f,y=.43f-j*.309f;
                    var a=Mark(.094f,.144f-j*.111f);
                    var b=Mark(x*.69f,y+.107f);
                    Solid(m,j==1?Brass:Gold,d,a,b,Mark(x,y+.136f),
                        Mark(x*.851f,y-.125f),Mark(.142f,-.029f-j*.127f));
                    Rod(m,a+d,b+d,.016f*r,.009f*r,Gold,5);
                }
            }
            Solid(m,Gold,d,p+up*(r*.46f),p+right*(r*.194f),p-up*(r*.7f),p-right*(r*.194f));
        }

        static Masonry ShutterLeaf(int sign)
        {
            var m=new Masonry();
            var outwards=N*sign;
            m.Block(U*1.976f,new(.233f,3.616f,2.357f),Oak);
            for(int j=0;j<7;j++)
            {
                var p=outwards*((j-3)*.337f);
                m.Block(p+U*1.963f-E*.124f,new(.027f,3.549f,.315f),j%3==0?Oak:Elm);
                if(j%2==1)continue;
                m.Block(p+U*2.15f-E*.145f,new(.028f,2.931f,.043f),Brass);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var f=E*i;
                for(int j=0;j<3;j++)
                {
                    var p=f*.164f+U*(j==0?.402f:j==1?1.539f:3.41f);
                    m.Block(p,new(.074f,.177f,2.296f),Iron);
                    for(int k=-2;k<=2;k++)
                    {
                        var pin=p+N*(k*.415f);
                        Rod(m,pin+f*.036f,pin+f*.07f,.051f,.042f,Brass,6);
                    }
                }
                Band(m,f*.144f+U*1.665f+outwards*1.009f,
                    f*.144f+U*3.308f-outwards*1.01f,(-outwards*.114f-U*.142f),f*.051f,Iron);
            }
            m.Block(U*1.979f-outwards*1.074f,new(.342f,3.628f,.134f),Brass);
            m.Block(U*3.756f,new(.366f,.108f,2.373f),Iron);
            m.Block(U*.217f,new(.369f,.148f,2.373f),Brass);
            return m;
        }
    }
}
