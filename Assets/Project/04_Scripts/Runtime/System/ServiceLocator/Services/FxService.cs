using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

public sealed class FxService : IGameService
{
    private TimeEffect m_timeEffect;

    public SO_ConfigVfx ConfigVfx { get; private set; }

    private readonly Dictionary<ParticleSystem, IObjectPool<ParticleSystem>> m_effectPools = new();

    private readonly struct EffectKey : IEquatable<EffectKey>
    {
        public readonly Transform Target;
        public readonly ParticleSystem Prefab;

        public EffectKey(Transform target, ParticleSystem prefab)
        {
            Target = target;
            Prefab = prefab;
        }

        public bool Equals(EffectKey other) => Target == other.Target && Prefab == other.Prefab;
        public override int GetHashCode() => HashCode.Combine(Target, Prefab);
    }

    private readonly Dictionary<EffectKey, ActiveEffectData> m_activeEffects = new();
    private readonly List<CancellationTokenSource> m_tokensBuffer = new();

    private GameObject m_vfxRoot;

    private struct ActiveEffectData
    {
        public ParticleSystem ParticleSystem;
        public CancellationTokenSource Cts;
    }

    #region IGameService Core

    public FxService(SO_ConfigVfx configVfx)
    {
        ConfigVfx = configVfx;
    }

    public UniTask InitializeService()
    {
        m_timeEffect = new TimeEffect();
        m_vfxRoot = new GameObject("[Global_VfxPool]");
        Object.DontDestroyOnLoad(m_vfxRoot);

        return UniTask.CompletedTask;
    }

    public void Dispose()
    {
        foreach (var activeEffect in m_activeEffects.Values)
        {
            activeEffect.Cts?.Cancel();
            activeEffect.Cts?.Dispose();
        }
        m_activeEffects.Clear();

        foreach (var pool in m_effectPools.Values)
        {
            pool.Clear();
        }
        m_effectPools.Clear();

        if (m_vfxRoot != null)
        {
            Object.Destroy(m_vfxRoot);
        }
    }

    public void ShutDownService() => Dispose();
    public void Tick() { }
    public bool IsInitialized { get; set; }

    #endregion

    public void HitStop() => m_timeEffect.HitStop().Forget();

    private IObjectPool<ParticleSystem> GetOrCreatePool(ParticleSystem prefab)
    {
        if (m_effectPools.TryGetValue(prefab, out var pool)) return pool;

        pool = new ObjectPool<ParticleSystem>(
            createFunc: () => Object.Instantiate(prefab, m_vfxRoot.transform),
            actionOnGet: ps =>
            {
                if (ps != null) ps.gameObject.SetActive(true);
            },
            actionOnRelease: ps =>
            {
                if (ps != null)
                {
                    ps.gameObject.SetActive(false);
                    ps.transform.SetParent(m_vfxRoot.transform);
                }
            },
            actionOnDestroy: ps =>
            {
                if (ps != null) Object.Destroy(ps.gameObject);
            },
            collectionCheck: true,
            defaultCapacity: 5,
            maxSize: 20
        );

        m_effectPools[prefab] = pool;
        return pool;
    }

    private ParticleSystem PrepareAttachedEffect(ParticleSystem effectPrefab, Transform targetTransform)
    {
        var ps = GetOrCreatePool(effectPrefab).Get();
        if (ps == null) return null;

        ps.transform.SetParent(targetTransform);
        ps.transform.localPosition = Vector3.zero;
        ps.transform.localRotation = Quaternion.identity;
        ps.transform.localScale = Vector3.one;

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Play(true);
        return ps;
    }

