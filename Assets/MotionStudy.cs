using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    MotionStudy motionStudy;
    void OpenMotionStudy()
    {
        archive.Show(0);
        motionStudy=new MotionStudy(mage,archive,GetComponent<Camera>(),game.selected);
        if(!testing)Cursor.lockState=CursorLockMode.None;
    }
    void CloseMotionStudy()
    {
        motionStudy.Close();
        motionStudy=null;
    }
}

internal sealed partial class Archive
{
    internal static Vector3 Stage=>stage;
}

// Step the live rig on the Archive floor. A rewind starts at the same
// stance and repeats the fixed movements to restore the pose history,
// including a planted foot, a joined stroke or a returning staff.
internal sealed partial class MotionStudy
{
    const float Dt=1/60f;
    const int Moving=0,Evading=1,Casting=2;
    readonly Archive archive;
    readonly Wizard wizard;
    readonly Camera camera;
    readonly int savedSpell;
    Vector3 at;
    int tab,move=1,direction=2,spell,rate=1;
    float carry,zoom=1,angle=-34,tilt=7,pan;
    bool playing=true,running,face,scrubbing,rotating,panning;
    Vector2 pointer;
    readonly Vector2[] framing=new Vector2[Grimoire.Book.Length*2];
    internal double FitPeak {get;private set;}
    internal int Frame {get;private set;}
    internal int Frames {get;private set;}
    internal bool Playing=>playing;
    internal bool Portrait=>face;
    internal bool Running=>running;
    internal float Speed=>rate==0?.25f:rate==1?.5f:1;
    internal int Tab=>tab;
    internal int Selected=>tab==Moving?move:tab==Evading?direction:spell;
    internal Vector3 Displacement=>at-Archive.Stage;
    internal MotionStudy(Wizard wizard,Archive archive,Camera camera,int spell)
    {
        this.wizard=wizard;this.archive=archive;this.camera=camera;
        savedSpell=wizard.StudySpell;
        this.spell=spell>=0 && spell<Grimoire.Book.Length?spell:Grimoire.Spring;
        Restart();
        Aim();
    }
    internal void Close()
    {
        wizard.EndStudy();
        wizard.StudySpell=savedSpell;
        wizard.StaffVisible=true;
        archive.CenterStage(Archive.Stage);
    }
    void Restart()
    {
        at=Archive.Stage;
        Frame=0;carry=0;
        wizard.ResetPose();
        wizard.Pose(at,0,0,10,true,Grimoire.Spring,0);
        if(tab==Casting)
        {
            wizard.StudySpell=spell;
            wizard.PlayStudy();
            Frames=Max(1,CeilToInt(wizard.StudyLength/Dt));
        }
        else if(tab==Evading)Frames=running?107:70;
        else Frames=move switch {7=>331,6=>176,5=>183,_=>146};
        Step(0);
    }
    void Step(int index)
    {
        float dt=index==0?0:Dt,time=index*Dt;
        Frame=index;
        float yaw=0;
        Vector3 delta=default;
        if(tab==Moving)
        {
            if(move==7)
                wizard.Meditation=Clamp01(Min(time-.18f,5.31f-time)/2.3f);
            else
            {
                float speed=move is 1 or 5 or 6?9:3.9f;
                var facing=move switch {
                    2=>Vector3.back,3=>Vector3.left,4=>Vector3.right,_=>Vector3.forward
                };
                if(move==5)
                {
                    // The same maximum turn rate as a change of travel bearing.
                    yaw=Clamp((time-1.06f)*660,0,136)-Clamp((time-2.08f)*660,0,136);
                    if(time>=1.06f && time<2.08f)facing=Quaternion.Euler(0,136,0)*Vector3.forward;
                }
                if(time<.12f || index>Frames-32 || move==6 && time>.86f && time<1.57f)speed=0;
                delta=facing*(speed*dt);
            }
        }
        else if(tab==Evading)
        {
            var course=Quaternion.Euler(0,direction*45,0)*Vector3.forward;
            int launch=running?39:12;
            float t=(index-launch)*Dt;
            float before=Clamp(Combat.DashSeconds-t+dt,0,Combat.DashSeconds);
            float after=Clamp(Combat.DashSeconds-t,0,Combat.DashSeconds);
            float phase=before>after && after>0?1-after/Combat.DashSeconds:-1;
            wizard.Dash(phase,course);
            wizard.Evade=phase<0?0:Sin(PI*phase);
            delta=course*Combat.DashDistance(before,after);
            if(running && index<Frames-29)
                delta+=Vector3.forward*(9*Max(0,dt-(before-after)));
        }
        // Give the same foot solver time to brake during the end of
        // the recovery, so the loop returns to a standing wizard.
        else if(running && index<Frames-29)delta=Vector3.forward*(dt*9);
        at+=delta;
        wizard.Advance(delta,yaw,dt,true);
        if(tab==Casting)wizard.PoseStudy(at,yaw,false,dt,1);
        else wizard.Pose(at,yaw,0,10,true,Grimoire.Spring,0);
        // Use clip time for the lids. Pausing also freezes a blink.
        wizard.InspectLids(Max(SmoothStep(0,1,InverseLerp(.43f,.83f,wizard.Meditation)),
            SmoothStep(0,1,Min((time-1.91f)/.068f,(2.122f-time)/.122f))));
    }
    internal void Seek(int to)
    {
        playing=false;
        carry=0;
        to=Clamp(to,0,Frames);
        if(to<Frame)Restart();
        while(Frame<to)Step(Frame+1);
        Aim();
    }
    // Select one fixed lens for the entire casting phrase, including its
    // recovery. A lens driven by only the current tip pulses on every swing.
    // The rehearsal has no audio, particles or game state to unwind.
    Vector2 Lens()
    {
        // The heel of the staff plants on the stage during meditation.
        // Leave room for its finial as the wrist lets go and re-grips.
        if(tab!=Casting)return new(1.106f,tab==Moving && move==7?4.106f:3.841f);
        int key=2*spell+(running?1:0);
        if(framing[key].y>0)return framing[key];
        var began=Time.realtimeSinceStartupAsDouble;
        float low=0,high=1.94f,wide=0;
        void Include(Vector3 q)
        {
            var p=q-at;
            float radius=Sqrt(p.x*p.x+p.z*p.z);
            // Account for a foreground hand coming closer to the lens as
            // it arcs forward. Both upright presets tilt down by 6–7°.
            high=Max(high,p.y+.133f*radius);
            low=Min(low,p.y-.29f*radius);
            wide=Max(wide,radius);
        }
        for(int i=0;i<=Frames;i++)
        {
            if(i>0)Step(i);
            Include(wizard.Hand+wizard.Shaft*(1.154f-WizardArt.Core));
            Include(wizard.Hand-wizard.Shaft*(WizardArt.Heel+WizardArt.Core));
            Include(wizard.FreeWrist);
            Include(wizard.BackFoot);
            Include(wizard.OtherFoot);
        }
        // 492 of the 800 logical pixels lie between the timeline and
        // the camera controls, including a small breathing margin.
        float span=Max(3.795f,Max(1.694f*(high-low),2.254f*wide+.21f));
        framing[key]=new(Lerp(low,high,.511f),span);
        Restart();
        FitPeak=System.Math.Max(FitPeak,(Time.realtimeSinceStartupAsDouble-began)*1000);
        return framing[key];
    }

