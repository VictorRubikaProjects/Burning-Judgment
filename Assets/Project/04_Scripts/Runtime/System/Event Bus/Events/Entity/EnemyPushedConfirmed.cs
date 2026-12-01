using Event_Bus;

public readonly struct EnemyPushedConfirmed :IEvent
{
    public readonly EnemyBase Enemy;

    public EnemyPushedConfirmed(EnemyBase enemy)
    {
        Enemy = enemy;
    }
}