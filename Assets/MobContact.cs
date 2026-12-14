using UnityEngine;

// Record the strongest closing contact. Do not deactivate or dismember
// a creature while PhysX is still visiting its contact pairs.
internal sealed class MobContact : MonoBehaviour
{
    internal float energy;
    internal Vector3 direction;
    float next;

    internal void Clear(){energy=next=0;}

    void OnCollisionEnter(Collision hit)
    {
        var body=hit.rigidbody;
        if(Time.time<next || !body || body.isKinematic || hit.contactCount==0 ||
           body.mass<6 || body.gameObject.layer==2)return;
        var contact=hit.GetContact(0);
        float speed=Mathf.Max(Mathf.Abs(Vector3.Dot(contact.normal,hit.relativeVelocity)),
            hit.impulse.magnitude/body.mass);
        if(speed<2.4f)return;
        float work=.5f*body.mass*speed*speed;
        if(work<240 || work<=energy)return;
        energy=work;
        direction=contact.normal;
    }

    internal int Consume()
    {
        if(energy<=0)return 0;
        int damage=Mathf.Clamp(Mathf.RoundToInt(energy/95),6,480);
        energy=0;next=Time.time+.42f;
        return damage;
    }
}
