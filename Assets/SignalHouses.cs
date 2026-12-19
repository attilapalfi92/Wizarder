using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

internal sealed partial class Marches
{
    sealed partial class Waymarks
    {
        // The two visible lights over the outer passes are reachable. The
        // road runs through an open cross vault. Each corner carries both
        // its arches, and each arch carries the roof and the signal above it.
        internal void HighSignals(Transform eye)
        {
            var enamel=new Material(facade);
            enamel.SetFloat("_Shrine",2);
            for(int i=0;i<Signals.Length;i++)
            {
                bool east=i==0;
                var at=At(Signals[i].x,Signals[i].y);
                var facing=Quaternion.Euler(0,east?-45:30,0);
                var tint=east?Chalk*.82f:new Color(.49f,.297f,.17f);
                var supports=new Section[4];
                var arches=new Section[4];
                for(int j=0;j<4;j++)
                {
                    var rotation=facing*Quaternion.Euler(0,j*90,0);
                    var stonework=new Masonry();
                    Column(stonework,11.54f,2.07f,tint,Sun);
                    var p=at+rotation*new Vector3(-4.8f,0,4.8f);
                    var outwards=new Vector3(-.707f,0,.707f);
                    stonework.Rib(outwards*2.32f-Up*.49f,outwards*.92f+Up*6.98f,1.18f,.47f,Slate,7);
                    for(int k=0;k<3;k++)
                        Band(stonework,outwards*(2.15f-.36f*k)+Up*(1.87f*k+.17f),
                            2.55f-.49f*k,.57f,tint,.92f,8);
                    supports[j]=Place(stonework,"Signal foundation",p,rotation,7,finish:enamel);
                }
                for(int j=0;j<4;j++)
                {
                    var bay=new Masonry();
                    var rotation=facing*Quaternion.Euler(0,j*90,0);
                    var p=at+rotation*Vector3.forward*4.8f;
                    Arch(bay,Up*6,3.95f,1.09f,1.62f,tint,19);
                    Arch(bay,Up*6+Vector3.forward*.81f,3.98f,.33f,.21f,Slate,23);
                    bay.Block(Up*11.27f,new(9.6f,.61f,1.95f),tint);
                    for(int side=-1;side<=1;side+=2)
                    for(int k=0;k<4;k++)
                    {
                        float x=side*(1.36f+k*.61f);
                        float h=.42f+.23f*k*k;
                        bay.Block(new(x,11.11f-h*.5f,0),new(.53f,h,.867f),k%2==0?Slate:tint,1.12f);
                    }
                    bay.Block(new(0,10.61f,.53f),new(.71f,1.16f,1.1f),Gilt,.82f);
                    arches[j]=Place(bay,"Signal arcade",p,rotation,5,supports[j],finish:enamel);
                    supports[(j+1)%4].above.Add(arches[j]);
                }

                var vault=new Masonry();
                Band(vault,Up*11.93f,12.46f,.92f,Slate,.936f,4);
                Band(vault,Up*12.61f,11.97f,.44f,tint,1.05f,4);
                Band(vault,Up*13.07f,9.87f,.81f,Verdigris,.77f);
                var lanterns=new LanternGlass();
                for(int j=0;j<4;j++)
                {
                    var dir=Arm(PI*.25f+j*PI*.5f);
                    var turret=dir*6.69f;
                    Band(vault,turret+Up*13.3f,1.86f,1.32f,tint,.86f);
                    Band(vault,turret+Up*16.07f,1.58f,4.54f,Slate,.017f);
                    Band(vault,turret+Up*15.46f,1.24f,.22f,Gilt,.96f);
                    vault.Rib(Up*8.34f,Up*11.77f+turret*.78f,.079f,.061f,Bronze);
                    lanterns.Add(turret+Up*18.49f,2.13f,Color.white*.81f,LanternGlass.Kind.Signal);
                }
                Band(vault,Up*8.37f,1.57f,.37f,Bronze,.71f);
                Band(vault,Up*7.36f,.416f,1.96f,Sun,2.34f,6);
                Band(vault,Up*6.24f,.71f,.39f,Gilt,.68f);
                lanterns.Add(Up*7.32f,4.82f,Color.white*1.87f,LanternGlass.Kind.Signal);
                var roof=Place(vault,"Sounding chamber",at,facing,7,arches[0],lanterns,enamel);
                roof.obj.AddComponent<SignalEcho>().Mount(eye,east);
                for(int j=1;j<4;j++)arches[j].above.Add(roof);

                var shaft=new Masonry();
                float mast=east?13.25f:9.63f;
                Column(shaft,mast,5.31f,Slate,Sun);
                for(int j=0;j<8;j++)
                {
                    var dir=Arm(j*PI/4+PI/8);
                    shaft.Rib(dir*4.3f,dir*2.66f+Up*mast*.81f,.58f,.17f,tint,6);
                    shaft.Rib(dir*2.42f+Up*(mast-.16f),dir*3.4f+Up*(mast+3.22f),.41f,.018f,Gilt,5);
                }
                var basePoint=at+Up*13.32f;
                var support=Place(shaft,"Resonator",basePoint,facing,6,roof,finish:enamel);
                var instrument=new Masonry();
                var glint=new LanternGlass();
                var hub=Up*5.18f;
                Band(instrument,Up*.87f,5.9f,1.78f,tint,.71f);
                if(east)
                {
                    // A complete sight wheel on the eastern shoulder.
                    Arch(instrument,hub,3.52f,.78f,1.37f,tint,36,0,Tau);
                    Hoop(instrument,hub,3.12f,.11f,Gilt);
                    for(int k=0;k<16;k++)
                    {
                        var axis=Arc(k*PI/8);
                        instrument.Rib(hub+axis*4.27f,hub+axis*(k%4==0?6.29f:4.89f),.24f,.026f,Bronze,4);
                        if(k%4==0)instrument.Rib(hub+axis*.53f,hub+axis*3.57f,.24f,.07f,Gilt,5);
                    }
                }
                else
                {
                    // Its broken counterpart points west along the rim.
                    Arch(instrument,hub,3.49f,1.13f,2.42f,tint,24,.94f,5.1f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        var tip=hub+new Vector3(4,4.16f*k,0);
                        instrument.Rib(hub+Arc(k*.93f)*3.78f,tip,.62f,.042f,Bronze,6);
                        instrument.Rib(hub-Vector3.right*3.7f,hub+Up*.34f*k,.094f,.061f,Gilt);
                    }
                }
                Band(instrument,hub-Up*.92f,1.23f,1.88f,Sun,2.37f);
                Band(instrument,hub+Up*1.19f,2.94f,2.48f,Sun,.046f);
                Band(instrument,hub,3.2f,.21f,Bronze);
                glint.Add(hub,11.7f,Color.white*2.38f,LanternGlass.Kind.Signal);
                glint.Add(hub,12.4f,Color.white*1.27f,LanternGlass.Kind.Signal,.073f);
                glint.Add(hub+Up*15,.62f,Color.white*.37f,LanternGlass.Kind.Signal,35);
                Place(instrument,east?"East signal":"West signal",basePoint+Up*mast,facing,5,support,glint,enamel);
            }
        }
    }
}
