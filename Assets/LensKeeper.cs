using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class CreatureArt
{
    // An astrolabe hangs between broken orrery vanes. The eye, ecliptic,
    // meridian, two wings and wrists all move around independent pivots.
    static Vector3 Astronomer(Transform root,Material mat,Shape body,Shape lens,
        System.Action<Shape,Vector3,string> mount)
    {
        bool far=body.Reduced;
        var blue=new Color(.024f,.036f,.067f,.19f);
        var wine=new Color(.102f,.017f,.021f,.18f);
        var brass=new Color(.539f,.294f,.083f,.84f);
        var ore=new Color(.148f,.076f,.022f,.65f);
        var steel=new Color(.052f,.058f,.074f,.72f);
        var sun=new Color(4.69f,1.77f,.294f,.92f);
        var moon=new Color(2.149f,3.287f,5.12f,.72f);
        var hinge=new Vector3(0,2.507f,.057f);

        // Heavy brocade falls under the breastplate in uneven strips.
        // Stitched bands run across the cloth and fray at the torn edges.
        Vector4[] robe={new(.109f,.379f,.308f,-.401f),new(.516f,.351f,.28f,-.305f),
            new(.972f,.286f,.242f,-.156f),new(1.34f,.236f,.202f,-.029f),
            new(1.655f,.29f,.23f,-.018f),new(1.988f,.465f,.281f,.004f),
            new(2.191f,.331f,.246f,.009f),new(2.252f,.088f,.087f,.021f)};
        Vector3 Cloth(float a,float t,float raised)
        {
            var p=Shape.Profile(robe,t);
            float f=a+.091f*Sin(t*6+a);
            float pleat=.021f*Cos(f*21)+.016f*Cos(f*29+t*7)+.006f*Sin(f*49);
            float hem=(.079f*Sin(17*a)+.072f*Cos(a*7)+.11f*Cos(3*a))*Pow(1-t,5);
            return new((p.y+raised+pleat)*Sin(a),p.x+hem,(p.z+raised+pleat)*Cos(a)+p.w);
        }
        body.Surface(119,48,true,(u,t)=>Cloth(Tau*u,t,0),blue,(u,t)=>.67f+.29f*Cos(u*21*Tau+t),true);
        for(int j=0;j<35;j+=far?2:1)
        {
            float a=Tau*j/35;
            float drop=.456f+.241f*Grain(73*j);
            Vector3 Pleat(float u,float t)
            {
                float wrinkle=.029f*Sin(7*u+8*t)+.044f*Cos(5*u+j);
                var p=Cloth(a+(u-.5f)*(far?.45f:.24f)-.206f*t,.56f-.55f*t,.016f+t*(.073f+wrinkle));
                return p+new Vector3(.23f*t*Sin(a),(.61f-drop)*t+.095f*Pow(t,7)*Sin(17*u+j),-.413f*t*t);
            }
            body.Surface(7,17,false,Pleat,j%5==0?wine:blue,(u,t)=>.72f+.21f*Sin(13*u+t)+.165f*Sin(83*t));
            if(j%3==1)body.Seam(t=>Pleat(.041f,t),17,.006f,brass);
            if(far)continue;
            for(int k=0;k<5;k++)
            {
                var p=Pleat(.07f+.196f*k,.94f);
                body.Curve(p,p+new Vector3(.073f*Sin(a),-.064f,-.043f),
                    p+new Vector3(.064f*Sin(a),-.111f*Grain(j+33*k),-.224f),.007f,.0005f,k==3?iron:soot,8,4,.048f);
            }
        }
        for(int j=0;j<7;j++)
        {
            float t=.467f+.034f*j;
            body.Seam(a=>Cloth(a*Tau,t+.031f*Sin(a*Tau*2+j*.42f),.049f),65,
                j==0?.023f:.011f,j%3==1?brass:ore,7);
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int i=0;i<7;i++)
            {
                float y=1.602f+.088f*i,w=.245f+.034f*i;
                Vector3 Plate(float u,float t)
                {
                    float a=Lerp(.073f,PI-.035f,u);
                    float rad=.04f*Sin(t*PI);
                    return new(s*(w+rad)*Sin(a),y+.126f*t+.079f*Sin(a)+.031f*Sin(4*a),
                        (.277f+rad)*Cos(a)+.029f*Cos(a*3));
                }
                body.Surface(41,11,false,Plate,i%3==0?ore:steel,(u,t)=>.62f+.32f*Sin(t*PI)+.13f*Cos(19*u),s>0);
                body.Seam(u=>Plate(u,.04f),39,.008f,brass,6);
                for(int j=0;j<6 && !far;j++)body.Ball(Plate(.059f+.171f*j,.34f),Vector3.one*.012f,iron,9);
                for(int j=0;j<8 && !far;j++)
                {
                    float f=(j+.28f)/8;
                    body.Seam(u=>Plate(f+.018f*u,.12f+.43f*Sin(PI*u)),8,.003f,ore,4);
                }
            }
            // Forty metal flight feathers hang in pairs off a curved
            // instrument frame. Missing tips break the radial symmetry.
            var vane=new Shape(far);
            var span=new Vector4[]{new(0,0,0,.103f),new(.367f*s,.082f,-.146f,.088f),
                new(.668f*s,.276f,-.247f,.067f),new(1.016f*s,.532f,-.296f,.049f),
                new(1.278f*s,.901f,-.348f,.033f),new(1.366f*s,1.294f,-.47f,.002f)};
            Tendon(vane,brass,49,13,.21f,span);
            vane.Seam(t=>(Vector3)Shape.Profile(span,t)+new Vector3(0,-.12f,.051f),37,.019f,iron,7);
            for(int i=0;i<20;i++)
            {
                float t=.106f+.042f*i;
                var at=(Vector3)Shape.Profile(span,t);
                float l=(.55f+.79f*Sin(t*PI))*(.76f+.37f*Grain(13*i+s));
                if(i==3 || i==13+s)l*=.38f;
                var point=at+new Vector3(s*(.057f+.55f*t),-l,-.42f-.153f*Sin(PI*t));
                var bend=Vector3.Lerp(at,point,.68f)+new Vector3(.161f*s,.041f,-.053f);
                Vector3 Quill(float u,float v)
                {
                    var p=Vector3.Lerp(Vector3.Lerp(at,bend,v),Vector3.Lerp(bend,point,v),v);
                    float w=.013f+.071f*Sin(PI*v);
                    float tear=Gauss((v-.66f-.211f*Grain(i+s))*19);
                    return p+new Vector3((2*u-1)*s*w*(1-.41f*tear),
                        w*.92f*Sin(Tau*u)-.027f*v*Sin(54*v),.04f*Cos(PI*(2*u-1)));
                }
                vane.Surface(6,19,false,Quill,i%4==0?ore:steel,(u,v)=>.61f+.28f*u+.2f*Sin(37*v));
                vane.Seam(u=>Quill(.51f,u),19,.008f,i%5==0?brass:iron,5);
                // Inlaid arcs follow one another across loose quills,
                // then split at the tips into small pointers and stars.
                float band=.36f+.106f*Cos(9*t);
                for(int j=0;j<3;j++)
                {
                    float v=band+.074f*j;
                    vane.Seam(u=>Quill(u,v+.028f*Sin(u*PI)),7,j==0?.009f:.005f,
                        j==0?brass:ore,5);
                }
                if(i%3==1)
                {
                    var mark=Quill(.51f,.735f)+Vector3.forward*.011f;
                    vane.Gem(mark,.034f,brass);
                    vane.Gem(mark+Vector3.forward*.018f,.018f,i%2==1?sun:moon);
                }
                vane.Ball(at,Vector3.one*.036f,i%3==0?moon:brass,10);
                if(i%4==1)
                {
                    var end=point+new Vector3(-.045f*s,-.271f-.173f*Grain(i),.046f);
                    vane.Curve(point,point+Vector3.down*.131f,end,.007f,.004f,iron,12);
                    vane.Gem(end,.054f,brass);
                }
                float a=Grain(19*i+s);
                vane.Curve(at,at+new Vector3(.044f*s,.24f,-.095f),
                    at+new Vector3(.176f*s,.286f+.33f*a,-.109f),.023f,.0008f,i%6==0?brass:steel,13);
            }
            mount(vane,new(.379f*s,2.008f,-.174f),"Vane of stars");

            var arm=new Shape(far);
            Vector3 elbow=new(.182f*s,-.497f,-.138f),wrist=new(.169f*s,-.886f,.266f);
            Tendon(arm,steel,43,16,.56f,new(0,.124f,.009f,.04f),new(.026f*s,.021f,-.01f,.15f),
                Knot(elbow*.44f,.107f),Knot(elbow*.88f,.067f),Knot(elbow,.091f),
                Knot(Vector3.Lerp(elbow,wrist,.24f),.127f),Knot(Vector3.Lerp(elbow,wrist,.88f),.067f),
                Knot(wrist,.057f));
            void Cuff(Vector3 pivot,Vector3 axis,float width)
            {
                var x=Vector3.Cross(axis,Vector3.forward).normalized;
                var y=Vector3.Cross(axis,x);
                Vector3 Circumference(float a)=>x*Cos(a*Tau)+y*Sin(a*Tau);
                arm.Surface(32,9,true,(u,t)=>pivot+Circumference(u)*(width+.016f*Sin(PI*t)+.006f*Cos(8*Tau*u))
                    +axis*(.09f*(t-.5f)),ore,(u,t)=>.66f+.29f*Sin(16*Tau*u)+.26f*t);
                for(int j=-1;j<=1;j+=2)
                    arm.Seam(u=>pivot+Circumference(u)*width+axis*(j*.045f),27,.011f,brass,6);
                if(far)return;
                for(int j=0;j<8;j++)
                    arm.Gem(pivot+Circumference(j/8f)*(width+.026f),.02f,j%4==1?moon:brass);
            }
            Cuff(elbow*.53f,elbow.normalized,.107f);
            Cuff(Vector3.Lerp(elbow,wrist,.86f),(wrist-elbow).normalized,.079f);
            for(int i=0;i<8;i++)
            {
                float a=i*Tau/8;
                var off=new Vector3(.127f*Cos(a),0,.127f*Sin(a));
                arm.Curve(off,off+new Vector3(.167f*s,.341f,-.082f),
                    off+new Vector3(.2f*s,.293f+.203f*Grain(i+5*s),-.067f),
                    .052f,.001f,i%3==0?brass:ore,12);
                arm.Curve(elbow+off*.72f,Vector3.Lerp(elbow,wrist,.57f)+off,
                    wrist+off*.29f,.019f,.008f,brass,13);
            }
            int hand=arm.VertexCount;
            arm.Ball(wrist+new Vector3(0,-.079f,.049f),new(.063f,.116f,.107f),steel,19);
            arm.Ball(wrist+new Vector3(.019f*s,-.121f,.061f),new(.064f,.072f,.129f),ore,19);
            Tendon(arm,brass,17,9,.54f,Knot(wrist+new Vector3(0,-.091f,.081f),.046f),
                Knot(wrist+new Vector3(-.056f*s,-.15f,.213f),.029f),
                Knot(wrist+new Vector3(-.121f*s,-.19f,.197f),.019f),
                Knot(wrist+new Vector3(-.154f*s,-.216f,.142f),.002f));
            for(int j=0;j<4;j++)
            {
                float n=(j-1.5f)*.057f;
                var p=wrist+new Vector3(.014f*s,-.144f,.066f+n);
                var joint=p+new Vector3(.047f*s,-.104f,.58f*n);
                var end=joint+new Vector3(-.029f*s,-.096f+Abs(n)*.49f,.015f+.28f*n);
                arm.Curve(p,p+new Vector3(.028f*s,-.042f,.25f*n),joint,.027f,.016f,brass,11);
                arm.Ball(joint,Vector3.one*.026f,steel,11);
                arm.Spindle(joint,end,.019f,.012f,brass,8);
                arm.Curve(end,end+new Vector3(-.022f*s,-.067f,.002f),
                    end+new Vector3(-.119f*s,-.049f,-.21f*n),.021f,.0003f,brass,11);
            }
            BeastRig.Mount(arm,root,new(.433f*s,2.017f,.041f),mat,"Arm",Species.Warden,elbow,wrist,hand);
        }
        // A stationary sun fixed in the breastplate echoes the revolving
        // astrolabe and keeps the torso readable during a full sweep.
        var heart=new Vector3(0,1.989f,.359f);
        body.Ball(heart,new(.109f,.125f,.046f),steel,21);
        for(int j=0;j<16;j++)
        {
            float a=Tau*j/16;
            Vector3 v=new(Cos(a),Sin(a),0);
            var p=heart+Vector3.forward*.041f;
            body.Spindle(p+.045f*v,p+v*(j%4==0?.182f:.113f),.013f,.001f,j%2==0?brass:iron);
        }
        body.Gem(heart+Vector3.forward*.064f,.051f,sun);
        for(int r=0;r<3;r++)
        {
            var rotation=r==0?lens:new Shape(far);
            float radius=.271f+.094f*r;
            Vector3 Ring(float f,float lift,float z)=>new((radius+lift)*Cos(f*Tau),(radius+lift)*Sin(f*Tau),z);
            rotation.Seam(t=>Ring(t,0,0),89,r==0?.024f:.017f,brass,9);
            rotation.Seam(t=>Ring(t,.039f,.014f),89,.008f,ore,7);
            for(int j=0;j<48;j++)
            {
                float f=j/48f;
                bool quarter=j%12==0;
                var start=Ring(f,-.021f,0);
                var end=Ring(f,j%6==0?.126f:.054f,0);
                rotation.Spindle(start,end,quarter?.018f:.009f,.002f,j%3==0?brass:ore,7);
                if(j%6==0)rotation.Gem(end,quarter?.039f:.019f,quarter?moon:sun);
            }
            if(r>0)mount(rotation,hinge,r==1?"Meridian":"Ecliptic");
        }
        lens.Ball(Vector3.zero,new(.239f,.239f,.227f),glass,42);
        lens.Ball(new(0,0,.183f),new(.149f,.149f,.051f),pitch,27);
        for(int j=0;j<24;j++)
        {
            float a=Tau*j/24;
            var p=new Vector3(.228f*Cos(a),.228f*Sin(a),.028f);
            var tip=new Vector3(.151f*Cos(a+.29f),.151f*Sin(a+.29f),.213f);
            lens.Curve(p,p+new Vector3(.013f*Sin(a),.017f*Cos(a),.146f),tip,.022f,.004f,
                j%6==1?sun:j%4==1?ore:steel,16,7);
        }
        for(int i=0;i<4;i++)
        {
            float r=.11f-.009f*i;
            lens.Seam(a=>new(Cos(a*Tau)*r,Sin(a*Tau)*r,.231f),57,.005f,i==2?brass:sun);
        }
        lens.Gem(new(0,0,.247f),.036f,moon);
        return hinge;
    }
}
