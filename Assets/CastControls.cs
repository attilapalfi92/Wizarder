using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Grimoire;

// A short right press cycles in hotkey order, followed by the unbound arts.
// The wheel uses relative mouse motion so opening it never moves the aim.
internal sealed class SpellWheel
{
    internal const float Delay=.17f, Inner=141, Outer=241, Border=191, DeadZone=31;
    internal readonly int[] spells=new int[Book.Length];
    internal bool Held {get;private set;}
    internal bool Visible {get;private set;}
    internal int Count {get;private set;}
    internal int Hover {get;private set;}=-1;
    internal Vector2 Cursor {get;private set;}
    internal int InnerCount=>Min(10,Count);
    float began;

    internal void Close(){Held=Visible=false;Hover=-1;Cursor=default;}
    internal int Update(Journey game,bool press,bool down,bool release,Vector2 movement,float time)
    {
        if(press)
        {
            Close();Held=true;began=time;
            Count=game.Order(spells);
        }
        if(!Held)return -1;
        // Ignore tiny tremors while waiting, but retain a deliberate flick.
        if(!press)Cursor=Vector2.ClampMagnitude(Cursor+movement,Count>10?Outer:Inner);
        if(time-began>=Delay)Visible=true;
        if(Visible)
        {
            Hover=-1;
            if(Cursor.sqrMagnitude>DeadZone*DeadZone)
            {
                bool outer=Count>10 && Cursor.sqrMagnitude>Border*Border;
                int n=outer?Count-10:InnerCount;
                float turns=Atan2(Cursor.x,Cursor.y)/(2*PI);
                if(n>0)Hover=spells[(outer?10:0)+(RoundToInt(turns*n)+n)%n];
            }
        }
        if(!release && down)return -1;
        int pick=release?(Visible?Hover:game.Cycle(game.selected,1,spells)):-1;
        Close();
        return pick;
    }
}

public sealed partial class Courtyard
{
    Journey game=Journey.Practice();
    readonly SpellWheel wheel=new();
    readonly int[] cycleOrder=new int[Book.Length];
    readonly System.Collections.Generic.Queue<int> castQueue=new(3);
    bool LastQueued(int id)
    {
        int tail=-1;
        foreach(int item in castQueue)tail=item;
        return id==tail;
    }

    void Choose(int id)
    {
        if(!game.Knows(id) || id==game.selected)return;
        // A change during wind-up affects the NEXT click. Current casts,
        // their gestures, and projectiles keep the element they started with.
        game.selected=id;
        if(!game.practice && playing)SaveSoon();
        if(Ready && !blade.Busy)Select(id);
    }
    bool ReadSelection(Keyboard keys,Mouse mouse,Vector2 motion)
    {
        if(game.known==0)return false;
        var right=mouse.rightButton;
        bool aiming=wheel.Held || right.wasPressedThisFrame;
        int pick=wheel.Update(game,right.wasPressedThisFrame,right.isPressed,
            right.wasReleasedThisFrame,motion*(900f/Max(480,Screen.height)),Time.unscaledTime);
        // For a quick right-left roll the casting finger can land just
        // before the selection finger lifts. Consume that tap once, before
        // the cast reads the selected art. A visible wheel still owns aim.
        if(wheel.Held && !wheel.Visible && mouse.leftButton.wasPressedThisFrame)
        {
            pick=game.Cycle(game.selected,1,cycleOrder);
            wheel.Close();
        }
        if(pick>=0)Choose(pick);
        int slot=Studies.Digit(keys);
        float scroll=mouse.scroll.y.ReadValue();
        if(slot>=0)
        {
            // Retain the original developer shortcuts in the proving ground.
            int id=game.practice && keys.ctrlKey.isPressed && slot<6?Wake+slot:game.slots[slot];
            Choose(id);
        }
        else if(keys.qKey.wasPressedThisFrame)Choose(Blade);
        else if(!aiming && scroll!=0)Choose(game.Cycle(game.selected,scroll>0?1:-1,cycleOrder));
        return aiming;
    }
    void FlushControls()
    {
        wheel.Close();
        castQueue.Clear();
    }

    // A button-up edge on a tap art does not cancel it. Preserve a small
    // sequence of distinct clicks even if they arrive during another wind-up.
    // Repeat clicks of the same art buffer one future shot, never an endless
    // stream. Dodge, death, focus loss, rest and menus all flush the buffer.
    void CastInput(bool press,bool down,bool release)
    {
        if(game.known==0)return;
        float now=SpellClock.Now;
        if(Charging && (Automatic(Selected)?Charge>=1:release || !down))ReleaseCast();
        if(press)
        {
            int id=game.selected;
            if(id==Blade && blade.Busy && castQueue.Count==0)blade.Press(craft);
            else if(castQueue.Count<3 && !LastQueued(id))castQueue.Enqueue(id);
        }
        // The active cast, a blade phrase or a dodge owns the hands.
        // Consume the next click on the first free update. A guessed wall
        // clock deadline can lose clicks to long frames or linked cuts.
        // Holds still require the button down at the start of the gesture.
        if(!Ready || blade.Busy || combat.Dodging)return;
        while(castQueue.Count>0)
        {
            int id=castQueue.Peek();
            if(id==Moths && now<nextBrood)break;
            castQueue.Dequeue();
            if(!game.Knows(id))continue;
            if(!down && !Automatic(id) && id!=Blade && id!=Moths)continue;
            Select(id);
            BeginCast();
            break;
        }
        if(Ready && !blade.Busy)Select(game.selected);
    }
}
