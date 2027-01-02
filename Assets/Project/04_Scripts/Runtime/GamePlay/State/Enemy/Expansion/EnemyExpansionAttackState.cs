using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Event_Bus;
using UnityEngine;
using Object = UnityEngine.Object;

public class EnemyExpansionAttackState : EnemyBaseState
{
    private const float MinChargeDuration = 0.01f;
    private const float ChargeCrossFadeDuration = 0.1f;
    private const float MinDirectionDistance = 0.01f;
    private const float VfxDestroyDelay = 1f;

    public bool IsFinished { get; private set; }
    public bool FinishedAttacking { get; private set; }

    private readonly EnemyExpansion m_expansion;
    private readonly Collider[] m_strikeHits = new Collider[4];

    private CancellationTokenSource m_cts;
    private CameraService m_cameraService;
    private ParticleSystem m_chargeVfx;

    public EnemyExpansionAttackState(EnemyExpansion owner) : base(owner)
    {
        m_expansion = owner;
    }

    public override void OnEnter()
    {
        base.OnEnter();

        IsFinished = false;
        FinishedAttacking = false;

        m_cts = new CancellationTokenSource();

        float safeDuration = Mathf.Max(MinChargeDuration, m_expansion.Stats.ChargeDuration);

        if (Owner.Animator != null)
        {
            Owner.Animator.speed = 1f / safeDuration;
            Owner.Animator.CrossFadeInFixedTime(ChargeAttackHash, ChargeCrossFadeDuration);
        }

        AttackAsync(safeDuration, m_cts.Token).Forget();
    }

    public override void OnExit()
    {
        base.OnExit();

        m_cts?.Cancel();
        m_cts?.Dispose();
        m_cts = null;

        if (Owner.Animator != null)
        {
            Owner.Animator.speed = 1f;
        }

        if (m_chargeVfx != null)
        {
            Object.Destroy(m_chargeVfx.gameObject, FinishedAttacking ? VfxDestroyDelay : 0);
            m_chargeVfx = null;
        }
    }

    private async UniTask AttackAsync(float duration, CancellationToken token)
    {
        StartChargeFeedback(duration);

        bool canceled = await UniTask
            .Delay(
                TimeSpan.FromSeconds(duration),
                cancellationToken: token,
                ignoreTimeScale: false)
            .SuppressCancellationThrow();

        if (canceled) return;

        if (Owner.Animator != null)
        {
            Owner.Animator.speed = 1f;
            Owner.Animator.CrossFadeInFixedTime(AttackHash, 0f);
        }

        ExecuteStrike();
        FinishedAttacking = true;
        IsFinished = true;
    }

    private void ExecuteStrike()
    {
        m_expansion.ConsumeAttackRequest();

        Vector3 center = m_expansion.TransformCache.position;

        int count = Physics.OverlapSphereNonAlloc(
            center,
            m_expansion.Stats.AttackRadius,
            m_strikeHits,
            m_expansion.Stats.PlayerLayer,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            PlayerCharacter player = m_strikeHits[i].GetComponentInParent<PlayerCharacter>();
            if (!player) continue;

            Vector3 offset = player.transform.position - center;
            offset.y = 0f;
            float distance = offset.magnitude;

            Vector3 direction = distance > MinDirectionDistance
                ? offset / distance
                : m_expansion.TransformCache.forward;

            float multiplier = m_expansion.Stats.GetFalloffMultiplier(distance);

            EventBus<ActorPushedEvent>.Raise(new ActorPushedEvent(
                player,
                direction,
                m_expansion.Stats.PushForce * multiplier,
                m_expansion.Stats.Destabilization,
                m_expansion.TransformCache.position,
                m_expansion.Stats.ComboPlayerDecrease));

            break;
        }

        m_cameraService ??= ServiceLocator.Get<CameraService>();
        m_cameraService?.Shake();
    }

    private void StartChargeFeedback(float duration)
    {
        if (m_expansion.VfxAttack == null || m_expansion.FeetTransform == null)
            return;

        m_chargeVfx = Object.Instantiate(
            m_expansion.VfxAttack,
            m_expansion.FeetTransform.position,
            Quaternion.identity
        );

        m_chargeVfx.transform.localScale = Vector3.one * m_expansion.Stats.AttackRadius;

        m_chargeVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ConfigureChildParticle(m_chargeVfx, 0, duration);
        ConfigureChildParticle(m_chargeVfx, 1, duration);

        m_chargeVfx.Play(true);
    }

    private static void ConfigureChildParticle(ParticleSystem root, int childIndex, float targetDuration)
    {
        if (childIndex < 0 || childIndex >= root.transform.childCount)
            return;

        if (!root.transform.GetChild(childIndex).TryGetComponent(out ParticleSystem child))
            return;

        ParticleSystem.MainModule main = child.main;
        main.duration = targetDuration;
        main.startLifetime = targetDuration;
    }
}