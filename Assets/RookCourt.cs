using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class Rookery
{
    internal const string Step="Dispatch court",Abutment="Registry pier",Arch="Registry arcade",
        Window="Enamelled lancet",Wing="Posthouse gable",Sundial="Escutcheon of Orra";
    internal sealed partial class Works
    {
        // The south-west quarter is in ruins. Leave it open to the long
        // stair, and leave the opposing east and west gates level with
        // the earth. Nothing on the floor obstructs the fan attack.
        internal void Court()
        {
            for(int i=0;i<16;i++)Paving(i);
            for(int start=1;start<=10;start+=9)
            {
                int length=start==1?6:5;
                Part last=null;
                for(int j=0;j<=length;j++)
                {
                    float t=(start+j)*PI/8;
                    var foot=Boss+(E*Cos(t)+N*Sin(t))*12.5f;
                    var m=new Masonry();
                    Pier(m,default,4.74f,.498f);
                    Rod(m,4.71f*U,8.37f*U,.554f,.437f,Smoke);
                    Rod(m,8.37f*U,8.57f*U,.439f,.634f,Chalk);
                    Rod(m,8.57f*U,8.71f*U,.607f,.607f,Brass);
                    Rod(m,8.71f*U,11.12f*U,.603f,.056f,Slate);
                    Rod(m,10.92f*U,11.58f*U,.127f,.019f,Gold);
                    var pier=Place(m,Abutment,foot,5);
                    if(last!=null)
                    {
                        var a=last.obj.transform.position;
                        Arcade(last,pier,(a+foot)*.5f,(foot-a).normalized,start+j);
                    }
                    last=pier;
                }
            }
            var centre=new Masonry();
            centre.Block(-.046f*U,new(5.84f,.163f,5.84f),Basalt,1,24);
            Ring(centre,.036f*U,E,N,2.591f,2.767f,.038f,Brass,48);
            Ring(centre,.045f*U,E,N,2.664f,2.693f,.021f,Gold,48);
            Ring(centre,.036f*U,E,N,.994f,1.076f,.038f,Gold,32);
            for(int j=0;j<8;j++)
            {
                float t=j*PI/4;
                var side=E*Cos(t)+N*Sin(t);
                var normal=Vector3.Cross(U,side);
                float len=j%2==0?2.516f:2;
                Solid(centre,Gold,U*.013f,.038f*U+side*.47f,.038f*U+side*1.177f+normal*.281f,.038f*U+side*len);
                Solid(centre,Brass,U*.013f,.038f*U+side*.47f,.038f*U+side*1.177f-normal*.281f,.038f*U+side*len);
            }
            Place(centre,Sundial,Boss,4);
        }
        void Paving(int i)
        {
            Vector3 Side(int index)=>E*Cos(index*Tau/16)+N*Sin(index*Tau/16);
            var a=Side(i);var b=Side(i+1);
            var p=(a+b)*3.51f;
            var m=new Masonry();
            // Jointed sectors share an edge. Register each wedge alone
            // so a heavy landing can lift one slice of the compass.
            void Edge(float near,float far,float y,float thickness,Color colour)
            {
                var q=U*y-p;
                Solid(m,colour,-U*thickness,q+a*near,q+a*far,q+b*far,q+b*near);
            }
            Edge(2.827f,11.885f,.024f,.197f,i%2==0?Stone:Ashlar);
            Edge(4.422f,4.521f,.032f,.018f,Smoke);
            Edge(4.539f,4.597f,.034f,.021f,Gold);
            Edge(9.213f,9.84f,.034f,.021f,Basalt);
            Edge(9.272f,9.334f,.045f,.018f,Gold);
            Edge(9.691f,9.756f,.045f,.018f,Gold);
            var margin=.032f*U-p;
            Band(m,margin+a*4.42f,margin+a*9.218f,.029f*U,.029f*Vector3.Cross(U,a),Brass);
            Place(m,Step,Boss+p,3);
        }
        void Arcade(Part left,Part right,Vector3 at,Vector3 tangent,int bay)
        {
            // Tangent follows the court anticlockwise. The carved edge of
            // the glass and the spandrel point inward for a player below.
            var inward=Vector3.Cross(tangent,U);
            var m=new Masonry();
            var p=4.69f*U;
            Pointed(m,p,tangent,4.038f,2.845f,.441f,1.28f,Smoke);
            Pointed(m,p+inward*.648f,tangent,3.97f,2.83f,.138f,.308f,Chalk);
            Pointed(m,p+inward*.691f,tangent,4.366f,3.052f,.074f,.243f,Gold);
            Band(m,8.047f*U-tangent*2.449f,8.047f*U+tangent*2.449f,.469f*U,1.213f*inward,Ashlar);
            Band(m,8.349f*U-tangent*2.449f,8.349f*U+tangent*2.449f,.139f*U,1.317f*inward,Brass);
            var arch=Place(m,Arch,at,4);
            props.buildings.CarryBetween(arch,2,left,right);
            if(bay is 3 or 5 or 12 or 14)
            {
                var crown=new Masonry();
                void Gable(float half,float height,float width,float depth,Color colour)
                {
                    var stem=half*tangent;
                    foreach(int side in new[]{-1,1})
                        Band(crown,side*stem,2.203f*U+U*height,width*U,depth*inward,colour);
                }
                Gable(2.506f,.41f,.452f,2.091f,Slate);
                Gable(2.496f,.241f,.192f,2.157f,Chalk);
                Gable(2.29f,.193f,.074f,2.164f,Gold);
                Ring(crown,.789f*U,tangent,U,.738f,.838f,.68f,Brass,16);
                Rosette(crown,.798f*U,tangent,inward,.75f,true);
                Rod(crown,2.64f*U,3.994f*U,.123f,.01f,Gold,7);
                Place(crown,Wing,at+8.383f*U,3,arch);
            }
            var panel=new Masonry();
            bool blue=bay%2==1;
            var colour=blue?Blue:Amber;
            var basePt=-.367f*inward;
            Band(panel,basePt+.141f*U-2.47f*tangent,basePt+U*.141f+2.47f*tangent,1.972f*U,.418f*inward,Brick);
            Band(panel,basePt+1.184f*U-2.47f*tangent,basePt+U*1.184f+2.47f*tangent,.192f*U,.745f*inward,Chalk);
            for(int i=-1;i<=1;i++)
            {
                var sill=basePt+1.194f*i*tangent+1.241f*U;
                Band(panel,sill,sill+3.38f*U,1.179f*tangent,.093f*inward,Iron);
                var tip=sill+U*3.347f;
                Solid(panel,Iron,.104f*inward,tip-tangent*.603f,tip+tangent*.603f,tip+1.038f*U);
                var glass=sill+inward*.077f+U*.153f;
                // Stained panes pass through the dark backing on both
                // sides. The coloured side used to face only the court.
                var pane=colour*.537f;
                pane.a=.065f;
                var centre=glass-.071f*inward;
                Band(panel,centre,centre+2.989f*U,.941f*tangent,.267f*inward,pane);
                for(int s=-1;s<=1;s+=2)
                {
                    var rail=sill+.579f*tangent*s+.183f*inward;
                    Rod(panel,rail,rail+U*3.343f,.083f,.083f,Brass,6);
                    var lead=glass+.069f*inward+.165f*tangent*s;
                    Rod(panel,lead,lead+U*2.963f,.031f,.031f,Iron,5);
                    var back=sill+.538f*tangent*s-.076f*inward;
                    Rod(panel,back,back+3.294f*U,.082f,.079f,Chalk,6);
                }
                Pointed(panel,tip+.164f*inward,tangent,1.026f,.774f,.12f,.234f,Brass,6);
                Pointed(panel,tip-.104f*inward,tangent,1.026f,.774f,.135f,.224f,Chalk,6);
                var diamond=glass+1.443f*U+.105f*inward;
                for(int k=0;k<4;k++)
                {
                    float angle=k*PI*.5f;
                    var a=U*Cos(angle)*1.327f+tangent*Sin(angle)*.449f;
                    var b=U*(-Sin(angle))*1.327f+tangent*Cos(angle)*.449f;
                    Rod(panel,diamond+a,diamond+b,.044f,.044f,Brass,5);
                    var back=diamond-.344f*inward;
                    Rod(panel,back+a,back+b,.033f,.033f,Brass,5);
                }
                Ring(panel,diamond,tangent,U,.209f,.304f,.139f,Brass,10);
                Ring(panel,diamond-.344f*inward,tangent,U,.172f,.233f,.098f,Brass,10);
                Rod(panel,diamond,diamond+.119f*inward,.182f,.182f,blue?Amber:Ruby,8);
            }
            Rosette(panel,basePt+5.971f*U,tangent,inward,.911f,blue);
            Place(panel,Window,at,2,arch,Mat.Glass);
        }
        static void Rosette(Masonry m,Vector3 p,Vector3 side,Vector3 forward,float r,bool cool)
        {
            Ring(m,p,side,U,r*.81f,r,.31f,Basalt,20);
            Ring(m,p,side,U,r*.939f,r*1.019f,.337f,Gold,20);
            for(int i=0;i<6;i++)
            {
                var centre=p+r*.509f*(side*Cos(i*PI/3)+U*Sin(i*PI/3));
                Ring(m,centre,side,U,.189f*r,.276f*r,.199f,Brass,9);
                Rod(m,centre-forward*.029f,centre+forward*.081f,.194f*r,.194f*r,cool?Blue:Amber,8);
            }
            Rod(m,p-forward*.114f,p+forward*.114f,.209f*r,.209f*r,Pearl,10);
        }
    }
}
