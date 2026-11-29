using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class MoveableElement : StrikeableElement, IBounceable
{
    [SerializeField] protected Rigidbody rb;
    [SerializeField] protected LayerMask obstacleMask;
    [SerializeField] protected LayerMask groundLayer;
    [SerializeField] protected AnimationCurve animationCurve;
    [SerializeField] protected float pushDuration = 0.3f;
    [SerializeField] protected float pushDistance = 6f;
    [SerializeField] protected float bounceDistance = 5f;
    [SerializeField] protected float fallDestroyDelay = 1f;

    protected KnockbackComponent KnockbackComponent { get; private set; }
    protected GroundCheckComponent GroundCheckComponent { get; private set; }
    protected StrikeContext CurrentContext { get; private set; }
    protected Vector3 MoveDirection { get; private set; }
    protected bool IsPushed { get; private set; }

    private bool m_hasFallen;

    public int BounceCount { get; private set; }

    protected virtual void Awake()
    {
        KnockbackComponent = new KnockbackComponent(null, rb);
        GroundCheckComponent = new GroundCheckComponent(null, transform, groundLayer, 0, 2f);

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
            await UniTask.Delay(TimeSpan.FromSeconds(fallDestroyDelay), cancellationToken: token);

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
        await KnockbackComponent.HitAsync(CurrentContext.Direction, pushDuration, pushDistance, animationCurve, obstacleMask);
        IsPushed = false;
    }

    public virtual void OnBounced(Vector3 direction, float distance)
    {
        BounceCount++;
        IsPushed = false;
        HandleStruck(new StrikeContext(transform.position, direction, distance > 0f ? distance : bounceDistance, 0f));
    }

    public virtual bool CanBounce() => IsPushed;
}