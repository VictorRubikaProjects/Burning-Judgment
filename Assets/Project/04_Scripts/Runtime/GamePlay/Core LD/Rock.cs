using Event_Bus;
using UnityEngine;

public class Rock : MoveableElement
{
    private readonly Collider[] m_strikeHits = new Collider[30];

    private SO_Rock RockData => GetData<SO_Rock>();

    private void FixedUpdate()
    {
        if (IsPushed && RockData != null)
        {
            HandleStrike();
        }
    }

    private void HandleStrike()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            RockData.StrikeRadius,
            m_strikeHits,
            RockData.TargetLayer,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Actor actor = m_strikeHits[i].GetComponentInParent<Actor>();
            if (actor == null) continue;

            Vector3 toActor = actor.transform.position - transform.position;
            toActor.y = 0f;

            Vector3 direction = toActor.normalized;
            if (Vector3.Dot(MoveDirection, direction) < RockData.MinForwardDot) continue;

            EventBus<ActorPushedEvent>.Raise(new ActorPushedEvent(
                actor,
                direction,
                RockData.ActorPushForce,
                0,
                transform.position));
        }
    }
}