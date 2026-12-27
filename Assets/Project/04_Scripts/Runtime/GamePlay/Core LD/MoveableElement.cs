using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class MoveableElement : StrikeableElement, IBounceable
{
    [SerializeField] protected Rigidbody rb;

    protected SO_MoveableElement MoveableData => GetData<SO_MoveableElement>();
    protected KnockbackComponent KnockbackComponent { get; private set; }
    protected GroundCheckComponent GroundCheckComponent { get; private set; }
    protected StrikeContext CurrentContext { get; private set; }
    protected Vector3 MoveDirection { get; private set; }
    protected bool IsPushed { get; private set; }

    private bool m_hasFallen;

    public int BounceCount { get; private set; }

    protected override void Awake()
    {
        base.Awake();

        LayerMask groundLayer = MoveableData != null ? MoveableData.GroundLayer : default;
        KnockbackComponent = new KnockbackComponent(null, rb);
        GroundCheckComponent = new GroundCheckComponent(null, transform, groundLayer, 1, 2f);

        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        OnStrike += HandleStruck;
    }

    protected virtual void OnDestroy() => OnStrike -= HandleStruck;

    protected virtual void Update()
    {
        if (!m_hasFallen && !GroundCheckComponent.IsGrounded())
        {
            m_hasFallen = true;
            OnGroundLost();
        }
    }

    protected virtual void OnGroundLost()
    {
        rb.isKinematic = false;
        rb.useGravity = true;
        DestroyAfterFallAsync(this.GetCancellationTokenOnDestroy()).Forget();
    }

    private async UniTaskVoid DestroyAfterFallAsync(CancellationToken token)
    {
        try
        {
            float delay = MoveableData != null ? MoveableData.FallDestroyDelay : 1f;
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token);

            if (this != null && gameObject != null)
            {
                Destroy(gameObject);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    protected virtual void HandleStruck(StrikeContext context)
    {
        if (IsPushed) return;

        CurrentContext = context;
        Vector3 dir = context.Direction;
        dir.y = 0f;
        MoveDirection = dir.normalized;

        OnStruckAsync().Forget();
    }

    private async UniTaskVoid OnStruckAsync()
    {
        IsPushed = true;

        float duration = MoveableData != null ? MoveableData.PushDuration : 0.3f;
        float distance = MoveableData != null ? MoveableData.PushDistance : 6f;
        AnimationCurve curve = MoveableData != null ? MoveableData.AnimationCurve : null;
        LayerMask obstacleMask = MoveableData != null ? MoveableData.ObstacleMask : default;

        await KnockbackComponent.HitAsync(CurrentContext.Direction, duration, distance, curve, obstacleMask);
        IsPushed = false;
    }

    public virtual void OnBounced(Vector3 direction, float distance)
    {
        BounceCount++;
        IsPushed = false;

        float fallbackDistance = MoveableData != null ? MoveableData.BounceDistance : 5f;
        HandleStruck(new StrikeContext(transform.position, direction, distance > 0f ? distance : fallbackDistance, 0f));
    }

    public virtual bool CanBounce() => IsPushed;

    private void OnDrawGizmosSelected()
    {
        GroundCheckComponent?.OnDrawGizmosSelected();
    }
}