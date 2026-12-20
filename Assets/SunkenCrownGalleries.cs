using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        // The two side wings feed a lower aqueduct at 8 m, then turn a
        // second time and cross back over the dry well at 16 m.
        internal void Galleries()
        {
            float[] wing={14,29,44,56,71,86,101,116,128};
            foreach(int s in Sides)
            {
                Stair(P(s*32,0,20),s>0?0:180,true);
                Stair(P(s*27,8,56),90,false);
                Stair(P(s*27,8,116),-90,false);
                Stair(P(s*27,0,152),-90,true);
                Stair(P(s*62,0,152),-90,true);
                for(int i=0;i<wing.Length-1;i++)
                {
                    float start=wing[i],end=wing[i+1];
                    float mid=(start+end)*.5f;
                    bool outward=s>0 || i!=4 && i!=5;
                    bool inward=i!=0 && i!=2 && i!=7;
                    var pier=Arcade(P(s*62,0,start+2.32f),8,12,0);
                    var floor=Deck(P(s*62,8,mid),end-start,12,90,pier,
                        s>0?outward:inward,s>0?inward:outward);
                    Hall(floor,s,i,mid,end-start);
                }
                foreach(float z in new[]{50f,122f})
                {
                    var outer=Arcade(P(s*52,0,z),8,12,90);
                    Deck(P(s*46,8,z),20,12,0,outer,true,true);
                    var corner=Arcade(P(s*34,0,z),8,12,90);
                    Deck(P(s*27,8,z),18,12,0,corner,z==50,false);
                    var near=Arcade(P(s*7,0,z),8,12,90);
                    Deck(P(s*9,8,z),18,12,0,near,true,true);
                }
                var head=Arcade(P(s*27,0,86),16,12,90);
                Deck(P(s*22,16,86),20,12,0,head,false,false);
            }
            var west=Arcade(P(-10,0,86),16,12,90,"West clock pier");
            var east=Arcade(P(10,0,86),16,12,90,"East clock pier");
            var middle=Deck(P(0,16,86),24,12,0,west,true,true,"The high meridian");
            east.above.Add(middle);
        }

        Section Arcade(Vector3 foot,float h,float width,float turn,string name="Fluted aqueduct pier")
        {
            var m=new Masonry();
            float w=width*.5f-1.25f;
            float spring=h-3.052f;
            foreach(int s in Sides)
            {
                var p=s*R*w;
                Pillar(m,p,spring,h>12?1.996f:1.574f,h>12);
                m.Block(p+U*(h-1.847f),new(1.35f,2.452f,1.288f),Silt);
            }
            Bow(m,U*spring,w-.543f,1.67f,.767f,1.38f,h>12);
            m.Block(U*(h-.827f),new(width-.965f,.533f,1.726f),Lime);
            return Place(m,name,foot,h>12?9:7,turn);
        }

        Section Deck(Vector3 top,float length,float width,float turn,Section pier,
                    bool front,bool back,string name="Canal gallery")
        {
            var m=new Masonry();
            m.Block(-U*.358f,new(length,.606f,width),Silt);
            m.Block(-U*.096f,new(length,.192f,width),Sand);
            foreach(int s in Sides)
            {
                m.Block(F*(s*(width*.5f-.738f)),new(length,.041f,.793f),Blue);
                m.Block(F*(s*(width*.5f-1.258f)),new(length,.043f,.157f),Jade);
                m.Block(F*(s*2.13f),new(length,.043f,.238f),Lime);
                var edge=F*(s*(width*.5f-.257f));
                m.Block(edge-U*.361f,new(length,.16f,.771f),Verdigris);
                if(!(s==1?front:back))continue;
                int bays=RoundToInt(length/3.812f);
                float segment=length/bays;
                for(int i=0;i<bays;i++)
                {
                    var post=edge+R*(segment*(i+.5f)-length*.5f);
                    m.Block(post+U*.538f,new(.7f,1.12f,.753f),Silt,.84f);
                    m.Block(post+U*1.084f,new(.736f,.234f,.763f),Lime);
                    m.Block(post+U*1.295f,new(.515f,.279f,.511f),Jade,.224f,6);
                }
                m.Block(edge+U*.513f,new(length,.22f,.421f),Clay);
                m.Block(edge+U*.932f,new(length,.135f,.522f),Gold);
            }
            return Place(m,name,top,6,turn,pier);
        }

        // Solid treads flank a sloping centre strip. Each flight is two
        // separate twelve-metre runs. Only its own piers carry a given run.
        void Stair(Vector3 foot,float turn,bool startsOnSand)
        {
            var direction=Quaternion.Euler(0,turn,0)*R;
            for(int part=0;part<2;part++)
            {
                var p=foot+direction*(part*12)+U*(4*part);
                bool solid=startsOnSand && part==0;
                Section bearing=null;
                if(!solid)
                {
                    float span=part==0?3.74f:8.176f;
                    var basePoint=p+direction*span;
                    float drop=basePoint.y-118;
                    basePoint.y=118;
                    bearing=Arcade(basePoint,drop+span/3,10,turn+90);
                }
                var m=new Masonry();
                Vector3 low=Vector3.zero,high=R*12+U*4;
                Slab(m,Sand,F*10,low,high,high-U*(solid?4.231f:.733f),low-U*(solid?.231f:.733f));
                // Cast the threshold and the shield into their own run.
                // A failed stair takes both direction markers down with it.
                bool climb=part==0;
                var lip=high*(climb?.033f:.967f);
                StairRelief.Lip(m,lip-F*2.302f,lip+F*2.302f,(U*3-R).normalized,climb,.19f);
                foreach(int side in Sides)
                {
                    Vector3 flank=F*side;
                    void Fillet(float offset,float width,float y,float depth,Color c,float nose)
                    {
                        var a=flank*offset+U*y;
                        var b=a+high;
                        // Stagger the end caps. A shared plane made the
                        // clay flash through the enamel at the landing.
                        if(climb)a-=high*(nose/12);
                        else b+=high*(nose/12);
                        Slab(m,c,F*width,a,b,b-U*depth,a-U*depth);
                    }
                    Fillet(2.62f,.309f,.018f,.081f,Blue,.012f);
                    Fillet(2.351f,.091f,.019f,.073f,Gold,.017f);
                    Fillet(4.754f,.54f,.61f,.983f,Silt,.021f);
                    Fillet(4.754f,.594f,.554f,.046f,Gold,.047f);
                    Fillet(4.754f,.631f,.666f,.134f,Jade,.073f);
                    for(int j=0;j<20;j++)
                    {
                        var tread=R*(.3f+.6f*j)+U*(.051f+.2f*j)+flank*3.656f;
                        m.Block(tread,new(.607f,.321f,1.759f),j%5==4?Lime:Clay);
                    }
                    for(int i=0;i<3;i++)
                    {
                        var end=high*((i+.5f)/3)+flank*4.754f;
                        bool marker=i==(climb?0:2);
                        float lift=marker?.467f:0;
                        m.Block(end+U*(.432f+lift*.5f),new(.827f,1.716f+lift,.817f),Blue,.83f);
                        Drum(m,end+U*(1.291f+lift),.93f,.152f,Lime);
                        Drum(m,end+U*(1.507f+lift),.51f,.288f,i==1?Jade:Amber,.215f,6);
                        if(marker)
                        {
                            var face=climb?-R:R;
                            // Follow the slight taper on the lapis post.
                            StairRelief.Add(m,end+U*1.246f+face*.362f,face+U*.0322f,U,.853f,climb);
                        }
                    }
                }
                Place(m,"Processional steps",p,6,turn,bearing);
            }
        }
    }
}
