using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class PlayerDashState : PlayerBaseState
{
    private const float MinSafeSpeed = 0.01f;
    private const float AttackPlayerEffectDuration = 0.5f;

    private readonly AudioService m_audioService;
    private readonly CameraService m_cameraService;
    private readonly FxService m_fxService;

    private CancellationTokenSource m_ctsDash;
    private Vector3 m_direction;
    private int m_enterChainCount;

    public bool IsFinished { get; private set; }
    public bool HasHit { get; private set; }
    public bool IsExhaustedDash { get; private set; }

    public PlayerDashState(PlayerCharacter owner, Animator animator, SO_PlayerStats playerStats)
        : base(owner, animator, playerStats, playerStats.DashAnimation)
    {
        m_audioService = ServiceLocator.Get<AudioService>();
        m_cameraService = ServiceLocator.Get<CameraService>();
        m_fxService = ServiceLocator.Get<FxService>();
    }

    public override void OnEnter()
    {
        HasHit = false;
        m_owner.ConsumeDashRequest();
        StartDash(m_owner.MoveDir, m_owner.DashDistance);
    }

    public override void OnExit()
    {
        StopDash(markFinished: false);
        m_owner.ResetDashDistance();
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        HandleDashStrike();
    }

    public void UpdateDashParameters(Vector3 newDirection, float newDistance)
    {
        HasHit = false;
        StartDash(newDirection, newDistance);
    }

    private void StartDash(Vector3 direction, float distance)
    {
        StopDash(markFinished: false);

        IsFinished = false;
        m_direction = direction;
        m_enterChainCount = m_owner.Chain.ChainCount;
        m_ctsDash = new CancellationTokenSource();

        bool hasStamina = m_owner.StaminaComponent.TryDash();
        IsExhaustedDash = !hasStamina;

        float effectiveSpeed = m_stats.GetEffectiveDashSpeed(hasStamina);
        float effectiveDistance = hasStamina
            ? distance
            : distance * m_stats.EmptyStaminaDashDistanceMultiplier;

        RunDashAsync(direction, effectiveDistance, effectiveSpeed, m_ctsDash.Token).Forget();
    }

    private void StopDash(bool markFinished)
    {
        if (m_ctsDash != null)
        {
            m_ctsDash.Cancel();
            m_ctsDash.Dispose();
            m_ctsDash = null;
        }

        StopDashVfx();

        if (markFinished)
        {
            IsFinished = true;
        }
    }

    private void StopDashVfx()
    {
        var sparkPrefab = m_fxService.ConfigVfx.GetVfxDashSparkByComboIndex(m_enterChainCount);
        m_fxService.StopEffect(m_owner.WeaponTransform, sparkPrefab);
    }

    private async UniTaskVoid RunDashAsync(Vector3 direction, float distance, float rawSpeed, CancellationToken token)
    {
        if (token.IsCancellationRequested) return;

        float speed = Mathf.Max(rawSpeed, MinSafeSpeed);
        float safeDistance = Mathf.Max(distance, 0f);
        float duration = safeDistance / speed;

        PlayAnimation(DashHash);

        m_audioService.PlaySfx(m_audioService.Bank.PlayerDashEvent, m_owner.TransformCache.position);
        PlayDashVfx(duration);

        try
        {
            await m_owner.Dash.DashAsync(direction, token, duration, safeDistance, m_stats.DashCurve, m_stats.ObstacleLayer);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (token.IsCancellationRequested) return;

        StopDashVfx();
        IsFinished = true;
    }

    private void PlayDashVfx(float duration)
    {
        if (!IsExhaustedDash)
        {
            m_fxService.PlayDashSparkEffect(m_owner.WeaponTransform, duration, m_enterChainCount);
        }

        m_fxService.PlayDashTrailEffect(m_owner.FeetTransform, duration, m_enterChainCount, 0.3f, false);
        m_fxService.PlayDashStartEffect(m_owner.TransformCache, duration);
    }

    private PlayerControllerComponent.StrikeData CreateAttackData(float forceMultiplier)
    {
        return new PlayerControllerComponent.StrikeData(
            m_stats.DashAttackRadius,
            m_stats.DashAttackLayer,
            m_stats.DashAttackOffset,
            true,
            forceMultiplier);
    }

    private PlayerControllerComponent.StrikeData CreateStrikeData(float forceMultiplier)
    {
        return new PlayerControllerComponent.StrikeData(
            m_stats.DashStrikeRadius,
            m_stats.DashStrikeLayer,
            m_stats.DashStrikeOffset,
            false,
            forceMultiplier);
    }

    private void HandleDashStrike()
    {
        if (HasHit || !m_owner.Dash.IsDashing) return;

        float forceMultiplier = m_owner.Chain.GetForceMultiplier;

        StrikeResult resultAttack = m_owner.Controller.TryStrike(CreateAttackData(forceMultiplier), m_direction);
        StrikeResult resultStrike = resultAttack.Accepted
            ? StrikeResult.Ignored
            : m_owner.Controller.TryStrike(CreateStrikeData(forceMultiplier), m_direction);

        if (!resultAttack.Accepted && !resultStrike.Accepted) return;

        HasHit = true;

        PlayAttackAnimation();
        StopDashVfx();

        if (resultAttack.AllowsChain)
        {
            m_owner.Chain.IncrementChain();
        }

        m_fxService.PlayAttackPlayerEffect(m_owner.TransformCache, AttackPlayerEffectDuration);
        m_cameraService.Shake();
        m_fxService.HitStop();
        m_audioService.PlaySfx(m_audioService.Bank.PlayerAttackEvent, m_owner.TransformCache.position);

        if (resultAttack is { Accepted: true, CancelsDash: true } ||
            resultStrike is { Accepted: true, CancelsDash: true })
        {
            StopDash(markFinished: true);
        }
    }
}