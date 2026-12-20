using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

// Exercise each approach in isolation, with the actual player capsule.
// Only the initial placement teleports. Every turn and slope is walked.
public sealed partial class Courtyard
{
    float routeMetres;
    static Vector3 OnPath(Vector2 p)=>new(p.x,Marches.Height(p.x,p.y),p.y);
    internal bool WalkRoute(string name,Vector3[] path,bool reverse=false,float tolerance=.48f)
    {
        Vector3 Point(int i)=>path[reverse?path.Length-i-1:i];
        walker.enabled=false;
        walker.transform.position=Point(0)+Vector3.up*.22f;
        walker.enabled=true;
        Physics.SyncTransforms();
        walker.Move(Vector3.down*.52f);
        bool Fail(int index,string reason)
        {
            var p=walker.transform.position;
            string around="";
            foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.38f,p+Vector3.up*1.44f,.79f))
                if(c!=walker && c.name is not ("Downland" or "Mountain ways"))around+=" "+c.name+" at "+c.bounds.center;
            Debug.LogError($"Route {name} {(reverse?"return":"out")} {index} {reason} at {p:F2} ground {Marches.Height(p.x,p.z):F2} to {Point(index):F2}, nearby{around}");
            return false;
        }
        if(Abs(Point(0).y-walker.transform.position.y)>tolerance)return Fail(0,"start");
        for(int i=1;i<path.Length;i++)
        {
            Vector3 next=Point(i);
            int cap=CeilToInt(Vector3.Distance(next,Point(i-1))*12)+23,stalls=0;
            for(int j=0;j<cap;j++)
            {
                var here=walker.transform.position;
                var to=next-here;to.y=0;
                if(to.sqrMagnitude<.072f*.072f)break;
                walker.Move(Vector3.ClampMagnitude(to,.16f)+Vector3.down*.164f);
                var step=walker.transform.position-here;
                routeMetres+=step.magnitude;
                stalls=Vector3.Dot(step,to.normalized)<.011f?stalls+1:0;
                if(stalls>8 || j==cap-1)return Fail(i,"blocked");
            }
            if(Abs(next.y-walker.transform.position.y)>tolerance)return Fail(i,"wrong landing");
        }
        return true;
    }

    IEnumerator FrontierCheck(int sector)
    {
        yield return null;
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        int count=0;
        bool ok=true;
        string label=new[]{"West","East","South"}[sector];
        void Walk(Vector2[] path,string title)
        {
            var points=System.Array.ConvertAll(path,OnPath);
            ok&=WalkRoute(label+title,points);
            ok&=WalkRoute(label+title,points,true);
            count++;
        }
        for(int i=sector*3;i<Min(sector*3+3,Marches.Passes.Length);i++)Walk(Marches.Passes[i]," pass "+i);
        if(sector==2)
        {
            // Check the road edge too. The centre line alone can pass
            // through a cutting so deep that a dodge steps into a cliff.
            int samples=0,cliffs=0,steep=0;
            float steepest=0;
            Vector2 edge=default;
            foreach(var line in FarSouth.Roads)
            for(int i=1;i<line.Length;i++)
            {
                var a=line[i-1];
                var delta=line[i]-a;
                var side=Vector3.Cross(delta,Vector3.up).normalized;
                int steps=CeilToInt(delta.magnitude/1.7f);
                for(int j=0;j<steps;j++)
                for(int k=-1;k<=1;k+=2)
                {
                    var at=a+delta*(j/(float)steps);
                    float Rise(float d)=>Marches.Height(at.x+side.x*k*d,at.z+side.z*k*d);
                    float step=Abs(Rise(4)-Rise(1.6f));
                    if(step>steepest){steepest=step;edge=new(at.x,at.z);}
                    if(step>1.3f && ++steep<=5)Debug.Log($"Crossfall {step:F2} m near {at} toward {side*k}");
                    if(Abs(Rise(12)-Rise(4))>5.6f)cliffs++;
                    samples++;
                }
            }
            Debug.Log($"South shoulder samples {samples}, steep banks {cliffs}, steep crossfalls {steep}, worst dodge rise {steepest:F2} m at {edge}");
            int leg=0;
            foreach(var road in FarSouth.Roads)Walk(System.Array.ConvertAll(road,p=>new Vector2(p.x,p.z))," road "+leg++);
            Walk(BlueFault.Low," glacier vault");
            Walk(BlueFault.High," glacier shelf");
            var lake=new[]{OnPath(new(-139,-992)),OnPath(new(-120,-1005)),OnPath(Glassmere.Pier),
                OnPath(Glassmere.PierEnd),OnPath(new(-33,-1041)),OnPath(Glassmere.Island)};
            lake[2].y=lake[3].y=34.132f;
            lake[5].y=38.267f;
            ok&=WalkRoute("Bell isle",lake);ok&=WalkRoute("Bell isle",lake,true);count++;
            for(int i=0;i<FarSouth.Landmarks.Length;i++)
                Walk(new[]{FarSouth.Approaches[i],FarSouth.Landmarks[i]}," spur "+i);
            for(int i=0;i<FarSouth.Circuits.Length;i++)Walk(FarSouth.Circuits[i]," landmark loop "+i);
            for(int i=0;i<FarSouth.Secrets.Length;i++)
                ok&=Breach(FarSouth.SecretDoors[i],FarSouth.SecretApproaches[i],FarSouth.Secrets[i]);
        }
        else
        {
            int leg=0;
            foreach(var trail in sector==0?Westreach.Trails:Eastreach.Trails)Walk(trail," road "+leg++);
            Walk(sector==0?new[]{Westreach.BridgeFrom,Westreach.BridgeTo}:
                new[]{Eastreach.BridgeFrom,Eastreach.BridgeTo}," bridge");
        }
        Debug.Log($"{label} walked {routeMetres:F0} m over {count} two-way routes");
        void View(string name,Vector3 eye,Vector3 target,float setback=0)
        {
            var stand=eye+Vector3.ProjectOnPlane(eye-target,Vector3.up).normalized*setback;
            Travel(stand.x,stand.z,Quaternion.LookRotation(target-eye).eulerAngles.y);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            Capture(label+name,tick:false);
        }
        if(sector!=2)
        {
            bool west=sector==0;
            var sites=west?Westreach.Landmarks:Eastreach.Landmarks;
            for(int i=0;i<sites.Length;i++)
            {
                var at=OnPath(sites[i]);
                var offset=(sector,i) switch{
                    (0,0)=>new Vector3(24,5,-10),
                    (0,1)=>new Vector3(13,25,60),
                    (0,2)=>new Vector3(23,6,8),
                    (0,3)=>new Vector3(21,14,21),
                    (0,4)=>new Vector3(-40,18,24),
                    (0,5)=>new Vector3(48,27,-40),
                    (0,6)=>new Vector3(-23,5,14),
                    (0,8)=>new Vector3(9,9,34),
                    (1,2)=>new Vector3(-32,19,28),
                    _=>new Vector3(west?12:-12,9,19)};
                var eye=at+offset;
                eye.y=Max(eye.y,Marches.Height(eye.x,eye.z)+3);
                float height=(sector,i) switch{
                    (0,0)=>9.2f,(0,1)=>23.5f,(0,2)=>4.7f,(0,3)=>12.5f,(0,5)=>28f,(0,6)=>6.8f,(0,8)=>13f,
                    _=>offset.y>12?offset.y-5:3};
                View("Site"+i,eye,at+Vector3.up*height);
                if(west)Debug.Log($"WestSite{i} frame {eye:F2}, bearing {transform.eulerAngles.y:F1}");
                yield return null;
            }
            if(west)
                for(int i=0;i<Westreach.Secrets.Length;i++)
                {
                    var at=OnPath(Westreach.Secrets[i]);
                    var front=Quaternion.Euler(0,i==0?85:-59,0)*Vector3.forward;
                    View(i==0?"LodgeSeal":"ChapelSeal",at+front*7+Vector3.up*1.76f,at+Vector3.up*1.53f,2.96f);
                }
            if(!west)View("Wells",new(787,36,-340),new(856,27,-296));
            var a=OnPath(west?Westreach.BridgeFrom:Eastreach.BridgeFrom);
            var b=OnPath(west?Westreach.BridgeTo:Eastreach.BridgeTo);
            View("Crossing",a+Vector3.up*2,b+Vector3.up*1.8f,west?2.78f:0);
            View("Span",Vector3.Lerp(a,b,.5f)+new Vector3(-40,16,29),Vector3.Lerp(a,b,.5f)-Vector3.up*12);
            var gate=OnPath(west?Westreach.Gate:Eastreach.Gate);
            if(west)View("Gate",gate+new Vector3(-5,33,94),gate+new Vector3(0,29,-28));
            else View("Gate",gate+new Vector3(0,24,53),gate+new Vector3(0,13,-37));
            if(west)
            {
                var lodge=OnPath(Westreach.Landmarks[2]);
                var face=Quaternion.Euler(0,85,0);
                Vector3 P(float x,float h,float z)=>lodge+face*new Vector3(x,h,z);
                View("Frieze",P(0,7.72f,17.48f),P(0,7.399f,8.1f));
                View("LodgeInside",P(-1.55f,2.18f,7.98f),P(.62f,1.986f,-4.53f),2.43f);
                for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
                Physics.SyncTransforms();
                var hall=new[]{P(0,0,11.7f),P(3.66f,.077f,6.1f),P(3.66f,.077f,-3.2f),
                    P(.32f,0,-5.11f),P(-3.66f,0,-5.08f),P(-3.66f,.077f,6.1f),P(0,0,11.7f)};
                float before=routeMetres;
                bool pass=WalkRoute("lodge interior",hall) && WalkRoute("lodge interior",hall,true);
                bool Hit(Structures.Section section,Ray ray,SpellLoad spell)=>
                    section!=null && Physics.Raycast(ray,out var hit,5,1<<11) && hit.collider==section.collider &&
                    props.Focus(section.collider,hit.point,ray.direction,spell);
                var carving=props.buildings.Find(Westreach.Frieze);
                var floor=props.buildings.Find(Westreach.Floor,P(0,0,2.204f));
                var beam=new Ray(P(0,6.36f,11.989f),face*Vector3.back);
                var blow=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor);
                bool shot=Hit(carving,beam,new(Grimoire.Spring,SpellDamage.Spring)) &&
                    carving.wear>0 && !carving.Broken && Hit(carving,beam,blow) && carving.Broken;
                bool seated=Hit(floor,new(P(1.21f,1.86f,2.204f),Vector3.down),blow) &&
                    floor.Broken && floor.above.Count==1 && floor.above[0].Broken &&
                    floor.above[0].obj.name==Westreach.Settle;
                ResetCourt();
                bool reset=shot && seated && !floor.Broken && !floor.above[0].Broken &&
                    !carving.Broken && carving.collider.sharedMesh==carving.original;
                Debug.Log($"West lodge {routeMetres-before:F1} m around hearth and seal {pass}, " +
                    $"frieze {shot}, bench dropped {seated}, restored {reset}");
                ok&=pass && reset;
            }
        }
        else
        {
            for(int i=0;i<FarSouth.Fires.Length;i++)
            {
                var fire=OnPath(FarSouth.Fires[i]);
                var eye=fire+new Vector3(-2,3,4);
                View("Fire"+i,eye,fire+new Vector3(11,11,-75));
                yield return null;
            }
            View("Glassmere",new(4,93,-951),new(4,40,-1100));
            View("Bell",new(-69,38,-1034),new(9,50,-1064));
            View("Belfry",new(-22,36,-1046),new(9,49,-1064));
            View("Reflection",new(-47,36,-1077),new(9,43,-1064));
            View("Pier",new(-103,37,-1017),new(-49,34,-1040));
            View("Dawnwatch",new(-91,300,-1946),new(14,230,-1910));
            var ridge=FarSouth.Roads[22];
            for(int i=0;i<ridge.Length-1;i+=2)
            {
                var eye=ridge[i]+Vector3.up*2.68f;
                View("Ascent"+i,eye,ridge[i+1]+Vector3.up*3.22f);
            }
            View("LastDescent",new(-12,77,-672),new(-11,71,-737));
            for(int i=0;i<FarSouth.Landmarks.Length;i++)
            {
                View("Spire"+i,FarSouth.Sight(i),FarSouth.Vista(i));
                yield return null;
            }
            yield return LandingChecks(pass=>ok&=pass);
        }
        Debug.Log(label+" check "+(ok?"passed":"FAILED"));
        Application.Quit(ok?0:1);
    }

    IEnumerator EarthCheck()
    {
        yield return null;
        bool ok=true;
        void Verify(bool pass,string what)
        {
            if(!pass)Debug.LogError("Earth check "+what);
            ok&=pass;
        }
        Verify(Marches.SharedVerge(),"fresh terrain verge");
        void Contact(float x,float z)
        {
            var p=OnPath(new(x,z));
            float diff=999;
            foreach(var hit in Physics.RaycastAll(p+Vector3.up,Vector3.down,2))
                if(hit.collider.name is "Downland" or "Mountain ways")diff=Min(diff,Abs(p.y-hit.point.y));
            Verify(diff<.008f,$"mesh height at {p:F3} off by {diff}");
        }
        foreach(var at in new Vector2[]{new(0,-56),new(-336,-148),new(164,-680),new(480,-200),new(96,-1736)})
        {
            var p=OnPath(at);
            props.GroundImpact(p,2,new(Grimoire.Spring,19));
            Marches.ApplyCraters();
            Verify(Abs(OnPath(at).y-p.y)<.001f,"weak cast displaced ground");
            props.GroundImpact(p,4.7f,new(Grimoire.Meteor,SpellDamage.Meteor,2));
            Marches.ApplyCraters();
            float depth=p.y-OnPath(at).y;
            Debug.Log($"Earth: {p} impact of {depth:F3} m");
            Verify(depth>.7f,"force too low "+p);
            for(int i=-16;i<=16;i++)
            {
                Contact(p.x+i*.27f,p.z-.076f);
                Contact(p.x+.054f,p.z+i*.27f);
            }
            if(p.x==0)
            {
                Travel(5,-51,225);
                transform.SetPositionAndRotation(p+new Vector3(4,3,6),Quaternion.LookRotation(new(-4,-3,-6)));
                Capture("EarthImpact",tick:false);
            }
            props.GroundImpact(OnPath(at),4.7f,new(Grimoire.Meteor,SpellDamage.Meteor,3));
            Marches.ApplyCraters();
            Verify(p.y-OnPath(at).y>depth,"repeated impact");
            if(at.x==-336 || at.y==-680)Verify(Marches.SharedVerge(),"excavated verge "+at);
            ResetCourt();
            Verify(Abs(OnPath(at).y-p.y)<.001f,"restore "+p);
            Contact(p.x,p.z);
        }
        Verify(Marches.SharedVerge(),"restored verge");
        yield return CheckCraterEscapes(Verify);
        CheckFallingGuard(Verify);
        Debug.Log("Earth check "+(ok?"passed":"FAILED"));
        Application.Quit(ok?0:1);
    }
}

