using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Dawnwatch
{
    sealed partial class Theatre
    {
        // The sounding board bends back towards the dark vault. The
        // neck sweeps forward, widening the fan of luminous bronze wire.
        static Vector3 Sound(float t)=>N(17.65f*t,11.7f+8.69f*t*t,71.54f);
        static Vector3 Neck(float t)=>N(20.93f*t,47.65f+11.24f*t*t,68.83f);
        static Vector3 Horn(int side,float t)=>N(side*(13.5f+8.9f*Sin(PI*t)+3.1f*t*t),
            11.5f+60*t,71.9f-5.2f*t*t);

        static void Crystal(Masonry m,Vector3 a,Vector3 b,float radius)
        {
            var d=(b-a).normalized;
            var x=Vector3.Cross(d,Z).normalized;
            var z=Vector3.Cross(d,x);
            var baseRing=new Vector3[6];
            var shoulder=new Vector3[6];
            var cap=new Vector3[6];
            for(int i=0;i<6;i++)
            {
                var u=radius*(x*Cos(i*PI/3)+z*(.67f*Sin(i*PI/3)));
                baseRing[i]=a+u*.76f;
                shoulder[i]=Vector3.Lerp(a,b,.54f+Cos(i*2.32f)*.086f)+u+d*radius*.28f;
                cap[i]=b+u*.032f;
            }
            Solid(m,Color.white,baseRing,shoulder);
            Solid(m,Color.white,shoulder,cap);
        }
        Section Horn(int side,out Section root)
        {
            var foot=new Masonry();
            var at=Horn(side,0)-Y*11.5f;
            Pillar(foot,at,2.22f,11.82f,Slate,10);
            foreach(int dir in Both)
            {
                var toe=at+X*(dir*2.13f);
                Bar(foot,toe,toe+Y*10.24f-X*(dir*.74f),1.38f,3.44f,Ivory,.71f);
                Pinnacle(foot,toe+Y*8.26f+Z*1.47f,.381f,6.91f,Night);
            }
            var baseCourse=Set(foot,"Lyre foot",8);
            root=null;
            var bearing=baseCourse;
            for(int run=0;run<3;run++)
            {
                var rib=new Masonry();
                var frost=new Masonry();
                for(int j=0;j<8;j++)
                {
                    int k=run*8+j;
                    float t=k/24f,next=(k+1)/24f;
                    var a=Horn(side,t);
                    var b=Horn(side,next);
                    float w=Lerp(4.57f,1.17f,t),u=Lerp(4.57f,1.17f,next);
                    float tilt=t<.54f?1:-1;
                    var v=(b-a).normalized;
                    Bar(rib,a-v*.18f,b+v*.18f,w,w*1.14f,k%4==0?CopperTone:Bronze,u/w);
                    foreach(int face in Both)
                    {
                        var rail=Z*(face*.565f);
                        Bar(rib,a+rail*w-v*.08f,b+rail*u+v*.08f,.51f*w,.19f,Gold,u/w);
                        Bar(rib,a+rail*w*1.056f,b+rail*u*1.056f,.131f*w,.162f,Night,u/w);
                    }
                    if(k%3==1)
                    {
                        var tip=a+X*(side*w*.28f);
                        Bar(rib,tip,tip+new Vector3(side*3.71f,4.23f,tilt),.742f,1.27f,Gold,.06f);
                    }
                    if(k%2==0)
                    {
                        float amp=Sin(PI*t);
                        var spike=a+new Vector3(side*(6.1f+11.2f*amp),10.84f+10.7f*t,-4.68f*amp);
                        Crystal(frost,a,spike,1.44f+.42f*amp);
                        Crystal(frost,a+v*.91f,Vector3.Lerp(a,spike,.61f)+Z*1.61f+Y*3.81f,.756f);
                    }
                }
                bearing=Set(rib,"Gilt antler",7,bearing,Fabric.Iron,finish:brass);
                if(run==0)root=bearing;
                Set(frost,"Lyre ice",4,bearing,Fabric.Glass,finish:ice);
            }
            var head=new Masonry();
            var halo=new LanternGlass();
            var cap=Horn(side,1);
            Pinnacle(head,cap-Y*1.15f,.96f,11.37f,Night);
            Gem(head,halo,cap+Y*10.46f,.89f,Opal,8.31f);
            Set(head,"Lyre finial",3,bearing,Fabric.Iron,halo);
            return bearing;
        }
        static readonly Color CopperTone=new(.459f,.229f,.064f,.79f);

        partial void Harp()
        {
            var left=Horn(-1,out var lowerLeft);
            var right=Horn(1,out var lowerRight);
            var bowl=new Masonry();
            var head=new Masonry();
            for(int j=0;j<36;j++)
            {
                float a=j/18f-1,b=(j+1)/18f-1;
                var d=(Sound(b)-Sound(a)).normalized;
                Bar(bowl,Sound(a)-d*.09f,Sound(b)+d*.09f,1.84f,2.38f,j%4==0?Gold:Bronze);
                var u=(Neck(b)-Neck(a)).normalized;
                Bar(head,Neck(a)-u*.066f,Neck(b)+u*.066f,1.73f,2.1f,j%3==0?Bronze:CopperTone);
                foreach(float k in new[]{-.54f,.54f})
                {
                    var trim=Y*k+Z*1.17f;
                    Bar(bowl,Sound(a)+trim,Sound(b)+trim,.261f,.238f,Pale);
                    Bar(head,Neck(a)+trim,Neck(b)+trim,.232f,.316f,Gold);
                }
            }
            var tray=Set(bowl,"Sounding board",6,lowerLeft,Fabric.Iron);
            lowerRight.above.Add(tray);
            var saddle=Set(head,"Harp neck",6,left,Fabric.Iron,finish:brass);
            right.above.Add(saddle);
            var pins=new Masonry();
            var lamps=new LanternGlass();
            for(int j=-12;j<=12;j++)
            {
                float t=j/12f;
                var low=Sound(t);
                var high=Neck(t);
                float r=j%6==0?.115f:j%3==0?.079f:.054f;
                var filament=new Masonry();
                var colour=j%6==0?Amber:j%3==0?Violet:j%2==0?Pale:Opal;
                var tint=colour;
                tint.a=r;
                filament.Rib(low,high,r,r,tint,8);
                var stringPart=Set(filament,"Harp string",1,tray,Fabric.Iron,finish:wire);
                // Give the shader a continuous radial direction at each
                // coincident pair of vertices. The collider keeps its true
                // physical diameter, including during a cut.
                var normals=stringPart.original.vertices;
                for(int k=0;k<normals.Length;k++)
                    normals[k]=Vector3.ProjectOnPlane(normals[k],high-low).normalized;
                stringPart.original.normals=normals;
                stringPart.kgPerMetre=10.6f*r;
                saddle.above.Add(stringPart);
                foreach(float f in new[]{.042f,.962f})
                {
                    var pin=Vector3.Lerp(low,high,f);
                    var basePoint=f<.5f?low:high;
                    pins.Rib(basePoint,pin,.328f,.18f,Gold,8);
                    Round(pins,pin,.297f,.327f,Bronze,.87f);
                }
                var sound=new Masonry();
                var flash=new LanternGlass();
                float phase=.26f+.13f*Cos(t*PI*2)+.071f*Sin(t*PI*3);
                var point=Vector3.Lerp(low,high,phase);
                Gem(sound,flash,point,j%3==0?.464f:.294f,colour,j%3==0?6.31f:4.67f);
                Set(sound,"Harmonic",1,stringPart,Fabric.Glass,flash);
                if(j%3==0)lamps.Add(low+Z*1.47f,2.53f,Amber*.59f,LanternGlass.Kind.Halo);
            }
            var pegs=Set(pins,"Tuning pegs",3,tray,Fabric.Iron,lamps);
            saddle.above.Add(pegs);
            Sun(saddle);
        }
        void Sun(Section support)
        {
            var star=new Masonry();
            var lamps=new LanternGlass();
            var core=N(0,61.35f,68.83f);
            Pinnacle(star,Neck(0),1.26f,13.64f,Night);
            Arch(star,core,X,7.65f,7.65f,.516f,.51f,Gold,48,0,Tau);
            Arch(star,core,X,6.79f,6.79f,.138f,.49f,Amber,48,0,Tau);
            Arch(star,core,X,4.26f,4.26f,.311f,.575f,Bronze,36,0,Tau);
            for(int i=0;i<24;i++)
            {
                var arm=Dial(i*Tau/24);
                var p=core+arm*7.94f;
                float outer=i%6==0?13.46f:i%3==0?11.41f:9.77f;
                Bar(star,p,core+arm*outer,i%3==0?1.18f:.574f,.61f,Gold,.047f);
                Bar(star,p,core+arm*4.41f,.28f,.326f,i%3==0?Gold:Ivory,.46f);
                if(i%3==0)Bar(star,core+arm*4.5f,core+arm*.87f,.42f,.433f,Gold,.12f);
                lamps.Add(p+Z*.45f,1.57f,Amber*.68f,LanternGlass.Kind.Halo);
            }
            Gem(star,lamps,core,2.74f,Amber,8.22f);
            Set(star,"Sun of Dawnwatch",4,support,Fabric.Iron,lamps);
        }
    }
}
