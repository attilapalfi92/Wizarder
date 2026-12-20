using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

internal sealed partial class Marches
{
    // Branches and the stem share a cuttable wood mesh. The crown hangs from
    // the same local origin and follows the upper piece on a low spell strike.
    sealed class Timber
    {
        internal Mesh trunk,crown,far;
        internal bool wet;
    }

    static Material Needles(bool wet)
    {
        int width=wet?512:256,left=0;
        var tex=new Texture2D(width,256,TextureFormat.RGBA32,true,true)
            {name=wet?"Cypress garlands":"Fir branchlets",wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[width*256];
        void Stroke(Vector2 start,Vector2 end,float radius,float brightness)
        {
            int steps=CeilToInt((end-start).magnitude*1.32f)+1;
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps,r=Max(.59f,radius*(1-.73f*t));
                var p=Vector2.Lerp(start,end,t);
                for(int x=Max(0,(int)(p.x-r));x<=Min(255,(int)(p.x+r));x++)
                for(int y=Max(0,(int)(p.y-r));y<=Min(255,(int)(p.y+r));y++)
                {
                    float a=x-p.x,b=y-p.y;
                    if(a*a+b*b>r*r)continue;
                    float f=brightness*(.62f+.37f*t);
                    pixels[left+x+width*y]=new Color(f,f,f);
                }
            }
        }
        for(int i=0;i<25;i++)
        {
            float t=(i+.35f)/25,y=14+212*t;
            var joint=new Vector2(128,y);
            float side=i%2==0?1:-1;
            var end=joint+new Vector2(side*Range(63f,105f)*(1-.76f*t),Range(28f,50f)*(1-.44f*t));
            Stroke(joint,end,3.4f,.56f);
            for(int j=0;j<11;j++)
            {
                var root=Vector2.Lerp(joint,end,(j+.2f)/11);
                var dir=(end-joint).normalized;
                var up=new Vector2(-dir.y,dir.x)*(j%2==0?1:-1);
                var tip=root+dir*Range(5f,17f)+up*Range(6f,17f);
                if(wet)tip=root+new Vector2(Range(-9f,9f),Range(11f,33f));
                Stroke(root,tip,wet?2.94f:1.72f,Range(.48f,1.06f));
                if(!wet)
                {
                    float f=Range(.58f,1f);
                    Stroke(root+dir*2,tip+dir*4+up*(4*Sin(j+2.3f*i)),1.2f,f);
                    Stroke(root,root+dir*6-up*(6+4*Cos(j*3.2f)),1.08f,f*.76f);
                }
            }
        }
        Stroke(new(128,0),new(128,254),4,.54f);
        if(wet)
        {
            // Moss trails in separate ropes of unequal length. A second
            // page keeps the gaps open when sprayed against a bright sky.
            var saved=state;
            InitState(92105);
            left=256;
            for(int k=0;k<18;k++)
            {
                float x=25+k*12;
                float length=Range(81f,249f)*(1-.23f*Abs(x-128)/128);
                float angle=Range(0,PI*2);
                var prev=new Vector2(128,0);
                for(int j=0;j<18;j++)
                {
                    float t=(j+1)/18f;
                    var next=new Vector2(Lerp(128,x,Blend(0,.38f,t))+7*Sin(angle+t*7),length*t);
                    Stroke(prev,next,Range(1.68f,3.1f)*(1-.65f*t),Range(.56f,.87f));
                    for(int s=-1;s<=1;s+=2)
                    {
                        var p=prev+new Vector2(s*Range(2f,8f),Range(7f,19f));
                        Stroke(prev,p,Range(.99f,2.7f),Range(.61f,1.05f));
                    }
                    prev=next;
                }
            }
            state=saved;
        }
        tex.SetPixels32(pixels);
        tex.Apply(true,true);
        var mat=new Material(Resources.Load<Shader>("Brush")){enableInstancing=true};
        mat.SetFloat("_Needles",wet?3:1);mat.SetTexture("_Brush",tex);
        return mat;
    }

