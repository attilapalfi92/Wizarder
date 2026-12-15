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
                return at+q*new Vector3(x,y,.57f+.52f*Sqrt(Max(0,1-x*x-y*y)))*site.z;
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
            Vector3 P(float x,float y,float z)=>at+q*new Vector3(x,y,z)*r;
            head.Ball(P(0,0,-.12f),new Vector3(1.43f,1.24f,.95f)*r,livid,24,q);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 Lid(float t,float h)
                {
                    float a=t*PI;
                    return P((1+h)*Cos(a),s*(.76f+h+.033f*Sin(9*a+j))*Sin(a),.562f+.329f*Sin(a)-.76f*h);
                }
                head.Seam(t=>Lid(t,0),24,.107f*r,blister,8);
                head.Seam(t=>Lid(t,.18f),24,.132f*r,s>0?marrow:sinew,8);
                head.Seam(t=>Lid(t,.42f),24,.148f*r,Dye(blister,.73f),7);
                for(int k=0;k<(far?3:13);k++)
                {
                    float f=(k+.3f)/(far?3:13);
                    float x=Cos(f*PI),y=s*Sin(f*PI);
                    var start=Lid(f,.13f);
                    head.Curve(start,P(1.19f*x,1.28f*y,.43f),P(1.69f*x,1.58f*y,-.6f),
                        r*.046f,r*.119f,k%3==0?livid:sinew,8);
                    if(s<0 || far)continue;
                    head.Curve(start,P(1.18f*x,1.11f*y,.92f),P(1.41f*x,(1.17f+.39f*Grain(j+k))*y,1.29f),
                        r*.026f,.00045f,livid,6,4);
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
