using UnityEngine;
using static UnityEngine.Mathf;

internal sealed class Wizard
{
    readonly Transform root,torso,skirt,head,focus;
    readonly Transform[] arms=new Transform[2], elbows=new Transform[2],legs=new Transform[2],boots=new Transform[2];
    readonly Material material=new Material(Resources.Load<Shader>("Vestment"));
    static readonly Color silk=new(.014f,.013f,.019f,.045f), velvet=new(.024f,.023f,.028f,.105f),
        plate=new(.051f,.05f,.066f,.58f),gold=new(.56f,.362f,.148f,.68f),
        silver=new(.55f,.52f,.46f,.76f), ivory=new(.88f,.77f,.59f,.11f),
        jewel=new(.076f,.16f,.32f,.86f), hair=new(.074f,.037f,.021f,.105f),skin=new(.62f,.349f,.22f,.025f);
    float stride,pace;
    public bool Visible=>root.gameObject.activeSelf;
    public Vector3 Hand=>focus.position+root.forward*.34f;

    // The edging follows the curved surface of the split surcoat.
    static void Panel(Shape cloth,int sign,float bottom,float top,float w,float w2,float d,float d2)
    {
        for(int i=-9;i<9;i++)
        {
            Vector3 At(int k,bool upper)
            {
                float a=k/9f*.63f;
                return new((upper?w2:w)*Sin(a),upper?top:bottom+.041f*Abs(a),sign*(upper?d2:d)*Cos(a));
            }
            var p=At(i,false);var q=At(i+1,false);
            cloth.Ribbon(p,q,At(i+1,true),At(i,true),ivory);
            cloth.Spindle(p,q,.005f,.005f,gold);
            if(i==-9||i==8)
            {
                int k=i==-9?i:i+1;
                cloth.Spindle(At(k,false),At(k,true),.008f,.008f,gold);
                for(int n=0;n<14;n++) cloth.Gem(Vector3.Lerp(At(k,false),At(k,true),n/14f),.007f,silver);
            }
        }
    }

