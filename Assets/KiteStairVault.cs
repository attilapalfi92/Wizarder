using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal static partial class KiteStair
{
    sealed partial class Perch
    {
        partial void Vault()
        {
            var at=Cell(0,0,0);
            var m=new Masonry();
            var lamps=new LanternGlass();
            VaultFinish(m);
            // A dry chamber sunk between the two shelf walls. The
            // raised feather on the shutter echoes the crest overhead.
            m.Block(new(0,2.41f,-6.154f),new(8.264f,5.693f,.867f),Stone);
            m.Block(new(0,5.269f,-2.89f),new(8.774f,.632f,7.847f),Slate,.94f);
            m.Block(new(0,5.654f,-2.89f),new(8.314f,.21f,7.468f),Chalk,.992f);
            m.Block(Y*4.714f,new(8.738f,.951f,1.75f),Chalk,.954f);
            m.Block(Y*4.194f,new(5.795f,.346f,1.614f),Bronze);
            var shutter=new Masonry();
            foreach(int s in Both)
            {
                var support=X*(s*3.679f)-Z*2.736f;
                m.Block(support+Y*2.3f,new(.874f,5.53f,6.728f),Stone);
                var pilaster=X*(s*2.956f);
                m.Block(pilaster+Y*1.938f,new(2.11f,4.654f,1.512f),Slate);
                Round(m,pilaster+Y*2.135f+Z*.887f,1.257f,5.342f,Chalk,.807f);
                foreach(float h in new[]{.635f,3.82f,4.16f})
                    Round(m,pilaster+Y*h+Z*.887f,1.34f,.154f,Bronze);
                Round(m,pilaster+Z*.887f+Y*4.324f,1.51f,.386f,Slate,1.15f);
                var side=X*(s*1.848f);
                m.Block(side+Y*1.92f+Z*.263f,new(.268f,4.291f,.66f),Brass);
                var sconce=pilaster+Z*1.733f+Y*2.687f;
                Bar(m,sconce-Z*.711f-Y*.739f,sconce-Y*.387f,.212f,.286f,Bronze);
                Lantern(m,sconce,Cold);
                lamps.Add(sconce+Z*.279f,1.71f,new(.443f,1.33f,2.072f),LanternGlass.Kind.Halo);
                var inner=X*(s*2.227f)-Z*5.192f+Y*2.233f;
                Bar(m,inner-Z*.685f+Y*.913f,inner+Y*.501f,.113f,.149f,Bronze);
                Lantern(m,inner,Sun,.832f);
                lamps.Add(inner+Z*.25f,1.872f,new(1.516f,.555f,.126f),LanternGlass.Kind.Halo);
                for(int k=0;k<3;k++)
                {
                    var basePoint=X*(s*(.454f+.496f*k))+Y*4.898f+Z*1.019f;
                    Feather(m,basePoint,basePoint+Y*(2.641f-.284f*k)+X*(s*(1.393f+k*.581f)),.842f,Z,
                        k==1?Patina:Bronze,Brass);
                }
                var hinge=X*(s*1.476f);
                shutter.Block(hinge+Y*1.912f+Z*.175f,new(.129f,3.914f,.122f),Copper);
                for(int j=0;j<5;j++)
                {
                    var p=new Vector3(s*(.056f+.137f*j),.376f+j*.579f,.24f);
                    Feather(shutter,p,p+new Vector3(s*(1.281f-.134f*j),1.15f,.054f),.576f,Z,
                        j%2==0?Copper:Patina,Gold);
                }
            }
            m.Block(Y*5.043f+Z*.829f,new(3.381f,.356f,.522f),Bronze,.867f);
            Bar(m,Y*5.522f+Z*.499f,Y*5.522f+Z*1.132f,1.277f,1.277f,Patina,.967f,16,Y);
            Halo(m,Y*5.522f+Z*1.137f,.598f,.132f,Gold);
            Halo(m,Y*5.522f+Z*1.137f,.435f,.066f,Cold);
            for(int j=0;j<6;j++)
                shutter.Block(new((j-2.5f)*.583f,1.961f,0),new(.584f,4.099f,.299f),
                    j%2==0?Blue:Coal);
            shutter.Block(Y*1.975f+Z*.213f,new(.114f,3.89f,.212f),Brass);
            Bar(shutter,Y*1.794f+Z*.113f,Y*1.794f+Z*.382f,.797f,.797f,Enamel,.929f,12,Y);
            Halo(shutter,Y*1.794f+Z*.39f,.36f,.088f,Gold);
            Halo(shutter,Y*1.794f+Z*.39f,.262f,.056f,Cold);
            var lintel=Set(m,Door,at,6,lamps:lamps);
            Set(shutter,Seal,at,2,lintel,Fabric.Iron);
        }
    }
}
