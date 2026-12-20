using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    static partial class Vestment
    {
        // Each bell hangs from its own loop. Carry the travel of the
        // cord into the lip, bell and clapper, including the dark throat.
        static void Knell(Shape m,Vector3 root,float length,float r)
        {
            float sway=length*.069f;
            var at=root-U*length;
            var braid=Loose(WhiteGold,sway);
            m.Curve(root,root-U*length*.43f+F*.019f,at,.01f,.007f,Bronze,12,6,sway);
            m.Seam(u=>at+Dial(u)*(.291f*r),18,.072f*r,braid);
            at-=U*.206f*r;
            Vector3 Shell(float u,float t)
            {
                float w=.172f+.423f*Sin(PI*.77f*t)+.413f*t*t*t;
                w+=.071f*Cos(8*PI*t)*t;
                return at+r*(Wheel(u)*w-U*(1.521f*t));
            }
            m.Surface(18,14,true,Shell,Loose(Bronze,sway),
                (u,t)=>.831f+.197f*Sin(PI*t)+.181f*Cos(Tau*(t*5.44f+u)));
            m.Ball(at-U*(1.484f*r),new Vector3(.921f,.149f,.921f)*r,Loose(Ink,sway),16);
            m.Ball(at-U*(1.629f*r),new Vector3(.193f,.237f,.193f)*r,Loose(Sun,sway),11);
            m.Seam(u=>Shell(u,.949f),22,.087f*r,braid,7);
            m.Seam(u=>Shell(u,.328f),18,.063f*r,braid);
            for(int j=0;j<6;j++)
            {
                float a=j/6f;
                m.Seam(t=>Shell(a,.321f+t*.369f),7,.044f*r,braid,4);
            }
        }

        static void Habit(Shape m,int sign)
        {
            // The split cope swings clear of the legs and leaves the
            // smouldering cleft in the chest visible between the two stoles.
            const float sway=.084f;
            Vector3 Cape(float u,float t)
            {
                float a=1.036f+u*2.157f;
                float neck=SmoothStep(0,1,t*5.37f);
                float w=.178f+neck*.214f+t*t*.22f+.031f*Sin(19*a+.882f*t);
                float hem=1.03f+.5f*u+.11f*Sin(13*a)+.047f*Cos(37*a+sign);
                return new(sign*Sin(a)*w,2.041f-t*hem-.041f*Sin(3*a),
                    Cos(a)*w-.054f-.153f*t*t);
            }
            Color Velvet(float u,float t)
            {
                float a=1.036f+u*2.157f;
                float fold=.68f+.27f*Sin(19*a+.882f*t)+.107f*Cos(53*a);
                var cloth=Color.Lerp(Wine,Ink,.231f+.47f*t*t);
                return Loose(Tone(cloth,fold),sway*t*t);
            }
            m.Surface(62,27,false,Cape,Wine,attributes:Velvet);
            Braid(m,(u,t)=>Cape(u,t)+new Vector3(.009f*sign,0,-.002f),0,.027f,WhiteGold,sway);
            m.Surface(62,3,false,(u,t)=>Cape(u,1-.044f*t)+.008f*new Vector3(sign*Sin(2.16f*u+1.04f),0,
                Cos(2.16f*u+1.04f)),Loose(Bronze,sway));
            Vector3 Stole(float u,float t)
            {
                float w=.181f+.032f*Sin(PI*t)-.057f*t;
                float ripped=t*t*t*(.066f*Sin(16*u)+.046f*Sin(25*u));
                float x=sign*(.226f-.103f*Sin(PI*t)+.103f*t+(u-.5f)*w);
                return new(x,2.018f-1.389f*t+ripped,
                    .113f+.126f*Sin(PI*t)+.228f*t*t+.027f*Sin(Tau*u+2*t)+.024f*Sin(13*t));
            }
            Color Brocade(float u,float t)
            {
                float border=Abs(u-.5f);
                float mark=Abs(Abs(Repeat(t*7+.17f,1)-.5f)-.27f+.29f*border);
                Color cloth=border>.423f?Bronze:(mark<.027f && border<.31f?Pale:Wine);
                return Loose(Tone(cloth,.911f+.39f*Sin(Tau*u+2*t)),.062f*t*t);
            }
            m.Surface(28,73,false,Stole,Wine,attributes:Brocade);
            foreach(float x in new[]{.063f,.924f})
                Braid(m,(u,t)=>Stole(u,t)+F*.006f,x-.021f,x+.021f,WhiteGold,.062f,73);
            for(int j=0;j<11;j++)
            {
                var tip=Stole(j*.1f,1);
                m.Curve(tip,tip+F*.014f-U*.05f,tip-U*(.079f+.057f*Noise(j*sign)),.007f,.002f,
                    Loose(j%2==0?WhiteGold:Wine,.062f),6,4);
            }
            // Glazed ceramic shoulder leaves hold the torn cloth down.
            for(int k=0;k<6;k++)
            {
                float a=k*.396f-.73f;
                var heel=new Vector3(.207f*sign,2.039f,-.06f);
                var blade=new Vector3((.531f-.04f*k)*sign,1.831f-.063f*Cos(k),.205f*Sin(a)+.068f);
                var bend=(heel+blade)*.5f+U*.211f;
                m.Curve(heel,bend,blade,.078f,.011f,k%2==0?Bronze:Pale,15,9);
                m.Gem(blade,.041f,k%2==0?WhiteGold:Sun);
            }
        }

        static void Cantor(Shape m)
        {
            // A white briar reliquary rises from the tree itself. The mask
            // is free to turn inside the opening while the two branches bow.
            Vector3 Arch(float a,float dr=0)
            {
                float radius=.818f+dr+.027f*Sin(5*a);
                return new(radius*Sin(a),2.224f+radius*Cos(a),-.137f+.067f*Sin(3*a));
            }
            foreach(int sign in new[]{-1,1})
            {
                Habit(m,sign);
                var shoulder=new Vector3(.331f*sign,1.908f,-.094f);
                m.Curve(shoulder,new(.777f*sign,1.97f,-.191f),Arch(1.51f*sign),.106f,.048f,Bronze,19,9);
                m.Seam(t=>Arch((1.71f-.1f*t)*sign*t),49,.054f,Pale,11);
                m.Seam(t=>Arch((1.68f*t)*sign,-.096f+.03f*Cos(t*31))+F*.041f,49,.017f,WhiteGold,7);
                m.Seam(t=>Arch((1.64f*t)*sign,.017f)+new Vector3(.02f*Cos(t*41),0,.067f*Sin(t*41)),
                    73,.017f,Bronze);
                for(int k=0;k<11;k++)
                {
                    if(sign<0 && k==0)continue;
                    float a=sign*.154f*k;
                    float height=k==0?.371f:(k%2==1?.152f:.244f)+.071f*Noise(k*sign);
                    var mid=Arch(a,.036f);
                    var control=Arch(a+sign*.179f,height*.52f)+F*.117f;
                    var tip=Arch(a+sign*.053f,height)+F*.037f;
                    m.Curve(mid,control,tip,.061f,.001f,Pale,14,8);
                    m.Curve(mid,mid+F*.141f,Arch(a-.098f*sign,height*.56f)+F*.188f,
                        .031f,.001f,Bronze,10,6);
                    m.Gem(mid+F*.061f,k%2==0?.057f:.04f,k%4==0?Sun:WhiteGold);
                }
                for(int k=0;k<3;k++)
                {
                    var hook=Arch((.74f+.383f*k)*sign,-.09f)+F*.036f;
                    Knell(m,hook,.284f+.161f*k,.073f+.017f*k);
                }
                var tipBranch=new Vector3(sign*1.134f,2.389f,.02f);
                m.Curve(Arch(1.336f*sign),tipBranch-U*.15f,tipBranch,.039f,.012f,Bronze,16);
                m.Curve(tipBranch,tipBranch+U*.17f,tipBranch+R*(.133f*sign)+U*.222f,
                    .041f,.002f,Pale,14);
                Knell(m,tipBranch,.663f-.122f*sign,.148f);
                m.Curve(new(.206f*sign,2.028f,.158f),new(.19f*sign,1.812f,.356f),
                    new(0,1.854f,.274f),.018f,.012f,WhiteGold,18);
            }
            // A broken sun clasp above the heart, mirrored on the cowl.
            var clasp=new Vector3(0,1.871f,.269f);
            m.Seam(t=>clasp+Dial(t*.913f)*.126f,27,.013f,WhiteGold,7);
            m.Gem(clasp,.087f,Sun);
            m.Gem(Arch(0,-.049f)+F*.042f,.113f,Sun);
        }
    }
}
