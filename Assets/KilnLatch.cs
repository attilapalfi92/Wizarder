using UnityEngine;

// Reinstalling the brake on a reset also returns the shutter and the
// moving collider to their initial positions in that same physics frame.
internal sealed class KilnLatch:MonoBehaviour
{
    internal KilnHoist arm;
    void OnEnable()
    {
        if(arm)arm.Close();
    }
}
