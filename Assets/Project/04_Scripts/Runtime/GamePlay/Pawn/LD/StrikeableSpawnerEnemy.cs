using System.Collections;
using System.Collections.Generic;
using Event_Bus;
using UnityEngine;

public class StrikeableSpawnerEnemy : MoveableElement
{
    private const float GroundOffset = 0.1f;
    private const int PlacementAttempts = 100;
    private const float MultiplierChargeEffect = 0.25f;
    private const string SpawnAnimStateName = "Spawn";

    [Header("Anticipation")]
    [SerializeField] private Animator animator;
    [SerializeField] private ParticleSystem spawnAnticipationParticles;
    [SerializeField] private ParticleSystem spawnTargetParticles;

    private readonly List<EnemyBase> m_spawned = new();

    private FrequencyTimer m_frequencyTimer;
    private GameService m_gameService;
    private Coroutine m_anticipationRoutine;
    private float m_spawnInterval = 1f;
    private bool m_isAnticipating;
    private bool m_isDestroyed;
    private bool m_deathNotified;

    private SO_StrikeableSpawnerEnemy SpawnerData => GetData<SO_StrikeableSpawnerEnemy>();

    protected override void Awake()
    {
        base.Awake();

        float spawnInterval = SpawnerData != null && SpawnerData.Frequency > 0f ? SpawnerData.Frequency : 1f;
        m_spawnInterval = spawnInterval;

        m_frequencyTimer = new FrequencyTimer(1f / m_spawnInterval);
        m_frequencyTimer.OnTick += BeginSpawnAnticipation;
        m_frequencyTimer.Reset();
        m_frequencyTimer.Start();

        EventBus<SpawnerSpawnedEvent>.Raise(new SpawnerSpawnedEvent(this));
    }