    static void Stem(Masonry bark,Color wood,System.Func<float,Vector3> point,
        System.Func<float,float> radius,float variant,float flareHeight,float flareWidth)
    {
        // Reuse the actual vertices at each bend. Separate tubes used to
        // show rings of sky or water through the trunk at shoulder height.
        const int sides=14,steps=12;
        Vector3[] Ring(float t)
        {
            var section=new Vector3[sides];
            var centre=t<0?Vector3.down*.58f:point(t);
            var flare=1-Blend(0,flareHeight,t);
            for(int k=0;k<sides;k++)
            {
                float a=k*(2*PI/sides)+.49f*t;
                float r=radius(Max(0,t))*(1+.05f*Sin(k*4.27f+variant+11*t));
                r+=flare*flareWidth*(1+.83f*Cos(k*2.91f+variant));
                section[k]=centre+new Vector3(Cos(a),0,Sin(a))*r;
            }
            return section;
        }
        var lower=Ring(-1);
        float low=-.58f;
        for(int j=0;j<=steps;j++)
        {
            float t=j/(float)steps;
            var upper=Ring(t);
            var mid=(lower[0]+lower[sides/2]+upper[0]+upper[sides/2])*.25f;
            float high=point(t).y;
            for(int k=0;k<sides;k++)
            {
                int next=(k+1)%sides;
                bark.Furrow(lower[k],lower[next],upper[next],upper[k],mid,wood,k,sides,
                    radius(.26f),low,high);
            }
            low=high;
            lower=upper;
        }
        bark.Polygon(lower,point(.94f),wood,-2);
    }

