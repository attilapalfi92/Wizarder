using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;

// Two sheets hung from separate spars. Iron stays, fabric, masts
// and the wings ahead of the bows can all be struck independently.
internal sealed partial class HighPass
{
    readonly Material canvas=new(Resources.Load<Shader>("CrownBanner")){name="Winter canvas"};

    void SetMast(Section step,Vector3 origin,float scale,float yaw,bool fallen)
    {
        float tilt=fallen?57:0;
        Quaternion Turned()=>Turn(yaw)*Quaternion.AngleAxis(tilt,Z);
        var rig=Turned();
        Vector3 AtHeight(float h)=>origin+rig*(Y*(h*scale));
        float seam=11.96f*scale;
        var tree=new Masonry();
        tree.Block(Y*(seam*.5f),new(.646f*scale,seam,.677f*scale),Pine(4),.596f,12);
        for(int i=0;i<=12;i++)
        {
            float size=(i==0?1.087f:.82f-.031f*i)*scale;
            tree.Block(Y*(scale*(.22f+i*.953f)),new(size,.159f*scale,size),i%4==0?Gold:Iron,.976f,12);
        }
        foreach(int sign in Both)
        {
            var a=Z*(.991f*scale*sign);
            tree.Board(a,Y*(3.12f*scale),X,.279f*scale,.25f*scale,Red);
        }
        void Lean(Section s)=>s.obj.transform.rotation=facing*rig;
        var trunk=Place(tree,Mast,origin,5,Fabric.Wood,step);
        Lean(trunk);
        // A cap protects the joint, beneath a smaller storm topsail.
        var tip=new Masonry();
        tip.Block(Y*(3.964f*scale),new(.418f*scale,8.173f*scale,.422f*scale),Pine(11),.403f,10);
        tip.Block(Y*(.062f*scale),new(1.043f*scale,.951f*scale,1.043f*scale),Red,.642f,10);
        for(int i=0;i<=7;i++)
        {
            float size=(.459f-.025f*i)*scale;
            tip.Block(Y*(scale*(.384f+i*1.053f)),new(size,.138f*scale,size),Gold,1,10);
        }
        var top=Y*(8.41f*scale);
        tip.Block(top,new(.654f*scale,.833f*scale,.654f*scale),Gold,.562f,10);
        tip.Rib(top,top+Y*(1.621f*scale),.18f*scale,.012f*scale,Window,8);
        var masthead=Place(tip,Foremast,AtHeight(11.931f),3,Fabric.Wood,trunk);
        Lean(masthead);
        void Sheet(float lift,float half,float height,Section support,bool upper)
        {
            var yard=new Masonry();
            half*=scale;height*=scale;
            foreach(int sign in Both)
            {
                var end=X*(sign*half);
                yard.Rib(Vector3.zero,end,.217f*scale,.114f*scale,Pine(7,.79f),8);
                yard.Rib(end*.96f,end*1.072f,.213f*scale,.111f*scale,Gold,8);
                yard.Rib(end*1.067f,end*1.188f+Y*(.395f*scale),.121f*scale,.013f*scale,Red,8);
                for(int i=0;i<=5;i++)
                {
                    var p=end*(.1f+.15f*i);
                    float r=(.254f-.018f*i)*scale;
                    yard.Rib(p,p+end*.027f,r,r,Iron,8);
                    yard.Rib(p+Z*(.109f*scale),p+Z*(.571f*scale),.076f*scale,.079f*scale,Gold,6);
                }
            }
            var point=AtHeight(lift);
            var arm=Place(yard,Spar,point,3,Fabric.Wood,support);
            Lean(arm);
            var fabric=new Masonry();
            Drape(fabric,half,height,upper,fallen);
            var panel=Place(fabric,Sail,point+rig*Z*(.49f*scale),2,Fabric.Wood,arm,finish:canvas);
            panel.kgPerMetre=1.248f;
            Lean(panel);
            var stays=new Masonry();
            foreach(int sign in Both)
            {
                var end=X*(sign*half);
                var crown=Y*((upper?1.369f:4.11f)*scale);
                stays.Rib(crown,end,.042f*scale,.052f*scale,Iron);
                stays.Rib(crown,end*.475f,.031f*scale,.026f*scale,Iron);
                var foot=new Vector3(sign*(upper?.64f:1.772f)*scale,-lift*scale,-1.934f*scale);
                // Keep the stays outside the buried cargo entrance.
                var middle=end*.46f+foot*.54f-Z*(scale*.781f);
                stays.Rib(end,middle,.055f*scale,.071f*scale,Pale,5);
                stays.Rib(middle,foot,.069f*scale,.043f*scale,Pale,5);
                for(int j=0;j<9;j++)
                {
                    Vector3 q=Vector3.Lerp(end,middle,(j+.432f)/9);
                    stays.Rib(q,q-Y*(.361f*scale),.092f*scale,.037f*scale,j%3==0?Red:Gold,6);
                }
            }
            var line=Place(stays,Rig,point,1,Fabric.Wood,arm);
            line.kgPerMetre=.884f;
            Lean(line);
        }
        Sheet(11.128f,6.186f,9.648f,trunk,false);
        if(!fallen)Sheet(18.731f,4.443f,6.194f,masthead,true);
        // Carved feathers turn upward from the stem in three sweeps.
        foreach(int sign in Both)
        {
            var bill=new Masonry();
            var root=X*(sign*1.56f*scale);
            var end=root+new Vector3(sign*1.92f,1.471f,.621f)*scale;
            bill.Rib(Vector3.zero,root,.162f*scale,.137f*scale,Pine());
            bill.Rib(root,end,.191f*scale,.079f*scale,Gold);
            for(int j=0;j<9;j++)
            {
                var p=Vector3.Lerp(root,end,(j+.5f)/9);
                var q=p+new Vector3(sign*(.739f+.021f*j),.417f+.199f*j,.167f)*scale;
                bill.Board(p-Y*(.111f*scale),q,Z,.157f*scale,.447f*scale,j%3==2?Red:Gold,.067f);
            }
            Place(bill,Wing,origin+Z*(4.824f*scale),2,Fabric.Wood,step);
        }
    }

