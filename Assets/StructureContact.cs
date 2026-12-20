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

    void OnCollisionEnter(Collision hit)=>Transfer(hit,false);

    void OnCollisionStay(Collision hit)
    {
        // A predictive contact may be reported one simulation step
        // before a genuine impact. Recheck only that pending pair once.
        if(section!=null && owner.PendingContacts && owner.AwaitingImpact(section,hit.collider))Transfer(hit,true);
    }

    void Transfer(Collision hit,bool continued)
    {
        if(hit.contactCount==0 || !isActiveAndEnabled)return;
        var contact=hit.GetContact(0);
        var body=section!=null?hit.rigidbody:contact.thisCollider.attachedRigidbody;
        if(!body || body.isKinematic || body.mass<20)return;
        // A recut or a same-frame restoration can retire either body
        // between contact generation and delivery of the solver events.
        bool live=body.gameObject.activeInHierarchy && contact.thisCollider &&
            contact.thisCollider.enabled && hit.collider && hit.collider.enabled &&
            hit.collider.gameObject.activeInHierarchy;
        if(!live)return;
        float incident=Mathf.Abs(Vector3.Dot(hit.relativeVelocity,contact.normal));
        float transferred=hit.impulse.magnitude/body.mass;
        // The predictive solver can report a face of a falling span
        // brushing a pier at full travel speed with zero impulse.
        // Only the change in momentum can fracture that pier.
        bool shard=section!=null && owner.Fragment(hit.collider);
        // Rotating spires can have very high contact speed even when
        // their centre of mass is barely moving. Include the solver impulse.
        float speed=shard?transferred:Mathf.Max(incident,transferred);
        if(section!=null && (owner.traceContact==section || owner.traceFamily!=null && owner.traceFamily==section.obj.name))
        {
            owner.traceEntries++;
            owner.traceSolved=Mathf.Max(owner.traceSolved,transferred);
            Debug.Log($"Bearing contact {section.obj.name} <- {body.name} at {contact.point:F2}, "+
                $"mass={body.mass:F1} speed={hit.relativeVelocity.magnitude:F2} normal={incident:F2} "+
                $"impulse={hit.impulse.magnitude:F1} transferred={transferred:F2} "+
                $"energy={.5f*body.mass*speed*speed:F0} shard={shard} continued={continued} "+
                $"centre={body.worldCenterOfMass:F2} t={Time.fixedTime:F3}");
        }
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
        float energy=.5f*body.mass*speed*speed;
        if(speed<1.5f || energy<6500)
        {
            if(shard && !continued && incident>=1.5f && .5f*body.mass*incident*incident>=6500)
                owner.AwaitImpact(section,hit.collider);
            return;
        }
        if(owner.Recoil(section,hit.collider,energy))return;
        if(body.TryGetComponent<StructureContact>(out _))section.struckByTower=true;
        owner.Impact(section,contact.point,contact.normal,Mathf.Clamp(1+(int)(energy/45000),1,section.capacity));
    }
}
