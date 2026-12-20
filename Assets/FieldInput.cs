using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class Courtyard
{
    // Isolated Unity input for the Windows checks. No desktop devices
    // are driven. Exercise the live player loop and real panel hit targets.
    sealed class FieldInput:System.IDisposable
    {
        readonly Courtyard world;
        readonly Keyboard keys=InputSystem.AddDevice<Keyboard>("Field check keys");
        readonly Mouse mouse=InputSystem.AddDevice<Mouse>("Field check pointer");
        internal FieldInput(Courtyard world){this.world=world;}
        internal IEnumerator Frame(Key key=Key.None,Vector2? at=null,bool left=false,bool right=false,Key also=Key.None,Vector2 look=default)
        {
            var state=new KeyboardState();
            if(key!=Key.None)state.Set(key,true);
            if(also!=Key.None)state.Set(also,true);
            var spot=(world.PageOffset+(at??new Vector2(600,366)))*world.UIScale;
            var pointer=new MouseState{position=new(spot.x,Screen.height-spot.y),delta=look}
                .WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right);
            InputSystem.QueueStateEvent(keys,state);InputSystem.QueueStateEvent(mouse,pointer);
            yield return null;
            if(!world.restoring)world.HandleInput(keys,mouse);
        }
        internal IEnumerator Tap(Key key)
        {
            yield return Frame(key);yield return Frame();
        }
        internal IEnumerator Text(string text)
        {
            foreach(char ch in text)InputSystem.QueueTextEvent(keys,ch);
            yield return Frame();
        }
        internal IEnumerator Click(Rect box,bool right=false)
        {
            yield return Frame(at:box.center,left:!right,right:right);
            yield return Frame(at:box.center);
        }
        internal IEnumerator For(float seconds,Key first=Key.None,Key second=Key.None)
        {
            float end=Time.unscaledTime+seconds;
            do{yield return Frame(first,also:second);}while(Time.unscaledTime<end);
        }
        public void Dispose()
        {
            InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keys);
        }
    }
    IEnumerator FieldPicture(string name)
    {
        if(Application.isBatchMode)
        {
            if(!Paused)Capture(name,tick:false);
            yield break;
        }
        yield return null;yield return new WaitForEndOfFrame();
        CaptureInterface(name);
    }
}