    void Aim()
    {
        var lens=Lens();
        archive.CenterStage(at);
        wizard.StaffVisible=!face;
        float y=Lerp(lens.x,1.04f,SmoothStep(0,1,wizard.Meditation));
        var focus=face?wizard.PortraitCenter:at+Vector3.up*y;
        // Place the figure over the scrub bar at every aspect ratio.
        float h=Max(800,1260/camera.aspect);
        float span=(face?.435f:lens.y)*h/800/zoom;
        float range=face?1.39f:Max(1.51f,span*1.67f);
        var orbit=Quaternion.Euler(tilt,180+angle,0);
        camera.fieldOfView=2*Atan(span/(2*range))*Rad2Deg;
        var offset=new Vector3(-185*span/h,(-54/h+pan)*span,-range);
        var eye=focus+orbit*offset;
        eye.y=Max(eye.y,at.y+.081f);
        camera.transform.SetPositionAndRotation(eye,orbit);
    }

    internal bool Input(Keyboard keys,Mouse mouse,Vector2 p)
    {
        bool down=mouse.leftButton.wasPressedThisFrame;
        bool left=mouse.leftButton.isPressed;
        var delta=p-pointer;pointer=p;
        if(down && Exit.Contains(p))return false;
        if(down)
        {
            rotating=false;
            scrubbing=Track.Contains(p);
            if(!scrubbing)rotating=!Press(p) && View.Contains(p);
        }
        if(!left){rotating=false;scrubbing=false;}
        if(scrubbing)Seek(RoundToInt(Frames*InverseLerp(Track.x,Track.xMax,p.x)));
        if(mouse.rightButton.wasPressedThisFrame)panning=View.Contains(p);
        if(!mouse.rightButton.isPressed)panning=false;
        if(!down && rotating)
        {
            angle-=delta.x*.412f;
            tilt=Clamp(tilt+delta.y*.172f,face?-33:-7,48);
        }
        if(panning && !mouse.rightButton.wasPressedThisFrame)pan=Clamp(pan+delta.y*.00137f,-.58f,.58f);
        if(View.Contains(p))zoom=Clamp(zoom*Pow(1.19f,Clamp(mouse.scroll.ReadValue().y,-1,1)),.67f,face?2.7f:4.1f);
        if(keys.rKey.wasPressedThisFrame)Recenter();
        if(keys.pKey.wasPressedThisFrame){face=!face;Recenter();}
        if(keys.spaceKey.wasPressedThisFrame)playing=!playing;
        if(keys.leftArrowKey.wasPressedThisFrame)Seek(Frame-1);
        if(keys.rightArrowKey.wasPressedThisFrame)Seek(Frame+1);
        if(keys.homeKey.wasPressedThisFrame)Seek(0);
        if(playing)
        {
            carry+=Min(.084f,Time.unscaledDeltaTime)*Speed;
            while(carry>=Dt)
            {
                carry-=Dt;
                if(Frame==Frames)Restart();
                else Step(Frame+1);
            }
        }
        Aim();
        return true;
    }
    void Recenter()
    {
        zoom=1;pan=0;angle=face?0:-34;tilt=face?0:7;
    }
}