    static Timber Trunk(bool wet,int variant)
    {
        var bark=new Masonry();
        var hands=new Batch();
        var far=new Batch();
        var wood=wet?new Color(.282f,.143f,.071f,.47f):new Color(.16f,.101f,.052f);
        var leaf=wet?new Color(.158f,.287f,.077f):new Color(.058f,.174f,.11f);
        leaf*=Range(.84f,1.31f);
        Vector3 Radial(float a)=>new(Cos(a),0,Sin(a));
        var lean=Radial(variant*2.38f)*Range(.15f,.75f);
        float height=wet?6.05f:9.17f;
        Vector3 Point(float t)=>new Vector3(lean.x*t*t,height*t,lean.z*t*t)+
            new Vector3(.094f*Sin(t*4.3f),0,.073f*Sin(t*7.2f))+
            (wet?.24f:.051f)*Sin(PI*t)*Radial(t*8.64f+variant);
        float Radius(float t)=>wet?.45f-.327f*t:.265f-.241f*t+.083f*Exp(-21*t);
        Stem(bark,wood,Point,Radius,variant,wet?.36f:.083f,wet?.19f:.081f);
        for(int j=0;j<9;j++)
        {
            var dir=Radial(.68f*j+variant);
            var knee=dir*Range(.38f,.71f)+Vector3.up*(wet?.61f+.17f*Cos(j):.19f+.11f*Sin(j));
            float length=wet?Range(1.16f,2f):Range(.74f,1.12f);
            var start=Point(wet?Range(.119f,.218f):Range(.043f,.093f));
            Crook(bark,start,knee,dir*length-Vector3.up*.449f,wet?.283f:.156f,
                wet?.161f:.109f,.031f,wood,7);
            if(wet && j%2==0)
                bark.Rib(dir*length-Vector3.up*.31f,dir*(length-.24f)+Vector3.up*Range(.61f,1.28f),.17f,.029f,wood);
        }
        // The tiny reserve at the centre of the texture holds the distant stem.
        for(int k=0;k<2;k++)
        {
            var cross=Radial(k*PI*.5f);
            far.Blade(Vector3.down*.41f,cross*(wet?.34f:.24f),Point(1),wood);
            far.v[^2]=Point(1)+cross*.04f;
            far.v[^1]=Point(1)-cross*.04f;
            for(int j=far.uv.Count-4;j<far.uv.Count;j++)far.uv[j]=new(wet?.25f:.5f,.045f);
        }
        if(!wet)
        {
            float baseHeight=Range(.23f,.38f);
            for(int j=0;j<18;j++)
            {
                float t=Range(.14f,baseHeight+.16f);
                var dir=Radial(j*2.39f);
                var p=Point(t);
                var tip=p+dir*Range(.31f,.89f)+Vector3.up*Range(-.36f,.25f);
                var fork=Vector3.Lerp(p,tip,.68f)+Vector3.up*(.077f*Sin(j*2.1f));
                bark.Rib(p,fork,.047f,.026f,wood);
                bark.Rib(fork,tip,.029f,.007f,wood,4);
                if(j%3!=0)
                {
                    var twig=tip+.176f*Radial(j*2.39f+1.23f)-Vector3.up*(.131f+.16f*Sin(j));
                    bark.Rib(fork,twig,.016f,.004f,wood,4);
                }
            }
            // Wind strips a different side of each tree. Keep each primary
            // branch on the same bearing in both LODs to preserve gaps and
            // long isolated tips as the walker passes through a stand.
            float wind=variant*2.72f+.17f;
            float fullness=.96f+.129f*Cos(variant*2.3f);
            void Bough(Batch batch,Vector3 from,Vector3 edge,Vector3 end,Color tint)
            {
                batch.Blade(from,edge,end,tint);
                batch.v[^2]=end+edge*.71f;
                batch.v[^1]=end-edge*.71f;
            }
            for(int j=0;j<92;j++)
            {
                float t=(j+.1f)/92f,u=Lerp(baseHeight,.985f,t);
                float bearing=2.397f*j+Range(-.12f,.12f);
                float lee=Cos(bearing-wind);
                float notch=Pow(Max(0,Sin(13.1f*t+wind+.83f*lee)),4);
                u+=.026f*Sin(j*4.63f+wind)*(1-t);
                var dir=Radial(bearing);
                var side=Vector3.Cross(dir,Vector3.up);
                float length=(.246f+2.13f*Pow(1-t,.74f))*Range(.73f,1.13f);
                length*=fullness*(1.07f+.162f*lee-.272f*notch+.108f*Sin(j*3.72f+variant));
                var root=Point(u);
                float bow=Sin(j*2.15f+.67f*variant);
                float drop=(1-t)*(.23f+.32f*notch);
                var elbow=root+dir*(.53f*length)+Vector3.up*(.23f*t-.147f-drop);
                var tip=root+(dir+side*(.124f*bow))*length+Vector3.up*(.49f*t-drop+Range(-.51f,.054f));
                if(j%3==0)
                {
                    Crook(bark,root,elbow,tip,.076f*(1-.62f*t),.031f,.008f,wood,4);
                }
                var shade=leaf*Range(.67f,1.27f)*(.68f+.72f*t);
                var blade=(side+Vector3.up*(.34f*bow))*(.426f*length);
                Bough(hands,root,blade,tip,shade);
                Bough(hands,root,(Vector3.up+side*(.37f*bow))*(.24f*length),tip,shade*.84f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var shoot=tip+side*(sign*length*Range(.15f,.38f))-Vector3.up*Range(.15f,.62f)*(1-.63f*t);
                    Bough(hands,elbow,(side+Vector3.up*(.82f*sign))*(.269f*length),shoot,shade);
                }
                float roll=j%2==0?Range(-1f,1f):bow;
                if(j%4!=3)
                    Bough(far,root,(side+Vector3.up*(.87f*roll))*(.58f*length),tip,shade);
                if(j%5==3)
                    Bough(far,elbow,(Vector3.up+side*bow)*(.318f*length),
                        tip-Vector3.up*(.41f*(1-t))+side*(.24f*length*roll),shade*.86f);
            }
            for(int j=0;j<5;j++)
            {
                var dir=Radial(2.4f*j);
                var tip=Point(1)+Vector3.up*(.48f-.11f*j)+dir*(j*.091f);
                Bough(hands,Point(.89f),dir*.34f,tip,leaf*1.29f);
                Bough(far,Point(.89f),dir*.34f,tip,leaf*1.29f);
            }
        }
        else
        {
            // Knees and water-worn buttresses support a flared crown. Pendulous
            // curtains of moss hang from the ends of the crooked boughs.
            void Spray(Batch batch,Vector3 p,Vector3 edge,Vector3 tip,Color shade,bool moss=false)
            {
                batch.Blade(p,edge,tip,shade);
                for(int i=batch.uv.Count-4;i<batch.uv.Count;i++)
                {
                    var uv=batch.uv[i];
                    batch.uv[i]=new Vector2(.484f*uv.x+(moss?.508f:.008f),uv.y);
                }
            }
            for(int j=0;j<11;j++)
            {
                var dir=Radial(j*2.39f);
                var side=Vector3.Cross(Vector3.up,dir);
                var root=Point(Range(.56f,.96f));
                var fork=root+dir*Range(.74f,1.77f)+Vector3.up*Range(.66f,1.29f);
                var bend=Vector3.Lerp(root,fork,.68f)+side*.21f-Vector3.up*(.18f*Cos(j));
                Crook(bark,root,bend,fork,.156f,.115f,.084f,wood,7);
                for(int k=0;k<3;k++)
                {
                    var tip=fork+dir*Range(.68f,1.44f)+side*((k-1)*.88f)+Vector3.up*Range(.25f,1.25f);
                    bark.Rib(fork,tip,.092f,.021f,wood,5);
                    var tint=leaf*Range(.5f,1.09f);
                    Spray(hands,fork,side*1.13f,tip+Vector3.up*.51f,tint);
                    Spray(hands,fork,Vector3.up*.89f,tip+dir*.82f,tint);
                    float drop=Range(.49f,2.71f);
                    for(int i=0;i<4;i++)
                    {
                        var fringe=tip+insideUnitSphere*.27f;
                        float fall=drop*(1.01f+.36f*Cos(i*1.41f+j));
                        var end=fringe-Vector3.up*fall+dir*(.26f+.21f*Sin(i*3.18f+k));
                        Spray(hands,fringe,Radial(i*.83f)*.65f,end,tint*.72f,true);
                    }
                    Spray(far,root,side*1.33f,tip+Vector3.up*.46f,tint);
                    Spray(far,tip,side*.94f,tip-Vector3.up*drop,tint*.67f,true);
                }
            }
        }
        var trunk=bark.Geometry(wet?"Fen cypress":"Silver fir");
        bark.LivingStem(trunk);
        return new Timber{trunk=trunk,wet=wet,
            crown=hands.Geometry("Living boughs"),far=far.Geometry("Distant boughs")};
    }
    static MeshRenderer RenderPart(GameObject obj,Mesh mesh,Material mat,bool shadow)
    {
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;
        renderer.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
        return renderer;
    }
    void Plant(Transform root,Material wood,Material leaf,Timber tree,float x,float z,float size)
    {
        float rotation=Range(0f,360f);
        // Reserve space for the spread of the boughs as well as the trunk.
        // Take the angle before culling to leave the rest of the grove fixed.
        if(WaysideBells.Reserve(x,z,2.9f+2.2f*size) ||
            Rookery.Reserve(x,z,2.92f) || RoadDistance(x,z)<4.16f)return;
        var stem=new GameObject(tree.trunk.name){layer=14};
        stem.transform.SetParent(root,false);
        stem.transform.SetPositionAndRotation(At(x,z,-.21f),Quaternion.Euler(0,rotation,0));
        stem.transform.localScale=Vector3.one*size;
        var trunk=RenderPart(stem,tree.trunk,wood,true);
        var boughs=new GameObject("Crown"){layer=14};
        boughs.transform.SetParent(stem.transform,false);
        var needles=RenderPart(boughs,tree.crown,leaf,true);
        var shape=new GameObject("Distant tree"){layer=14};
        shape.transform.SetParent(stem.transform,false);
        var far=RenderPart(shape,tree.far,leaf,false);
        var group=stem.AddComponent<LODGroup>();
        group.SetLODs(new[]{
            new LOD(.284f,new Renderer[]{trunk,needles}),
            new LOD(.012f,new Renderer[]{far})
        });
        group.RecalculateBounds();
        props.Add(stem,ashSize:1).leaves=boughs;
    }

