using UnityEngine;
using static UnityEngine.Mathf;

// The clerk has no arms left. Nerves spilling from a swollen, asymmetric
// cranium reach the ground on either side of a narrow walking rib cage.
internal static partial class CreatureArt
{
    // Longitude, latitude, half width, lid tilt. Orient all the sockets in
    // the surface frame so a side or rear view still reveals watching eyes.
    static readonly Vector4[] sockets={
        new(0,2,.218f,-11), new(-34,10,.134f,16),new(29,19,.128f,-31),
        new(-16,32,.123f,-15),new(7,49,.082f,26),new(60,8,.147f,-41),
        new(-59,31,.103f,42),new(-63,-4,.151f,19),new(-27,-22,.108f,-29),
        new(6,-29,.157f,4),new(34,-8,.091f,30),new(56,-29,.102f,-8),
        new(97,22,.153f,12),new(-98,1,.126f,-33),new(-127,37,.087f,19),
        new(140,-11,.129f,26),new(-148,-18,.145f,-51),new(176,14,.184f,-19),
        new(92,57,.119f,33)
    };
    static readonly Color marrow=new(.622f,.32f,.189f,.49f),
        blister=new(.332f,.079f,.053f,.82f), livid=new(.071f,.012f,.025f,.67f);
    static Vector3 Cerebrum(Vector3 n)
    {
        float r=1+.052f*Sin(n.y*12+n.x*4)+.046f*Cos(n.x*9-n.z*7)+.048f*Sin(n.z*14+n.y*6);
        return new(.81f*r*n.x-.11f*n.y,.704f*r*n.y+.069f*n.x,.654f*r*n.z-.077f*n.y);
    }
    // The cornea and socket share a drooping boundary. The upper corner
    // pulls toward scar tissue while fluid weighs down the lower lid.
    static Vector3 Globe(int j,float x,float y)
    {
        float sag=.157f+.112f*Sin(j*3.47f);
        float droop=y*(.87f+.146f*Sin(j*2.4f)+.137f*x*Cos(j)-.071f*Cos(5*x+j))-
            sag*(1-x*x)+.046f*Sin(j+5*x);
        return new(x+.071f*y*Sin(j+x*2),droop,.571f+.52f*Sqrt(Max(0,1-x*x-y*y)));
    }
    static void Eyes(Transform head,Material mat,bool reduced)
    {
        var eyes=new Shape(reduced);
        for(int j=0;j<sockets.Length;j++)
        {
            var site=sockets[j];
            var q=Quaternion.Euler(-site.y,site.x,site.w);
            var normal=q*Vector3.forward;
            var at=Cerebrum(normal);
            // Pack independent aperture coordinates into the vertex colour.
            eyes.Surface(28,15,false,(u,v)=>{
                float x=u*2-1,y=(v*2-1)*.76f*Sqrt(Max(0,1-x*x));
                return at+q*Globe(j,x,y)*site.z;
            },Color.white,null,true,(u,v)=>new Color(u,v,j*.051f,1));
        }
        var glass=eyes.Mount(head,Vector3.zero,mat,"Corneas");
        glass.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Vector3 Watchman(Transform root,Material mat,Shape trunk,Shape head)
    {
        bool far=head.Reduced;
        Vector3 Lobe(float a,float h)=>Cerebrum(new(Sin(a)*Cos(h),Sin(h),Cos(a)*Cos(h)));
        head.Surface(99,58,true,(u,v)=>Lobe(u*Tau,(v-.5f)*PI),blister,
            (u,t)=>.71f+.22f*Cos(18*Tau*u+8*Sin(t*17)));
        // Folds meander over the occiput. Keep the deeper tissue visible
        // between lobes and wrap branching vessels along the same surface.
        for(int j=0;j<37;j++)
        {
            float a=j*Tau/37,phase=j*1.43f,depth=.016f+.038f*Grain(j);
            Vector3 Ridge(float t,float off)
            {
                float h=Lerp(-1.38f,1.48f,t)+.08f*Cos(21*t+phase);
                return Lobe(a+off+.064f*Sin(34*t+phase)+.133f*Cos(t*11),h);
            }
            head.Seam(t=>Ridge(t,0),66,depth,Dye(j%4==0?marrow:blister,.58f+.58f*Grain(j+8)),7);
            if(far)continue;
            head.Seam(t=>Ridge(t,.038f)*1.045f,63,.011f,j%3==0?livid:sinew,5);
            for(int k=0;k<8;k++)
            {
                float t=Grain(j*137+k);
                var p=Ridge(t,.089f);
                var radius=.035f+.073f*Grain(89*j-k);
                head.Ball(p,new(radius*.61f,radius,radius*.58f),j%2==0?sinew:livid,10,Quaternion.Euler(k*27,j*7,33));
            }
        }
        for(int j=0;j<sockets.Length;j++)
        {
            var site=sockets[j];
            var q=Quaternion.Euler(-site.y,site.x,site.w);
            var at=Cerebrum(q*Vector3.forward);
            float r=site.z;
            head.Ball(at-q*Vector3.forward*(.16f*r),new Vector3(1.31f,1.13f,.87f)*r,livid,18,q);
            Vector3 Lid(float u,float t)
            {
                float a=Tau*u,x=Cos(a),y=Sin(a);
                var rim=Globe(j,x,.76f*y);
                float bag=.21f*Max(0,-y)*(.67f+.42f*Sin(j*1.6f+a*3));
                float width=.64f+.203f*Cos(a*3+j)+.121f*Sin(9*a+j)+bag;
                float pull=t*(.96f+.18f*Sin(14*t+a*2+j))-.064f;
                float furrow=.074f*Sin(16*t+2*Sin(4*a+j)+4*bag)+.041f*Cos(27*a+7*t+j);
                float mound=.121f*Sin(PI*Min(1,t*3))+.069f*Cos(a*7+j);
                rim.x+=pull*(x*width+.17f*y);
                rim.y+=pull*y*(width+.29f)-bag*Sin(t*PI);
                rim.z+=mound+furrow*Sin(t*PI)-1.18f*t*t+.025f;
                return at+q*rim*r;
            }
            head.Surface(52,17,true,Lid,sinew,null,false,(u,t)=>{
                float a=u*Tau;
                float fold=.73f+.15f*Sin(a*14+4*t+j)+.14f*Cos(t*16+Sin(4*a+j));
                float bruise=.16f+.41f*Sin(a*4+j)+.131f*Sin(a*21+9*t)+.37f*t;
                var flesh=Color.Lerp(blister,marrow,SmoothStep(0,1,bruise));
                return Dye(Color.Lerp(livid,flesh,SmoothStep(0,1,6*t)),fold);
            });
            if(far)continue;
            for(int k=0;k<21;k++)
            {
                float t=(k+.91f*Grain(j*41+k))/21;
                var start=Lid(t,.142f);
                float n=Grain(j*71+k);
                if(k%3==0)
                    head.Seam(f=>Lid(t+.036f*Sin(f*6+j),.14f+.63f*f),11,.014f*r,livid,4);
                if(t<.5f && n>.37f)
                {
                    var v=q*new Vector3(Cos(Tau*t),Sin(Tau*t),.31f);
                    head.Curve(start,start+q*Vector3.forward*(.32f*r),start+v*(n*.61f*r)+q*Vector3.forward*(.17f*r),
                        .023f*r,.00036f,livid,7,4);
                }
                if(t>.57f && n>.68f)
                {
                    var p=Lid(t,.36f);
                    var drip=q*new Vector3(.12f*Sin(k),-.21f-.71f*n,.14f)*r;
                    head.Curve(p,p+drip*.46f+q*Vector3.forward*(r*.12f),p+drip,.019f*r,.001f,livid,9,5,.011f);
                }
            }
        }

        // Two articulated hanks of muscle curl forwards to seize. Fine,
        // slack threads anchored at the temples continue to drift between steps.
        for(int s=-1;s<=1;s+=2)
        {
            var hank=new Shape(far);
            for(int k=0;k<12;k++)
            {
                float a=k*2.4f;
                float x=.099f*Cos(a),z=.114f*Sin(a);
                float length=1.38f+.75f*Grain(k*s+37);
                var tint=k%4==0?marrow:k%3==0?livid:blister;
                Tendon(hank,tint,30,9,.91f,new(x,-.015f,z,.046f),
                    new(x+.14f*s,-.34f,z-.17f,.05f),new(x+.21f*s,-.67f,z-.034f,.037f),
                    new(x-.027f*s,-1.04f,z+.13f,.031f),new(x+.076f*s,-length*.84f,2*z+.24f,.022f),
                    new(x+.211f*s,-length,2*z+.31f,.012f),new(x+.292f*s,-length+.059f,2*z+.44f,.0008f));
                if(far)continue;
                for(int j=0;j<4;j++)
                {
                    var end=new Vector3((.12f+Grain(k*j)*.24f)*s,-length+.065f*j,z-.27f*Grain(87*k+j));
                    hank.Curve(new(x,0,z),new(s*(.15f+.67f*Grain(k*j+s)),-.65f,-.3f),end,.009f,.0006f,
                        j==0?marrow:livid,23,4,.088f);
                }
            }
            hank.ShadeFolds();
            hank.Mount(root,new(.595f*s,2.39f,-.096f),mat,"Tress");

            var foot=new Shape(far);
            // A forward kneecap, a constricted ankle and a spread of long
            // nibs poised on the ground. The ink-black ends leave the shin pale.
            Tendon(foot,marrow,41,19,.57f,new(0,.096f,0,.022f),new(0,0,0,.136f),
                new(s*.046f,-.228f,.108f,.096f),new(.083f*s,-.45f,.235f,.048f),
                new(.093f*s,-.592f,.302f,.088f),new(.083f*s,-.776f,.188f,.062f),
                new(.036f*s,-1.053f,.031f,.027f),new(.041f*s,-1.157f,-.054f,.051f));
            foot.Curve(new(0,0,-.068f),new(.094f*s,-.324f,-.031f),new(.091f*s,-.592f,.302f),.071f,.032f,livid,17);
            for(int k=0;k<4;k++)
            {
                var toe=new Vector3(.041f*s,-1.157f,-.054f);
                float u=(k-1.5f)*.053f;
                Tendon(foot,pitch,14,8,.47f,new(toe.x,toe.y+.087f,toe.z+.045f,.027f),
                    new(toe.x+u*.5f,-1.166f,toe.z,.034f),new(toe.x+u,-1.208f,toe.z+.092f,.021f),
                    new(toe.x+u*1.36f,-1.255f,toe.z+.284f-.047f*Abs(k-1),.002f));
            }
            for(int k=0;k<7;k++)
            {
                float f=k/6f;
                foot.Curve(new(.12f*s,-.56f,.301f),new(.24f*s,-.576f-.18f*f,.21f),
                    new((.153f+.12f*f)*s,-.63f-.33f*f,.077f-.17f*f),.017f,.0007f,marrow,11);
            }
            BeastRig.Mount(foot,root,new(.143f*s,1.269f,-.034f),mat,"Leg",Species.Witness,
                new(.093f*s,-.592f,.302f),new(.041f*s,-1.157f,-.054f));

            for(int j=0;j<8;j++)
            {
                float t=j/7f,y=1.37f+.586f*t,w=s*(.213f+.146f*t+.038f*Cos(t*Tau));
                Tendon(trunk,Dye(marrow,.89f),20,8,.55f,new(0,y,-.135f,.034f),
                    new(w*.8f,y+.093f,-.117f,.028f),new(w,y+.061f,.072f,.037f),
                    new(w*.74f,y-.032f,.196f,.019f),new(w*.17f,y-.148f,.172f,.002f));
            }
        }
        Tendon(trunk,livid,37,22,.85f,new(0,1.12f,-.044f,.03f),new(0,1.274f,-.049f,.221f),
            new(-.021f,1.46f,-.095f,.109f),new(.017f,1.812f,-.062f,.165f),new(0,2.23f,0,.256f));
        for(int i=0;i<15;i++)
        {
            float y=1.27f+i*.055f;
            trunk.Ball(new(0,y,-.194f),new(.091f,.042f,.086f),marrow,12,Quaternion.Euler(0,0,8*Sin(i)));
            trunk.Curve(new(0,y,-.216f),new(0,y,-.298f),new(0,y+.039f,-.33f),.037f,.002f,blister);
        }
        // Ragged carbon paper caught around the pelvis, written in narrow
        // lines of tarnished gold. Gaps at the front expose its divided gait.
        for(int j=0;j<19;j++)
        {
            float a=1.06f+j*.23f,l=.39f+.73f*Grain(j*3),w=.057f+.041f*Grain(89*j);
            trunk.Surface(7,23,false,(u,t)=>{
                float angle=a+(u-.5f)*.36f+.086f*Sin(t*5+j);
                float r=.186f+t*(.152f+w*Cos(8*u));
                return new(Sin(angle)*r,1.365f-l*t-.064f*Sin(u*17)*t*t,Cos(angle)*r-.049f-.36f*t);
            },soot,null,false,(u,t)=>Dye(j%4==0?gristle:soot,.77f+.21f*Sin(t*137)+.21f*Cos(8*u)));
        }
        return new(0,2.602f,.074f);
    }
}
