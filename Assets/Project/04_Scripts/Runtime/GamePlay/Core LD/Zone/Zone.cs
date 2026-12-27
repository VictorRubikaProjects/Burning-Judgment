using System.Collections.Generic;
using UnityEngine;

public abstract class Zone : MonoBehaviour
{
    [SerializeField] private ZoneType m_zoneType = ZoneType.None;

    private readonly Dictionary<Actor, int> m_contactCounts = new();

    public ZoneType Type => m_zoneType;
    protected IReadOnlyCollection<Actor> ActorsInZone => m_contactCounts.Keys;

    protected virtual void OnDisable()
    {
        if (m_contactCounts.Count == 0) return;

        List<Actor> actorsSnapshot = new(m_contactCounts.Keys);
        foreach (Actor actor in actorsSnapshot)
        {
            ReleaseActor(actor);
        }
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        if (!TryGetActor(other, out Actor actor)) return;
        HandleActorEnter(actor);
    }

    protected virtual void OnTriggerExit(Collider other)
    {
        if (!TryGetActor(other, out Actor actor)) return;
        HandleActorExit(actor);
    }

    private void HandleActorEnter(Actor actor)
    {
        if (m_contactCounts.TryGetValue(actor, out int count))
        {
            m_contactCounts[actor] = count + 1;
            return;
        }

        m_contactCounts[actor] = 1;
        actor.AddZoneFlag(m_zoneType);
        Enter(actor);
    }

    private void HandleActorExit(Actor actor)
    {
        if (!m_contactCounts.TryGetValue(actor, out int count)) return;

        if (count > 1)
        {
            m_contactCounts[actor] = count - 1;
            return;
        }

        ReleaseActor(actor);
    }

    private void ReleaseActor(Actor actor)
    {
        m_contactCounts.Remove(actor);
        actor.RemoveZoneFlag(m_zoneType);
        Exit(actor);
    }

    protected virtual void Enter(Actor actor) { }

    protected virtual void Exit(Actor actor) { }

    private static bool TryGetActor(Collider other, out Actor actor)
    {
        actor = other.GetComponentInParent<Actor>();
        return actor != null;
    }
}