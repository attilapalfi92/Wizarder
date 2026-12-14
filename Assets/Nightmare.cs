using UnityEngine;
using static UnityEngine.Mathf;

// The contagion grows like a second skeleton. Each animal carries a
// different stage. Everything is baked into the existing animated parts.
internal static partial class CreatureArt
{
    static readonly Color pearl=new(.77f,.709f,.563f,.45f),
        sinew=new(.278f,.056f,.063f,.79f), vein=new(.089f,.016f,.035f,.72f),
        nacre=new(.176f,.253f,.287f,.86f), pitch=new(.009f,.006f,.017f,.92f),
        verdigris=new(.056f,.17f,.143f,.74f), wax=new(.464f,.396f,.343f,.49f);

    // Torn lips recede into the host. Teeth grow in two uneven rows
    // from the inner folds, with the deepest row disappearing in shadow.
    static void Throat(Shape m,Vector3 p,Quaternion q,float x,float y,float depth,int teeth)
    {
        Vector3 At(float a,float r,float z)
        {
            float lobe=1+.089f*Sin(3*a)+.061f*Cos(7*a+.4f)+.047f*Sin(11*a);
            float taper=.74f+.18f*Cos(2*a)-.14f*Sin(a);
            return p+q*new Vector3(x*(r*lobe*taper*Cos(a)+.108f*Sin(4*a)*r+.121f*Sin(a)),
                y*r*lobe*Sin(a),depth*(z+r*(.127f*Sin(3*a+1)+.11f*Sin(8*a))));
        }
        m.Surface(65,15,true,(u,t)=>At(Tau*u,1.49f*t,.15f+.39f*Gauss((t-.62f)*7)-.64f*Pow(t,7)),
            gum,null,true,(u,t)=>Dye(Color.Lerp(hollow,vein,SmoothStep(0,1,(t-.43f)*5)),.44f+.68f*t+.19f*Sin(93*u)));
        for(int j=0;j<(m.Reduced?2:4);j++)
        {
            float r=.82f+j*.116f;
            m.Seam(t=>At(Tau*t,r+.053f*Sin(t*41+j),.46f-j*.111f+.088f*Sin(11*Tau*t+j)),
                64,x*(j==0?.101f:.077f),j==1?sinew:j==2?gristle:vein,6);
        }
        if(m.Reduced)teeth/=2;
        for(int i=0;i<teeth;i++)
        {
            float a=(i+.47f*Grain(i+11))*Tau/teeth, n=Grain(i+42);
            float h=.88f-.15f*Grain(i+98);
            m.Curve(At(a,h,.39f),At(a+.067f,.74f,.97f),At(a+.25f*(n-.35f),.71f-.42f*n,.32f+.45f*n),
                x*(.038f+.048f*n),.00045f,Dye(bone,.28f+.64f*n),6,5);
            if(!m.Reduced && i%3!=0)
                m.Curve(At(a,.69f,.26f),At(a-.076f,.54f,.59f),At(a-.09f,.23f+.29f*n,.29f),
                    x*.047f,.0004f,Dye(skull,.27f),5,4);
            if(m.Reduced)continue;
            float l=1.2f+Grain(18*i)*.39f;
            m.Curve(At(a,1.01f,.36f),At(a+.071f,l,.28f),At(a+.17f,l+.17f,-.99f),
                x*.061f,.001f,i%3==0?gristle:vein,7,4);
        }
        if(m.Reduced)return;
        for(int k=0;k<6;k++)
        {
            float a=.27f+.241f*k;
            m.Curve(At(-a,.87f,.51f),At(-a-.6f,.524f,.293f),At(-PI+a,.82f,.49f),
                .0017f,.0006f,Dye(nacre,.44f),7,3);
        }
    }

