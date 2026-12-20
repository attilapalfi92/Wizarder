using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt;

internal sealed partial class Hunt
{
    internal static readonly string[] PatrolNames={
        "Caravan hound","Cistern scarab","Hartwood courser","Abbey penitent"
    };
    internal static readonly Species[] PatrolSpecies={
        Species.Jackal,Species.Scourge,Species.Hart,Species.Mourner
    };

    // Build the first patrol outfit once. The prototype and each placed
    // copy have independent damage state but share the mesh and material.
    internal static Renderer PatrolRegalia(Mob m,int id,Renderer sample=null)
    {
        if((uint)id>=PatrolSpecies.Length || PatrolSpecies[id]!=m.species)return null;
        Transform socket=m.root.Find("Body");
        Renderer worn;
        if(sample)
        {
            worn=Object.Instantiate(sample,socket,false);
            worn.enabled=true;
            worn.SetPropertyBlock(null);
        }
        else
        {
            var mesh=new Shape();
            Vestment.Equip(mesh,id);
            if(mesh.VertexCount==0)return null;
            mesh.ShadeFolds();
            var surface=socket.GetComponent<Renderer>().sharedMaterial;
            worn=mesh.Mount(socket,Vector3.zero,surface,"Regalia").GetComponent<Renderer>();
        }
        worn.gameObject.layer=m.root.gameObject.layer;
        return worn;
    }

    static partial class Vestment
    {
        static readonly Color Leather=new(.173f,.069f,.023f,.511f),
            Hasp=new(.518f,.282f,.081f,.79f),Hemlock=new(.056f,.167f,.109f,.23f),
            Moss=new(.224f,.296f,.103f,.26f),Twill=new(.667f,.555f,.357f,.21f);

        internal static void Equip(Shape m,int id)
        {
            switch(id)
            {
                case 0:Hound(m);break;
                case 1:Scarab(m);break;
                case 2:Courser(m);break;
                case 3:Penitent(m);break;
            }
        }

        // Embroidered cloth moves from the free edge while the collar and
        // girth stay in contact with the animal. Keep one surface per half.
        static void Cloth(Shape m,System.Func<float,float,Vector3> panel,Color dye,Color trim,
            float sway,float folds,int width=40,int rows=28)
        {
            Color Weave(float u,float t)
            {
                float edge=Min(Min(u,1-u),Min(t,1-t));
                float hem=Abs(Abs(Repeat(u*folds+.5f,1)-.5f)-Abs(t-.826f)*4);
                var c=edge<.042f || hem<.066f && t>.72f?trim:dye;
                return Loose(Tone(c,.852f+.216f*Cos(u*folds*Tau)+.047f*Sin(18*t+13*u)),sway*t*t);
            }
            m.Surface(width,rows,false,panel,dye,attributes:Weave);
        }
        static void Tassels(Shape m,System.Func<float,float,Vector3> panel,int n,float sway,Color c)
        {
            for(int k=0;k<n;k++)
            {
                var p=panel((k+.5f)/n,1);
                var end=p-U*(.043f+.087f*Noise(19*k))-F*.046f;
                m.Curve(p,Vector3.Lerp(p,end,.61f)-F*.03f,end,.011f,.001f,Loose(c,sway),6,4);
            }
        }
    }
}
