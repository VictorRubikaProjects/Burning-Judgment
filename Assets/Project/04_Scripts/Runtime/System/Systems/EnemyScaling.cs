using System.Collections.Generic;
using UnityEngine;

public class EnemyScaling
{
    private const int FloorsPerLevel = 5;

    private readonly Dictionary<SO_ConfigEnemy, SO_ConfigEnemy> m_scaledConfigs = new();

    public int EnemyLevel { get; private set; }

    public void SetFloor(int floor)
    {
        int level = (floor - 1) / FloorsPerLevel;
        if (level == EnemyLevel) return;

        Clear();
        EnemyLevel = level;
    }

    public TStats Get<TStats>(TStats config) where TStats : SO_ConfigEnemy
    {
        if (!m_scaledConfigs.TryGetValue(config, out SO_ConfigEnemy scaledConfig))
        {
            scaledConfig = config.CreateScaledCopy(EnemyLevel);
            m_scaledConfigs.Add(config, scaledConfig);
        }

        return (TStats)scaledConfig;
    }

    public void Clear()
    {
        foreach (SO_ConfigEnemy scaledConfig in m_scaledConfigs.Values)
        {
            Object.Destroy(scaledConfig);
        }

        m_scaledConfigs.Clear();
    }
}