    // Reuse the project's adult head topology, with a separate deformation
    // for each cast. Keep the cheekbones, lids and lip contours continuous.
    static void Effigy(Shape m,Vector3 p,float scale,Quaternion q,Color clay,bool singing=false)
    {
        bool small=scale<.115f || m.Reduced;
        var cast=Resources.Load<Mesh>("Library/Human");
        Vector3 P(Vector3 v)=>p+q*(v*scale);
        Vector3 Warp(Vector3 pt)
        {
            Vector3 v=(pt-new Vector3(0,.122f,.017f))*9.52f;
            float x=Abs(v.x), y=v.y;
            float front=SmoothStep(0,1,(v.z+.22f)*2);
            float jaw=SmoothStep(0,1,(-y-.43f)*1.63f);
            float eye=Gauss((x-.295f)*5.6f)*Gauss((y-.092f)*10)*front;
            v.z-=front*(.071f*Gauss((x-.36f)*6)*Gauss((y+.369f)*4)+.021f*Sin(v.x*14+v.y*3));
            v.z+=.039f*Gauss((y-.29f)*9)*front;
            v.y+=.025f*v.x+.019f*Sin(7*v.x+5*v.y)*front;
            v.y=Lerp(v.y,.074f+.03f*x,eye*.91f);
            v.x*=1-.16f*jaw;
            if(singing)
            {
                float open=SmoothStep(0,1,(-y-.526f)*10);
                v.y-=open*.58f*front;
                v.z-=open*.103f*front;
            }
            if(y<-.97f)v.z-=Max(0,-v.y-1.06f)*.34f;
            return v;
        }
        Color Tint(Vector3 v)
        {
            float x=Abs(v.x), y=v.y;
            float orbit=Gauss((x-.296f)*4.39f)*Gauss((y-.067f)*6.29f);
            float lip=Gauss(x*4.35f)*Gauss((y+.597f)*12);
            float tear=Gauss((x-.263f+.053f*Sin(6*y+v.x))*33)*Gauss((y+.249f)*2.45f);
            float cheek=Gauss((x-.416f)*5)*Gauss((y+.353f)*5);
            float f=.61f+.24f*SmoothStep(0,1,v.z*1.34f)-.31f*cheek;
            return Color.Lerp(Dye(clay,f),new Color(.043f,.021f,.023f,.69f),
                Clamp01(orbit*1.43f+lip*.89f+tear*.57f));
        }
        m.Impression(cast,v=>P(Warp(v)),v=>Tint(Warp(v)),small);
        for(int s=-1;s<=1;s+=2)
        {
            // Broken, recessed line across the almost sealed eye.
            Vector3 Lid(float u,float d)
            {
                float a=.135f+.318f*u;
                return P(new Vector3(s*a,.091f+.04f*u-.046f*Sin(PI*u)+d,.618f-.092f*u+.04f*Sin(PI*u)));
            }
            if(m.Reduced)continue;
            m.Seam(t=>Lid(t,0),14,.013f*scale,hollow);
            m.Seam(t=>Lid(t,-.041f),14,.018f*scale,Dye(clay,.27f));
            m.Ball(P(new(.294f*s,.091f,.513f)),new Vector3(.153f,.073f,.078f)*scale,pitch,13,q);
            for(int j=0;j<(small?2:9);j++)
            {
                float u=Grain(52*j+s);
                Vector3 Cheek(float t)
                {
                    float x=.179f+.19f*u+.064f*Sin(t*5+.78f*s+.28f*j);
                    return P(new Vector3(s*x,.069f-t*(.42f+.57f*u),.582f-.13f*x+.023f*Cos(11*t)-.149f*t*t));
                }
                m.Seam(Cheek,13,scale*(.004f+.007f*u),j%3==1?vein:Dye(gristle,.54f),4);
            }
        }
    }