    private void Start()
    {
        m_gameService = ServiceLocator.Get<GameService>();

        if (spawnTargetParticles != null)
        {
            spawnTargetParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
            
        if (spawnAnticipationParticles != null)
        {
            spawnAnticipationParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void OnDisable()
    {
        if (m_anticipationRoutine != null)
        {
            StopCoroutine(m_anticipationRoutine);
            m_anticipationRoutine = null;
        }

        m_isAnticipating = false;
        ResetAnimatorSpeed();
        StopTargetFx();
    }

    protected override void OnDestroy()
    {
        NotifyDestroyed();
        m_isDestroyed = true;

        if (m_anticipationRoutine != null)
        {
            StopCoroutine(m_anticipationRoutine);
            m_anticipationRoutine = null;
        }

        if (m_frequencyTimer != null)
        {
            m_frequencyTimer.OnTick -= BeginSpawnAnticipation;
            m_frequencyTimer.Stop();
            m_frequencyTimer.Dispose();
            m_frequencyTimer = null;
        }

        StopTargetFx();

        if (spawnTargetParticles != null)
        {
            Destroy(spawnTargetParticles.gameObject);
        }

        base.OnDestroy();
    }

    private void BeginSpawnAnticipation()
    {
        if (m_isDestroyed || m_isAnticipating || SpawnerData == null) return;

        if (GroundCheckComponent == null || !GroundCheckComponent.IsGrounded())
        {
            Debug.LogWarning("StrikeableSpawnerEnemy: not grounded, spawn skipped.", this);
            return;
        }

        m_gameService ??= ServiceLocator.Get<GameService>();
        if (m_gameService == null || m_gameService.Player == null) return;

        if (SpawnerData.MaxAlive <= 0)
        {
            Debug.LogWarning("StrikeableSpawnerEnemy: MaxAlive <= 0.", this);
            return;
        }

        EnemyBase[] enemies = SpawnerData.Enemies;
        if (enemies == null || enemies.Length == 0)
        {
            Debug.LogWarning("StrikeableSpawnerEnemy: No enemies assigned to spawn.", this);
            return;
        }

        m_spawned.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy);
        if (m_spawned.Count >= SpawnerData.MaxAlive) return;

        EnemyBase prefab = enemies[Random.Range(0, enemies.Length)];
        if (prefab == null || prefab.StatsBase == null) return;

        float height = prefab.StatsBase.Height;
        if (!TryFindSpawnPosition(height, out Vector3 plannedPosition))
        {
            Debug.LogWarning("StrikeableSpawnerEnemy: no valid spawn position found.", this);
            return;
        }

        float anticipationDuration = Mathf.Max(0.05f, m_spawnInterval * MultiplierChargeEffect);

        m_anticipationRoutine = StartCoroutine(AnticipateAndSpawnRoutine(prefab, plannedPosition, anticipationDuration));
    }

    private IEnumerator AnticipateAndSpawnRoutine(EnemyBase prefab, Vector3 plannedPosition, float anticipationDuration)
    {
        m_isAnticipating = true;

        PlaySpawnAnticipationAnimation(anticipationDuration);
        PlaySpawnAnticipationParticles(anticipationDuration);
        PlayTargetFx(plannedPosition, anticipationDuration);

        yield return new WaitForSeconds(anticipationDuration);

        ResetAnimatorSpeed();

        m_isAnticipating = false;
        m_anticipationRoutine = null;

        if (m_isDestroyed || prefab == null || m_gameService == null || m_gameService.Player == null)
        {
            yield break;
        }

        FinalizeSpawn(prefab, plannedPosition);
    }

    private void PlaySpawnAnticipationAnimation(float duration)
    {
        if (animator == null) return;

        animator.speed = 1f;
        animator.Play(SpawnAnimStateName, 0, 0f);
        animator.Update(0f);

        float clipLength = animator.GetCurrentAnimatorStateInfo(0).length;
        animator.speed = clipLength > 0f ? clipLength / duration : 1f;
    }

    private void ResetAnimatorSpeed()
    {
        if (animator != null) animator.speed = 1f;
    }

    private void PlaySpawnAnticipationParticles(float duration)
    {
        if (spawnAnticipationParticles == null) return;

        spawnAnticipationParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = spawnAnticipationParticles.main;
        main.duration = duration;
        main.startLifetime = duration;

        spawnAnticipationParticles.Play();
    }

    private void PlayTargetFx(Vector3 plannedPosition, float duration)
    {
        if (spawnTargetParticles == null) return;
        
        spawnTargetParticles.transform.SetParent(null, true);
        spawnTargetParticles.transform.position = plannedPosition;

        spawnTargetParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = spawnTargetParticles.main;
        main.duration = duration;
        main.startLifetime = duration;

        spawnTargetParticles.Play();
    }

    private void StopTargetFx()
    {
        if (spawnTargetParticles == null) return;

        spawnTargetParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void FinalizeSpawn(EnemyBase prefab, Vector3 spawnPosition)
    {
        m_spawned.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy);
        if (m_spawned.Count >= SpawnerData.MaxAlive) return;

        EnemyBase enemy = Instantiate(prefab, spawnPosition, Quaternion.identity);
        enemy.SetupPlayerRef(m_gameService.Player);
        enemy.SetControlContext(EnemyControlContext.RoundGameplay);
        m_spawned.Add(enemy);

        EventBus<EnemySpawnedEvent>.Raise(new EnemySpawnedEvent(enemy));
        ServiceLocator.Get<CameraService>().Shake();
    }

    private bool TryFindSpawnPosition(float height, out Vector3 position)
    {
        float range = SpawnerData.Range;
        if (range <= 0f)
        {
            position = Vector3.zero;
            return false;
        }

        float halfHeight = height * 0.5f;
        float checkRadius = Mathf.Max(0.1f, halfHeight);

        for (int i = 0; i < PlacementAttempts; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * range;
            Vector3 rayStart = transform.position + new Vector3(randomCircle.x, range, randomCircle.y);

            if (!Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, range * 2f, SpawnerData.LayerGround))
                continue;

            Vector3 candidate = hit.point + new Vector3(0f, halfHeight + GroundOffset, 0f);

            if (Physics.CheckSphere(candidate, checkRadius, SpawnerData.LayerBlocking, QueryTriggerInteraction.Ignore))
                continue;

            position = candidate;
            return true;
        }

        position = Vector3.zero;
        return false;
    }

    private void NotifyDestroyed()
    {
        if (m_deathNotified) return;
        m_deathNotified = true;

        EventBus<SpawnerDiedEvent>.Raise(new SpawnerDiedEvent(this));
    }

    private void OnDrawGizmos()
    {
        if (SpawnerData == null) return;

        Gizmos.color = Color.aquamarine;
        Gizmos.DrawWireSphere(transform.position, SpawnerData.Range);
    }
}