    internal Wizard()
    {
        root=new GameObject("Aurel • human sorcerer").transform;
        material.SetTexture("_Weave",Resources.Load<Texture2D>("Library/quatrefoil_jacquard_fabric"));
        material.SetTexture("_Hide",Resources.Load<Texture2D>("Library/brown_leather"));
        var tails=new Shape();
        tails.Band(silk,64,.015f,(-.24f,.254f,.188f,0),(-.07f,.203f,.15f,0),(.076f,.146f,.124f,0));
        tails.Band(silver,64,.015f,(-.24f,.255f,.19f,0),(-.232f,.254f,.189f,0));
        foreach(int s in new[]{-1,1})Panel(tails,s,-.272f,.055f,.26f,.169f,.204f,.141f);
        tails.Spindle(new(0,-.27f,.205f),new(0,.04f,.144f),.006f,.002f,silk);
        skirt=tails.Mount(root,Vector3.up*.975f,material,"Ivory tabard");
        var coat=new Shape();
        coat.Band(velvet,44,.012f,(-.052f,.194f,.153f,0),(.09f,.148f,.123f,0),(.32f,.216f,.153f,0),(.44f,.247f,.132f,0),(.5f,.104f,.094f,0));
        coat.Band(plate,32,0,(-.016f,.186f,.15f,0),(.05f,.17f,.138f,0));
        coat.Band(gold,32,0,(.041f,.174f,.141f,0),(.051f,.172f,.14f,0));
        coat.Band(silk,28,0,(.45f,.102f,.106f,0),(.545f,.082f,.083f,0));
        coat.Band(ivory,28,0,(.525f,.088f,.088f,0),(.542f,.085f,.085f,0));
        Panel(coat,1,.055f,.382f,.121f,.181f,.143f,.177f);
        foreach(int face in new[]{-1,1})
        {
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 P(float x,float y,float z)=>new(x*side,y,z*face);
                for(int i=0;i<3;i++)
                {
                    var a=P(.004f,.484f-.022f*i,.121f);
                    var b=P(.083f+i*.021f,.386f,.151f);
                    var end=P(.04f,.33f-.021f*i,.167f);
                    coat.Curve(a,b,end,.007f,.005f,i==0?silver:gold);
                    coat.Curve(end,P(.165f,.345f,.141f),P(.22f,.437f-.021f*i,.096f),.005f,.009f,i==0?gold:silver);
                }
                for(int k=0;k<6;k++)
                {
                    float t=k/6f;
                    var a=P(.05f+.13f*t,.438f-.046f*t,.151f-.035f*t);
                    var b=P(.044f+.086f*t,.276f+.061f*t,.173f-.022f*t);
                    coat.Curve(a,P(.145f,.375f-.012f*k,.178f),b,.0055f,.003f,k%2==0?gold:ivory);
                    coat.Gem(b,.012f,gold);
                }
                for(int k=0;k<3;k++)
                {
                    float y=.09f+.044f*k;
                    coat.Curve(P(0,y,.17f),P(.08f,y+.012f,.175f),P(.117f,y+.106f,.146f),.004f,.002f,gold);
                }
                coat.Curve(P(.194f,.397f,.108f),P(.177f,.229f,.134f),P(0,.194f,.156f),.012f,.003f,gold);
                coat.Curve(P(0,.194f,.156f),P(.131f,.159f,.145f),P(.039f,.054f,.147f),.006f,.003f,silver);
                coat.Curve(P(.151f,.072f,.091f),P(.09f,-.018f,.17f),P(.015f,.022f,.166f),.006f,.005f,gold);
            }
            coat.Gem(new(0,.316f,face*.177f),.074f,plate);
            coat.Gem(new(0,.316f,face*.192f),.061f,gold);
            coat.Gem(new(0,.316f,face*.207f),.039f,jewel);
            coat.Gem(new(0,.408f,face*.163f),.061f,gold);
            coat.Gem(new(0,.406f,face*.182f),.036f,jewel);
            coat.Gem(new(0,.018f,face*.154f),.047f,gold);
        }
        torso=coat.Mount(root,Vector3.up*.975f,material,"Gilt brocade");
        var locks=new Shape();
        locks.Ball(new(0,.204f,.001f),new(.097f,.056f,.112f),hair,32);
        locks.Ball(new(0,.122f,-.042f),new(.098f,.117f,.076f),hair,32);
        locks.Ball(new(0,.134f,-.045f),new(.099f,.128f,.081f),hair,34);
        for(int i=0;i<154;i++)
        {
            float a=i*2*PI/154;
            float x=Sin(a),z=Cos(a),strand=Sin(53*a);
            Color tint=hair*(.5f+.53f*Abs(Sin(a*19)));
            float front=SmoothStep(0,1,(z-.32f)*2);
            var end=new Vector3(x*.107f+.005f*strand-.026f*front,.012f+.143f*front+.013f*strand+.012f*z+.018f*x*front,.126f*z+.005f*strand);
            var peak=new Vector3(x*.135f+.016f,.228f,.155f*z);
            locks.Curve(new(.036f,.25f,.017f),peak,end,.018f,.0012f,tint,11,5);
        }
        for(int i=0;i<21;i++)
            locks.Curve(new(.045f,.239f,.042f),new(.04f-i*.006f,.20f,.149f),new(-.001f-i*.004f,.124f+.00135f*i,.119f-i*.0015f),.011f,.0003f,hair*(.7f+i*.035f));
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            var eye=new Vector3(s*.035f,.125f,.093f);
            locks.Ball(eye-Vector3.forward*.015f,new(.015f,.013f,.015f),new(.42f,.337f,.263f,.021f),18);
            locks.Ball(eye,new(.0062f,.0065f,.0028f),new(.046f,.022f,.012f,.018f));
            locks.Ball(eye+Vector3.forward*.002f,new(.0033f,.005f,.0014f),silk);
            locks.Ball(eye+new Vector3(.0013f,.002f,.0032f),Vector3.one*.00091f,ivory,8);
            locks.Curve(new(s*.017f,.124f,.096f),new(s*.034f,.136f,.101f),new(s*.051f,.126f,.088f),.0017f,.0012f,hair);
            locks.Curve(new(s*.012f,.137f,.101f),new(s*.037f,.147f,.101f),new(s*.062f,.139f,.086f),.0041f,.0011f,hair);
            locks.Curve(new(s*.016f,.134f,.099f),new(s*.036f,.145f,.102f),new(s*.056f,.14f,.088f),.0025f,.0005f,hair);
        }
        head=locks.Mount(torso,Vector3.up*.541f,material,"Chestnut hair");
        var faceMesh=Object.Instantiate(Resources.Load<Mesh>("Library/Human"));
        var pigment=new Color[faceMesh.vertexCount];var positions=faceMesh.vertices;
        for(int k=0;k<positions.Length;k++)
        {
            var p=positions[k];
            float lip=Exp(-Pow((p.y-.051f)*170,2)-Pow(p.x*42,2));
            float socket=Exp(-Pow((Abs(p.x)-.035f)*46,2)-Pow((p.y-.128f)*67,2));
            float cheek=Exp(-Pow((Abs(p.x)-.054f)*53,2)-Pow((p.y-.082f)*41,2));
            float undercut=.27f*Exp(-Pow((p.y-.03f)*39,2))+.42f*SmoothStep(0,1,(p.y-.14f)*31);
            var complexion=Color.Lerp(skin,new Color(.52f,.186f,.128f,.025f),cheek*.64f);
            complexion*=1-.57f*socket-undercut;
            pigment[k]=Color.Lerp(complexion,new Color(.31f,.075f,.05f,.025f),lip);
            pigment[k].a=.025f;
        }
        faceMesh.colors=pigment;
        var faceObj=new GameObject("Human");
        faceObj.transform.SetParent(head,false);
        faceObj.AddComponent<MeshFilter>().sharedMesh=faceMesh;
        faceObj.AddComponent<MeshRenderer>().sharedMaterial=material;
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            var sleeve=new Shape();
            sleeve.Band(silk,28,.013f,(-.34f,.058f,.063f,0),(-.24f,.069f,.068f,0),(-.09f,.083f,.091f,0),(.025f,.08f,.078f,0));
            sleeve.Ball(new(0,.006f,0),new(.101f,.077f,.127f),ivory,24);
            for(int j=0;j<3;j++)
            {
                float y=-.034f-j*.023f;
                sleeve.Band(j==0?gold:silver,32,0,(y,.098f,.112f,0),(y+.007f,.099f,.115f,0));
            }
            sleeve.Band(gold,28,0,(-.183f,.079f,.084f,0),(-.17f,.08f,.085f,0));
            arms[i]=sleeve.Mount(torso,new(s*.224f,.419f,0),material,"Pearl mantle");
            var hand=new Shape();
            hand.Band(silk,32,.014f,(-.26f,.1f,.097f,0),(-.22f,.088f,.083f,0),(-.082f,.059f,.062f,0),(.028f,.061f,.067f,0));
            hand.Band(gold,32,0,(-.258f,.102f,.099f,0),(-.249f,.101f,.098f,0));
            for(int j=0;j<8;j++)
            {
                float a=j*PI/4;
                Vector3 At(float r,float angle,float y)=>new(r*Cos(angle),y,r*Sin(angle));
                hand.Curve(At(.101f,a,-.25f),At(.084f,a+.55f,-.16f),At(.068f,a,-.085f),.006f,.002f,silver);
                hand.Gem(At(.094f,a,-.219f),.018f,gold);
            }
            hand.Ball(new(0,-.29f,0),new(.047f,.074f,.045f),plate);
            for(int f=0;f<4;f++)
            {
                float z=.032f-.021f*f;
                hand.Curve(new(.024f*s,-.317f,z),new(.032f*s,-.382f+.005f*f,z),new(-.015f*s,-.365f+.003f*f,z+.003f),.013f,.009f,skin,10);
            }
            hand.Curve(new(-.028f*s,-.297f,.009f),new(-.041f*s,-.343f,.053f),new(-.01f*s,-.348f,.04f),.016f,.01f,skin);
            elbows[i]=hand.Mount(arms[i],Vector3.down*.307f,material,"Embroidered cuff");
            var thigh=new Shape();
            thigh.Band(velvet,32,.027f,(-.452f,.081f,.079f,0),(-.325f,.109f,.102f,0),(-.118f,.116f,.127f,0),(0,.09f,.101f,0));
            thigh.Band(silver,28,.018f,(-.229f,.118f,.121f,0),(-.22f,.119f,.122f,0));
            foreach(int side in new[]{-1,1})
            {
                Vector3 Stitch(float a,float y)=>new(.117f*Sin(a),y,side*.13f*Cos(a));
                for(int j=-2;j<2;j++)
                {
                    float a=.68f*j;
                    thigh.Curve(Stitch(a,-.231f),Stitch(a+.21f,-.254f),Stitch(a+.34f,-.295f),.004f,.005f,silver);
                    thigh.Curve(Stitch(a+.34f,-.295f),Stitch(a+.52f,-.261f),Stitch(a+.68f,-.231f),.005f,.004f,silver);
                }
            }
            legs[i]=thigh.Mount(root,new(s*.103f,.94f,0),material,"Breeches");
            var boot=new Shape();
            boot.Band(silk,32,.015f,(-.486f,.074f,.157f,.053f),(-.412f,.077f,.159f,.056f),(-.353f,.062f,.078f,0),(-.29f,.067f,.068f,0),(-.12f,.099f,.092f,0),(.06f,.088f,.084f,0));
            boot.Band(plate,32,0,(-.52f,.076f,.162f,.053f),(-.482f,.077f,.162f,.053f));
            for(int j=0;j<3;j++)
            {
                float y=-.38f+.137f*j, r=.073f+.015f*j;
                boot.Band(j==0?gold:plate,24,0,(y,r,r,0),(y+.023f,r,r,0));
            }
            boot.Band(silver,28,0,(-.386f,.081f,.135f,.036f),(-.367f,.073f,.111f,.029f));
            boots[i]=boot.Mount(legs[i],Vector3.down*.426f,material,"High boots");
        }
        var blade=new Shape();
        blade.Spindle(new(0,0,-.19f),new(0,0,.17f),.022f,.026f,plate);
        for(int sign=-1;sign<=1;sign+=2)
        {
            blade.Curve(new(0,0,.18f),new(sign*.196f,0,.062f),new(sign*.107f,.008f,.24f),.031f,.003f,plate);
            blade.Curve(new(sign*.092f,0,.11f),new(sign*.118f,0,.28f),new(sign*.02f,0,.337f),.016f,.001f,silver);
            blade.Spindle(new(sign*.044f,0,.24f),new(0,0,1.12f),.018f,.001f,silver,5);
        }
        blade.Spindle(new(0,0,.165f),new(0,0,1.12f),.056f,.001f,plate,4);
        blade.Gem(new(0,0,.164f),.077f,jewel);
        focus=blade.Mount(elbows[1],new(0,-.336f,0),material,"Astral thorn");
    }

    public void Pose(Vector3 at,float yaw,Vector3 move,float charge,float elapsed,bool visible,bool fire,float pitch)
    {
        root.gameObject.SetActive(visible);
        if(!visible) return;
        root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        pace=MoveTowards(pace,Clamp01(move.magnitude),Time.unscaledDeltaTime*7);
        stride+=Time.deltaTime*9*pace;
        float step=Sin(stride)*pace;
        float reach=Exp(-elapsed*4.1f);
        float lift=SmoothStep(0,1,charge);
        float draw=Max(lift,1-SmoothStep(0,1,elapsed/.145f));
        reach*=SmoothStep(0,1,elapsed/.095f);
        torso.localPosition=Vector3.up*(.975f+.009f*Sin(Time.time*3)+.031f*Abs(step)-draw*.08f);
        torso.localRotation=Quaternion.Euler(6*pace+reach*18,-draw*29+reach*18+step*5,draw*-5);
        head.localRotation=Quaternion.Euler(pitch*.51f,draw*26,0);
        skirt.localRotation=Quaternion.Euler(8*pace,step*6,step*3);
        for(int k=0;k<2;k++)
        {
            float sign=k*2-1;
            legs[k].localRotation=Quaternion.Euler(step*sign*29-6*pace,0,sign*2);
            boots[k].localRotation=Quaternion.Euler(Max(0,sign*Cos(stride))*pace*36,0,0);
            arms[k].localRotation=Quaternion.Euler(-9+sign*step*24-draw*(k==1?88:59)-reach*(97-pitch*.6f),-sign*17,sign*(14+draw*36));
            elbows[k].localRotation=Quaternion.Euler(-18-draw*(k==1?43:24),0,-sign*9);
        }
        focus.localRotation=Quaternion.Euler(-21+draw*64+reach*98,62-draw*41-reach*26,fire?35:0);
    }
}
