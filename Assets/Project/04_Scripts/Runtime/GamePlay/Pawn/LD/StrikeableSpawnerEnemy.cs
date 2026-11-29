using System.Collections.Generic;
using Event_Bus;
using PrimeTween;
using UnityEngine;

public class StrikeableSpawnerEnemy : MoveableElement
{
    private const float MinFrequency = 0.01f;
    private const float GroundOffset = 0.1f;
    private const int PlacementAttempts = 100;

    [Header("Spawner Settings")]
    [SerializeField, Min(MinFrequency)] protected float frequency = 1f;
    [SerializeField] protected float range;
    [SerializeField, Min(1)] protected int maxAlive = 10;
    [Space]
    [SerializeField] protected EnemyBase[] enemies;
    [SerializeField] protected LayerMask layerGround;
    [SerializeField] protected LayerMask layerBlocking;

    [Header("Visual Feedback (PrimeTween)")]
    [SerializeField] private Transform visual;
    [SerializeField] private float spinDuration = 3f;
    [SerializeField] private Vector3 spawnPunchScale = new(0.25f, -0.2f, 0.25f);
    [SerializeField] private float spawnPunchDuration = 0.25f;

    private readonly List<EnemyBase> m_spawned = new();

    private FrequencyTimer m_frequencyTimer;
    private GameService m_gameService;
    private Tween m_spinTween;
    private Tween m_punchTween;
    private Vector3 m_baseScale;

    private bool m_isDestroyed;

    protected override void Awake()
    {
        base.Awake();

        Transform targetVisual = visual != null ? visual : transform;
        m_baseScale = targetVisual.localScale;

        m_frequencyTimer = new FrequencyTimer(1f / Mathf.Max(MinFrequency, frequency));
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
        Transform targetVisual = visual != null ? visual : transform;
        Vector3 startAngles = targetVisual.localEulerAngles;

        m_spinTween = Tween.LocalEulerAngles(
            targetVisual,
            startValue: startAngles,
            endValue: startAngles + new Vector3(0f, 360f, 0f),
            duration: spinDuration,
            ease: Ease.Linear,
            cycles: -1,
            cycleMode: CycleMode.Restart);
    }

    private void PlaySpawnPunchScale()
    {
        Transform targetVisual = visual != null ? visual : transform;

        if (m_punchTween.isAlive)
        {
            m_punchTween.Stop();
        }

        targetVisual.localScale = m_baseScale;
        m_punchTween = Tween.PunchScale(
            targetVisual,
            strength: spawnPunchScale,
            duration: spawnPunchDuration,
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
        if (m_isDestroyed) return;

        if (GroundCheckComponent == null || !GroundCheckComponent.IsGrounded()) return;

        if (enemies == null || enemies.Length == 0)
        {
            Debug.LogWarning("StrikeableSpawnerEnemy: No enemies assigned to spawn.", this);
            return;
        }

        m_spawned.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy);
        if (m_spawned.Count >= maxAlive) return;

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

        for (int i = 0; i < PlacementAttempts; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * range;
            Vector3 rayStart = transform.position + new Vector3(randomCircle.x, range, randomCircle.y);

            if (!Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, range * 2f, layerGround)) continue;

            Vector3 candidate = hit.point + new Vector3(0f, halfHeight + GroundOffset, 0f);

            if (Physics.CheckSphere(candidate, halfHeight, layerBlocking, QueryTriggerInteraction.Ignore)) continue;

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
        Gizmos.color = Color.aquamarine;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}