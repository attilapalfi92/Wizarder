using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Exercise each crossing after the falling load has reached the
    // valley floor. The short, low route can require another cut. The
    // rim walks must work without clearing or restoring any debris.
    IEnumerator DetourCheck()
    {
        yield return null;
        StartJourney(TestSlot("detours"),false);
        using var pilot=new FieldInput(this);
        bool ok=true;
        void Check(bool pass,string text)
        {
            ok&=pass;
            Debug.Log($"Detour {pass} {text}");
        }
        void Quiet()
        {
            var hunt=props.hunt;
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        routeMetres=0;
        for(int area=1;area<=2;area++)
        {
            Quiet();
            bool west=area==1;
            string name=west?"Gorge":"Canal";
            var c=ChartCrossing(area);
            Check(c.deck.Count==(west?16:7) && c.Report=="Intact",name+" intact deck");
            if(c.deck.Count==0)continue;
            var pos=west?Westreach.OnBridge(3.5f/16):Vector3.Lerp(OnPath(c.a),OnPath(c.b),1.5f/7);
            Marches.GroundView(pos);
            Physics.SyncTransforms();
            var ray=new Ray(pos+Vector3.up*3,Vector3.down);
            bool struck=Physics.Raycast(ray,out var hit,4,1<<11) && props.buildings.Resolve(hit.collider,out var part) &&
                c.deck.Contains(part) && props.Focus(hit.collider,hit.point,ray.direction,
                    new(Grimoire.Meteor,SpellDamage.Meteor,2));
            Check(struck && c.Missing>0,name+" struck at "+pos);
            if(!struck)continue;
            yield return new WaitForSeconds(9.65f);
            Check(c.Missing>0 && ChartCrossing(3-area).Missing==0,name+" "+c.Report+" after settling");
            Quiet();
            int count=c.choices.Count;
            // Complete the high approaches before dealing with any
            // obstacle on the lower road. Compare with the map in metres.
            var north=c.bypass.path[0];var south=c.bypass.path[^1];
            for(int k=count-1;k>=0;k--)
            {
                var choice=c.choices[k];
                var route=choice.road.path;
                Check((route[0]-north).magnitude<.01f && (route[^1]-south).magnitude<.01f,
                    choice.name+" uses the same two junctions");
                if(!west && k==0)
                {
                    yield return LowRoadOpening(route,result=>route=result);
                    Check(route!=null,"passage under the canal");
                    if(route==null)continue;
                }
                float start=routeMetres;
                bool outwards=WalkRoute(choice.name,route),back=WalkRoute(choice.name,route,true);
                float metres=(routeMetres-start)*.5f;
                Check(outwards && back && Abs(metres-choice.road.metres)<.04f*metres,
                    $"{choice.name} both directions, chart {choice.road.metres}, walked {metres:F1} m one way");
                yield return null;
            }
            yield return pilot.Tap(Key.M);
            yield return pilot.Click(MapTool(0));
            var at=Plot(LandmarkPosition(area,1));
            var marker=ChartHit(at);
            Check(worldPage && marker==(area+2,1) && ChartHint(marker).Contains(c.Report),name+" warning on world chart");
            yield return FieldPicture("BridgeWorld"+name);
            yield return pilot.Click(AroundPage(at));
            Check(ReadingDetour && province==area && SelectedCrossing==c && !reverseDetour &&
                game.pin==0,name+" inspect from north fork without replacing pin");
            if(ReadingDetour && province==area)
            {
                for(int i=0;i<count;i++)
                {
                    Check(c.route==i && OnSheet(Plot(Fork(true))) && OnSheet(Plot(Fork(false))),
                        name+" both junctions visible along "+c.choices[i].name);
                    if(!Application.isBatchMode)
                    {
                        yield return new WaitForEndOfFrame();
                        Check(RoadInk(out var seen),name+" "+seen);
                        CaptureInterface("Bridge"+name+i);
                    }
                    if(i==0)yield return pilot.Click(NextWay);
                    else yield return pilot.Tap(Key.E);
                }
                Check(c.route==0,name+" route index wraps");
                var first=Fork(true);
                yield return pilot.Click(PinFork);
                yield return pilot.Tap(Key.B);
                Check(TrackedAt(first) && reverseDetour && Fork(false)==first,name+" reversal leaves the pin alone");
                yield return pilot.Click(PreviousWay);
                Check(c.route==count-1 && Fork(false)==first,name+" choose previous");
                yield return pilot.Click(ReverseWay);
                yield return pilot.Tap(Key.Enter);
                Check(!reverseDetour && game.pin==0,name+" clear the pin");
            }
            yield return pilot.Tap(Key.M);
            ResetCourt();
            yield return null;
            Check(c.Missing==0 && c.Report=="Intact" && !Paused,name+" reset removes the warning");
            yield return pilot.Tap(Key.M);
            yield return pilot.Click(ChartTab(area));
            yield return pilot.Click(ChartSite(1));
            Check(ReadingDetour && province==area && c.route==0 && game.pin==0,name+" intact alternatives from landmarks");
            yield return FieldPicture("BridgeIntact"+name);
            yield return pilot.Tap(Key.M);
        }
        Debug.Log($"Detour check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
        static Rect AroundPage(Vector2 spot)=>new(spot.x-1,spot.y-1,2,2);
    }
}