    private void DetachEffect(ParticleSystem ps, bool stopEmitting)
    {
        if (ps == null) return;

        ps.transform.SetParent(m_vfxRoot.transform);
        if (stopEmitting)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private async UniTaskVoid LaunchEffectAsync(
        ParticleSystem effectPrefab,
        Transform targetTransform,
        float duration,
        float? detachAfter = null,
        bool stopEmittingOnDetach = true)
    {
        if (effectPrefab == null || targetTransform == null) return;

        var effectKey = new EffectKey(targetTransform, effectPrefab);
        if (m_activeEffects.TryGetValue(effectKey, out var existingData))
        {
            existingData.Cts?.Cancel();
        }

        ParticleSystem ps = PrepareAttachedEffect(effectPrefab, targetTransform);
        if (ps == null) return;

        var cts = new CancellationTokenSource();
        m_activeEffects[effectKey] = new ActiveEffectData
        {
            ParticleSystem = ps,
            Cts = cts
        };

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            targetTransform.GetCancellationTokenOnDestroy(),
            ps.GetCancellationTokenOnDestroy(),
            cts.Token);

        try
        {
            float safeDuration = Mathf.Max(0f, duration);

            if (detachAfter.HasValue)
            {
                float safeDetach = Mathf.Clamp(detachAfter.Value, 0f, safeDuration);
                if (safeDetach > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(safeDetach), cancellationToken: linkedCts.Token);
                }

                DetachEffect(ps, stopEmittingOnDetach);

                float remainingFollow = safeDuration - safeDetach;
                if (remainingFollow > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(remainingFollow), cancellationToken: linkedCts.Token);
                }
            }
            else if (safeDuration > 0f)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(safeDuration), cancellationToken: linkedCts.Token);
                DetachEffect(ps, stopEmitting: true);
            }

            float linger = Mathf.Max(0f, ps.main.startLifetime.constantMax);
            if (linger > 0f)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(linger), cancellationToken: linkedCts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            ReturnToPool(effectKey, ps, effectPrefab, cts, isCancelledExternally: true);
            return;
        }

        ReturnToPool(effectKey, ps, effectPrefab, cts, isCancelledExternally: false);
    }

    private async UniTaskVoid LaunchEffectUnparentedAsync(ParticleSystem effectPrefab, Transform targetTransform, float duration)
    {
        if (effectPrefab == null || targetTransform == null) return;

        var pool = GetOrCreatePool(effectPrefab);
        ParticleSystem ps = pool.Get();
        if (ps == null) return;

        ps.transform.SetParent(m_vfxRoot.transform);
        ps.transform.position = targetTransform.position;
        ps.transform.rotation = targetTransform.rotation;
        ps.transform.localScale = Vector3.one;

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Play(true);

        var cts = new CancellationTokenSource();
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ps.GetCancellationTokenOnDestroy(), cts.Token);

        try
        {
            float safeDuration = Mathf.Max(0f, duration);
            if (safeDuration > 0f)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(safeDuration), cancellationToken: linkedCts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            if (ps != null && ps.gameObject != null) pool.Release(ps);
            cts.Dispose();
            return;
        }

        if (ps != null && ps.gameObject != null) pool.Release(ps);
        cts.Dispose();
    }

    private void ReturnToPool(
        EffectKey effectKey,
        ParticleSystem ps,
        ParticleSystem effectPrefab,
        CancellationTokenSource cts,
        bool isCancelledExternally)
    {
        if (m_activeEffects.TryGetValue(effectKey, out var current) && current.Cts == cts)
        {
            m_activeEffects.Remove(effectKey);
        }

        if (cts != null)
        {
            cts.Dispose();
        }

        if (ps != null && ps.gameObject != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.transform.SetParent(m_vfxRoot.transform);
            GetOrCreatePool(effectPrefab).Release(ps);
        }
    }

    public void StopEffect(Transform targetTransform, ParticleSystem effectPrefab)
    {
        if (targetTransform == null || effectPrefab == null) return;

        var effectKey = new EffectKey(targetTransform, effectPrefab);
        if (m_activeEffects.TryGetValue(effectKey, out var data))
        {
            data.Cts?.Cancel();
        }
    }

    public void StopAllEffectsOnTarget(Transform targetTransform)
    {
        if (targetTransform == null) return;

        m_tokensBuffer.Clear();
        foreach (var kvp in m_activeEffects)
        {
            if (kvp.Key.Target == targetTransform && kvp.Value.Cts != null)
            {
                m_tokensBuffer.Add(kvp.Value.Cts);
            }
        }

        for (int i = 0; i < m_tokensBuffer.Count; i++)
        {
            m_tokensBuffer[i].Cancel();
        }
        m_tokensBuffer.Clear();
    }

    public void PlayEffect(
        ParticleSystem effectPrefab,
        Transform targetTransform,
        float duration,
        float? detachAfter = null,
        bool stopEmittingOnDetach = true)
        => LaunchEffectAsync(effectPrefab, targetTransform, duration, detachAfter, stopEmittingOnDetach).Forget();

    public void PlayEffectAtTargetPosition(ParticleSystem effectPrefab, Transform targetTransform, float duration)
        => LaunchEffectUnparentedAsync(effectPrefab, targetTransform, duration).Forget();

    #region Helper

    public void PlayHitEffect(Transform target, float duration)
        => PlayEffect(ConfigVfx.VfxPrefabHit, target, duration);

    public void PlayEjectionEffect(Transform targetTransform, float duration)
        => PlayEffect(ConfigVfx.VfxPrefabEjection, targetTransform, duration);

    public void PlayAttackPlayerEffect(Transform playerTransform, float duration)
        => PlayEffect(ConfigVfx.VfxPrefabAttackPlayer, playerTransform, duration);

    public void PlayDashSparkEffect(Transform targetTransform, float duration, int combo, float? detachAfter = null, bool stopEmittingOnDetach = true)
        => PlayEffect(ConfigVfx.GetVfxDashSparkByComboIndex(combo), targetTransform, duration, detachAfter, stopEmittingOnDetach);

    public void PlayDashTrailEffect(Transform targetTransform, float duration, int combo, float? detachAfter = null, bool stopEmittingOnDetach = true)
        => PlayEffect(ConfigVfx.GetVfxDashTrailByComboIndex(combo), targetTransform, duration, detachAfter, stopEmittingOnDetach);

    public void PlayDashStartEffect(Transform targetTransform, float duration, float? detachAfter = null, bool stopEmittingOnDetach = true)
        => PlayEffect(ConfigVfx.VfxPrefabDashStart, targetTransform, duration, detachAfter, stopEmittingOnDetach);

    public void PlayDasherAttack(Transform targetTransform, float duration)
        => PlayEffect(ConfigVfx.VfxPrefabDasherAttack, targetTransform, duration);

    public void PlayChainSuccessEffect(Transform targetTransform, float duration)
        => PlayEffectAtTargetPosition(ConfigVfx.VfxPrefabChainInputSuccess, targetTransform, duration);

    public void PlayKillConfirmEffect(Transform targetTransform, float duration)
        => PlayEffectAtTargetPosition(ConfigVfx.VfxPrefabConfirmKill, targetTransform, duration);

    public void PlaySpawnEffect(Transform targetTransform, float duration)
        => PlayEffectAtTargetPosition(ConfigVfx.VfxPrefabSpawn, targetTransform, duration);

    public void PlayJumpEffect(Transform targetTransform, float duration)
        => PlayEffectAtTargetPosition(ConfigVfx.VfxPrefabJump, targetTransform, duration);

    #endregion
}