    static void HartRack(Shape m,Vector4[] beam,int side)
    {
        // The antlers carry a torn, capillary veil under uneven tension.
        Vector3 Strand(float u,float t)
        {
            Vector3 top=Shape.Profile(beam,.207f+u*.487f);
            float sag=.49f*Pow(Sin(PI*u),.65f)+.104f*u;
            return top+new Vector3(side*.056f*Sin(PI*u)*t,-sag*t,
                t*(.066f*Sin(u*71)+.114f*Sin(u*5))-.13f*t*t);
        }
        for(int j=0;j<17;j++)
        {
            float u=(j+.36f)/17, length=.62f+.65f*Grain(78+j*side);
            var root=Strand(u,0);
            var tip=Strand(u,length);
            if(j%4!=0)
                m.Surface(5,9,false,(x,t)=>Strand(u+x*.059f,t*length*(1-.49f*Sin(PI*x))),
                    j%3==0?sinew:vein,(x,t)=>.59f+.25f*Sin(x*22)+.32f*t);
            m.Curve(root,Strand(u,.41f),tip,.014f,.002f,j%5==0?pearl:vein,9,5);
            if(j%3==1)
                m.Ball(tip,new(.008f,.022f,.008f),blood,8);
        }
        for(int i=0;i<7;i++)
        {
            var p=Shape.Profile(beam,.225f+i*.071f);
            m.Curve(p,new(p.x-side*.089f,p.y+.091f,p.z+.041f),
                new(p.x-side*(.09f+Grain(i)*.073f),p.y+.148f,p.z+.193f),
                .024f,.0005f,Dye(pearl,.7f),8,6);
        }
    }

    static void HollowHart(Shape face,Shape body)
    {
        // The split starts at the poll and narrows down the nasal ridge.
        face.Seam(t=>new(.009f*Sin(t*47),.216f-.249f*t,.038f+.4f*t),29,.011f,vein);
        Throat(face,new(0,.141f,.187f),Quaternion.Euler(-42,0,0),.051f,.101f,.042f,23);
        foreach(int s in new[]{-1,1})
        {
            for(int j=0;j<6;j++)
            {
                float z=.56f-j*.12f;
                Tendon(body,Dye(pearl,.48f+.063f*j),18,7,.84f,
                    new(.061f*s,1.329f,z,.044f),new(.295f*s,1.315f,z-.074f,.031f),
                    new(.42f*s,1.061f,z-.052f,.032f),new(.368f*s,.806f,z+.048f,.018f),
                    new(.286f*s,.69f,z+.184f,.002f));
            }
        }
    }

    static void Briar(Shape face,Shape body)
    {
        // Two halves of the snout have pulled back around a vertical maw.
        Throat(face,new(0,-.071f,.533f),Quaternion.Euler(11,0,0),.104f,.217f,.089f,37);
        foreach(int s in new[]{-1,1})
        {
            for(int k=0;k<7;k++)
            {
                float x=(.011f+k*.021f)*s;
                Tendon(face,k==0?vein:Dye(soot,1.2f+.79f*Grain(k*s)),19,7,1.2f,
                    new(x,.291f,.013f,.005f),new(x*1.3f,.257f-.01f*k,.098f,.021f),
                    new(x*.91f,.124f-.008f*k,.235f,.028f),new(x*.74f,.069f-.006f*k,.391f,.031f),
                    new(x*.89f,.093f-.009f*k,.513f,.009f));
            }
            var cut=new Vector3(s*.12f,-.074f,.493f);
            face.Ball(cut,new(.072f,.108f,.064f),gristle,15,Quaternion.Euler(9,0,-11*s));
            face.Ball(cut+new Vector3(.003f*s,.021f,.06f),new(.019f,.044f,.012f),hollow,13);
            for(int j=0;j<11;j++)
            {
                float u=j/10f;
                var start=new Vector3((.162f+.143f*Sin(u*PI))*s,.12f+.14f*u,.191f-.321f*u);
                var tip=new Vector3(s*(.266f+.22f*u),.229f+.321f*Grain(j+s),.177f-.57f*u);
                face.Curve(start,Vector3.Lerp(start,tip,.55f)+Vector3.back*.118f,tip,
                    .037f,.001f,j%3==0?Dye(bone,.55f):claw,10);
                float h=Grain(j*8+s);
                var root=new Vector3(s*(.27f+h*.1f),1.168f,.439f-.081f*j);
                Tendon(body,j%3==0?Dye(soot,1.7f):Dye(bone,.27f+.36f*h),17,7,.94f,
                    new(root.x,root.y,root.z,.059f),new(s*.483f,1.32f,root.z-.021f,.041f),
                    new(s*(.441f+h*.136f),1.45f+h*.215f,root.z-.095f,.023f),
                    new(s*(.284f+h*.218f),1.53f+h*.251f,root.z-.27f,.001f));
            }
            // Bristles and weeping scar tissue at the tusk roots.
            for(int j=0;j<32;j++)
            {
                float a=j*2.4f;
                Vector3 r=new(s*(.211f+.043f*Sin(a)),-.184f+.085f*Cos(a),.338f+.062f*Sin(a));
                face.Curve(r,r+new Vector3(s*.131f,-.066f,.132f),
                    r+new Vector3(s*.141f,-.092f-.168f*Grain(j+s),.147f),
                    .012f,.0006f,j%7==0?blood:vein,6,4,.028f);
            }
        }
    }

