using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // This site has a second arrival point below its gallery. Exercise
    // the journal, compass and actual player arrival in the same save.
    IEnumerator KiteAtlas(FieldInput player,System.Action<bool,string> check)
    {
        var crossing=ChartCrossing(3);
        var high=crossing.choices[1].road;
        var low=crossing.choices[0].road;
        void Stand(Vector3 p,Vector3 next)
        {
            Travel(p.x,p.z,Quaternion.LookRotation(next-p).eulerAngles.y);
            walker.Move(Vector3.down*.52f);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        IEnumerator Picture(string name,ApproachRoad expected)
        {
            bool selected=ReadingDetour && province==3 && ActiveRoad==expected &&
                OnSheet(Plot(Fork(true))) && OnSheet(Plot(Fork(false)));
            check(selected,name+" both forks on the selected route");
            if(!selected || Application.isBatchMode)yield break;
            yield return new WaitForEndOfFrame();
            check(RoadInk(out string samples),name+" "+samples);
            CaptureInterface(name);
        }
        void Compass(ApproachRoad road,int from,int to)
        {
            int step=from<to?1:-1;
            int samples=0,last=int.MaxValue;
            bool follows=true;
            float worst=0;
            var end=road.path[to];
            for(int k=from;k!=to;k+=step)
            {
                var a=road.path[k];var b=road.path[k+step];
                var heading=new Vector2(b.x-a.x,b.z-a.z);
                int count=Max(1,CeilToInt(heading.magnitude*.5f));
                for(int i=0;i<count;i++)
                {
                    var p=Vector3.Lerp(a,b,i/(float)count);
                    if(road==low)p.y=Marches.Height(p.x,p.z);
                    if((p-end).sqrMagnitude<49)continue;
                    if(!GuideToGate(p,out var lead,out int m,out var name))
                    { follows=false;continue; }
                    if(m-1>last || name!=PinName() || (lead-p).sqrMagnitude<1)follows=false;
                    if((b-p).sqrMagnitude>121)
                        worst=Max(worst,Vector2.Angle(heading,new(lead.x-p.x,lead.z-p.z)));
                    last=m;samples++;
                }
            }
            check(follows && samples>=10 && worst<1 && last<18 &&
                !GuideToGate(end,out _,out _,out _) &&
                !GuideToGate(road.path[from]+Vector3.up*39,out _,out _,out _),
                $"{PinName()} compass {from} to {to}, {samples} bearings, worst {worst:F2} degrees, last {last} m");
        }
        var start=high.path[0];
        Stand(start,high.path[1]);
        check(crossing.deck.Count==11 && crossing.Report=="Gallery intact" &&
            Abs(high.metres-176)<4 && Abs(low.metres-215)<4,
            $"{crossing.deck.Count} Kite road sections, {high.metres} m gallery, {low.metres} m trail");
        yield return player.Tap(Key.M);
        yield return player.Click(ChartSite(KiteIndex));
        check(!reverseDetour && TrackedAt(KiteStair.Map) && PinName()==KiteStair.Title &&
            GoalPoint(goalIndex)==high.path[5] && game.kindled==0,"Kite pin on the elevated crossing before kindling");
        yield return Picture("KiteUpper",high);
        Compass(high,0,5);Compass(high,high.path.Length-1,5);
        check(GuideToGate(low.path[7],out var back,out _,out _) && back.x<low.path[7].x,
            "approach the high landmark via the nearer western ramp");
        yield return player.Tap(Key.Q);
        check(TrackedAt(KiteStair.Map),"preview lower trail without moving the landmark pin");
        yield return Picture("KiteLower",low);
        yield return player.Click(RouteButton(1));
        check(TrackedAt(KiteStair.Low[^3]) && PinName().EndsWith("East fork"),"pin east destination for lakeside trail");
        Compass(low,0,low.path.Length-3);
        yield return player.Tap(Key.B);
        check(reverseDetour && TrackedAt(Fork(true)),"Kite reversal leaves the destination pin in place");
        yield return player.Tap(Key.F);
        check(TrackedAt(KiteStair.Low[3]) && PinName().EndsWith("West fork") && game.Valid(),"pin west destination");
        Compass(low,low.path.Length-1,3);
        yield return player.Click(RouteButton(2));
        yield return player.Click(NextWay);
        yield return player.Click(RouteButton(0));
        check(!reverseDetour && crossing.RouteIndex==1 && TrackedAt(KiteStair.Map),"return to gallery and pin the bird");
        yield return player.Tap(Key.Enter);
        check(game.pin==0 && !GuideToGate(start,out _,out _,out _),"remove the Kite pin from the keyboard");
        yield return player.Tap(Key.Enter);
        yield return player.Tap(Key.M);
        bool reached=WalkRoute("Kite atlas arrival",new[]{high.path[4],high.path[5]});
        FieldTick();
        check(reached && walker.isGrounded && game.pin==0 && Abs(Player.y-KiteStair.Level)<.1f,
            "arrival under the bird clears the high pin");

        Stand(start,high.path[1]);
        var ray=new Ray(KiteStair.Watch[0]+Vector3.up*2,Vector3.down);
        bool hit=Physics.Raycast(ray,out var slab,3,1<<11) && slab.collider.name==KiteStair.Deck;
        bool marked=hit && props.Focus(slab.collider,slab.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring));
        check(marked && crossing.Missing==0 && crossing.Report=="Gallery damaged","visible wear keeps the upper road open");
        yield return player.Tap(Key.M);
        yield return player.Tap(Key.RightArrow);
        yield return player.Tap(Key.UpArrow);
        check(ReadingDetour && ActiveRoad==high && game.pin==0,"keyboard selection previews the surviving gallery before tracking");
        yield return player.Tap(Key.Enter);
        yield return FieldPicture("KiteWear");
        yield return player.Tap(Key.M);
        bool broken=hit && props.Focus(slab.collider,slab.point,ray.direction,new(Grimoire.Meteor,SpellDamage.Meteor));
        Physics.SyncTransforms();
        check(broken && crossing.Missing>0 && crossing.Report=="Gallery closed" &&
            TrackedAt(KiteStair.Map) && GoalPoint(goalIndex)==KiteStair.Approach &&
            PinName().EndsWith("Vault"),"the same pin now points to the low vault");
        check(GuideToGate(high.path[5],out var retreat,out _,out _) && retreat.x<high.path[5].x &&
            GuideToGate(high.path[7],out var stairs,out _,out _) && stairs.z<high.path[7].z,
            "leave each surviving gallery end without walking towards the gap");
        Compass(low,0,7);Compass(low,low.path.Length-1,7);
        yield return player.Tap(Key.M);
        yield return player.Tap(Key.Backspace);
        yield return player.Click(MapTool(0));
        var p=Plot(KiteStair.Map);
        var hitTest=ChartHit(p);
        check(worldPage && hitTest==(5,KiteIndex) && ChartHint(hitTest).Contains("Gallery closed"),
            "Kite warning on the world map");
        yield return FieldPicture("KiteWarning");
        yield return player.Click(new Rect(p.x-1,p.y-1,2,2));
        yield return player.Tap(Key.E);
        yield return player.Click(PreviousWay);
        check(crossing.RouteIndex==0 && TrackedAt(KiteStair.Map) &&
            GoalPoint(goalIndex)==KiteStair.Approach,"broken gallery cannot be selected");
        yield return Picture("KiteBypass",low);
        yield return player.Tap(Key.F);
        Compass(low,0,low.path.Length-3);
        yield return player.Tap(Key.M);
        Stand(low.path[8],low.path[9]);
        FieldTick();
        check(notice!="Reached your map pin" || Time.time-noticeAt>4.65f,
            "a new bearing retires the previous arrival prompt");
        yield return FieldPicture("KiteCompassEast");
        yield return player.Tap(Key.M);
        yield return player.Click(ChartSite(KiteIndex));
        if(!reverseDetour)yield return player.Tap(Key.B);
        yield return player.Click(RouteButton(1));
        Compass(low,low.path.Length-1,3);
        yield return player.Tap(Key.M);
        Stand(low.path[8],low.path[7]);
        FieldTick();
        yield return FieldPicture("KiteCompassWest");
        yield return player.Tap(Key.M);
        yield return player.Click(ChartSite(KiteIndex));
        check(TrackedAt(KiteStair.Map) && game.Valid(),"preserve the Kite landmark across route changes");
        yield return player.Tap(Key.M);
        reached=WalkRoute("Kite vault arrival",new[]{low.path[7],KiteStair.Approach});
        FieldTick();
        check(reached && walker.isGrounded && game.pin==0,"arrival at the vault clears the pin below the broken crossing");
        ResetCourt();
        yield return null;
        check(!Paused && game.pin==0 && crossing.Report=="Gallery intact","reset restores the gallery and retires its warning");
    }
}
