using Event_Bus;
using UnityEngine;

public class Rock : MoveableElement
{
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private float strikeRadius = 1.5f;
    [SerializeField] private float actorPushForce = 100f;
    [SerializeField] [Range(-1f, 1f)] private float minForwardDot = 0.2f;

    private readonly Collider[] m_strikeHits = new Collider[30];

    private void FixedUpdate()
    {
        if (IsPushed)
        {
            HandleStrike();
        }
    }

    private void HandleStrike()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            strikeRadius,
            m_strikeHits,
            targetLayer,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Actor actor = m_strikeHits[i].GetComponentInParent<Actor>();
            if (actor == null) continue;

            Vector3 toActor = actor.transform.position - transform.position;
            toActor.y = 0f;

            Vector3 direction = toActor.normalized;
            if (Vector3.Dot(MoveDirection, direction) < minForwardDot) continue;

            EventBus<ActorPushedEvent>.Raise(new ActorPushedEvent(
                actor,
                direction,
                actorPushForce,
                0,
                transform.position));
        }
    }
}