    static bool TreeGap(float x,float z)
    {
        if(Reserved(x,z,2.3f,false) || PlantingRoad(x,z)<4.16f)return true;
        if(Abs(x+250)<14 && Abs(z+126)<22 || Abs(x-234)<14 && Abs(z+130)<14)return true;
        if(Abs(x-236)<18 && Abs(z+393)<22 || Abs(x-76)<16 && Abs(z+541)<18)return true;
        // Keep the view from the meadow to the eastern chain open.
        if(x>172 && z<-325 && z>-407 && Abs(x+z+167)<19)return true;
        return false;
    }
    void Woodlands()
    {
        var saved=state;
        InitState(3127);
        var fir=Needles(false);var cypress=Needles(true);
        var wood=new Material(woodFinish);
        wood.SetFloat("_Bark",2);
        var trees=new Timber[8];
        for(int i=0;i<trees.Length;i++)trees[i]=Trunk(i>=5,i);
        var forest=new GameObject("Firwood and fen").transform;
        // Jittered plots give each trunk room to fall. Thin the forest into
        // scattered stands and wind-bent solitary trees near the snowline.
        for(int u=110;u<302;u+=8)
        for(int v=-248;v<-30;v+=8)
        {
            float x=u+Range(1f,7f),z=v+Range(1f,7f);
            if(TreeGap(x,z) || value>.53f+.37f*PerlinNoise(.08f*x,.08f*z))continue;
            Plant(forest,wood,fir,trees[Range(0,5)],x,z,Range(1.13f,2.36f));
        }
        for(int u=-297;u<-117;u+=12)
        for(int v=-230;v<-36;v+=12)
        {
            float x=u+Range(2f,10f),z=v+Range(2f,10f);
            if(TreeGap(x,z) || value<.35f)continue;
            Plant(forest,wood,cypress,trees[Range(5,8)],x,z,Range(.82f,1.56f));
        }
        for(int u=74;u<302;u+=11)
        for(int v=-488;v<-244;v+=11)
        {
            float x=u+Range(1f,10f),z=v+Range(1f,10f);
            if(TreeGap(x,z) || x<110 && z>-378)continue;
            float h=Height(x,z);
            float density=(.52f+.49f*Cos(x*.11f+z*.14f))*Blend(59,18,h);
            if(value>density*.76f || Abs(Height(x+1,z)-h)>.68f)continue;
            Plant(forest,wood,fir,trees[Range(0,5)],x,z,Range(.75f,1.69f)*Lerp(1,.68f,Blend(25,51,h)));
        }
        state=saved;
    }
}
