using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    // The observatory's oldest navigators. A logarithmic ammonite shell
    // grows around a living siphon. Every chamber has its own nacre lip.
    static Vector3 Augur(Shape shell,Shape siphon,System.Action<Shape,Vector3,string> mount)
    {
        Color alabaster=new(.786f,.602f,.384f,.47f),stripe=new(.196f,.048f,.02f,.56f),
            turquoise=new(.032f,.343f,.324f,.85f),ink=new(.019f,.024f,.043f,.97f),
            jet=new(.057f,.067f,.146f,.89f),gold=new(.568f,.328f,.09f,.81f);
        bool far=shell.Reduced;
        const float end=-.5f*PI;
        float Spiral(float a)=>.89f*Exp(.139f*(a-end));
        Vector3 Coil(float a,float b,float d=1)
        {
            float r=Spiral(a);
            float scallop=1+.032f*Sin(27*a+2.63f*Sin(b*2)+1.69f*Cos(b))+.019f*Cos(17*b-3*a);
            float z=Sin(b)*d*r*.498f*scallop;
            float radius=r*(1+.463f*d*Cos(b)*scallop);
            return new(Cos(a)*radius,1.092f+Sin(a)*radius,z);
        }
        float Opening(float b)=>end+.17f*Sin(b+.54f)+.061f*Sin(3*b);
        shell.Surface(53,286,true,(u,t)=>Coil(Lerp(end-15.81f,Opening(u*Tau),t),Tau*u),alabaster,null,true,
            (u,t)=>{
                float b=u*Tau,a=Lerp(end-15.81f,Opening(b),t);
                float ripple=27*a+2.63f*Sin(2*b)+1.69f*Cos(b);
                float band=SmoothStep(0,1,(Sin(ripple*.51f)+.37f*Cos(b*12)+.17f*Sin(ripple*2.5f))*.91f);
                return Dye(Color.Lerp(alabaster,stripe,band),.84f+.196f*Sin(ripple)+.053f*Sin(57*b-a));
            });
        // The old growth chambers tighten into a chipped umbilicus.
        shell.Ball(new(0,1.092f,0),new(.166f,.171f,.095f),Dye(stripe,.41f),17);
        for(int j=0;j<12;j++)
        {
            float a=j*.5236f;
            var p=new Vector3(.118f*Cos(a),1.092f+.124f*Sin(a),0);
            shell.Ball(p,new(.058f,.031f,.093f),Dye(alabaster,.41f+Grain(j)*.37f),13,Quaternion.Euler(0,0,51+j*30));
        }
        for(int j=0;j<43;j++)
        {
            float a=end-j*.218f;
            float r=Spiral(a);
            Vector3 Partition(float u,float d)
            {
                float b=u*Tau;
                return Coil(a+Opening(b)-end,b,d);
            }
            shell.Seam(u=>Partition(u,1),51,(j==0?.058f:.019f)*r,j%5==0?gold:alabaster,7);
            if(!far)
                shell.Seam(u=>Partition(u,.97f),38,.031f*r,Dye(stripe,.71f),7);
            // A keeled row of eroded, slanting blades along the outer rim.
            for(int s=-1;s<=1;s+=2)
            {
                float n=Grain(j*11+s),h=s*(.374f+.164f*n);
                var p=Coil(a,h,.91f);
                var edge=Coil(a-.052f,h,1.257f);
                var tip=Coil(a-.207f,h*.57f,1.41f+.69f*n);
                shell.Curve(p,edge,tip,.082f*r,.001f,alabaster,11,9);
                shell.Curve(p,edge*.32f+p*.68f,edge,.09f*r,.05f*r,gold,7,9);
                if(far || j>27)continue;
                for(int k=0;k<7;k++)
                {
                    float v=.11f+.473f*Grain(k*j+17);
                    var basePoint=Coil(a-.047f*k,Sign(s)*(1.04f+.34f*v),.984f);
                    var crown=basePoint+new Vector3(.033f*Sin(k),.031f*Cos(k),.082f*s)*r*v;
                    shell.Spindle(basePoint,crown,.029f*r,.018f*r,alabaster,8);
                    shell.Ball(crown,new Vector3(.015f,.015f,.007f)*r,turquoise,8);
                }
            }
        }
        // Narrow collars around the aperture turn into flutes along the
        // siphon. Its split tip closes like three leaves of a camera iris.
        var socket=new Vector3(.061f,.246f,.206f);
        Carve(siphon,jet,.46f,new(-.397f,.148f,.17f,.123f),new(-.072f,.391f,.342f,.012f),
            new(.203f,.433f,.34f,-.021f),new(.44f,.306f,.253f,.049f),
            new(.537f,.189f,.186f,.088f),new(.621f,.156f,.144f,.122f));
        for(int i=0;i<23;i++)
        {
            float a=i*Tau/23;
            Vector3 Lip(float t)
            {
                float angle=a+1.03f*t;
                float r=.354f+.074f*Sin(t*5)-.132f*t*t;
                return new(Cos(angle)*r,Sin(angle)*r*.804f+.11f*t*t,.607f*t-.047f);
            }
            siphon.Seam(Lip,19,.021f,i%3==0?turquoise:ink,7);
        }
        siphon.Ball(new(0,.128f,.593f),new(.149f,.154f,.139f),ink,18);
        for(int k=0;k<3;k++)
        {
            float a=k*Tau/3;
            Vector3 Mandible(float u,float t)
            {
                float h=a+u*1.96f+.64f*t;
                float r=.196f+.059f*Sin(t*PI)-.173f*t*t-.044f*Cos(u*Tau);
                return new(Cos(h)*r,.12f+Sin(h)*r,.509f+t*(.207f+.158f*Sin(PI*u)));
            }
            siphon.Surface(17,19,false,Mandible,gold,(u,t)=>.82f+.17f*Sin(u*34)+.17f*t);
            siphon.Seam(t=>Mandible(.5f,t),16,.013f,alabaster);
        }
        // Two trailing trains and two forward searching feelers are posed
        // independently. Fine filaments trail their heavier ink-filled tips.
        for(int s=-1;s<=1;s+=2)
        {
            var train=new Shape(far);
            for(int k=0;k<16;k++)
            {
                float q=Grain(17*k+s),l=1.09f+1.43f*q;
                Vector3 Strand(float t)
                {
                    float bend=Sin(t*6+k*1.73f)*(.034f+.107f*t);
                    return new(s*(t*(.49f+.84f*q)+bend),-.61f*Sin(t*2.92f)+bend-.096f*q,-l*t+.051f*Cos(5*k));
                }
                var point=Strand(1);
                train.Seam(Strand,26,k%3==0?.026f:.012f,k%4==0?turquoise:ink,7);
                train.Curve(point,(point-Strand(.863f))*.49f+point,point+new Vector3(.011f*s,.121f,-.397f),
                    .021f,.00045f,jet,14,5,.101f);
                if(k%5==0)
                    for(int j=2;j<21;j++)
                    {
                        float f=j/22f,r=.033f+.014f*Sin(f*PI);
                        train.Ball(Strand(f),new(r,.83f*r,1.35f*r),j%4==0?gold:jet,11);
                    }
            }
            mount(train,socket+new Vector3(.21f*s,.012f,-.241f),"Train");

            var feeler=new Shape(far);
            Vector3 Curl(float t)
            {
                float a=7.23f*t;
                float r=.603f*(1-.846f*t);
                return new(s*(.763f-r*Cos(a))-.14f*s,.103f*t-r*Sin(a),.667f*t+.172f*Sin(t*PI));
            }
            // The abraded outer side shows pale bays between fine ridges.
            // Inside the curl, suckers dwindle to pinholes toward the tip.
            Vector3 Inward(float t)=>Vector3.Cross(Vector3.forward,Curl(t+.001f)-Curl(t-.001f)).normalized*s;
            float Girth(float t)=>(.132f-.108f*t)*(1+.069f*Sin(39*t+s)-.31f*Gauss((t-.37f-.08f*s)*41));
            Vector3 Hide(float u,float t)
            {
                float a=u*Tau+.51f*Sin(t*6+s);
                float r=Girth(t)*(1+.061f*Cos(7*a+6*t)+.066f*Sin(69*t+2*Cos(a*4)));
                return Curl(t)+r*(Inward(t)*Cos(a)+Vector3.forward*Sin(a));
            }
            feeler.Surface(27,113,true,Hide,jet,null,s>0,(u,t)=>{
                float n=.73f+.19f*Sin(146*t-3*Sin(u*Tau))+.23f*Cos(7*Tau*u+41*t);
                float wear=Gauss(42*(t-.367f-.08f*s)+1.7f*Sin(u*Tau))+.75f*Gauss(119*(t-.69f)+2*Sin(3*u*Tau));
                return Dye(Color.Lerp(jet,alabaster,.68f*wear),n);
            });
            for(int j=0;j<(far?12:46);j++)
            {
                float t=.061f+Grain(j*17+s)*.821f;
                float u=.22f+.55f*Grain(j*31);
                float r=Girth(t)*(.071f+.17f*Grain(j*4));
                var scar=Hide(u,t);
                var scarEnd=Hide(u+.13f,t+.023f);
                feeler.Curve(scar,Hide(u+.059f,t+.016f),scarEnd,r,.001f,j%4==2?Dye(alabaster,.59f):ink,8,5);
            }
            for(int i=0;i<34;i++)
            {
                float t=i/34f;
                var p=Curl(t);
                var normal=Inward(t);
                float r=Girth(t)*(.41f+.17f*Grain(i*s));
                var tilt=Quaternion.FromToRotation(Vector3.up,(normal+Vector3.forward*.58f).normalized);
                var cup=p+normal*Girth(t);
                var patina=Dye(i%5==0?gold:turquoise,.42f+.43f*Grain(i-8));
                feeler.Ball(cup,new(r,.74f*r,r),patina,12,tilt);
                feeler.Ball(cup+tilt*Vector3.up*(.67f*r),new(.68f*r,.16f*r,.68f*r),ink,10,tilt);
                if(i<16 && i%4!=1)
                    feeler.Curve(p-normal*.072f,p-normal*.18f,p-normal*(.19f+.13f*Grain(i))+Vector3.back*.104f,
                        .037f,.0007f,i%3==0?Dye(alabaster,.57f):ink,9);
            }
            feeler.Ball(Curl(1),new(.024f,.024f,.023f),turquoise);
            mount(feeler,socket+new Vector3(.26f*s,.02f,.238f),"Feeler");
        }
        // The tide is a single instanced mesh, only visible during an attack.
        // Its unit radius is scaled by the same function as the damage test.
        var tide=new Shape(far);
        Color salt=new(2.162f,2.65f,2.38f,.56f);
        for(int j=0;j<216;j++)
        {
            float a=j*Tau/216;
            float h=.141f+.394f*Grain(j*13)+.164f*Cos(a*21);
            var radial=new Vector3(Cos(a),0,Sin(a));
            var p=radial*(.986f+.029f*Grain(j));
            var tip=p+Vector3.up*h+radial*.042f;
            tide.Spindle(p-Vector3.up*.076f,tip,.019f,.001f,j%5==0?salt:alabaster,5);
        }
        tide.Seam(t=>new Vector3(Cos(t*Tau),.071f,Sin(t*Tau)),128,.013f,salt,5);
        mount(tide,new(0,-.94f,0),"Brine");
        return socket;
    }
}
