using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class HangingAbbey
{
    sealed partial class Works
    {
        readonly Section[,] pillars=new Section[2,5];
        readonly Section[,] deck=new Section[6,8];
        partial void BuildCrypt()
        {
            Undercroft();
            // Four bays of stone groin vault. A pair of long, low flights
            // descend into this space from opposite sides of the hill.
            for(int i=0;i<5;i++)
            for(int k=0;k<2;k++)
            {
                int side=2*k-1;
                var pier=new Masonry();
                Pier(pier,Vector3.zero,8.5f,1.04f,Grey);
                Column(pier,U*8.44f,1.32f,.53f,Bone,1.67f);
                var light=new LanternGlass();
                Light(pier,light,new(-side*1.44f,2.91f,0),.96f,Fire);
                for(int n=0;n<4;n++)
                {
                    var d=Arm(PI*n*.5f);
                    Vector3 old=U*5.38f;
                    for(int j=1;j<=6;j++)
                    {
                        float t=j/6f;
                        Vector3 next=U*(5.38f+3.65f*Sin(t*1.571f))+d*(t*5.47f);
                        pier.Rib(old,next,.306f,.298f,Flint,6);old=next;
                    }
                }
                pillars[k,i]=Place(pier,"Ossuary arch",P(10*side,-10,48+i*16),6,emit:light);
            }
            for(int i=0;i<6;i++)
            for(int j=0;j<8;j++)
            {
                // A missing square of stone opens a view from the
                // north-east aisle to the lighted burial niches below.
                if(i==4 && j==2)continue;
                int x=-25+10*i;
                float s=42+9.5f*(j+.5f);
                var bay=new Masonry();
                // One closed slab, with a different spread of cold ash on
                // each bay. The residue follows every piece down to the crypt.
                var c=-U*.51f;
                var east=R*5;
                var north=F*4.75f;
                CutStone(bay,(i+j)%3==0?Flint:Ash,-9-((13*i+7*j)%11)*.031f,U*1.148f,
                    c-east-north,c+east-north,c+east+north,c-east+north);
                foreach(int end in Sides)
                {
                    bay.Block(new(end*4.71f,.063f,0),new(.22f,.028f,9.5f),Bone);
                    bay.Block(new(0,.063f,end*4.63f),new(9.36f,.025f,.21f),Bone);
                    if(Abs(x)==5 && end==1)bay.Block(new(-Sign(x)*2.52f,.074f,0),new(.123f,.018f,9.5f),Gold);
                }
                bay.Block(-U*1.23f,new(9.99f,.33f,1.24f),Grey,.91f);
                // The end piers support the middle bays. Edge slabs
                // have their own footing in the hill outside the crypt.
                var basePier=i==0 || i==5?null:pillars[i<3?0:1,RoundToInt((s-48)/16)];
                deck[i,j]=Place(bay,"Vault floor",P(x,0,s),4,below:basePier);
            }
            // Two rows of recumbent effigies frame the processional aisle.
            for(int k=0;k<2;k++)
            for(int i=0;i<6;i++)
            {
                int side=k*2-1;
                int s=54+i*10;
                if(side<0 && Abs(s-62)<9 || side>0 && Abs(s-98)<9)continue;
                var tomb=new Masonry();
                tomb.Block(U*.32f,new(2.84f,.74f,5.89f),Flint,.89f);
                tomb.Block(U*.77f,new(2.72f,.28f,5.67f),Pearl,.93f);
                tomb.Block(U*.962f,new(2.8f,.17f,5.71f),Gold);
                tomb.Block(U*1.21f-F*.16f,new(1.68f,.49f,3.67f),Grey,.64f,8);
                tomb.Block(U*1.31f+F*1.81f,new(.935f,.88f,1.12f),Bone,.67f,8);
                foreach(int t in Sides)
                {
                    tomb.Rib(new(.61f*t,1.38f,.83f),new(.24f*t,1.58f,.15f),.141f,.101f,Bone);
                    tomb.Block(new(1.32f*t,.521f,0),new(.11f,.29f,4.09f),Iron);
                }
                Place(tomb,"Recumbent saint",P(side*18,-10,s),3,side*90);
            }
            // The sealed reliquary is part of the crypt and can be reached
            // from both descents, or from the broken gallery floor.
            var cell=new Masonry();
            foreach(int side in Sides)
            {
                cell.Block(new(side*4.5f,4.41f,0),new(.89f,9.16f,9.63f),Grey);
                Pier(cell,new(3.48f*side,0,-3.88f),6.35f,.738f,Bone);
            }
            cell.Block(new(0,4.41f,4.27f),new(9,9.18f,.86f),Ash);
            cell.Block(new(0,7.55f,-3.95f),new(8.36f,3.29f,.81f),Grey);
            Lancet(cell,new(0,3.47f,-4.41f),2.83f,3.52f,.49f,.79f,Bone);
            Place(cell,"The first burial",P(0,-10,50),5);
            Screen(SecretDoors[0],P(0,-10,54),6.12f,6.07f,0,3,Fabric.Stone,true);
            foreach(int side in Sides)
            {
                var corridor=new Masonry();
                for(int j=0;j<5;j++)
                {
                    var q=new Vector3(0,0,-4.1f+j*2.05f);
                    for(int k=0;k<2;k++)
                        corridor.Block(q+R*(k*2-1)*.13f+U*(3.76f+k*.36f),new(.44f,7.7f,2.18f),k==0?Ash:Grey);
                }
                int s=side<0?62:98;
                foreach(int d in Sides)
                    Place(corridor,"Underpass abutment",P(side*26,-8.9f,s+d*10),5);
            }
        }

        void Screen(string name,Vector3 where,float span,float h,float angle,int strength,Fabric material,bool glasswork=false)
        {
            var m=new Masonry();
            var glow=new LanternGlass();
            m.Block(U*(h*.49f),new(span,h*1.015f,.26f),glasswork?Jade:Oak);
            for(int i=0;i<=12;i++)
            {
                float x=(i/12f-.5f)*span;
                m.Block(new(x,h*.5f,0),new(i==6?.184f:.071f,h,.386f),Iron);
            }
            foreach(int side in Sides)
            {
                var face=F*side*.233f;
                foreach(float y in new[]{.074f,.88f,.97f})
                    m.Block(face+U*(h*y),new(span,.176f,.163f),Gold);
                foreach(int k in Sides)
                    Beam(m,face+new Vector3(span*.45f*k,.11f*h,0),face+U*h*.72f,.17f,.126f,Iron);
                float r=Min(span,h)*.284f;
                var centre=face*1.41f+U*h*.48f;
                Rose(m,centre,r,8,false);
                glow.Add(centre+F*(.19f*side),1.76f,glasswork?Opal*.33f:Fire*.16f,LanternGlass.Kind.Halo);
            }
            Place(m,name,where,strength,angle,null,material,glow);
        }
    }
}
