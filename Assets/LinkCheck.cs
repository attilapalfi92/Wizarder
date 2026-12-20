using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Walk unbroken legs from the old hearths onto the new roads. Keep each
// instrument physically present even outside its normal draw range.
public sealed partial class Courtyard
{
    IEnumerator LinkCheck()
    {
        yield return null;
        StartJourney(TestSlot("links"),false);
        bool ok=true;
        int legs=0;
        void Check(bool result,string detail)
        {
            Debug.Log($"Link {result} {detail}");
            ok&=result;
        }
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        var o=Marches.Trails;
        var w=Westreach.Trails;
        var p=Marches.Passes;
        var s=System.Array.ConvertAll(FarSouth.Roads,
            row=>System.Array.ConvertAll(row,q=>new Vector2(q.x,q.z)));
        var fires=Marches.Hearths;
        var lens=Hearthfires.At(Hearthfires.LensStop);
        hearths.Tick(lens,game);
        for(int i=0;i<Hearthfires.LensStop;i++)
            hearths.Stand(i).obj.transform.parent.gameObject.SetActive(true);
        Physics.SyncTransforms();
        var dial=hearths.Dial(Hearthfires.LensStop);
        var seat=hearths.Stand(Hearthfires.LensStop);
        Check(seat.obj.activeInHierarchy && seat.collider.enabled &&
            dial.obj.activeInHierarchy && dial.collider.enabled,"Last Lens mounted");
        var path=new List<Vector3>();
        void To(Vector2 q)
        {
            Vector3 point=OnPath(q);
            if(path.Count==0 || (path[^1]-point).sqrMagnitude>.0004f)path.Add(point);
        }
        void Span(Vector2[] road,int start=0,int end=-1)
        {
            if(end<0)end=road.Length-1;
            for(int i=start;;i+=start<end?1:-1)
            {
                To(road[i]);
                if(i==end)break;
            }
        }
        void Walk(int from,int to,string via="")
        {
            To(fires[to]);
            string route=Marches.HearthName(from)+" to "+Marches.HearthName(to)+via;
            Vector3[] points=path.ToArray();
            float was=routeMetres;
            bool there=WalkRoute(route,points);
            bool back=WalkRoute(route,points,true);
            Check(there && back,$"{route}, {routeMetres-was:F0} m both ways");
            path.Clear();
            legs++;
        }
        To(fires[0]);Span(o[1],22,0);Span(o[3],0,3);Walk(0,2);
        To(fires[1]);Span(o[1],42,22);Walk(1,0);
        To(fires[1]);Span(o[1],42);Span(o[4],0,3);Walk(1,3);
        To(fires[2]);Span(o[3],3,7);Span(p[0]);Span(w[0],0,5);Walk(2,10);
        To(fires[3]);Span(o[4],3,7);Span(o[6],0,5);Walk(3,7);
        To(fires[4]);Span(o[2],26,0);Span(o[3],12,9);Span(o[5],0,5);Walk(4,6);
        To(fires[5]);To(o[0][^1]);Span(o[7],7,0);Walk(5,6);
        To(fires[6]);Span(o[5],5,8);Span(p[1]);Span(w[1],7,5);Span(w[3]);Walk(6,12," via quarry");
        To(fires[6]);Span(o[5],5,9);Span(o[13]);Span(p[2]);Span(w[4]);Span(w[3],2);
        Walk(6,12," via west signal");
        To(fires[7]);Span(o[6],5,11);Walk(7,8);
        To(fires[8]);Span(o[6],11);Walk(8,9);
        To(fires[6]);Span(o[5],5);Walk(6,9," via the signal junction");
        To(fires[5]);To(o[0][^1]);Span(o[7],7,9);Span(o[9]);Span(o[6],15);
        Walk(5,9," via the central climb");
        To(fires[9]);Span(o[11],0,2);Span(p[6]);Span(s[0],0,4);Walk(9,20," via west saddle");
        To(fires[9]);Span(p[7]);Span(s[1],0,4);Span(s[5]);Walk(9,21);
        To(fires[9]);Span(o[11]);Span(p[8]);Span(s[^1]);Span(s[1],5);Walk(9,20," via the Last Lens");
        To(fires[12]);Span(w[6],0,11);Span(w[13]);Span(w[14],1,0);Span(w[11],2,0);
        Span(w[6],13);Span(w[9],0,1);Walk(12,14," via Gorge Bridge");
        To(fires[24]);Span(s[22],0,6);To(HighPass.TrailHead);Walk(24,HighPass.Camp);
        To(fires[HighPass.Camp]);To(HighPass.TrailHead);Span(s[22],7);Walk(HighPass.Camp,27);
        for(int i=0;i<approaches.Length;i++)
        {
            var row=approaches[i];
            var site=plans[row.building];
            var course=RoadTo(i);
            var track=course.path;
            var end=new Vector2(track[^1].x,track[^1].z);
            float start=routeMetres;
            Pin(site.Entrance);
            int guided=0,last=course.metres;
            bool follows=true;
            float worst=0;
            for(int k=1;k<track.Length;k++)
            {
                var a=track[k-1];var b=track[k];
                var forward=new Vector2(b.x-a.x,b.z-a.z);
                int n=Mathf.Max(1,Mathf.CeilToInt(forward.magnitude*.5f));
                for(int j=0;j<n;j++)
                {
                    var sample=Vector3.Lerp(a,b,j/(float)n);
                    sample.y=Marches.Height(sample.x,sample.z);
                    if(Vector3.Distance(sample,track[^1])<7)continue;
                    if(!GuideToGate(sample,out var lead,out int rest,out var name))
                    { follows=false;continue; }
                    guided++;
                    if((lead-sample).sqrMagnitude<1 || rest>last+1 || name!=site.title)follows=false;
                    if((b-sample).sqrMagnitude>11*11)
                        worst=Mathf.Max(worst,Vector2.Angle(forward,new(lead.x-sample.x,lead.z-sample.z)));
                    last=rest;
                }
            }
            Check(follows && guided>20 && last<=10 && worst<1 &&
                !GuideToGate(track[0]+Vector3.up*30,out _,out _,out _) &&
                !GuideToGate(track[^1],out _,out _,out _),
                $"{site.title} compass follows {guided} samples, worst heading {worst:F2} degrees, last {last} m");
            Track(0);
            Check(!GuideToGate(track[0],out _,out _,out _),"clearing pin restores free bearing");
            bool there=WalkRoute(site.title,track);
            bool back=WalkRoute(site.title,track,true);
            float length=.5f*(routeMetres-start);
            Check(there && back && (end-site.Entrance).sqrMagnitude<.25f &&
                Mathf.Abs(length-course.metres)<Mathf.Max(4,length*.04f),
                $"walk from {Hearthfires.Name(row.camp)} to {site.title} and return. Chart {course.metres} m, walked {length:F1} m one way");
            legs++;
        }
        Check(!dial.Broken && !seat.Broken && dial.obj.activeInHierarchy && seat.obj.activeInHierarchy,
            "crossing leaves the instrument standing");
        float gap=0;
        for(int i=1;i<p[8].Length;i++)
        for(int j=0;j<=26;j++)
        {
            Vector2 q=Vector2.Lerp(p[8][i-1],p[8][i],j/26f);
            gap=Mathf.Max(gap,Marches.RoadDistance(q.x,q.y));
        }
        Check(gap<.8f,$"painted trail matches the chart around the Last Lens, error {gap:F2} m");

        void Photo(string title,Vector2 from,Vector2 toward)
        {
            var eye=OnPath(from)+Vector3.up*2.1f;
            var target=OnPath(toward)+Vector3.up*1.8f;
            var turn=Quaternion.LookRotation(target-eye);
            var spot=from+(from-toward).normalized*2.7f;
            Travel(spot.x,spot.y,turn.eulerAngles.y);
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,turn);
            hearths.Tick(eye,game);
            Capture("Link"+title,tick:false);
        }
        Photo("Quarry",new(-217,-387),o[5][8]);
        Photo("Signal",new(-201,-422),o[13][0]);
        Photo("West",new(-49,-603),p[6][1]);
        Photo("Gorge",new(-803,-858),w[13][0]);
        Photo("Glass",new(198,-1125),s[7][0]);
        Photo("Lens",new(-12,-637),new(-12,-653));
        Photo("Crossing",new(-16.7f,-652),new(-12,-667));
        Photo("Summit",new(-12,-666),new(-12,-692));
        Photo("Snow",new(-12,-688),new(-11,-716));
        Photo("Buttress",new(-719,-557),new(-734,-538));
        Photo("Aqueduct",new(-748,-543),new(-728,-531));
        int seats=0;
        float burial=float.PositiveInfinity,fall=0;
        foreach(var part in props.buildings.Originals)
        {
            if(part.obj.name!="High watercourse pier" || part.obj.transform.position.z>=0)continue;
            var points=part.original.vertices;
            var t=part.obj.transform;
            for(int side=-1;side<=1;side+=2)
            {
                var toe=t.TransformPoint(new Vector3(0,0,side*3));
                fall=Mathf.Max(fall,t.position.y-Marches.Height(toe.x,toe.z));
                float low=float.PositiveInfinity;
                foreach(var q in points)if(q.z*side>2.5f)low=Mathf.Min(low,q.y);
                if(float.IsPositiveInfinity(low))continue;
                foreach(var q in points)
                {
                    if(q.z*side<1.8f || Mathf.Abs(q.y-low)>.001f)continue;
                    var at=t.TransformPoint(q);
                    burial=Mathf.Min(burial,Marches.Height(at.x,at.z)-at.y);
                }
                seats++;
            }
        }
        Check(seats==12 && !float.IsInfinity(burial) && burial>.25f,
            $"{seats} aqueduct toes, shallowest edge {burial:F2} m below grade, maximum fall {fall:F2} m");
        var stones=new List<Structures.Section>();
        foreach(var part in props.buildings.Originals)
            if(part.obj.name==Marches.Meridian && part.obj.transform.position.z<0)stones.Add(part);
        Check(stones.Count==4 && stones.TrueForAll(stone=>{
            var q=stone.obj.transform.position;
            return stone.collider.enabled && stone.obj.activeInHierarchy &&
                Marches.RoadDistance(q.x,q.z)>4 && Mathf.Abs(Marches.Height(q.x,q.z)-q.y)<.01f;
        }),$"{stones.Count} meridian stones clear of both approaches");
        if(stones.Count>0)
        {
            var stone=stones[0];
            var t=stone.obj.transform;
            var source=t.position+t.forward*1.93f+Vector3.up*.93f;
            var lamp=t.Find("Lamplight");
            var ray=new Ray(source,-t.forward);
            Physics.SyncTransforms();
            bool Strike(SpellLoad load)=>stone.collider.Raycast(ray,out var hit,3) &&
                props.Focus(stone.collider,hit.point,ray.direction,load);
            Check(Strike(new(Grimoire.Spring,SpellDamage.Spring)) && !stone.Broken && stone.wear>0 &&
                lamp && lamp.gameObject.activeInHierarchy,"first Springbolt chips the stone");
            Check(Strike(new(Grimoire.Meteor,SpellDamage.Meteor,3)) && stone.Broken &&
                lamp && !lamp.gameObject.activeInHierarchy,"Meteor takes down the stone and light");
            ResetCourt();
            Check(!stone.Broken && stone.collider.sharedMesh==stone.original &&
                lamp && lamp.gameObject.activeInHierarchy,"stone restored with light");
        }
        Debug.Log($"Link check passed={ok}, {legs} legs, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}
