using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal static partial class Cistern
{
    internal const string Ascent="Surveyor's climb",Rail="Brass pacing rail",
        Return="Wall of the return",Alcove="Shelves of the tributaries",Flume="Parapet spout",
        Well="Tower of lines",Stage="Cage of the horizon",Pearl="The standing pearl",
        Strut="Sight of the meridian";
    sealed partial class Works
    {
        static void Plaques(Masonry rail,Vector3 a,Vector3 b)
        {
            Vector3 direction=Vector3.ProjectOnPlane(b-a,U).normalized;
            for(int i=0;i<2;i++)
            {
                var p=Vector3.Lerp(a,b,i==0?.056f:.944f);
                var face=i==0?-direction:direction;
                Drum(rail,p-U*.104f,1.299f,.237f,Patina,.863f,8);
                Drum(rail,p+U*1.15f,.131f,.309f,Gold,.821f,8);
                var plaque=p+face*.205f+U*.771f;
                StairRelief.Add(rail,plaque,face,U,.896f,i==0?b.y>a.y:b.y<a.y);
            }
        }

        void Climb(Vector3 a,Vector3 b,bool rails)
        {
            var stair=Road(Ascent,a,b,5.34f,.737f);
            if(!rails)return;
            Vector3 side=Vector3.Cross(b-a,U).normalized;
            for(int s=-1;s<=1;s+=2)
            {
                var rail=new Masonry();
                var edge=side*(s*2.492f);
                // Leave a turning space at the elevated crossing.
                var trim=(b-a).normalized*1.131f;
                var first=edge+.043f*U+trim;
                var last=edge+.043f*U+b-a-trim;
                Baluster(rail,first,last,.831f);
                Inlay(rail,first+U*.128f,last+U*.128f,.181f,.164f,Cobalt);
                Plaques(rail,first,last);
                Place(rail,Rail,a,2,stair,Fabric.Iron);
            }
        }

        void Terrace(float east,float high,int sequence)
        {
            var wall=new Masonry();
            var point=P(east,0,56.53f);
            // Roof and apron return into the native sandstone. When a
            // section is breached the level behind it stays traversable.
            wall.Block(U*(high*.5f-.922f),new(7.448f,high+1.18f,1.661f),Pink,.976f);
            wall.Block(V(0,high-.716f,2.042f),new(7.476f,.591f,6.136f),Limestone);
            wall.Block(V(0,high-1.176f,0),new(7.511f,.351f,2.257f),Glaze);
            wall.Block(V(0,high-1.474f,0),new(7.451f,.19f,2.213f),Gold);
            int floors=high<14.67f?2:3;
            float h=(high-1.671f)/floors;
            for(int i=0;i<floors;i++)
            {
                var sill=V(0,.159f+i*h,-.996f);
                wall.Block(sill,new(7.43f,.389f,.727f),Umber);
                for(int j=-1;j<=1;j+=2)
                {
                    var p=sill+E*(j*3.228f);
                    wall.Block(p+U*(h*.472f),new(.899f,h+.196f,.904f),Sienna,.863f);
                    Drum(wall,p+U*(h-.43f),.298f,.644f,Ivory,.816f,8);
                    Drum(wall,p+U*.251f,.219f,.619f,Glaze,.83f,8);
                }
            }
            var bearing=Place(wall,Return,point,8);
            var niches=new Masonry();
            for(int i=0;i<floors;i++)
            {
                var sill=V(0,.269f+i*h,-1.069f);
                for(int j=-1;j<=1;j++)
                {
                    float r=.704f;
                    var foot=sill+E*(j*1.791f);
                    var arch=foot+U*(h-1.534f);
                    var paint=(sequence+i+j)%5==0?Glaze:Ink;
                    niches.Block(foot+U*((h-1.534f)*.5f),new(1.443f,h-1.49f,.531f),paint);
                    Rim(niches,arch,E,U,.117f,.62f,.524f,paint,9,PI);
                    Rim(niches,arch,E,U,r,.164f,.76f,Limestone,9,PI);
                    foreach(int side in new[]{-1,1})
                        niches.Rib(foot-S*.301f+E*(side*.738f),arch-S*.301f+E*(side*.738f),.096f,.081f,Ivory,6);
                    if((i+j+sequence)%4!=0)
                        niches.Block(arch-V(0,.396f,.269f),new(.217f,.855f,.047f),GoldenWindow(sequence+i+j));
                }
            }
            Place(niches,Alcove,point,4,bearing);
            if(sequence%2==0)
            {
                var channel=new Masonry();
                var corner=U*(high-2.302f)-S*1.142f;
                channel.Block(corner-S*.91f,new(1.41f,1.47f,2.173f),Cobalt,.91f);
                channel.Block(corner-U*.48f-S*1.578f,new(1.944f,.464f,2.094f),Bronze);
                Rim(channel,corner-S*2.058f,E,U,.396f,.184f,.197f,Gold,12);
                Drum(channel,corner-U*1.19f-S*2,.437f,.127f,Glaze,2.57f,8);
                Place(channel,Flume,point,2,bearing,Fabric.Iron);
            }
        }
        static Color GoldenWindow(int k)=>k%3==1?Amber:k%4==2?Gold:Cobalt;

        // At a distance the twin gauges are recognisable by the water
        // pearl between two curved sights. Up close the broken tiers can
        // be removed individually, including the cage around the jewel.
        void Instrument(Vector3 site,int sign)
        {
            var drum=new Masonry();
            float h=sign<0?14.42f:17.18f;
            drum.Block(-U*.82f,new(6.57f,3.26f,6.57f),Umber,.904f,8);
            Drum(drum,U*.697f,h,2.637f,Sienna,.671f,12);
            for(int i=0;i<12;i++)
            {
                float t=i*PI/6;
                var arm=E*Cos(t)+S*Sin(t);
                var root=arm*2.512f+U*.748f;
                var head=arm*1.798f+U*(h+.38f);
                drum.Rib(root,head,.764f,.339f,i%2==0?Glaze:Ivory,7);
                drum.Rib(root+arm*.764f,head+arm*.331f,.113f,.081f,Gold,5);
            }
            for(int j=0;j<5;j++)
            {
                float t=j/4f;
                float width=Lerp(3.179f,2.176f,t);
                var c=U*(1.092f+t*(h-1.324f));
                Drum(drum,c,.446f,width,Bronze,.931f);
                Drum(drum,c+.464f*U,.117f,width,Gold,.911f);
            }
            Drum(drum,U*h,1.273f,2.213f,Cobalt,1.472f,12);
            Drum(drum,U*(h+1.274f),.421f,3.353f,Limestone,.932f);
            var core=Place(drum,Well,site,11);
            var lantern=new Masonry();
            var baseAt=site+(h+1.665f)*U;
            for(int j=0;j<8;j++)
            {
                var ray=E*Cos(j*PI/4)+S*Sin(j*PI/4);
                var t=ray*2.521f;
                lantern.Rib(t,t+U*6.018f,.268f,.186f,Limestone,9);
                for(int k=0;k<4;k++)
                    Drum(lantern,t+U*(.426f+k*1.67f),.177f,.366f,Gold,.93f,8);
            }
            Drum(lantern,U*5.891f,.656f,3.281f,Cobalt,.924f,8);
            Drum(lantern,U*6.524f,3.031f,3.111f,Glaze,.438f,12);
            Drum(lantern,U*9.482f,.437f,1.592f,Gold,.447f,12);
            var cage=Place(lantern,Stage,baseAt,7,core);
            var glass=new Masonry();var lights=new LanternGlass();
            var heart=U*3.067f;
            var colour=sign<0?Amber:Ice;
            Drum(glass,heart-U*1.642f,1.681f,.411f,colour,3.593f,10);
            Drum(glass,heart,1.674f,1.469f,colour,.261f,10);
            glass.Rib(U*.01f,U*5.973f,.216f,.191f,Bronze,8);
            Rim(glass,heart,E,S,1.411f,.163f,.431f,Gold,24);
            lights.Add(heart,4.79f,colour,LanternGlass.Kind.Halo);
            Place(glass,Pearl,baseAt,2,cage,Fabric.Glass,lights);
            var sight=new Masonry();
            var cursor=U*12.483f;
            Rim(sight,cursor,E,U,2.473f,.321f,.453f,Gold,26,PI*1.673f,PI*.655f);
            Rim(sight,cursor,E,U,2.034f,.172f,.372f,Patina,26,PI*1.673f,PI*.655f);
            sight.Rib(U*9.863f,U*16.162f,.327f,.039f,Bronze,9);
            sight.Rib(cursor-S*.261f,cursor+S*.261f,.671f,.631f,colour,12);
            for(int i=0;i<18;i++)
            {
                float a=PI*(.655f+i*1.673f/17);
                var ray=E*Cos(a)+U*Sin(a);
                sight.Rib(cursor+ray*2.211f,cursor+ray*(i%3==0?3.471f:2.979f),.117f,.043f,Gold);
            }
            Place(sight,Strut,baseAt,4,cage,Fabric.Iron);
        }
        partial void South()
        {
            Portal(Rear,false);
            Climb(P(-18,0,10),P(-18,0,18),false);
            Climb(P(-18,0,18),P(-18,Gallery,44),true);
            Climb(P(-18,Gallery,44),P(-18,Gallery,66),false);
            Climb(P(-18,Gallery,66),P(14,Crown,66),true);
            Climb(P(14,Crown,66),P(32,Crown,66),false);
            Climb(P(21,Crown,66),Rear,false);
            Climb(P(32,Crown,66),P(64,Gallery,66),true);
            Climb(P(64,Gallery,66),P(68,Gallery,66),false);
            Climb(P(68,Gallery,66),P(68,Gallery,62),false);
            Climb(P(68,Gallery,62),P(68,0,36),true);
            Climb(P(68,0,36),P(68,0,34),false);
            Portico(P(-18,0,14),E);
            Portico(P(-18,Gallery,54),E);
            Portico(P(68,0,31),E);
            CutBank(true,30,9.05f);
            CutBank(true,39,9.05f);
            CutBank(true,48,9.05f);
            CutBank(false,49.33f,10.36f);
            for(int i=0;i<10;i++)
            {
                float east=-7.22f+i*7.44f;
                float high=Gallery+(Crown-Gallery)*Clamp01((east+18)/32)*(1-Clamp01((east-32)/32));
                Terrace(east,high-.66f,i);
            }
            Instrument(P(-24.179f,Gallery,65),-1);
            Instrument(P(74.117f,Gallery,65),1);
        }
    }
}
