using UnityEngine;

public abstract class Enemy<TStats> : EnemyBase where TStats : SO_ConfigEnemy
{
    [SerializeField] private TStats stats;

    public TStats Stats => stats;
    public override SO_ConfigEnemy StatsBase => stats;

    protected override void Awake()
    {
        stats = ServiceLocator.Get<GameService>().GetScaledConfig(stats);
        base.Awake();
    }
}