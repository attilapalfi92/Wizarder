using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        // The old distribution channels have silted up. Their broken edges
        // provide intermittent cover below the clear elevated shot lines.
        void Channels()
        {
            foreach(int s in Sides)
            {
                Flume(s*12.639f,58.624f,7.162f,0,s<0);
                Flume(s*12.639f,71.49f,7.047f,0,s>0);
                Flume(s*12.639f,90.472f,12.36f,0,s<0);
                Flume(s*20.81f,79.742f,12.209f,0,s>0);
                Flume(s*32,27.556f,8.098f,90,s<0);
                Fragments(19.67f*s,4.44f,s*52);
                Fragments(23.58f*s,42.307f,s*19);
                Fragments(10.233f*s,56.789f,s*44);
                Fragments(40.411f*s,105.332f,s*5);
                Fragments(37.247f*s,150.361f,s*41);
            }
            Fragments(-43.331f,76.334f,-63);
            Fragments(-40.79f,89.67f,34);
            // The roof has gone, leaving a series of bays with sight lines
            // across the buried conduit to the vault on the other side.
            for(int i=0;i<3;i++)
            {
                var p=P(-43,0,73.94f+i*9.86f);
                if(i!=1)Arcade(p,9.392f,17,0);
                else
                {
                    var m=new Masonry();
                    Pillar(m,-R*7.17f,5.583f,1.734f);
                    Pillar(m,R*7.17f,2.786f,1.734f);
                    m.Block(U*.816f,new(7.023f,1.734f,1.761f),Blue,.725f,8,18);
                    Place(m,"Collapsed conduit",p,4);
                }
            }
            Flume(-43,78.543f,9.018f,0,false);
            Flume(-43,89.113f,9.648f,0,true);
        }

        void Flume(float x,float z,float d,float turn,bool fallen)
        {
            var m=new Masonry();
            m.Block(-U*.159f,new(2.078f,.517f,d),Silt);
            m.Block(U*.065f,new(1.386f,.302f,d),Blue);
            foreach(int side in Sides)
            {
                var shift=R*(side*1.06f);
                for(int i=0;i<4;i++)
                {
                    var p=shift+F*(d*((i+.5f)*.25f-.5f));
                    float h=fallen && (side>0 || i==1)?.391f+.16f*Sin(i*x):1.12f;
                    m.Block(p+U*(h*.5f-.075f),new(.628f,h+.139f,d*.248f),Clay,.931f);
                    m.Block(p+U*h,new(.708f,.165f,d*.247f),i%2==0?Jade:Lime);
                }
            }
            var head=F*(d*.5f-.563f);
            m.Block(head+U*.803f,new(2.89f,1.731f,1.256f),Silt,.781f);
            m.Block(head+U*1.689f,new(2.337f,.262f,1.311f),Lime);
            var mouth=head-F*.647f+U*1.03f;
            Band(m,mouth,.279f,.113f,.344f,Bronze,10);
            // A pair of low stone drip jars.
            foreach(int s in Sides)
            {
                var at=head+R*(s*.746f)+U*1.781f;
                Drum(m,at+U*.15f,.568f,.322f,Blue,1.324f,8);
                Drum(m,at+U*.486f,.749f,.368f,Verdigris,.586f,8);
                Drum(m,at+U*.684f,.471f,.111f,Gold,1.134f,8);
            }
            Place(m,"Silted watercourse",P(x,0,z),4,turn);
        }

        void Fragments(float x,float z,float turn)
        {
            var m=new Masonry();
            for(int i=0;i<17;i++)
            {
                float a=i*2.39996f+turn;
                float size=Max(.23f,1.25f-i*.078f);
                Vector3 p=new(2.573f*Cos(a)*Sqrt(i*.063f),size*(.168f+.153f*Cos(a*.563f)),
                    1.687f*Sin(a)*Sqrt(i*.063f));
                m.Block(p,new(size*1.317f,size*.76f,size*.791f),
                    i%6==0?Blue:i%3==0?Lime:Silt,.813f,5+i%3,31*i);
            }
            Place(m,"Discarded tiles",P(x,0,z),2,turn);
        }
    }
}
