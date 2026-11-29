using System.Collections.Generic;
using Event_Bus;
using PrimeTween;
using UnityEngine;

public class StrikeableSpawnerEnemy : MoveableElement
{
    private const float GroundOffset = 0.1f;
    private const int PlacementAttempts = 100;

    [SerializeField] private Transform visual;

    private readonly List<EnemyBase> m_spawned = new();

    private FrequencyTimer m_frequencyTimer;
    private GameService m_gameService;
    private Tween m_spinTween;
    private Tween m_punchTween;
    private Vector3 m_baseScale;

    private bool m_isDestroyed;

    private SO_StrikeableSpawnerEnemy SpawnerData => GetData<SO_StrikeableSpawnerEnemy>();

    protected override void Awake()
    {
        base.Awake();

        Transform targetVisual = visual != null ? visual : transform;
        m_baseScale = targetVisual.localScale;

        float freq = SpawnerData != null ? SpawnerData.Frequency : 1f;
        m_frequencyTimer = new FrequencyTimer(1f / freq);
        m_frequencyTimer.OnTick += SpawnEnemy;
        m_frequencyTimer.Reset();
        m_frequencyTimer.Start();

        EventBus<SpawnerSpawnedEvent>.Raise(new SpawnerSpawnedEvent(this));
    }

    private void Start()
    {
        m_gameService = ServiceLocator.Get<GameService>();
        StartSpinLoop();
    }

    private void StartSpinLoop()
    {
        if (SpawnerData == null) return;

        Transform targetVisual = visual != null ? visual : transform;
        Vector3 startAngles = targetVisual.localEulerAngles;

        m_spinTween = Tween.LocalEulerAngles(
            targetVisual,
            startValue: startAngles,
            endValue: startAngles + new Vector3(0f, 360f, 0f),
            duration: SpawnerData.SpinDuration,
            ease: Ease.Linear,
            cycles: -1,
            cycleMode: CycleMode.Restart);
    }

    private void PlaySpawnPunchScale()
    {
        if (SpawnerData == null) return;

        Transform targetVisual = visual != null ? visual : transform;

        if (m_punchTween.isAlive)
        {
            m_punchTween.Stop();
        }

        targetVisual.localScale = m_baseScale;
        m_punchTween = Tween.PunchScale(
            targetVisual,
            strength: SpawnerData.SpawnPunchScale,
            duration: SpawnerData.SpawnPunchDuration,
            frequency: 8);
    }

    protected override void OnDestroy()
    {
        if (m_spinTween.isAlive)
        {
            m_spinTween.Stop();
        }

        if (m_punchTween.isAlive)
        {
            m_punchTween.Stop();
        }

        if (m_frequencyTimer != null)
        {
            m_frequencyTimer.OnTick -= SpawnEnemy;
            m_frequencyTimer.Stop();
            m_frequencyTimer.Dispose();
            m_frequencyTimer = null;
        }

        NotifyDestroyed();

        base.OnDestroy();
    }

    private void SpawnEnemy()
    {
        if (m_isDestroyed || SpawnerData == null) return;

        if (GroundCheckComponent == null || !GroundCheckComponent.IsGrounded()) return;

        EnemyBase[] enemies = SpawnerData.Enemies;
        if (enemies == null || enemies.Length == 0)
        {
            Debug.LogWarning("StrikeableSpawnerEnemy: No enemies assigned to spawn.", this);
            return;
        }

        m_spawned.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy);
        if (m_spawned.Count >= SpawnerData.MaxAlive) return;

        EnemyBase prefab = enemies[Random.Range(0, enemies.Length)];
        float height = prefab.StatsBase.Height;

        if (!TryFindSpawnPosition(height, out Vector3 spawnPosition)) return;

        EnemyBase enemy = Instantiate(prefab, spawnPosition, Quaternion.identity);
        enemy.SetupPlayerRef(m_gameService.Player);
        enemy.SetControlContext(EnemyControlContext.RoundGameplay);
        m_spawned.Add(enemy);
        EventBus<EnemySpawnedEvent>.Raise(new EnemySpawnedEvent(enemy));

        PlaySpawnPunchScale();
    }

    private bool TryFindSpawnPosition(float height, out Vector3 position)
    {
        float halfHeight = height * 0.5f;
        float range = SpawnerData.Range;

        for (int i = 0; i < PlacementAttempts; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * range;
            Vector3 rayStart = transform.position + new Vector3(randomCircle.x, range, randomCircle.y);

            if (!Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, range * 2f, SpawnerData.LayerGround)) continue;

            Vector3 candidate = hit.point + new Vector3(0f, halfHeight + GroundOffset, 0f);

            if (Physics.CheckSphere(candidate, halfHeight, SpawnerData.LayerBlocking, QueryTriggerInteraction.Ignore)) continue;

            position = candidate;
            return true;
        }

        position = Vector3.zero;
        return false;
    }

    private void NotifyDestroyed()
    {
        if (m_isDestroyed) return;
        m_isDestroyed = true;

        EventBus<SpawnerDiedEvent>.Raise(new SpawnerDiedEvent(this));
    }

    private void OnDrawGizmos()
    {
        if (SpawnerData == null) return;

        Gizmos.color = Color.aquamarine;
        Gizmos.DrawWireSphere(transform.position, SpawnerData.Range);
    }
}