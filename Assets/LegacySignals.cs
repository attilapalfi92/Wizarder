using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class HuntSignals
{
    // A roundel on each answering voice. The clock hand contracts from
    // its rim. The barbs rise only on that voice's individual bell.
    void Refrain(HuntingArt art,float t,float power)
    {
        float radius=art.BellRadius;
        for(int i=0;i<art.Bells;i++)
        {
            var centre=Land(art.Bell(i));
            float age=t-art.Toll(i);
            if(age>.296f)continue;
            float fade=1-SmoothStep(0,1,InverseLerp(.068f,.269f,age));
            float intensity=fade*(.4f+power*.36f+.67f*SmoothStep(0,1,InverseLerp(-.22f,0,age)));
            var seal=new Color(t,Clamp01(1+age*3),0,fade*(.69f+.28f*power));
            Vector3 Disc(float x,float z)=>Land(centre+new Vector3(x*radius,0,z*radius));
            for(int x=-2;x<2;x++)
            for(int z=-2;z<2;z++)
            {
                float u=x*.5f,v=z*.5f;
                veil.Patch(Disc(u,v),Disc(u+.5f,v),Disc(u,v+.5f),Disc(u+.5f,v+.5f),
                    seal,u,u+.5f,v,v+.5f,1);
            }
            Arc(centre,art.heading,180,radius,sap*intensity,.101f,40,true);
            if(age<0)
            {
                var colour=amber*intensity;
                Arc(centre,art.heading,180,radius*InverseLerp(0,-.62f,age),colour,.057f,26);
                Light(centre,radius,colour*.22f);
                if(i!=0)Rail(art.aim,centre,.039f,colour*.49f,true);
            }
            for(int j=0;j<9;j++)
            {
                float angle=j*40+i*27;
                var dir=Ray(angle);
                var root=Land(centre+dir*(radius*.84f));
                var bead=root+up*(.15f+.24f*Sin(angle+Time.time*3));
                fire.Glow(bead,.183f,sun*intensity);
                if(age<-.046f)continue;
                float grow=SmoothStep(0,1,InverseLerp(-.046f,.049f,age))*fade;
                float length=(1.69f+.72f*Grain(i*29+j))*grow;
                Thorn(root-up*.1f,-dir,length,.163f*grow,angle,true);
                var spark=root+up*length-dir*(.26f*length);
                fire.Line(spark,spark+up*grow*.491f,.055f,amber*fade,.08f);
                if(j%3==0)
                    Thorn(centre+dir*.41f,-dir,2.78f*grow,.231f*grow,angle,false);
            }
            if(age>=0)fire.Glow(centre+up*.37f,2.4f*fade,sun*Max(0,1-6.66f*age));
        }
    }

    // A dark lane in the wall of water is safe. Two trailing pennants
    // mark its banks from the moment the player sees the pool.
    void Whirlpool(HuntingArt art,float t,float power)
    {
        float ring=art.Flood(t),half=180-art.GapAngle;
        var opening=art.Breakwater(t);
        float lift=SmoothStep(0,1,InverseLerp(.05f,.21f,t));
        float fade=1-SmoothStep(0,1,InverseLerp(.76f,.94f,t));
        var colour=spray*(power*fade);
        Arc(art.aim,-opening,half,ring,colour,.189f,72);
        Arc(art.aim,-opening,half,ring+.42f,snow*(fade*.54f),.083f,72,true);
        for(int side=-1;side<=1;side+=2)
        {
            var bank=Turn(opening,art.GapAngle*side);
            var tip=Land(art.aim+bank*ring);
            Rail(art.aim+bank*.85f,tip,.073f,amber*(power*fade));
            fire.Line(tip,tip+up*1.51f,.109f,amber*fade,.07f);
            fire.Glow(tip+up*1.53f,.47f,amber*fade);
        }
        Vector3 last=default,baseEdge=default,topEdge=default,innerEdge=default,outerEdge=default;
        var pool=new Color(t,power,0,fade*(.64f+.25f*power));
        var swell=new Color(t,power,0,fade*lift);
        for(int j=0;j<=79;j++)
        {
            var d=Turn(-opening,half*(j*2f/79-1));
            var w=Vector3.Cross(up,d);
            var root=Land(art.aim+d*ring);
            float amp=(.84f+Sin(j*.421f-t*26)*.31f+.46f*Grain(j))*lift*fade;
            float u=j/79f,front=(j-1f)/79;
            float outerRadius=ring+.46f,innerRadius=Max(0,ring-.46f);
            var toe=Land(art.aim+d*innerRadius);
            var tail=Land(art.aim+d*outerRadius);
            var crest=root+up*(amp*.61f)+d*(.14f*lift);
            var foam=root+up*amp+(-d*.31f+w*.142f)*Min(ring,amp);
            if(j>0 && ring>.01f)
            {
                veil.Patch(innerEdge,outerEdge,toe,tail,pool,-1,1,front,u,2);
                if(lift>.001f)
                {
                    veil.Patch(baseEdge,root,topEdge,crest,swell,front,u,0,.56f,3);
                    veil.Patch(topEdge,crest,last,foam,swell,front,u,.56f,1,3);
                }
            }
            if(t<.156f && j%5==1)
            {
                var inner=Land(art.aim+d*ring*.57f);
                fire.Line(inner+w*.41f,inner-d*.56f,.066f,colour,.54f);
                fire.Line(inner-w*.41f,inner-d*.56f,.066f,colour,.54f);
            }
            if(j>0 && lift>.001f)
            {
                fire.Line(last,foam,.09f,colour*.48f);
                if(j%3==0)fire.Glow(foam,.74f,spray*(.42f*fade),1.18f,true);
                for(int k=0;k<3;k++)
                {
                    int id=j*13+k;
                    float age=Repeat(t*5.9f+Grain(id*7),1);
                    float arc=age*(1-age)*4;
                    var air=up*arc*(.19f+.43f*Grain(id*83));
                    var drift=w*(Grain(id*43)-.5f)-d*(.28f+.53f*Grain(id*63));
                    var p=foam+(air+drift*age)*amp;
                    float size=.014f+.051f*Grain(id+839);
                    fire.Line(p,p+(up*(1-2*age)+drift)*(.127f*amp),size,snow*(arc*fade),.14f);
                }
            }
            last=foam;topEdge=crest;baseEdge=root;innerEdge=toe;outerEdge=tail;
        }
        if(t>.742f)
        {
            float splash=Sin(PI*InverseLerp(.742f,1,t));
            var centre=Land(art.aim);
            for(int i=0;i<16;i++)
            {
                var endpoint=centre+(Ray(i*22.5f)*.761f+up*(1.22f+1.16f*Grain(i)))*splash;
                fire.Line(centre,endpoint,.112f,snow*splash,.03f);
            }
        }
    }

    // Thin standing waves swell into ice in the order heard. The untouched
    // snow between them is a safe step, even at half health.
    void Arpeggio(HuntingArt art,float t,float power)
    {
        for(int i=0;i<art.Strings;i++)
        {
            float age=t-art.Pluck(i);
            if(age>.24f)continue;
            float glow=power*SmoothStep(0,1,InverseLerp(-.49f,-.05f,age));
            float fade=1-SmoothStep(0,1,InverseLerp(.05f,.211f,age));
            float grow=fade*SmoothStep(0,1,InverseLerp(-.032f,.048f,age));
            var point=art.StringAt(i);
            var from=point-art.heading*9;
            var to=point+art.heading*9;
            var width=art.Across*art.StringWidth;
            var tint=Color.Lerp(rime,snow,glow*.86f)*fade;
            var enamel=new Color(t,glow,0,fade*(.65f+.33f*power));
            var left=Land(from-width);var right=Land(from+width);
            var last=Land(from);
            for(int j=0;j<=24;j++)
            {
                float u=j/24f;
                var root=Land(Vector3.Lerp(from,to,u));
                var a=Land(root-width);var b=Land(root+width);
                if(j>0)
                {
                    veil.Patch(left,right,a,b,enamel,-1,1,(j-1)/24f,u,0);
                    if(age<0 && j%5!=0)
                    {
                        fire.Line(left,a,.049f,tint*.41f);
                        fire.Line(right,b,.049f,tint*.41f);
                    }
                }
                left=a;right=b;
                float bow=Sin(PI*u);
                var high=root+up*(.12f+bow*(.042f+.33f*glow+.14f*Sin(t*111+i*7)*glow));
                if(j>0)fire.Line(last,high,.041f+.11f*glow,tint*(.42f*power+1.19f*glow));
                if(j==0 || j==24)fire.Glow(high,.55f,tint*power);
                last=high;
                if(grow<=.001f)continue;
                float lean=Grain(i*71+j)*2-1;
                var spike=root+(up*(.89f+1.42f*Grain(j*13+i))+art.Across*(lean*.321f)+art.heading*.164f)*grow;
                ice.Shard(root-up*.14f,spike,.327f*grow,j*2.77f+i,.84f);
                var tooth=root-art.Across*(lean*.54f);
                ice.Shard(tooth-up*.13f,Vector3.Lerp(tooth,spike,.43f),.183f*grow,j*3.86f,.68f);
                fire.Line(spike,spike+up*.347f*grow,.079f,snow*fade,.096f);
                if(j%3==0)fire.Glow(spike,.468f,tint*glow);
            }
        }
    }
}
