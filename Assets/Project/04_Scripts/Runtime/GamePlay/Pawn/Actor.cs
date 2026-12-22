using System.Collections.Generic;
using Helpers.Runtime.Math;
using UnityEngine;

public class Actor : Pawn
{
    
    [SerializeField] public Transform FeetTransform;
    [SerializeField] public StabilityVisuals stabilityVisuals;

    private readonly List<ActorComponent> m_components = new();

    private float m_stability;

    protected bool m_isDead;

    private readonly Dictionary<ZoneType, int> m_zoneCounts = new();
    private int m_zoneMask;

    public int ZoneMask => m_zoneMask;

    public bool IsInZone(ZoneType zoneType) => m_zoneMask.ContainsFlag((int)zoneType);

    public int GetZoneCount(ZoneType zoneType) => m_zoneCounts.TryGetValue(zoneType, out int count) ? count : 0;

    public void AddZoneFlag(ZoneType zoneType)
    {
        if (zoneType == ZoneType.None) return;

        m_zoneCounts.TryGetValue(zoneType, out int count);
        m_zoneCounts[zoneType] = count + 1;
        m_zoneMask = m_zoneMask.AddFlag((int)zoneType);
    }

    public void RemoveZoneFlag(ZoneType zoneType)
    {
        if (!m_zoneCounts.TryGetValue(zoneType, out int count)) return;

        if (count > 1)
        {
            m_zoneCounts[zoneType] = count - 1;
            return;
        }

        m_zoneCounts.Remove(zoneType);
        m_zoneMask = m_zoneMask.RemoveFlag((int)zoneType);
    }

    public float GetStability() => m_stability;

    protected virtual void SetStability(float stability)
    {
        m_stability = Mathf.Clamp(stability, 0.1f, 1.0f);
        stabilityVisuals.SetStabilityVisuals(m_stability);
    }

    public virtual void Kill() { }

    protected override void Update()
    {
        base.Update();

        foreach (ActorComponent component in m_components)
        {
            component.Update();
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();

        foreach (ActorComponent component in m_components)
        {
            component.FixedUpdate();
        }
    }

    protected virtual void OnDestroy()
    {
        foreach (ActorComponent component in m_components)
        {
            component.Dispose();
        }

        m_components.Clear();
    }

    protected T AddActorComponent<T>(T component) where T : ActorComponent
    {
        m_components.Add(component);
        component.Initialize();
        return component;
    }

    public T GetActorComponent<T>() where T : ActorComponent
    {
        foreach (ActorComponent component in m_components)
        {
            if (component is T match) return match;
        }

        return null;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        foreach (ActorComponent component in m_components)
        {
            component.OnDrawGizmosSelected();
        }
    }
}