    static void Brood(Shape body,Shape face)
    {
        // The false head is suspended above the real one on the brood sac.
        // Porcelain cheeks grow out of a ring of split, recurved shell.
        var cranium=new Vector3(0,1.163f,-.421f);
        body.Ball(cranium,new(.284f,.362f,.219f),Dye(vein,.53f),22);
        Effigy(body,cranium+new Vector3(.021f,.012f,.146f),.293f,Quaternion.Euler(11,14,18),pearl);
        // The host closes over the edges of the face. Anchor the fibres
        // on the temple and let them pull into the old abdominal seam.
        for(int k=0;k<47;k+=body.Reduced?3:1)
        {
            float a=Tau*(k+.31f*Grain(k))/47;
            float x=Cos(a),y=Sin(a),n=Grain(138*k);
            var anchor=cranium+new Vector3(.017f+.192f*x,.021f+.282f*y,.194f-.081f*y);
            var tuck=cranium+new Vector3(.282f*x,.376f*y,.154f+.036f*n);
            var end=cranium+new Vector3(.293f*x,.323f*y-.119f,-.126f-.086f*n);
            Tendon(body,Dye(k%5==0?gristle:k%4==0?soot:vein,.49f+.44f*n),13,6,1.05f,
                new(anchor.x,anchor.y,anchor.z,.003f),new(tuck.x,tuck.y,tuck.z,.016f+.023f*n),
                new(end.x,end.y,end.z,.012f));
            if(body.Reduced)continue;
            body.Curve(tuck,tuck+new Vector3(.062f*x,-.193f,.086f),
                tuck+new Vector3(.077f*x,-.127f-.287f*n,.074f),
                .005f,.0006f,k%4==0?gristle:pitch,7,4,.019f);
        }
        for(int j=0;j<17;j++)
        {
            float a=Tau*(j+.33f*Grain(11*j))/17;
            float h=Grain(3*j+91);
            var d=new Vector3(Cos(a),Sin(a),0);
            Vector3 Shell(float u,float t)
            {
                float b=a+(u-.5f)*(.38f+.26f*h)*(1-t*t)+.061f*Sin(4*t+j);
                float r=.247f+.133f*Sin(t*PI)+.182f*t*h+.044f*Sin(u*PI)+.021f*Sin(9*u+j);
                return cranium+new Vector3(r*Cos(b),r*1.21f*Sin(b),-.19f+.44f*t+.163f*h*t*t);
            }
            body.Surface(7,12,false,Shell,j%3==0?Dye(nacre,.27f):shell,
                (u,t)=>.42f+.59f*t+.14f*Sin(u*21+t),true);
            body.Seam(t=>Shell(.51f,t),13,.007f,j%2==0?Dye(wax,.49f):vein);
            if(j%2==0)
            {
                var top=Shell(.51f,1);
                body.Curve(top,top+d*.17f+Vector3.down*.21f,top+Vector3.down*(.29f+.31f*h),
                    .012f,.001f,sinew,10,6,.047f);
            }
        }
        Throat(face,new(0,-.081f,.241f),Quaternion.Euler(22,0,0),.086f,.097f,.052f,19);
        foreach(int s in new[]{-1,1})
        {
            // Fine ivory pedipalps independently probe below the chelicerae.
            for(int j=0;j<4;j++)
            {
                float x=.228f+.054f*j+.042f*Grain(5*j+s);
                Tendon(face,j==0?Dye(bone,.53f):Dye(wax,.24f+.34f*Grain(33*j+s)),21,7,1.21f,
                    new(s*.179f,-.029f,.072f,.034f),new(x*s,-.002f,.193f,.029f),
                    new((x+.067f)*s,-.078f,.317f,.022f),
                    new((x-.119f)*s,-.257f-.047f*j,.503f-.043f*j,.014f),
                    new((x-.181f)*s,-.301f-.045f*j-.087f*Grain(j*s),.473f-.066f*j,.001f));
            }
        }
    }

