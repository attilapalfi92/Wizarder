using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    // A blind filter feeder. Two broad plates share a hinge deep in the
    // throat. Their combs interleave on closure and part around the tongue.
    static Vector3 Sluice(Transform root,Material mat,Shape body,Shape skullPlate,System.Action<Shape,Vector3,string> mount)
    {
        bool far=body.Reduced;
        Color back=new(.039f,.063f,.051f,.73f),speck=new(.268f,.177f,.054f,.63f),
            chin=new(.267f,.196f,.103f,.62f),mouth=new(.127f,.012f,.011f,.79f),
            frill=new(.428f,.104f,.031f,.47f),toe=new(.077f,.091f,.058f,.71f),
            rot=new(.036f,.009f,.012f,.78f),enamel=new(.529f,.413f,.239f,.51f);
        var hinge=new Vector3(0,.773f,.33f);
        var rings=new Vector4[]{
            new(-1.36f,.084f,.01f,.343f),new(-1.16f,.361f,.253f,.421f),new(-.78f,.604f,.452f,.603f),
            new(-.31f,.752f,.581f,.719f),new(.046f,.82f,.508f,.696f),new(.354f,.681f,.38f,.724f),
            new(.47f,.487f,.213f,.728f),new(.51f,.018f,.023f,.762f)};
        Vector3 Flank(float a,float t)
        {
            var p=Shape.Profile(rings,t);
            float r=1+.018f*Sin(31*t+2*a)+.026f*Cos(7*a-t*9);
            return new(p.y*Cos(a)*r,p.w+p.z*Sin(a)*r,p.x);
        }
        body.Surface(58,59,true,(u,t)=>Flank(u*Tau,t),back,null,true,
            (u,t)=>Dye(Color.Lerp(chin,back,SmoothStep(0,1,(Sin(u*Tau)+.66f)*2)),.86f+.13f*Sin(u*23+t*21)));
        // Raised lateral lines run from the sound pits down to the haunches.
        for(int s=-1;s<=1;s+=2)
        for(int j=0;j<6;j++)
        {
            float latitude=.2f*j+.051f;
            float angle=s<0?PI-latitude:latitude;
            body.Seam(t=>Flank(angle+.061f*Sin(17*t+j),.14f+.674f*t),33,
                .021f+j*.003f,j==0?speck:Dye(back,1.1f+j*.11f),7);
        }
        for(int j=0;j<(far?72:427);j++)
        {
            float a=Grain(j*3+12)*3.62f-.23f,t=.12f+.65f*Grain(j*7);
            var p=Flank(a,t);
            float d=.016f+.052f*Pow(Grain(73*j),2);
            var q=Quaternion.Euler(0,0,a*Rad2Deg);
            body.Ball(p,new(.72f*d,d,d*1.26f),j%5==0?speck:Dye(back,.82f+Grain(j)),10,q);
            if(j%4==0)body.Ball(p+q*Vector3.right*(.66f*d),new(.11f*d,.53f*d,.68f*d),pitch,9,q);
        }
        // Collapsible orange sound vanes behind the mouth, each stretched
        // across a comb of flexible, branching rays.
        for(int s=-1;s<=1;s+=2)
        {
            var fin=new Shape(far);
            Vector3 Fan(float u,float t)
            {
                float a=Lerp(-.53f,1.32f,u),flute=.08f*Cos(11*Tau*u);
                float r=t*(.55f+.31f*Sin(PI*u)+.076f*Cos(5*PI*u)+flute*Pow(t,5));
                return new(s*(.105f+r)*Cos(a),(.12f+r)*Sin(a),-r*(.35f+.3f*u+.92f*flute));
            }
            fin.Surface(89,13,false,Fan,frill,null,false,(u,t)=>
                Dye(Color.Lerp(back,frill,SmoothStep(0,1,t)),.83f+.25f*Cos(11*Tau*u)+.061f*Sin(40*t)));
            for(int k=0;k<=11;k++)
            {
                float u=k/11f;
                fin.Seam(t=>Fan(u,t),12,.016f,Dye(chin,.57f),6);
                var end=Fan(u,1);
                fin.Curve(Fan(u,.98f),end+(end-Fan(u,.73f))*.34f,end+new Vector3(.064f*s,.053f*u,-.137f),.018f,.001f,toe,9);
                if(!far)
                    fin.Seam(t=>Fan(u+.033f*t,.467f+.511f*t),11,.004f,frill,4);
            }
            mount(fin,new(.593f*s,.79f,.168f),"Vane");

            for(int pair=0;pair<2;pair++)
            {
                bool hind=pair==0;
                var thigh=new Shape(far);
                // Broad bent shanks and spreading paddles. Rig pivots sit
                // inside the pads, with a separate ankle for level contact.
                var socket=new Vector3((hind?.47f:.615f)*s,.647f,hind?-.613f:.193f);
                var knee=new Vector3((hind?.463f:.371f)*s,-.231f,hind?.264f:-.261f);
                var ankle=new Vector3((hind?.442f:.302f)*s,-.571f,hind?-.295f:.307f);
                Vector4 Node(Vector3 p,float radius)=>new(p.x,p.y,p.z,radius);
                float bulk=hind?.253f:.181f;
                Tendon(thigh,back,33,19,.31f,Node(-knee*.31f,bulk*.41f),Node(knee*.12f,bulk),
                    Node(.61f*knee+new Vector3(0,.076f,0),bulk*1.14f),Node(knee,bulk*.76f),
                    Node(Vector3.Lerp(knee,ankle,.48f),bulk*.69f),Node(ankle,bulk*.32f));
                thigh.Curve(knee*.41f+Vector3.up*.08f,knee+new Vector3(.22f*s,.041f,0),ankle,.091f,.047f,toe,19,10);
                thigh.Ball(ankle,new(.142f,.053f,.137f),toe,18);
                Vector3 Paddle(float u,float v)
                {
                    float a=Lerp(-.94f,1.096f,u);
                    float l=.41f+.053f*Cos(8*PI*u)-.09f*Abs(a);
                    return ankle+new Vector3(s*Sin(a)*(.081f+v*l),-.026f-.027f*v+.034f*v*Sin(u*4*PI),Cos(a)*l*v);
                }
                thigh.Surface(36,9,false,Paddle,chin,(u,t)=>.79f+.16f*Cos(u*8*PI));
                for(int j=0;j<=4;j++)
                {
                    float u=j*.25f;
                    var pad=Paddle(u,1);
                    thigh.Seam(t=>Paddle(u,t),13,.026f,back,7);
                    thigh.Ball(pad,new(.048f,.022f,.062f),speck,11);
                }
                for(int j=0;j<(far?9:36);j++)
                {
                    float t=Grain(j*s+4),r=.019f+.022f*Grain(12*j);
                    var p=knee*t+new Vector3(s*bulk*.72f,.106f*Sin(j*1.69f),bulk*.59f*Cos(j*1.69f));
                    thigh.Ball(p,new(r,r,r),j%3==0?speck:toe,9);
                }
                BeastRig.Mount(thigh,root,socket,mat,"Leg",Species.Maw,knee,ankle);
            }
        }
        // Upper and lower jaws each include their inside surface. A row
        // runs from the hinge, over the lip and back into the palate.
        for(int sign=-1;sign<=1;sign+=2)
        {
            var jaw=sign>0?skullPlate:new Shape(far);
            var hide=sign>0?back:Dye(chin,.46f);
            float Scar(float u)=>Gauss(46*(u-(sign>0?.417f:.579f)))+.68f*Gauss(31*(u-(sign>0?.716f:.25f)));
            Vector3 Arc(float u,float r,float h)
            {
                float a=(2*u-1)*1.705f;
                float x=Sin(a),z=Cos(a);
                float scab=.014f*Sin(24*a+sign)+.012f*Sin(45*a+4*r)+.011f*Sin(79*a+9*h);
                float lift=.067f*Cos(4*a+.72f*sign)+.041f*Sin(8*a)+.031f*Sin(12*a+sign);
                float tear=Scar(u)*(.18f-.45f*h);
                return new(.795f*x*(.56f+.44f*r)+.021f*Sin(a*7+3*r)+scab,
                    sign*(.043f+h+.056f*z+lift*r+scab+tear)+.031f*Sin(a*3),
                    .957f*r*z+.048f+.036f*Sin(6*a+sign*7)+.034f*Cos(13*a+4*h)+scab-tear*.47f);
            }
            var curve=new Vector4[]{
                new(.01f,.29f,0,0),new(.35f,.348f,0,0),new(.64f,.308f,0,0),new(.86f,.246f,0,0),
                new(.99f,.14f,0,0),new(1.014f,.059f,0,0),new(.996f,0),new(.964f,-.018f,0,0),
                new(.902f,.006f,0,0),new(.831f,.061f,0,0),new(.74f,.107f,0,0),new(.47f,.141f,0,0),new(.016f,.128f,0,0)};
            Vector3 Skin(float u,float t)
            {
                var q=Shape.Profile(curve,t);
                float sculpt=Sin(19*u+8*t)*.026f+Cos(71*u-4*t)*.018f+.011f*Sin(42*u+24*t);
                var p=Arc(u,q.x,q.y+sculpt);
                p.y+=sign*(.064f+.093f*Cos(15*u))*Sin(u*PI)*SmoothStep(1,0,t*2);
                return p;
            }
            jaw.Surface(161,51,false,Skin,hide,null,sign<0,(u,t)=>{
                float n=Sin(84*u+11*t)*Sin(42*t-12*u);
                var pigment=Color.Lerp(hide,rot,Scar(u)*1.38f+Max(0,n-.38f));
                pigment=Color.Lerp(pigment,mouth,SmoothStep(0,1,(t-.313f+.046f*Sin(u*41))*6));
                return Dye(pigment,(1.02f-.75f*Pow(t,2))*(.79f+.47f*n+.118f*Cos(40*t+11*u)));
            });
            // Pale receding tissue, split and curled at each tear. Break the
            // outer seam into separate strips, exposing the darker gum below.
            for(int k=0;k<41;k++)
            {
                float u=(k+.14f*Grain(k))/41,n=Grain(k*13+sign);
                var p=Skin(u,.392f);
                var q=Skin(u+.021f,.417f);
                var peel=new Vector3(.034f*Cos(k),-sign*(.022f+.086f*n*n),.029f);
                jaw.Curve(p,(p+q)*.5f+peel*.47f,q,.015f+.022f*n,.008f,
                    k%5==0?rot:Dye(gristle,.58f+.42f*n),9,8);
                if(n>.61f)jaw.Curve(p,p+peel,q+peel*1.17f,.018f,.0008f,k%2==0?rot:gristle,11,5,.017f);
            }
            for(int k=0;k<69;k+=far?2:1)
            {
                float u=(k+Grain(k+sign)*.74f)/69,n=Grain(k*7+sign);
                float l=(.048f+.238f*n+.079f*Pow(Sin(PI*u),4))*(sign>0?1:.74f);
                if(Scar(u)>.53f)l*=.24f;
                var p=Arc(u,.956f,0);
                var tint=Dye(enamel,.37f+.68f*Grain(k+71));
                float dx=.039f*Cos(k*1.17f)-.101f*p.x;
                jaw.Curve(p,p+new Vector3(dx*.12f,-sign*l*.63f,.052f*n),p+new Vector3(dx,-sign*l,-.022f-.073f*n),
                    .012f+.024f*n,.001f,tint,10,7);
                jaw.Ball(p,new(.019f,.031f,.023f),Dye(mouth,.56f+n),10);
                if(far)continue;
                jaw.Curve(Arc(u,.89f,.064f),p+new Vector3(-p.x*.08f,-sign*.021f,-.037f),
                    p+new Vector3(-p.x*.122f,-sign*l*.41f,-.136f),.012f,.001f,speck,6,5);
                if(k%4==0)
                    jaw.Curve(p,p+new Vector3(dx,-sign*l*.89f,.066f),p+new Vector3(dx*1.83f,-sign*l*1.62f,-.038f),
                        .008f,.001f,Dye(nacre,.58f),11,4,.025f);
            }
            // Broken bony struts and hairline vessels follow the exact skin
            // surface, with small colonies of hollow limestone barnacles.
            for(int j=0;j<23;j++)
            {
                float u=.012f+.97f*(j+.37f*Grain(j+sign))/23;
                float f=.062f+.126f*Grain(j*41);
                Vector3 Furrow(float t,float offset)=>Skin(u+offset*t+.006f*Sin(t*12+j),Lerp(f,.46f,t));
                float size=.019f+.024f*Grain(j*3+sign);
                jaw.Seam(t=>Furrow(t,0),25,size,Dye(j%3==0?gristle:hide,1.15f),7);
                if(far)continue;
                jaw.Seam(t=>Furrow(t,.024f),23,.008f,rot,5);
                jaw.Seam(t=>Furrow(t,-.027f),23,.005f,vein,5);
                var p=Furrow(.12f,0);
                if(sign>0 && j%4==1)
                    jaw.Curve(Furrow(.25f,0),p+new Vector3(.02f,.187f,-.06f),
                        p+new Vector3(.082f*Sin(j),.238f*Grain(j+45),-.313f),.071f,.002f,Dye(chin,.76f),14,9);
            }
            for(int j=0;j<(far?13:79);j++)
            {
                int seed=7*j+sign;
                float u=.499f+.272f*Sin(seed*5.61f)+.092f*Cos(j);
                float t=.139f+.179f*Grain(seed);
                var p=Skin(u,t);
                var n=new Vector3(.95f*Sin((u-.5f)*3),sign*.65f,Cos((u-.5f)*3)).normalized;
                var q=Quaternion.FromToRotation(Vector3.up,n);
                float r=.016f+.044f*Grain(seed*19);
                jaw.Ball(p,new(1.21f*r,r,r),j%3==1?rot:Dye(hide,1.76f),11,q);
                if(j%3!=1)continue;
                jaw.Surface(11,5,true,(v,h)=>{
                    float angle=v*Tau;
                    float radius=r*(1.07f-.53f*h+.11f*Cos(angle*5));
                    return p+q*new Vector3(Cos(angle)*radius,r*h*(1.73f+.16f*Sin(angle*5)),Sin(angle)*radius);
                },Dye(enamel,.46f),(v,h)=>.82f+.26f*Cos(v*Tau*5)+.21f*h);
                jaw.Ball(p+n*(r*1.46f),new(.56f*r,.16f*r,.56f*r),hollow,11,q);
            }
            for(int j=0;j<9;j++)
            {
                float r=.18f+j*.084f;
                jaw.Seam(u=>Arc(u,r,.131f-.052f*r),43,.017f,Dye(mouth,.6f+.08f*j),7);
            }
            for(int s=-1;s<=1;s+=2)
            {
                jaw.Ball(new(.61f*s,.19f*sign,.227f),new(.23f,.183f,.326f),rot,23);
                for(int j=0;j<9;j++)
                {
                    float h=.131f+.035f*j;
                    var edge=Skin(s<0?.136f:.864f,.074f+.031f*j);
                    var temple=new Vector3(.576f*s,h*sign,.154f);
                    jaw.Curve(temple,new(.99f*s,sign*(h-.156f),.292f),edge,.051f,.018f,
                        j%3==0?gristle:Dye(hide,1.43f),18,9);
                }
                if(sign<0)continue;
                for(int j=0;j<5;j++)
                {
                    var pit=new Vector3((.562f-.036f*j)*s,.318f+.029f*j,.391f-.062f*j);
                    var q=Quaternion.Euler(36,21*s,-28*s);
                    jaw.Ball(pit,new(.101f,.059f,.061f),speck,18,q);
                    jaw.Ball(pit+q*Vector3.up*.038f,new(.069f,.027f,.038f),pitch,18,q);
                }
            }
            if(sign<0)mount(jaw,hinge,"Jaw");
        }
        // Recess the rear wall of the mouth into the body. Do not let the
        // pale underside of the lower jaw shine through the combs.
        body.Ball(hinge+Vector3.forward*.143f,new(.669f,.367f,.111f),rot,27);
        var lash=new Shape(far);
        lash.Surface(28,59,true,(u,t)=>{
            float d=.081f+.052f*Gauss(6*t)+.081f*Gauss(21*(t-.95f))+.007f*Sin(124*t);
            d*=1-.92f*SmoothStep(0,1,(t-.97f)*33);
            return new(Cos(u*Tau)*d,Sin(u*Tau)*d*.71f+.144f*Sin(t*PI*1.59f),t);
        },sinew,(u,t)=>.87f+.18f*Sin(u*Tau*6+t*9)+.083f*Sin(t*124),true);
        for(int j=0;j<13;j++)
        {
            float a=j*Tau/13;
            var p=new Vector3(.116f*Cos(a),-.14f+.08f*Sin(a),.962f);
            lash.Curve(p,p+new Vector3(.113f*Cos(a),.12f*Sin(a),.037f),
                p+new Vector3(.128f*Cos(a),.141f*Sin(a),-.017f),.036f,.0008f,speck,11);
        }
        mount(lash,hinge,"Tongue");
        return hinge;
    }
}
