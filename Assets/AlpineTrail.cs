using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Westreach;

internal static partial class FarSouth
{
    sealed partial class Highlands
    {
        // Read the local fall line from either shoulder. A comb of stone
        // or ice emerges on the uphill side, breaks into an apron of
        // smaller stones and leaves a window onto the valley opposite.
        // Keep the summit sightline, junctions and safe landings open.
        void AlpineTrail(List<Stand> fir)
        {
            var weather=new Sequence(82241);
            int trees=0,ribs=0,talus=0,ice=0;
            bool StoneAt(Stone kind,Vector3 at,float size,float yaw)
            {
                var shape=outcrops[(int)kind,weather.Pick(outcrops.GetLength(1))];
                if(!Seat(kind,shape,at.x,at.z,size,yaw))return false;
                if(kind==Stone.Serac)ice++;
                else if(size>1.65f)ribs++;
                else talus++;
                return true;
            }
            void FirAt(Vector3 at,float size)
            {
                var x=at.x;var z=at.z;
                if(Marches.Height(x,z)>150 || Grade(x,z)>.67f ||
                    Reserve(x,z,3.2f*size) || !Claim(x,z,1.71f*size))return;
                fir[weather.Pick(fir.Count)].Plant(props,parent,x,z,size,weather.Range(0,360));
                trees++;
            }
            float Ground(Vector3 p)=>Marches.Height(p.x,p.z);
            void Shelf(Vector3 point,Vector3 along,bool spine)
            {
                float level=Ground(point);
                if(level<92 || point.z> -1547)return;
                var up=Vector3.Cross(Vector3.up,along);
                float rise=Ground(point+up*16)-Ground(point-up*16);
                if(rise<0)up=-up;
                bool stand=level<144 && weather.Unit<Blend(155,104,level);
                if(stand)
                {
                    // Uneven ages and spacing, with dwarfed trees just
                    // below the line of permanent ice.
                    var foot=point-up*weather.Range(11,23);
                    int count=weather.Pick(8)+4;
                    for(int j=0;j<count;j++)
                    {
                        float a=j*2.39996f;
                        float r=Sqrt(j)*weather.Range(2.25f,4.42f);
                        var p=foot+along*(r*Sin(a)*1.38f)+up*(r*Cos(a));
                        float scale=weather.Range(.52f,1.31f)*Lerp(1,.63f,Blend(108,149,level));
                        FirAt(p,scale);
                    }
                }
                float head=weather.Range(14,29);
                var crest=point+up*head;
                float yaw=Atan2(up.x,up.z)*Rad2Deg+weather.Range(-13,13);
                bool frozen=level>138 && point.x<275 && weather.Unit<(spine?.46f:.33f);
                var kind=frozen?Stone.Serac:Stone.Granite;
                float size=weather.Range(2.1f,spine?6.42f:5.3f);
                int teeth=weather.Pick(3)+2;
                float dip=weather.Range(-.65f,.65f);
                for(int j=0;j<teeth;j++)
                {
                    float step=(j-(teeth-1)*.5f)*size*1.57f;
                    var p=crest+step*(along+up*dip);
                    if(!StoneAt(kind,p,size*weather.Range(.63f,1.08f),yaw+weather.Range(-21,21)))
                        StoneAt(kind,p-up*(head*.26f),size*.49f,yaw);
                }
                // Exposed scree is concentrated on the inside of a bend.
                // Each piece uses the standard rock hit volumes, fragments
                // and spell strength, including the smallest detritus.
                int scatter=weather.Pick(4)+(spine?6:3);
                for(int j=0;j<scatter;j++)
                {
                    float offset=weather.Range(-1,1);
                    var p=point+along*offset*16+up*weather.Range(8.25f,14.8f);
                    float scale=Lerp(.43f,1.73f,(1-Abs(offset))*.52f+weather.Unit*.48f);
                    StoneAt(Stone.Granite,p,scale,yaw+weather.Range(-39,39));
                }
            }
            for(int path=16;path<Roads.Length;path++)
            {
                bool spine=path==22;
                var run=Roads[path];
                for(int j=0;j+1<run.Length;j++)
                {
                    var delta=run[j+1]-run[j];
                    delta.y=0;
                    float length=delta.magnitude;
                    var tangent=delta/length;
                    float pitch=spine?42:76;
                    if(run[j].z> -1470 && run[j+1].z> -1470)continue;
                    int n=Max(1,RoundToInt(length/pitch));
                    for(int k=0;k<n;k++)
                    {
                        float fraction=(k+weather.Range(.19f,.77f))/n;
                        Shelf(run[j]+delta*fraction,tangent,spine);
                    }
                }
            }
            Debug.Log($"Upper passes with {trees} firs, {ribs} granite ribs, {ice} seracs and {talus} loose rock groups");
        }
    }
}
