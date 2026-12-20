using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

internal sealed partial class Marches
{
    sealed class Vegetation
    {
        readonly Batch sprays=new();
        readonly LanternGlass fireflies=new();
        static Vector3 Dir(float a)=>new(Cos(a),0,Sin(a));

        void Card(int page,Vector3 root,Vector3 across,Vector3 end,Color tint)
        {
            if(sprays.v.Count>64000)return;
            sprays.Blade(root,across,end,tint);
            var corner=new Vector2(page%4,page/4);
            for(int i=sprays.uv.Count-4;i<sprays.uv.Count;i++)
                sprays.uv[i]=(corner+.98f*sprays.uv[i]+Vector2.one*.01f)*.25f;
        }
        void Bush(int page,Vector3 at,float height,float width,int stems)
        {
            float a=Range(0f,PI);
            for(int i=0;i<stems;i++)
            {
                float dir=a+2.42f*i;
                var tip=at+Vector3.up*(height*Range(.76f,1.14f))+Dir(dir)*(width*.28f);
                float brightness=Range(.74f,1.27f);
                if(page is 3 or 4 or 5 or 6 or 7 or 15)brightness*=1.63f;
                Card(page,at,Dir(dir+PI*.5f)*width,tip,new(brightness,brightness,brightness));
            }
        }
        void Rosette(Vector3 at)
        {
            float h=Range(.29f,.76f),a=Range(0f,PI);
            for(int i=0;i<8;i++)
            {
                var arm=Dir(i*2.39f+a);
                var tip=at+(arm*Range(.49f,1.21f)+Vector3.up*Range(.36f,1.12f))*h;
                float light=Range(.74f,1.48f);
                Card(i%3,at,Vector3.Cross(arm,Vector3.up)*h*.29f,tip,new(light,light,light));
            }
        }
        void LilyPads(Vector3 p)
        {
            int pads=Range(3,8);
            for(int k=0;k<pads;k++)
            {
                var dir=Dir(2.4f*k);
                var mid=p+dir*(k*.16f);
                if(WaterDepth(mid.x,mid.z)<.074f)continue;
                mid.y=Waterline+.026f+.007f*k;
                float radius=Range(.169f,.347f);
                Card(k==0?12:11,mid-radius*dir,Vector3.Cross(dir,Vector3.up)*radius,mid+radius*dir,Color.white);
                if(k==0 && value>.47f)
                {
                    Bush(5,mid,.133f,.078f,3);
                    fireflies.Add(mid+Vector3.up*.21f,.76f,new(.43f,.83f,.271f),LanternGlass.Kind.Moth);
                }
            }
        }
        internal void FenBank(float x,float z)
        {
            if(RoadDistance(x,z)<2.11f)return;
            var at=At(x,z,-.027f);
            float bank=at.y-Waterline;
            if(bank<-.244f)
            {
                if(value<.143f)LilyPads(at);
                return;
            }
            if(bank<.21f)
            {
                float h=Range(.64f,1.33f);
                Bush(Range(8,11),at,h,.49f*h,3);
                if(value<.36f)Bush(10,at,h*.73f,.51f*h,3);
            }
            else if(value<.31f)Rosette(at);
            if(value<.18f)
            {
                var colour=Color.Lerp(new(1.64f,1.43f,.37f),new(.32f,1.37f,.44f),value);
                fireflies.Add(at+Vector3.up*Range(.61f,1.42f),Range(.43f,1.39f),colour,LanternGlass.Kind.Moth);
            }
        }
        internal void Wood(float x,float z)
        {
            if(RoadDistance(x,z)<2.17f)return;
            var at=At(x,z,-.023f);
            if(value<.87f)Rosette(at);
            else Bush(value<.61f?4:3,at,Range(.37f,.93f),.26f,3);
        }
        internal void Pasture(float x,float z)
        {
            float road=RoadDistance(x,z);
            if(road<1.71f || Height(x,z)>39)return;
            float flower=PerlinNoise(x*.127f,z*.094f);
            if(flower<.51f && (road>3.2f || value<.81f))return;
            float t=PerlinNoise(x*.059f+132,z*.081f);
            int hue=t<.36f?7:t<.483f?5:t<.528f?15:t<.671f?3:4;
            if(value<.24f)hue=6;
            float h=hue is 3 or 4?Range(.46f,.84f):Range(.28f,.57f);
            for(int i=0;i<3;i++)
            {
                var p=At(x+Range(-.54f,.54f),z+Range(-.54f,.54f),-.022f);
                Bush(hue,p,h*Range(.69f,1.13f),.25f,2);
            }
        }
        internal void Desert(float x,float z)
        {
            if(RoadDistance(x,z)<3.1f || Height(x,z)>18)return;
            var p=At(x,z,-.061f);
            int page=value<.34f?14:13;
            float h=Range(.38f,.93f);
            Bush(page,p,h,h*.61f,4);
        }
        internal void Finish(Material plants,Material glass,Transform root,Breakables props)
        {
            if(sprays.v.Count==0)return;
            var go=sprays.Build("Ground cover",plants,16);
            go.transform.SetParent(root,false);
            var mesh=go.GetComponent<MeshFilter>().sharedMesh;
            props.Underbrush(mesh,sprays.v,Vector3.zero,sprays.uv);
            mesh.UploadMeshData(true);
            fireflies.Attach(glass,go.transform,14);
        }
    }
    void Understory(Material glass)
    {
        var saved=state;
        InitState(98427);
        var plants=new Herbarium().Draw();
        var root=new GameObject("Banks and alpine flowers").transform;
        const int span=36;
        for(int u=-315;u<303;u+=span)
        for(int v=-463;v<-17;v+=span)
        {
            if(u>-140 && u<77)continue;
            var population=new Vegetation();
            int count=v<-249 && u<0?31:v<-249?572:252;
            for(int j=0;j<count;j++)
            {
                float x=u+value*span,z=v+value*span;
                if(z>-26 || x>308 || Reserved(x,z))continue;
                if(Fen(x,z)>.56f)population.FenBank(x,z);
                else if(x>117 && z>-236)population.Wood(x,z);
                else if(x>124 && z<-234)population.Pasture(x,z);
                else if(x<-119 && z<-262 && z>-416)population.Desert(x,z);
            }
            population.Finish(plants,glass,root,props);
        }
        state=saved;
    }
}
