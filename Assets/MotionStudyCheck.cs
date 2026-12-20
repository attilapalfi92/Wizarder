using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Studies;

public sealed partial class Courtyard
{
    IEnumerator MotionStudyCheck()
    {
        yield return null;
        StartJourney(TestSlot("motion-study"),false);
        using var pilot=new FieldInput(this);
        bool ok=true;
        void Test(bool pass,string detail)
        {
            ok&=pass;
            Debug.Log($"Rehearsal {pass} {detail}");
        }
        var journey=game;
        string original=JsonUtility.ToJson(journey);
        yield return pilot.Tap(Key.F12);
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(YardToggle(2));
        yield return FieldPicture("MovementMenu");
        var start=Player;
        int saved=mage.StudySpell;
        string build=JsonUtility.ToJson(game);
        yield return pilot.Click(showMotion);
        var view=motionStudy;
        Test(view!=null && archive.Open && Time.timeScale==0 && Reviewing && view.Selected==1 &&
            view.Playing && view.Speed==.5f,"F12 opens sprint at half speed with no spells enabled");
        if(view==null){Application.Quit(1);yield break;}
        yield return pilot.Tap(Key.Space);
        int still=view.Frame;
        yield return pilot.For(.14f);
        Test(!view.Playing && still==view.Frame,"space freezes playback");
        yield return pilot.Click(MotionStudy.Rate(0));
        Test(view.Speed==.25f,"quarter speed");
        yield return pilot.Click(MotionStudy.Rate(2));
        Test(view.Speed==1,"full speed");
        yield return pilot.Click(MotionStudy.Rate(1));
        var bar=MotionStudy.Track;
        yield return pilot.Click(bar);
        Test(view.Frame==view.Frames/2 && !view.Playing,"scrub to the middle");
        yield return pilot.Click(MotionStudy.CameraAt(1));
        var grip=mage.Grip;var foot=mage.BackFoot;
        // A long staff can pass behind the top controls or the
        // timeline even when the full body remains visible.
        void Framing(string name)
        {
            Vector2 ScreenAt(Vector3 q)
            {
                var pixel=GetComponent<Camera>().WorldToScreenPoint(q);
                return new Vector2(pixel.x,Screen.height-pixel.y)/UIScale-PageOffset;
            }
            var head=ScreenAt(mage.PortraitCenter);
            var heel=ScreenAt(mage.BackFoot);
            var tip=ScreenAt(mage.Hand+mage.Shaft*(1.153f-WizardArt.Core));
            bool Visible(Vector2 q)=>q.x>358 && q.x<1196 && q.y>55 && q.y<572;
            Test(Visible(head) && Visible(heel) && Visible(tip),
                $"{name} clear of controls, face {head:F1} boot {heel:F1} staff {tip:F1}");
        }
        // Check the real ferrule and the highest twig in every frame.
        // In meditation the right hand releases the staff entirely.
        var lens=GetComponent<Camera>();
        float tight=float.PositiveInfinity;
        int samples=0;
        string tightest="";
        void Sweep()
        {
            void Project(string name,Vector3 point)
            {
                var px=lens.WorldToScreenPoint(point);
                var p=new Vector2(px.x,Screen.height-px.y)/UIScale-PageOffset;
                // The cameras end at 54 and the timeline starts at 572.
                float margin=Min(Min(p.x-355,1200-p.x),Min(p.x<605?p.y:p.y-54,572-p.y));
                if(margin<tight)
                {
                    tight=margin;
                    tightest=$"tab {view.Tab} item {view.Selected} frame {view.Frame} {name} {p:F1}";
                }
            }
            view.Seek(0);
            for(int i=0;i<=view.Frames;i++)
            {
                view.Seek(i);
                Project("top",mage.Hand+mage.Shaft*(1.153f-WizardArt.Core));
                Project("bottom",mage.Hand-mage.Shaft*(WizardArt.Heel+WizardArt.Core));
                Project("left",mage.BackFoot);
                Project("right",mage.OtherFoot);
                Project("face",mage.PortraitCenter);
                Project("off hand",mage.FreeWrist);
                samples++;
            }
            view.Seek(view.Frames/2);
        }
        Framing("sprint");
        yield return FieldPicture("MovementSprint");
        yield return pilot.Click(MotionStudy.Stepper(0));
        Test(view.Frame==view.Frames/2-1 && (foot-mage.BackFoot).sqrMagnitude+(grip-mage.Grip).sqrMagnitude>.00001f,
            "step backward into the previous stride");
        yield return pilot.Tap(Key.RightArrow);
        float shift=Max((grip-mage.Grip).magnitude,(foot-mage.BackFoot).magnitude);
        Test(shift<.0003f,$"return to the same hand and foot within {shift*1000:F3} mm");
        bool poses=true;
        for(int i=0;i<8;i++)
        {
            yield return pilot.Click(MotionStudy.Choice(i));
            Sweep();
            poses&=view.Selected==i && !view.Playing && mage.PortraitDetail && mage.PortraitCenter.y>Archive.Stage.y+.43f;
            if(i<7)poses&=view.Displacement.sqrMagnitude>1;
            if(i==1)poses&=view.Displacement.z>9;
        }
        Test(poses && mage.Meditation==1,"all eight motion paths and a seated lotus");
        yield return pilot.Click(MotionStudy.CameraAt(0));
        Framing("meditation");
        yield return FieldPicture("MovementLotus");
        yield return pilot.Click(MotionStudy.Category(1));
        float error=0;
        bool directions=true;
        for(int d=0;d<8;d++)
        {
            yield return pilot.Click(MotionStudy.Choice(d));
            Sweep();
            view.Seek(22);
            directions&=view.Tab==1 && view.Selected==d && mage.Evade>.92f && mage.Meditation==0;
            view.Seek(view.Frames);
            var expected=Quaternion.Euler(0,d*45,0)*Vector3.forward*(.32f*(5.1f+19.6f/PI));
            error=Max(error,(view.Displacement-expected).magnitude);
        }
        Test(directions && error<.0004f,$"eight commitment angles, travel error {error*1000:F3} mm");
        yield return pilot.Click(MotionStudy.Choice(2));
        yield return pilot.Click(MotionStudy.Run);
        view.Seek(49);
        Test(view.Running && view.Displacement.z>5 && view.Displacement.x>1.4f &&
            mage.Evade>.9f,"a running sidestep reaches its apex");
        Framing("sidestep");
        yield return FieldPicture("MovementDodge");
        yield return pilot.Click(MotionStudy.Face);
        Test(view.Portrait && !mage.StaffVisible && !view.Playing,"portrait during a paused dodge");
        yield return FieldPicture("MovementHead");
        yield return pilot.Tap(Key.P);
        Test(!view.Portrait && mage.StaffVisible,"return to full figure");
        var originalView=transform.rotation;
        yield return pilot.Frame(at:new Vector2(761,271),left:true);
        yield return pilot.Frame(at:new Vector2(891,306),left:true);
        yield return pilot.Frame();
        Test(Quaternion.Angle(transform.rotation,originalView)>40 && view.Frame==49,"orbit without advancing time");
        yield return pilot.Tap(Key.R);
        yield return pilot.Click(MotionStudy.Category(2));
        int seen=0;
        bool correct=true;
        float gap=0;
        for(int i=0;i<25;i++)
        {
            int art=i==24?Grimoire.Blade:Paths[i/6][i%6];
            yield return pilot.Click(i==24?MotionStudy.Blade:MotionStudy.Art(i/6,i%6));
            correct&=view.Tab==2 && view.Selected==art && mage.StudySpell==art && view.Playing && view.Running;
            Sweep();
            correct&=view.Displacement.z>.42f && mage.StudyProgress>=.46f && mage.StudyProgress<=.54f;
            gap=Max(gap,mage.RigError());
            seen|=1<<art;
            if(art==Grimoire.Meteor){Framing("Starfall");yield return FieldPicture("MovementMeteor");}
            if(art==Grimoire.Blade)yield return FieldPicture("MovementBlade");
            if(art==Grimoire.Reverse)
            {
                view.Seek(46);
                yield return FieldPicture("MovementReverse");
            }
        }
        Test(correct && seen==(1<<Grimoire.Book.Length)-1 && gap<.001f,
            $"all {Grimoire.Book.Length} spells on the run, max joint error {gap*1000:F3} mm");
        yield return pilot.Click(MotionStudy.Run);
        for(int i=0;i<25;i++)
        {
            yield return pilot.Click(i==24?MotionStudy.Blade:MotionStudy.Art(i/6,i%6));
            Sweep();
        }
        Test(tight>0 && samples>5000,$"{samples} full figure poses, narrowest margin {tight:F1} at {tightest}, lens peak {view.FitPeak:F2} ms");
        yield return pilot.Click(MotionStudy.Art(0,0));
        yield return pilot.Click(MotionStudy.Play);
        Test(!view.Playing && !view.Running && view.Displacement==Vector3.zero,"stationary spell");
        yield return pilot.Click(MotionStudy.Loop);
        yield return pilot.For(.13f);
        Test(view.Playing && view.Frame>=2,"replay advances");
        yield return pilot.Click(MotionStudy.Exit);
        Test(motionStudy==null && panel==Overlay.Review && !archive.Open && Player==start && mage.StaffVisible &&
            mage.StudySpell==saved && JsonUtility.ToJson(game)==build && mage.Meditation==0,
            "return to the unchanged yard and original grimoire");
        yield return pilot.Click(showMotion);
        yield return pilot.Tap(Key.Escape);
        Test(motionStudy==null && panel==Overlay.Review && !archive.Open,"Escape closes the study");
        yield return pilot.Click(YardNavigation(2));
        Test(!Reviewing && game==journey && JsonUtility.ToJson(journey)==original,
            "campaign isolated from the rehearsal");
        Debug.Log($"Rehearsal check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
