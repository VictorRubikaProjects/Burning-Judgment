using Event_Bus;

public readonly struct EnemyPushedConfirmed : IEvent
{
    public readonly EnemyBase Enemy;
    public readonly float Damage;

    public EnemyPushedConfirmed(EnemyBase enemy, float damage)
    {
        Enemy = enemy;
        Damage = damage;
    }
}