using UnityEngine;
using static UnityEngine.Mathf;
using Sequence=Westreach.Sequence;

internal static partial class FarSouth
{
    sealed partial class Highlands
    {
        // Reuse the actual broken granite and glacial erratics of the
        // lake. Dress the cut banks after the surrounding wood is grown
        // so local changes do not move the trees in any other valley.
        internal void KiteBluffs()
        {
            var dice=new Sequence(46517);
            var fires=System.Array.ConvertAll(KiteStair.Turns,KiteStair.Shoulder);
            var shelves=new Vector3[]{
                new(-194,2.33f,-1198),new(-184,.92f,-1188),new(-187,1.47f,-1194),
                new(-164,1.26f,-1190),new(-158,2.1f,-1197),new(-150,1.44f,-1197),
                new(-217,2.76f,-1198),new(-210,1.68f,-1185),new(-199,2.8f,-1165),
                new(-173,1.94f,-1168),new(-145,1.64f,-1181),new(-215,2.612f,-1233),
                new(-188,1.742f,-1220),new(-165,2.21f,-1220),new(-127,1.18f,-1219)
            };
            int placed=0;
            foreach(var shelf in shelves)
            for(int i=0;i<5;i++)
            {
                float size=shelf.y*(i==0?1:dice.Range(.27f,.712f));
                var delta=i==0?Vector3.zero:Westreach.Radial(2.417f*i)*
                    (dice.Range(1.16f,2.383f)*shelf.y);
                float x=shelf.x+delta.x,z=shelf.z+delta.z;
                var kind=i==0 && size>1.3f?Stone.Granite:Stone.Boulder;
                var mesh=outcrops[(int)kind,dice.Pick(outcrops.GetLength(1))];
                float yaw=dice.Range(-173,173);
                float r=size*(kind==Stone.Granite?1.956f:1.461f);
                if(Marches.RoadDistance(x,z)<r+4.48f || z< -1203+r && z> -1213-r && x> -204-r && x< -137+r ||
                    Abs(x+175)<5.14f+r && Abs(z+1193)<5.46f+r ||
                    Abs(x+146)<6.74f+r && Abs(z+1218)<13+r ||
                    Abs(x+194)<3.57f+r && Abs(z+1189)<3.57f+r)continue;
                bool lamp=false;
                foreach(var p in fires)
                    if(Abs(p.x-x)<r+1.15f && Abs(p.z-z)<r+1.15f){lamp=true;break;}
                if(lamp)continue;
                float h=Marches.Height(x,z);
                // A rock should sit in the bank even at the downhill toe.
                float grade=Grade(x,z);
                if(grade>1.41f)continue;
                var fall=Vector3.zero;
                float worst=0;
                for(int j=0;j<8;j++)
                {
                    var d=Westreach.Radial(j*PI/4);
                    float step=(h-Marches.Height(x+d.x*size,z+d.z*size))/size;
                    worst=Max(worst,Abs(step));
                    fall+=d*(step*.25f);
                }
                if(worst>1.316f || !Claim(x,z,r*.76f))continue;
                var lean=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(
                    Vector3.up,(fall+Vector3.up).normalized),.45f);
                SetRock(kind,mesh,x,z,size,lean*Quaternion.Euler(0,yaw,0));
                placed++;
            }
            Debug.Log($"Kite Stair {placed} granite outcrops");
        }
    }
}
