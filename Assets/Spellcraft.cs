using UnityEngine;
using UnityEngine.InputSystem;

// Keep tuning independent from campaign unlocks. Each cast records both
// multipliers at its start, so changing a stat cannot alter a flying spell.
internal sealed class Spellcraft
{
    internal int Power {get;private set;}=100;
    internal int Speed {get;private set;}=100;
    internal float Strength=>Power*.01f;
    internal float Rate=>Speed*.01f;

    internal void Set(int power,int speed)
    {
        Power=Mathf.Clamp(power,50,200);
        Speed=Mathf.Clamp(speed,50,160);
    }

    internal void Adjust(int power,int speed)
    {
        // At 160% a set of three fracture slots still covers the suspension tail.
        Set(Power+power,Speed+speed);
    }

    internal void Read(Keyboard keys)
    {
        int Delta(Key plus,Key minus)=>(keys[plus].wasPressedThisFrame?10:0)-(keys[minus].wasPressedThisFrame?10:0);
        Adjust(Delta(Key.Equals,Key.Minus),Delta(Key.RightBracket,Key.LeftBracket));
    }
}
