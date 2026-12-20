using UnityEngine;
using static UnityEngine.Mathf;
using Course=Structures.Section;

internal static partial class Cistern
{
    internal const string Pile="Piers of the measure",Bend="Walk of sounding rods",
        Ramp="East spillway ramp",High="Survey balcony",Stilt="Plummet pier";
    sealed partial class Works
    {
        Course Pier(float x,float south,float top=Gallery)
        {
            var block=new Masonry();
            var foot=P(x,0,south);
            float y=Marches.Height(foot.x,foot.z)-foot.y-1.71f;
            float height=top-y-.37f;
            block.Block(U*(y+1.11f),new(2.934f,2.22f,2.934f),Umber,.81f,8);
            Drum(block,U*(y+.43f),height-.67f,.968f,Pink,.736f,10);
            int count=Max(1,FloorToInt((height-2.69f)/1.41f));
            for(int i=0;i<=count;i++)
            {
                float t=(float)i/count;
                float r=Lerp(1.14f,.833f,t);
                var at=U*Lerp(y+1.78f,top-1.87f,t);
                Drum(block,at,.143f,r,i%3==0?Glaze:Ivory,.932f,10);
                if(i%3==0)Drum(block,at-.171f*U,.11f,r,Gold,.92f,10);
            }
            Drum(block,U*(top-2.02f),1.1f,.74f,Limestone,1.91f,8);
            block.Block(U*(top-.843f),new(2.78f,.476f,2.78f),Cobalt,1.17f);
            block.Block(U*(top-.554f),new(3.18f,.199f,3.18f),Gold);
            return Place(block,top==Gallery?Pile:Stilt,foot,6);
        }
        Course Deck(Vector3 a,Vector3 b,Course from,Course to=null)
        {
            var m=new Masonry();var d=b-a;
            Path(m,U*.042f,d+U*.042f,4.8f,.693f,Limestone);
            var side=Vector3.Cross(d,U).normalized;
            for(int k=-1;k<=1;k+=2)
            {
                var edge=side*(k*2.313f);
                Inlay(m,edge-.36f*U,d+edge-.36f*U,.17f,.326f,Cobalt);
                Inlay(m,edge-.31f*U,d+edge-.31f*U,.184f,.07f,Gold);
            }
            if(to!=null && d.x>4)Barrel(m,to.obj.transform.position.x-a.x);
            else if(d.z< -5)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    var post=V(i*.327f,-3.784f,7);
                    var beam=V(i*1.669f,-.612f,.971f);
                    m.Rib(post,beam,.382f,.277f,Glaze,8);
                    m.Rib(post+U*.462f,beam+S*2.71f,.208f,.135f,Bronze,8);
                }
            }
            var section=Place(m,Bend,a,4,from);
            to?.above.Add(section);
            return section;
        }
        partial void Crossing()
        {
            // Two actual corridors share the same ground coordinates.
            // The forecourt opens beneath a bridge, not a solid berm.
            var a=Pier(-12,44);
            var b=Pier(-5,44);
            var c=Pier(10,44);
            var d=Pier(16,44);
            // Set the first slab into the shoulder of the high road.
            // A full-width overlap would put a chest-high sill across
            // the final two metres of the climbing lane.
            Deck(P(-15.374f,Gallery,44),P(-12,Gallery,44),a);
            Deck(P(-12,Gallery,44),P(-5,Gallery,44),a,b);
            Deck(P(-5,Gallery,44),P(10,Gallery,44),b,c);
            Deck(P(10,Gallery,44),P(18.4f,Gallery,44),c,d);
            Deck(P(16,Gallery,40),P(16,Gallery,41.6f),d);
            var g=Pier(16,25.6f);
            Deck(P(16,Gallery,18.6f),P(16,Gallery,28),g);
            var ramp=new Masonry();
            Path(ramp,U*.042f,V(1.61f,.042f,0),4.8f,.79f,Ivory);
            Path(ramp,V(1.61f,.042f,0),V(22.6f,-9.958f,0),4.8f,.813f,Limestone);
            Baluster(ramp,V(1.6f,.01f,-2.24f),V(22.24f,-9.83f,-2.24f),.894f);
            Baluster(ramp,V(1.6f,.01f,2.24f),V(22.24f,-9.83f,2.24f),.894f);
            Plaques(ramp,V(1.6f,.01f,-2.24f),V(22.24f,-9.83f,-2.24f));
            for(int i=-1;i<=1;i+=2)
            {
                var corner=V(.62f,-4.02f,i*.49f);
                var post=V(12.6f,-7.61f,i*.44f);
                var strut=V(6.21f,-2.892f,i*1.431f);
                ramp.Rib(corner,strut,.341f,.247f,Limestone,8);
                ramp.Rib(post,strut,.434f,.236f,Umber,8);
                ramp.Rib(post,V(15.46f,-7.268f,i*1.55f),.328f,.246f,Limestone,7);
            }
            var stairs=Place(ramp,Ramp,P(18.4f,Gallery,21),5,g);
            Pier(19.02f,21).above.Add(stairs);
            var middle=new Masonry();
            Drum(middle,-U*1.79f,5.93f,.761f,Limestone,.72f,8);
            middle.Block(U*4.2f,new(1.52f,.46f,3.79f),Glaze,1.12f);
            Place(middle,Pile,P(31,0,21),5).above.Add(stairs);
            // At the southern rim a surveyor standing on the high plate
            // looks down both routes. Its two stone piles leave the
            // shorter passage on the lower floor clear for a second visit.
            var left=Pier(11.8f,49,Crown);var right=Pier(16.2f,49,Crown);
            var high=new Masonry();
            Path(high,S*(-2.94f)+U*.044f,S*13.371f+U*.044f,5.86f,.826f,Glaze);
            for(int i=-1;i<=1;i+=2)
            {
                var east=E*(i*2.763f);
                Baluster(high,east-S*2.87f,east+S*11.47f,.884f);
                var knee=V(i*2.2f,-4.38f,-1);
                high.Rib(knee,V(i*2.2f,-.76f,5.75f),.422f,.334f,Cobalt,8);
                high.Rib(knee+U*.53f,V(i*2.2f,-.689f,-2.633f),.334f,.231f,Bronze,8);
            }
            Rim(high,V(0,-2.996f,-1),E,U,1.694f,.628f,1.573f,Ivory,13,PI);
            Baluster(high,V(-2.761f,0,-2.79f),V(2.761f,0,-2.79f),.904f);
            Rim(high,U*.047f,E,S,1.67f,.242f,.031f,Gold,32);
            Rim(high,U*.047f,E,S,.879f,.197f,.04f,Ink,24);
            for(int i=0;i<16;i++)
            {
                var ray=E*Cos(i*PI/8)+S*Sin(i*PI/8);
                Inlay(high,ray*1.117f+.063f*U,ray*(i%4==0?1.653f:1.43f)+.063f*U,.041f,.05f,Ivory);
            }
            var ledge=Place(high,High,P(14,Crown,50),6,left);
            right.above.Add(ledge);
        }
    }
}
