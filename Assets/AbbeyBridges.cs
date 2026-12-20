using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class HangingAbbey
{
    sealed partial class Works
    {
        // Use true sloping faces between landings. Shallow risers of
        // contrasting stone cast lines of shadow but never catch a roll.
        Section Crossing(Vector3 start,Vector3 end,float width,bool rails,Section bearing=null,string name="Abbey gallery")
        {
            var d=end-start;
            float rise=d.y;d.y=0;
            float span=d.magnitude;
            float angle=Atan2(d.x,d.z)*Rad2Deg;
            var m=new Masonry();
            var a=U*.017f-F*.036f;
            var b=U*(rise+.017f)+F*(span+.036f);
            Stone(m,Grey,R*width,a,b,b-U*.963f,a-U*.963f);
            foreach(int side in Sides)
            {
                var edge=R*side*(width*.5f-.126f);
                var inside=edge*.86f;
                if(!rails)
                {
                    // Cantilevered gallery lips remain legible in snow.
                    StairRelief.Lip(m,a+edge,b+edge,U,true,.204f);
                    continue;
                }
                Stone(m,Gold,R*.098f,a+inside,b+inside,b+inside+U*.014f,a+inside+U*.014f);
                m.Rib(a+edge+U*.934f,b+edge+U*.934f,.091f,.091f,Gold,6);
                m.Rib(a+edge+U*.175f,b+edge+U*.175f,.156f,.156f,Flint,6);
                int n=Max(2,RoundToInt(span/.964f));
                for(int i=0;i<=n;i++)
                {
                    var q=Vector3.Lerp(a,b,i/(float)n)+edge;
                    if(rise!=0 && (i==0 || i==n))
                    {
                        var face=i==0?-F:F;
                        bool climb=(i==0)==(rise>0);
                        Column(m,q+U*.654f,.168f,1.45f,Iron,.874f);
                        Column(m,q+U*1.436f,.206f,.171f,Gold,.52f);
                        StairRelief.Add(m,q+U*.932f+face*.153f,face,U,1.069f,climb);
                        continue;
                    }
                    Column(m,q+U*.52f,i%5==0?.106f:.056f,1.01f,Iron,1,5);
                    if(i%5==0)Column(m,q+U*1.139f,.147f,.32f,Gold,.052f,6);
                    if(rise==0 && i<n && (i+1)%3==0)
                    {
                        var mid=q+U*.546f+F*(span/(2*n));
                        var tang=F*(span/(2*n));
                        Stone(m,Flint,R*.113f,mid-U*.322f,mid+tang,mid+U*.351f,mid-tang);
                        Stone(m,Gold,R*.143f,mid-U*.249f,mid+F*.152f,mid+U*.256f,mid-F*.152f);
                    }
                }
            }
            if(rise!=0)
            {
                var path=(b-a).normalized;
                var normal=Vector3.Cross(path,R).normalized;
                var half=R*width*.402f;
                var low=a+path*.237f;
                var high=b-path*.237f;
                StairRelief.Lip(m,low-half,low+half,normal,rise>0,.165f);
                StairRelief.Lip(m,high-half,high+half,normal,rise<0,.165f);
            }
            int stones=Max(2,RoundToInt(span/(rise==0?2.36f:.47f)));
            for(int i=0;i<stones;i++)
            {
                var p=Vector3.Lerp(a,b,i/(float)stones);
                m.Block(p+U*.011f,new(width*.963f,.041f,rise==0?.061f:.086f),i%4==0?Bone:Flint);
            }
            return Place(m,name,start,5,angle,bearing);
        }
        Section Stilt(float x,float s,float h,string name="Gallery pier")
        {
            var m=new Masonry();
            Pier(m,-U*.41f,h-.79f,1.041f,Grey);
            m.Block(U*(h-1.346f),new(2.4f,.91f,2.41f),Bone,1.53f);
            return Place(m,name,P(x,0,s),6);
        }
        partial void BuildStairs()
        {
            Crossing(P(56,0,16),P(26,Loft,16),6.55f,true,Stilt(29,16,9.49f),"Processional stair");
            Crossing(P(26,Loft,16),P(18,Loft,16),6.55f,false,Stilt(22,16,Loft));
            foreach(int side in Sides)
            {
                float x=side*22;
                float[] path=side==1?new[]{18.82f,29,45,55,75,85,100}:
                    new[]{46f,55,75,86,104,122,137.75f};
                for(int i=1;i<path.Length;i++)
                {
                    float mid=(path[i]+path[i-1])*.5f;
                    float support=mid;
                    if(mid>=41 && mid<56)support=46;
                    if(mid>=57 && mid<72)support=side==1?59:69;
                    if(mid>=72 && mid<87)support=75;
                    if(mid>=88 && mid<106)support=91;
                    if(mid>=106 && mid<118)support=115;
                    Crossing(P(x,Loft,path[i-1]),P(x,Loft,path[i]),6.04f,
                        Abs(50-mid)>7 && Abs(80-mid)>8 && mid<132 && mid>22,Stilt(x,support,Loft));
                }
            }
            Crossing(P(-18.986f,Loft,80),P(18.986f,Loft,80),5.84f,true,Stilt(0,80,Loft,Bearing),"The vesper bridge");
            Crossing(P(-26,Loft,141),P(-18,Loft,141),6.64f,false,Stilt(-23,141,Loft));
            Crossing(P(-56,0,141),P(-26,Loft,141),6.64f,true,Stilt(-33,141,8.05f),"Cloister return");

            Crossing(P(19,Loft,50),P(-19,Loft,50),5.74f,true,Stilt(-3,50,Loft));
            Crossing(P(-25,Loft,50),P(-55,Loft,50),5.74f,true,Stilt(-42,50,Loft));
            Crossing(P(-58,Loft,47),P(-58,Loft,66),6.41f,false,Stilt(-61,57,Loft));
            Crossing(P(-58,Loft,66),P(-58,Top,94),6.23f,true,Stilt(-58,86,16.9f),"Bell stair");
            Crossing(P(-58,Top,94),P(-58,Top,103),6.16f,false,Stilt(-58,99,Top));
            for(int i=0;i<6;i++)
            {
                float x=-61+i*20;
                var support=Stilt(x+11,106,Top,"Sky pier");
                Crossing(P(x,Top,106),P(x+20,Top,106),6.14f,i>0 && i<5,support,"Sky bridge");
            }
            Crossing(P(54,Top,109),P(54,Top,113),6.34f,false,Stilt(51,111,Top));
            Crossing(P(54,Top,113),P(54,Loft,141),6.21f,true,Stilt(52,131,13.69f),"Bell stair");
            Crossing(P(54,Loft,141),P(54,Loft,152),6.31f,false,Stilt(52,147,Loft));
            Crossing(P(24,Loft,149),P(51,Loft,149),5.89f,false,Stilt(39,149,Loft));
            Crossing(P(24,Loft,146),P(24,Loft,158.1f),6.2f,false,Stilt(26,152,Loft));
            Crossing(P(27.1f,Loft,155),P(57.1f,0,155),6.21f,true,Stilt(35,155,7.77f),"Choir return");
            var shrine=new Masonry();
            shrine.Block(-U*.47f,new(11.8f,.973f,8.28f),Grey);
            foreach(int side in Sides)
                shrine.Block(F*side*3.58f+U*3.29f,new(9.24f,6.67f,.83f),Flint);
            shrine.Block(R*4.39f+U*3.36f,new(.83f,6.8f,8.17f),Grey);
            shrine.Block(U*6.83f,new(9.84f,.72f,8.77f),Bone);
            foreach(int k in Sides)
                Needle(shrine,U*7.18f+R*(4*k),.84f,7.07f);
            Place(shrine,"Gable chapel",P(65,Top,106),6,below:Stilt(66,106,Top));
            Screen(SecretDoors[1],P(61,Top,106),6.56f,6.53f,90,3,Fabric.Stone,true);
        }
    }
}