    static void Barb(Shape tail,Vector3 tip)
    {
        // A spine terminating in a blind, feeding flower above the sting.
        var crown=tip+new Vector3(-.031f,.003f,.098f);
        tail.Ball(crown,new(.198f,.207f,.152f),vein,19);
        Throat(tail,crown+Vector3.forward*.148f,Quaternion.Euler(6,0,0),.144f,.154f,.08f,32);
        for(int j=0;j<16;j++)
        {
            float a=(j+Grain(7*j)*.46f)*Tau/16;
            var d=new Vector3(Cos(a),Sin(a),0);
            var e=new Vector3(-d.y,d.x,0);
            var r=crown+d*.147f;
            tail.Curve(r,r+d*(.174f+.105f*Grain(j+22))+e*.109f,
                r+d*(.071f+.131f*Grain(j*19))+e*.083f+Vector3.forward*(.147f+.173f*Grain(j+76)),
                .039f,.002f,j%3==1?sinew:Dye(bone,.33f+.62f*Grain(j)),14,7);
            for(int k=0;k<3;k++)
            {
                float h=Grain(13*j+k);
                tail.Curve(r,r+d*.24f+e*(.08f*h),r+d*(.18f+.14f*h)+Vector3.down*(.071f+.26f*h)+Vector3.forward*.12f,
                     .009f,.0006f,k==1?gristle:vein,9,4,.029f);
            }
        }
        for(int i=0;i<11;i++)
        {
            float t=i*.221f;
            var a=new Vector3(.159f*Sin(t*1.29f),.528f*(1-Cos(t))+.115f*t,-.704f*Sin(t)+.177f*t);
            for(int s=-1;s<=1;s+=2)
                tail.Curve(a,a+new Vector3(.259f*s,-.103f,-.227f),
                    a+new Vector3(.216f*s,.11f+.16f*Grain(i+s),-.161f),.047f,.002f,Dye(bone,.68f),10);
        }
    }