internal sealed partial class Marches
{
    // Compare the actual shared mesh streams. Both lighting and the
    // physical edge must survive a crater crossing the change of pitch.
    internal static bool SharedVerge()
    {
        var coarse=new System.Collections.Generic.Dictionary<Vector2Int,(Vector3 p,Vector3 n,Color32 c)>();
        int fine=0;
        float gap=0,norm=0;
        int color=0;
        foreach(int step in new[]{Pitch,1})
        foreach(var tile in groundTiles)
        {
            if(tile.step!=step || !tile.Touches(CoreWest,CoreSouth,CoreEast,North))continue;
            int extent=step*TileSize;
            if(tile.x!=CoreEast && tile.x!=CoreWest && tile.x+extent!=CoreWest && tile.x+extent!=CoreEast &&
                tile.z!=CoreSouth && tile.z+extent!=CoreSouth)continue;
            var p=tile.full.vertices;
            var normal=tile.full.normals;
            var masks=tile.full.colors32;
            for(int i=0;i<p.Length;i++)
            {
                int x=RoundToInt(p[i].x),z=RoundToInt(p[i].z);
                if(Max(Abs(x)-CoreEast,CoreSouth-z)!=0)continue;
                var key=new Vector2Int(x,z);
                if(step==Pitch){coarse[key]=(p[i],normal[i],masks[i]);continue;}
                int dx=x&1,dz=z&1;
                var a=coarse[key-new Vector2Int(dx,dz)];
                var b=coarse[key+new Vector2Int(dx,dz)];
                gap=Max(gap,Vector3.Distance(p[i],(a.p+b.p)*.5f));
                norm=Max(norm,Vector3.Distance(normal[i],(a.n+b.n)*.5f));
                if(!masks[i].Equals(Color32.Lerp(a.c,b.c,.5f)))color++;
                fine++;
            }
        }
        Debug.Log($"Verge samples {coarse.Count}/{fine} max gap={gap*1000:F3} mm, normal delta={norm:F5}, color mismatches={color}");
        return fine>2000 && coarse.Count==3*CoreSpan/Pitch+1 && gap<.0005f && norm<.0002f && color==0;
    }
}
