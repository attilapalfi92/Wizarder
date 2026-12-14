using System.Collections.Generic;
using UnityEngine;

// The walker is a character controller. Transfer a limited amount of
// horizontal momentum when it leans against loose debris.
internal sealed class WalkerContact : MonoBehaviour
{
    readonly HashSet<Rigidbody> touched=new();
    int frame=-1;

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var body=hit.rigidbody;
        if(!body || body.isKinematic || Mathf.Abs(hit.normal.y)>.62f)return;
        var direction=Vector3.ProjectOnPlane(-hit.normal,Vector3.up).normalized;
        float into=Vector3.Dot(hit.moveDirection,direction);
        if(into<=.05f || Time.deltaTime<=0)return;
        if(frame!=Time.frameCount){frame=Time.frameCount;touched.Clear();}
        if(!touched.Add(body))return;
        float speed=Mathf.Min(2.8f,hit.moveLength*into/Time.deltaTime);
        float closing=speed-Vector3.Dot(body.GetPointVelocity(hit.point),direction);
        if(closing<=0)return;
        // Limited by both momentum exchange and the wizard's traction.
        float impulse=Mathf.Min(420*Mathf.Min(.05f,Time.deltaTime),closing/(1/82f+1/body.mass));
        body.AddForceAtPosition(direction*impulse,hit.point,ForceMode.Impulse);
    }
}
