using System;
using Cysharp.Threading.Tasks;
using Event_Bus;
using UnityEngine;

public class Rock : StrikeableElement, IBounceable
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private AnimationCurve animationCurve;
    [SerializeField] private float pushDuration = 0.3f;
    [SerializeField] private float pushDistance = 6f;
    [SerializeField] private float strikeRadius = 1.5f;
    [SerializeField] private float actorPushForce = 100f;
    [SerializeField] [Range(-1f, 1f)] private float minForwardDot = 0.2f;
    [SerializeField] private float bounceDistance = 5f;

    private KnockbackComponent m_knockbackComponent;
    private GroundCheckComponent m_groundCheckComponent;
    
    private StrikeContext m_context;
    private Vector3 m_moveDirection;
    private bool m_isPushed;

    private readonly Collider[] m_strikeHits = new Collider[30];

    private void Awake()
    {
        m_knockbackComponent = new KnockbackComponent(null, rb);
        m_groundCheckComponent = new GroundCheckComponent(null, transform,groundLayer, 0, 2f);

        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        OnStrike += OnStruckRock;
    }

    private void OnDestroy() => OnStrike -= OnStruckRock;

    private void FixedUpdate() => HandleMoveStrike();

    private void Update()
    {
        if (!m_groundCheckComponent.IsGrounded())
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }

    private void OnStruckRock(StrikeContext context)
    {
        if (m_isPushed) return;
        
        m_context = context;
        m_moveDirection = context.Direction;
        m_moveDirection.y = 0f;
        m_moveDirection.Normalize();
        OnStruckRockAsync().Forget();
    }

    private async UniTaskVoid OnStruckRockAsync()
    {
        m_isPushed = true;
        await m_knockbackComponent.HitAsync(m_context.Direction, pushDuration, pushDistance, animationCurve, obstacleMask);
        m_isPushed = false;
    }

    private void HandleMoveStrike()
    {
        if (!m_isPushed) return;

        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            strikeRadius,
            m_strikeHits,
            targetLayer,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Actor actor = m_strikeHits[i].GetComponentInParent<Actor>();
            if (actor == null) continue;

            Vector3 toActor = actor.transform.position - transform.position;
            toActor.y = 0f;

            Vector3 direction = toActor.normalized;
            if (Vector3.Dot(m_moveDirection, direction) < minForwardDot) continue;

            EventBus<ActorPushedEvent>.Raise(new ActorPushedEvent(
                actor,
                direction,
                actorPushForce,
                0,
                transform.position));
        }
    }

    public int BounceCount { get; private set; }

    public void OnBounced(Vector3 direction, float distance)
    {
        m_isPushed = false;
        OnStruckRock(new StrikeContext(transform.position, direction, bounceDistance, 0f));
    }

    public bool CanBounce() => m_isPushed;
}