    static void Drape(Masonry m,float half,float length,bool upper,bool torn)
    {
        const int cols=46,rows=18;
        var sail=new Vector3[cols+1,rows+1];
        var thread=new Color[cols+1,rows+1];
        float thickness=.026f*Min(1,half/4);
        for(int i=0;i<=cols;i++)
        {
            float u=i*2f/cols-1;
            float ragged=(i%7==0 || i%17==0)?.153f:.014f*Cos(i*1.64f);
            bool clipped=torn && (i>=27 && i<35 || i>=16 && i<19);
            float hem=(upper?.317f:.516f)*Pow(1-Abs(u),1.45f)+ragged+
                (clipped?.487f:torn?.136f:0);
            for(int j=0;j<=rows;j++)
            {
                float t=(float)j/rows;
                float billow=Sin(PI*t);
                float v=(1-hem)*t;
                float pinch=Abs(u)*Abs(u);
                float x=half*u*(1-.17f*billow-.181f*t*t);
                float y=-length*v+.007f*Sin(i*2.71f);
                float z=length*(billow*(.24f-.179f*pinch)+.041f*t)+
                    (.162f*Sin(16.62f*u+3.677f*t)+.071f*Sin(35*u-.831f*t))*(t+.28f);
                sail[i,j]=new(x,y,z);
                bool accent=i==0 || i==cols-1 || j==0 || j==rows-1;
                float gust=.902f+.075f*Cos(17.172f*u);
                thread[i,j]=accent?Gold:(i%9==0?new Color(.234f,.028f,.011f):
                    upper?new Color(.403f,.056f,.033f):new Color(.696f,.041f,.008f))*gust;
            }
        }
        var d=Z*thickness;
        for(int i=0;i<cols;i++)
        for(int j=0;j<rows;j++)
        {
            var a=sail[i,j];
            var b=sail[i+1,j];
            var c=sail[i+1,j+1];
            var e=sail[i,j+1];
            var p=(a+b+c+e)*.25f;
            Color dye=thread[i,j];
            m.Polygon(new[]{a+d,b+d,c+d,e+d},p-Z*(length*2),dye,-9);
            m.Polygon(new[]{a-d,b-d,c-d,e-d},p+Z*(length*2),dye,-9);
            void Edge(Vector3 start,Vector3 end)=>m.Polygon(new[]{start+d,start-d,end-d,end+d},p,Gold,-9);
            if(i==0)Edge(e,a);
            if(i==cols-1)Edge(b,c);
            if(j==0)Edge(a,b);
            if(j==rows-1)Edge(c,e);
        }
    }
}