    static void Cantor(Shape face)
    {
        // The gill roots hug the jaw. Each sheet hangs off its own
        // bent spine, with exposed filaments where the fringe is torn.
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=0;j<12;j++)
            {
                float f=j/11f, phase=Grain(89*j+s), tear=Grain(41*j+s);
                float angle=1.18f-2.41f*f+.096f*phase-.119f*s;
                float length=.16f+.31f*phase+.159f*Sin(PI*f)-.077f*Cos(j*2+s);
                var start=new Vector3(.123f*s,.091f-.26f*f,.04f-.166f*phase);
                Vector3 Web(float u,float v)
                {
                    float a=angle+(u-.5f)*(.52f-.19f*v);
                    float r=length*(v-.113f*Pow(v,6)*(1+Sin(23*u+j)*.57f+Cos(51*u)*.26f));
                    float arc=r*(1.47f-.59f*r);
                    return start+new Vector3(s*arc*Cos(a),arc*Sin(a)-r*r*(.34f+f),
                        -.56f*r-.217f*v*v+.046f*Sin(7*u+phase+2*v)+.022f*Cos(23*u-5*v));
                }
                face.Surface(16,11,false,Web,Dye(j%4==0?vein:sinew,.32f+.33f*tear),
                    (u,v)=>.31f+.57f*v+.29f*Sin(17*u+v*4),s>0);
                face.Seam(t=>Web(.54f,t),13,.008f,vein,5);
                var tip=Web(.5f,1);
                var hook=tip+new Vector3((.041f+.081f*tear)*s,.088f-.242f*f,-.19f*phase);
                var mid=Web(.5f,.58f);
                Tendon(face,Dye(j%3==0?bone:gristle,.43f+.42f*tear),16,7,1,
                    new(start.x,start.y,start.z,.035f),new(mid.x,mid.y,mid.z,.024f),
                    new(tip.x,tip.y,tip.z,.012f),new(hook.x,hook.y,hook.z,.001f));
                for(int k=0;k<6;k+=face.Reduced?3:1)
                {
                    float a=Grain(13*k+17*j+s);
                    var p=Web(k*.158f,.89f);
                    face.Curve(p,p+new Vector3(.07f*s,-.09f*a,-.19f),p+new Vector3(.054f*s,-.094f-.28f*a*f,-.216f*phase-.079f),
                        .003f+.006f*tear,.0004f,k%3==0?gum:vein,7,4,.032f);
                }
            }
            for(int j=0;j<11;j++)
            {
                var p=new Vector3((.067f+.008f*j)*s,-.147f,.081f-.028f*j);
                face.Curve(p,p+new Vector3(.13f*s,-.2f,-.034f),
                    p+new Vector3(.091f*s,-.277f-.35f*Grain(j+s),-.339f),
                    .019f,.0005f,j%4==0?gristle:vein,10,5,.039f);
            }
        }
    }

    static void Ossuary(Shape face,Shape body)
    {
        // The keeper is a walking ossuary. Niches in the broken slate
        // contain wax funerary impressions, still trailing votive cloth.
        face.Ball(new(0,.02f,.199f),new(.249f,.348f,.16f),pitch,21);
        // Split reliquary. The stone halves are held apart by a bright,
        // vertical pupil buried beneath the inner ribs of the shrine.
        var heart=new Vector3(.002f,.029f,.396f);
        face.Ball(heart,new(.082f,.131f,.066f),new(.029f,.016f,.009f,.89f),23);
        face.Ball(heart+Vector3.forward*.041f,new(.023f,.111f,.031f),new(1.73f,.756f,.226f,.05f),16);
        face.Ball(heart+Vector3.forward*.068f,new(.009f,.077f,.011f),hollow,12);
        for(int j=0;j<61;j+=face.Reduced?5:1)
        {
            float a=j*2.4f,h=Grain(63*j);
            face.Curve(heart+new Vector3(.026f*Cos(a),.082f*Sin(a),.056f),
                heart+new Vector3(.073f*Cos(a+.14f),.127f*Sin(a+.14f),.052f),
                heart+new Vector3(.105f*Cos(a),.158f*Sin(a),-.035f),.003f+h*.003f,.001f,
                Dye(j%3==0?gristle:vein,.39f+.66f*h),9,4);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 Arch(float u,float t,float lift)
            {
                float w=Sin(PI*t), r=.064f+.11f*w;
                float x=.012f+.092f*w+.019f*Sin(t*8)+u*r;
                float y=-.339f+.785f*t+.118f*u*(t-.5f);
                float z=.37f-.232f*u*u-.139f*Pow(2*t-1,2)+.015f*Sin(u*19)+lift;
                return new(s*x,y,z);
            }
            face.Surface(14,27,false,(u,t)=>Arch(u,t,0),wax,
                (u,t)=>.63f+.14f*Cos(u*35)+.137f*Sin(t*22+u),s<0);
            foreach(float u in new[]{0f,.16f,.38f,.87f,1f})
                face.Seam(t=>Arch(u,t,.006f),28,.012f,u==0?iron:verdigris);
            for(int j=0;j<9;j++)
            {
                float t=.104f+j*.091f+.036f*Grain(j*11+s);
                var p=Arch(.17f,t,0);
                face.Curve(p,p+new Vector3(-.078f*s,.012f,.076f),
                    p+new Vector3(-.103f*s,-.048f,.071f),.018f,.001f,j%3==0?iron:pearl,9);
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=0;j<4;j++)
            {
                float x=s*(.189f+.081f*j);
                float h=.41f+.57f*Grain(77+s*j)+.39f*(1-j*.25f);
                Vector3 basePoint=new(x,1.582f,.049f-j*.04f);
                var end=basePoint+new Vector3(s*(.066f+.078f*j),h,-.199f);
                body.Spindle(basePoint,end,.143f,.009f,j%2==0?ash:soot,5);
                body.Curve(basePoint,end+new Vector3(s*.031f,-.23f,.156f),end,.042f,.003f,verdigris,10,5);
                var a=Vector3.Lerp(basePoint,end,.49f+.17f*Grain(s*7+j))+Vector3.forward*.147f;
                body.Ball(a+Vector3.back*.041f,new(.097f,.136f,.093f),soot,11);
                Effigy(body,a,.092f+.021f*Grain(s*j+4),Quaternion.Euler(-21+17*j,21*s,(-13+16*j)*s),j%2==0?wax:Dye(bone,.79f));
                for(int k=0;k<7;k++)
                {
                    float n=Grain(13*k+s*9+j);
                    var at=a+new Vector3(s*(n-.52f)*.18f,.067f,.003f);
                    body.Curve(at,at+new Vector3(.09f*s,-.22f,.07f),
                         at+new Vector3(.13f*s,-.26f-.39f*n,-.06f),.012f,.001f,k%3==1?vein:soot,10,4,.033f);
                }
            }
            for(int i=0;i<9;i++)
            {
                float n=Grain(71+i*s);
                var at=new Vector3((.172f+.066f*i+.034f*n)*s,1.61f+.28f*n,.276f-.007f*i);
                body.Curve(at+new Vector3(-s*.106f,-.088f,-.213f),at+Vector3.up*.108f,at,
                    .059f,.024f,vein,12,7);
                body.Ball(at,new(.031f,.038f,.031f),iron,9);
                body.Curve(at,at+new Vector3((.019f+.17f*n)*s,-.217f,.259f+.167f*n),
                    at+new Vector3((.192f-.249f*n)*s,-.277f-.815f*n,.194f+.111f*Sin(i*5)),.024f,.001f,
                    i%4==0?verdigris:Dye(vein,.57f),12,6,.041f);
            }
        }
        for(int j=0;j<10;j++)
        {
            var p=new Vector3(.27f*Sin(j*2.4f),1.048f+j*.061f,.433f);
            body.Curve(p,p+new Vector3(-.031f,-.146f,.114f),p+new Vector3(.019f,-.231f-.149f*Grain(j),.067f),
                .015f,.003f,Dye(wax,.68f),8,5);
        }
    }

    static void Lament(Shape face,Shape body)
    {
        // Two closed faces turn away from the one still singing.
        for(int s=-1;s<=1;s+=2)
        {
            Effigy(face,new(s*.143f,.019f+.034f*s,.086f),.12f,Quaternion.Euler(-17+s*15,55*s,-31*s),wax);
            for(int j=0;j<9;j++)
            {
                float r=.176f+j*.024f;
                var a=new Vector3(s*.142f,.103f,.018f);
                face.Curve(a,new(s*(r+.079f),.126f,.19f),new(s*r,-.234f-.367f*Grain(s*j),.088f),
                    .019f,.0007f,j%4==0?wax:pitch,12,5,.065f);
            }
            // A second pair of arms is folded over the breast.
            var elbow=new Vector3(s*.342f,1.083f,.139f);
            Vector3 wrist=new(.062f*s,1.358f,.364f);
            body.Curve(new(.197f*s,1.447f,.087f),new(.331f*s,1.213f,.063f),elbow,.081f,.043f,vein,16);
            body.Curve(elbow,new(.266f*s,1.202f,.327f),wrist,.054f,.024f,wax,18,8);
            body.Curve(elbow,new(.223f*s,1.161f,.36f),wrist,.026f,.012f,sinew,14);
            body.Ball(wrist+new Vector3(-.029f*s,.044f,0),new(.037f,.073f,.054f),wax,14);
            for(int i=0;i<5;i++)
            {
                var a=wrist+new Vector3(-.029f*s,.072f,(i-2)*.023f);
                body.Curve(a,a+new Vector3(-.031f*s,.068f,.012f),a+new Vector3(-.026f*s,.146f-.013f*Abs(i-2),-.022f),
                    .012f,.003f,pearl,9);
            }
            for(int j=0;j<9;j++)
            {
                float width=.51f+.031f*j;
                var a=new Vector3(.168f*s,1.608f,.011f);
                var end=new Vector3(s*width,.134f+.39f*Grain(j+11),-.454f);
                body.Curve(a,new(width*s,1.448f+.133f*Sin(j),.044f),end,.038f,.002f,j%4==0?verdigris:pitch,17,6,.089f);
            }
        }
        // Scalloped layers of old mourning lace drape from the wrists
        // of the folded arms to the front of the shroud.
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 Shroud(float u,float t)
            {
                float r=.137f+.127f*t+.137f*Sin(PI*t)+.029f*Sin(22*u+3*t);
                float hem=.214f*Sin(PI*u)+.069f*Abs(Sin(6*PI*u))+.103f*Sin(u*7);
                return new(s*(.058f+.147f*t+r*Sin(1.73f*u)),
                    1.352f-.177f*u-(.947f+hem)*t,
                    (.323f-.123f*t)*Cos(u*1.8f)-.297f*t*t);
            }
            body.Surface(44,27,false,Shroud,new(.087f,.036f,.048f,.32f),
                (u,t)=>.66f+.21f*Sin(22*u+3*t)+.091f*Sin(u*96),s>0);
            foreach(float u in new[]{.012f,.09f,.884f,.992f})
                body.Seam(t=>Shroud(u,t),34,.005f,iron);
            for(int j=0;j<2;j++)body.Seam(u=>Shroud(u,.94f+.056f*j),51,.006f,j==0?iron:wax);
            for(int j=0;j<17;j++)
            {
                var p=Shroud(j/16f,.994f);
                body.Curve(p,p+Vector3.down*.091f,p+new Vector3(.023f*s,-.2f*Grain(j*s+42),-.103f),
                    .011f,.0006f,j%3==0?iron:vein,8,5,.03f);
            }
        }
        // A broken corona of tarnished filigree sockets into the spine.
        Vector3 Circle(float a,float r)=>new(Sin(a)*r,1.792f+Cos(a)*r,-.059f-.143f*Cos(a));
        for(int j=0;j<3;j++)
            body.Seam(t=>Circle((t-.5f)*5.18f+.13f*j,.456f+.019f*j+.01f*Sin(43*t)),69,.007f,iron);
        for(int j=0;j<27;j++)
        {
            float a=(j-13)*.172f+.071f*Grain(101*j);
            float len=.079f+.161f*Grain(618+j)+(j%3==1?.121f:0);
            var tip=Circle(a+.056f,.497f+len);
            body.Curve(Circle(a,.417f),Circle(a-.034f,.551f),tip,.013f,.001f,j%4==0?wax:iron,9);
            body.Seam(t=>Circle(a+.172f*t,.476f-.103f*Sin(t*PI)),10,.006f,iron);
            body.Ball(Circle(a,.471f),new(.014f,.022f,.012f),blood,7);
        }
    }
}
