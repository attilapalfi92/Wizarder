using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Sample the actual road cut and patrols around the high roadside
    // sites. The optional grid uses the 2 m pitch and decimetre heights.
    IEnumerator RidgeSurvey()
    {
        yield return null;
        var hunt=props.hunt;
        hunt.SetCampaign(true,36);
        bool ok=true;
        bool grid=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-heightGrid")>=0;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        var s=FarSouth.Roads;
        foreach(var (id,a,b,c) in new[]{
            ("Train",s[19][2],s[19][3],s[19][4]),
            ("Shrine",s[22][6],Vector3.Lerp(s[22][6],s[22][7],.5f),s[22][7]),
            ("Saddle",s[6][1],s[6][2],s[6][3])})
        {
            int x0=RoundToInt(b.x),z0=RoundToInt(b.z);
            Marches.GroundView(b);
            bool Near(Vector3 p)=>Abs(p.x-x0)<=80 && Abs(p.z-z0)<=80;
            for(int i=0;i<hunt.Count;i++)
            {
                var m=hunt.At(i);
                if(Near(m.home))Debug.Log($"Ridge {id} mob {i} {m.Title} {m.Level} {m.home:F1}");
            }
            foreach(var item in props.buildings.Originals)
            {
                var p=item.obj.transform.position;
                if(grid && Near(p))Debug.Log($"Ridge {id} existing {item.obj.name} {p:F1}");
            }
            if(grid)for(int z=z0-54;z<=z0+54;z+=2)
            {
                var row=new System.Text.StringBuilder($"Ridge {id} {z} {x0-54}");
                for(int x=x0-54;x<=x0+54;x+=2)row.Append(" ").Append(RoundToInt(10*Marches.Height(x,z)));
                Debug.Log(row.ToString());
            }
            Vector3 Eye(Vector3 p,float lift=1.81f)=>new(p.x,Marches.Height(p.x,p.z)+lift,p.z);
            void Look(string name,Vector3 from,Vector3 to)
            {
                Marches.GroundView(from);
                transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
                Capture("Ridge"+id+name,tick:false);
            }
            var approach=Eye(Vector3.MoveTowards(b,a,35));
            var exit=Eye(Vector3.MoveTowards(b,c,35));
            var axis=exit-approach;axis.y=0;
            var side=Vector3.Cross(axis.normalized,Vector3.up);
            Look("Before",approach,Eye(b,5));
            Look("After",exit,Eye(b,5));
            Look("Left",Eye(b),Eye(b)+side*23);
            Look("Right",Eye(b),Eye(b)-side*23);
            Look("Over",Eye(b,84)+Vector3.back*22,b);
            var path=new[]{approach-Vector3.up*1.81f,Eye(b,0),exit-Vector3.up*1.81f};
            bool at=WalkRoute(id,path) && WalkRoute(id,path,true);
            ok&=at;
            Debug.Log($"Ridge {id} road {at}");
            yield return null;
        }
        Debug.Log("Ridge check passed="+ok);
        Application.Quit(ok?0:1);
    }
}
