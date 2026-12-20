using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class KiteStair
{
    internal const string Bank="Falcon landing bastion",Wind="Wind lantern";
    sealed partial class Perch
    {
        // The slope below the landing is much steeper than the approach.
        // Carry the front wall down the rock with two raking buttresses.
        void EastFace(Section landing,Vector3 at)
        {
            var wall=new Masonry();
            float drop=8.2f;
            foreach(int sign in Both)
                for(int i=0;i<5;i++)
                    drop=Max(drop,Depth(at+X*6.594f+Z*(1+sign*i))+.18f);
            var crown=X*4.11f+Z;
            wall.Block(crown-Y*.581f,new(.897f,1.16f,6.312f),Chalk);
            wall.Block(crown+X*.28f-Y*.793f,new(.861f,.172f,6.696f),Patina);
            wall.Block(crown+X*.24f-Y*.431f,new(.874f,.116f,6.867f),Bronze);
            wall.Block(crown+X*.47f-Y*(drop+.916f)*.5f,new(2.599f,drop-.916f,5.928f),Stone,.902f);
            // The three tail plumes hang beneath the stair crest. A
            // single cut takes them away with the supporting masonry.
            var course=crown+X*1.43f-Y*4.846f;
            wall.Block(course,new(1.182f,.332f,5.928f),Chalk,.914f);
            wall.Block(course+Y*.141f,new(1.456f,.105f,6.164f),Slate);
            wall.Block(course-Y*.212f+X*.312f,new(.655f,.127f,4.493f),Bronze);
            wall.Block(course-Y*1.994f+X*.284f,new(.487f,3.74f,3.21f),Slate,.966f);
            for(int j=-1;j<=1;j++)
            {
                var basePoint=course-Y*.251f+X*.552f+Z*(j*.778f);
                var tip=basePoint-Y*(j==0?3.238f:2.313f)+Z*(j*.348f);
                Feather(wall,basePoint,tip,.97f,X,j==0?Brass:Patina,Gold);
            }
            wall.Block(course-Y*3.941f,new(1.36f,.37f,5.993f),Chalk,.909f);
            var centre=crown+X*2.646f-Y*3.182f;
            Bar(wall,centre-X*1.42f,centre+X*.111f,3.306f,3.506f,Slate,.802f,8,Y);
            Bar(wall,centre+X*.094f,centre+X*.165f,2.238f,2.461f,Brass,.957f,8,Y);
            Bar(wall,centre+X*.137f,centre+X*.194f,1.986f,2.229f,Onyx,.979f,8,Y);
            StairRelief.Add(wall,centre+X*.202f,X,Y,2.114f,true);
            foreach(int sign in Both)
            {
                var d=Z*sign;
                var foot=crown+X*2.168f+d*2.978f-Y*drop;
                var p=crown+d*2.694f;
                wall.Block(foot+Y*.466f,new(2.296f,1.78f,2.112f),Slate,.812f);
                Bar(wall,foot,p-Y*.132f,1.973f,1.69f,Chalk,.694f,6);
                Bar(wall,foot+Y*.682f+X*.837f,p-Y*1.11f+X*1.724f,.7f,.746f,Slate,.643f,6);
                var rise=p-Y*1.286f+X*1.217f;
                wall.Block(rise,new(1.242f,.773f,1.477f),Stone,1.106f);
                wall.Block(rise+Y*.331f,new(1.471f,.174f,1.552f),Brass);
                for(int i=1;i<=4;i++)
                {
                    var collar=Vector3.Lerp(foot,p,i*.184f);
                    wall.Block(collar,new(2.348f,.233f,2.219f),i==4?Bronze:Stone,.94f,6);
                }
            }
            var use=Set(wall,Bank,at,5);
            // Each lantern also has its own collision surface. Losing a
            // strand of stair or a lantern need not erase the other route.
            foreach(int s in Both)
            {
                var m=new Masonry();
                var lights=new LanternGlass();
                var p=Z*(s>0?3.56f:-1.672f)+X*4.161f;
                Round(m,p+Y*.498f,.944f,1.234f,Slate,.784f);
                Round(m,p+Y*1.128f,.841f,.236f,Bronze,1.118f);
                Round(m,p+Y*1.869f,.496f,1.554f,Chalk,.686f);
                var end=p+Y*2.721f;
                Round(m,end,.664f,.294f,Brass,.857f);
                var lens=end+Y*.886f;
                Lantern(m,lens,Sun,1.458f);
                lights.Add(lens+X*.293f,2.197f,new(1.519f,.69f,.158f),LanternGlass.Kind.Halo);
                lights.Add(lens-X*.293f,1.687f,new(1.32f,.658f,.177f),LanternGlass.Kind.Halo);
                foreach(int side in Both)
                {
                    var n=X*side;
                    Bar(m,end+n*.269f,end+Y*.565f+n*.617f,.141f,.112f,Brass);
                    Bar(m,end+Y*.565f+n*.617f,end+Y*1.498f+n*.54f,.141f,.112f,Bronze);
                    var top=end+Y*1.414f+n*.553f;
                    Feather(m,top,top+Y*1.566f+n*.186f,.539f,Z,Patina,Brass);
                }
                Bar(m,end+Y*1.556f-X*.631f,end+Y*1.556f+X*.631f,.198f,.236f,Gold);
                var lantern=Set(m,Wind,at,2,use,Fabric.Iron,lights);
                landing.above.Add(lantern);
            }
        }

        static void GateCrest(Masonry m)
        {
            var centre=Y*6.379f-X*.271f;
            Bar(m,centre-X*.421f,centre+X*.493f,1.483f,1.483f,Slate,.944f,16,Y);
            Bar(m,centre-X*.589f,centre-X*.384f,1.197f,1.197f,Bronze,1.086f,16,Y);
            Bar(m,centre-X*.673f,centre-X*.556f,.846f,.846f,Sun,1.106f,12,Y);
            for(int j=0;j<=10;j++)
            {
                float a=j*PI*.1f;
                var ray=Z*Cos(a)+Y*Sin(a);
                Feather(m,centre+ray*.622f,centre+ray*(j%2==0?1.573f:1.073f),.524f,-X,
                    j%2==0?Enamel:Bronze,Gold);
            }
            foreach(int s in Both)
            {
                var a=centre+Z*(s*.476f)-Y*.362f;
                var b=centre+Z*(s*3.749f)-Y*.417f;
                Bar(m,a,b,.211f,.422f,Bronze);
                Bar(m,a+Y*.231f,b,.094f,.167f,Brass);
            }
        }
    }
}
