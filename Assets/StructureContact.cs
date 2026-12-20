using UnityEngine;

// Only sample contact here. Hierarchy changes and mesh work run outside
// the solver, with a separate budget for each rendered frame.
internal sealed class StructureContact : MonoBehaviour
{
    Structures owner;
    internal Structures Owner=>owner;
    Structures.Section section;
    internal bool cracked;
    internal Vector3 point;
    internal void Bind(Structures buildings,Structures.Section wall)
    {
        owner=buildings;
        section=wall;
    }

    void OnCollisionEnter(Collision hit)
    {
        if(hit.contactCount==0)return;
        var contact=hit.GetContact(0);
        var body=section!=null?hit.rigidbody:contact.thisCollider.attachedRigidbody;
        if(!body || body.isKinematic || body.mass<20)return;
        // Rotating spires can have very high contact speed even when
        // their centre of mass is barely moving. Include the solver impulse.
        float speed=Mathf.Max(Mathf.Abs(Vector3.Dot(hit.relativeVelocity,contact.normal)),
            hit.impulse.magnitude/body.mass);
        if(section==null)
        {
            // Debris at the pivot and low obstacles should not rupture the
            // entire stack as it starts to rotate. The struck wall still
            // receives the load through its own contact.
            if(hit.rigidbody && hit.rigidbody.mass<body.mass*.08f)return;
            var height=Vector3.Dot(contact.point-body.position,body.rotation*Vector3.up);
            float lever=Vector3.Dot(body.centerOfMass,Vector3.up);
            if(height<lever*.82f && Vector3.Dot(body.rotation*Vector3.up,Vector3.up)>.5f)return;
            if(!cracked && speed>(hit.collider.TryGetComponent<StructureContact>(out _)?1.5f:3.6f))
            {
                cracked=true;
                point=contact.point;
            }
            return;
        }
        if(speed<1.5f)return;
        float energy=.5f*body.mass*speed*speed;
        if(energy<6500 || owner.Recoil(section,hit.collider,energy))return;
        if(body.TryGetComponent<StructureContact>(out _))section.struckByTower=true;
        owner.Impact(section,contact.point,contact.normal,Mathf.Clamp(1+(int)(energy/45000),1,section.capacity));
    }
}
