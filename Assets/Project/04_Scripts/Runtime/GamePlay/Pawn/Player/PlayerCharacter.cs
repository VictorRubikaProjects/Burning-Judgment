using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Event_Bus;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

public class PlayerCharacter : Actor, IBounceable
{
    public readonly struct DashContext
    {
        public readonly Vector3 Direction;
        public readonly float Distance;

        public DashContext(in Vector3 direction, float distance)
        {
            Direction = direction;
            Distance = distance;
        }
    }
    
    public struct PlayerPersistentData
    {
        public readonly float Stability;

        public PlayerPersistentData(float stability)
        {
            Stability = stability;
        }
    }

    #region Fields & Properties

    [Header("References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform weaponTransform;
    [SerializeField] private SpriteRenderer dashIndicatorSprite;
    [SerializeField] private RectTransform joystickRectT;
    [SerializeField] private GameObject helperUI;
    [field:SerializeField] public PlayerStaminaComponent StaminaComponent {get; private set;}
    [field: SerializeField] public DamagePopUp DamagePopUp { get; protected set; }
    [SerializeField] private JumpAsync jumpAsync;

    [Header("Aspect")]
    [SerializeField] private Material playerMaterial;
    [SerializeField] private SkinnedMeshRenderer playerRenderer;
    [field: SerializeField] public GameObject playerHud;
    [SerializeField] private Image damageImage;
    [SerializeField] private CanvasGroup glueAlpha;

    [Header("Config")]
    [SerializeField] private SO_PlayerStats baseStats;

    public PlayerControllerComponent Controller { get; private set; }
    public PlayerInputComponent Input { get; private set; }
    public PlayerAspectComponent Aspect { get; private set; }
    public HitGateComponent HitGate { get; private set; }
    public KnockbackComponent KnockBack { get; private set; }
    public GroundCheckComponent GroundCheck { get; private set; }
    public DashComponent Dash { get; private set; }
    public PlayerChainComponent Chain { get; private set; }
    public DashIndicatorComponent DashIndicator { get; private set; }
    
    public PlayerControlContext ControlContext { get; private set; } = PlayerControlContext.RoundCountdown;
    public PlayerActionPermissions ActionPermissions { get; private set; } = PlayerActionPermissions.FromContext(PlayerControlContext.RoundCountdown);
    
    public event Action<PlayerControlContext> OnControlContextChanged;

    public Vector3 MoveDir => m_currentDashContext.Direction;
    public Vector3 PendingKnockbackDirection => m_pendingKnockbackDirection;
    
    public float DashDistance => m_currentDashContext.Distance;
    public float PendingKnockbackForce => m_pendingKnockbackForce;
    public bool PendingHitDealsDamage { get; private set; } = true;
    
    public Transform WeaponTransform => weaponTransform;
    
    public string CurrentStateName => m_stateMachine?.GetCurrentState()?.ToString() ?? "None";

    public IState GetPlayerState() => m_stateMachine.GetCurrentState();

    private StateMachine m_stateMachine;
    private DashContext m_currentDashContext;

    private Vector3 m_pendingKnockbackDirection;
    
    private float m_pendingKnockbackForce;

    private bool m_wantsDash;
    private bool m_hitRequested;

    private PlayerIdleState m_playerIdleState;
    private PlayerDeathState m_playerDeathState;
    private PlayerDashState m_playerDashState;
    private PlayerHitState m_playerHitState;
    private PlayerFallState m_playerFallState;

    private EventBinding<ActorPushedEvent> m_playerPushedBinding;
    private EventBinding<FloorStartedEvent> m_floorStartedBinding;
    private EventBinding<RunEndedEvent> m_roundEndedBinding;
    
    private SO_PlayerStats m_runtimeStats;

    public SO_PlayerStats ActiveStats => m_runtimeStats ? m_runtimeStats : baseStats;
    
    public int BounceCount { get; private set; }

    private Tween m_tweenGlue;

    protected override void SetStability(float stability)
    {
        base.SetStability(stability);
        EventBus<PlayerStabilityUpdate>.Raise(new PlayerStabilityUpdate(stability));
    }

    #endregion

    #region Unity Lifecycle

    protected override void Awake()
    {
        base.Awake();
        InitializeStats();
        InitializeComponents();
        SetupStateMachine();
    }

    protected override void Start()
    {
        base.Start();
        RegisterActorComponents();
        ServiceLocator.Get<CameraService>().AddTarget(transform, 1f);
        damageImage.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        Input.OnJoystickRelease += HandleJoystickRelease;
        Input.OnChargeUpdate += HandleChargeUpdate;
        Input.OnChargeEnd += HandleChargeEnd;

        m_playerPushedBinding = new EventBinding<ActorPushedEvent>(HandleActorPushed);
        m_floorStartedBinding = new EventBinding<FloorStartedEvent>(HandleFloorStarted);
        m_roundEndedBinding = new EventBinding<RunEndedEvent>(HandleRunEnded);
            
        EventBus<ActorPushedEvent>.Register(m_playerPushedBinding);
        EventBus<FloorStartedEvent>.Register(m_floorStartedBinding);
        EventBus<RunEndedEvent>.Register(m_roundEndedBinding);
    }

    private void OnDisable()
    {
        Input.OnJoystickRelease -= HandleJoystickRelease;
        Input.OnChargeUpdate -= HandleChargeUpdate;
        Input.OnChargeEnd -= HandleChargeEnd;

        EventBus<ActorPushedEvent>.Unregister(m_playerPushedBinding);
        EventBus<FloorStartedEvent>.Unregister(m_floorStartedBinding);
        EventBus<RunEndedEvent>.Unregister(m_roundEndedBinding);
    }

    protected override void Update()
    {
        base.Update();
        m_stateMachine.Update();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        m_stateMachine.FixedUpdate();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (m_runtimeStats) Destroy(m_runtimeStats);
        if (m_tweenGlue.isAlive) m_tweenGlue.Stop();
    }

    #endregion

    #region Initialization Helpers

    private void InitializeStats()
    {
        AugmentService augmentService = ServiceLocator.Get<AugmentService>();
        AugmentDeltas deltas = augmentService != null ? augmentService.Total : default;

        if (augmentService == null)
        {
            Debug.LogError("Augment Service null in PlayerCharacter Awake");
        }

        m_runtimeStats = baseStats.CreateRuntimeCopy(deltas);
        
        SetStability(m_runtimeStats.Stability);
        
        StaminaComponent.Initialize(ActiveStats);
    }

    private void InitializeComponents()
    {
        GroundCheck = new GroundCheckComponent(this, transform, ActiveStats.GroundLayer, ActiveStats.GroundCheckHeight, ActiveStats.GroundCheckDistance);
        KnockBack = new KnockbackComponent(this, rb);
        HitGate = new HitGateComponent(this, ActiveStats.InvincibilityDuration);
        Dash = new DashComponent(this, rb, GroundCheck);
        Input = new PlayerInputComponent(this, ActiveStats, joystickRectT,helperUI);
        Controller = new PlayerControllerComponent(this, rb, ActiveStats);
        Aspect = new PlayerAspectComponent(this, playerMaterial, playerRenderer, ActiveStats);
        Chain = new PlayerChainComponent(this, ActiveStats);
        DashIndicator = new DashIndicatorComponent(this, dashIndicatorSprite,width:m_runtimeStats.DashAttackRadius * 5);
    }

    private void RegisterActorComponents()
    {
        AddActorComponent(GroundCheck);
        AddActorComponent(KnockBack);
        AddActorComponent(HitGate);
        AddActorComponent(Input);
        AddActorComponent(Controller);
        AddActorComponent(Aspect);
        AddActorComponent(Chain);
        AddActorComponent(DashIndicator);
    }

    private void SetupStateMachine()
    {
        m_stateMachine = new StateMachine();

        m_playerIdleState = new PlayerIdleState(this, animator, ActiveStats);
        m_playerDashState = new PlayerDashState(this, animator, ActiveStats);
        m_playerDeathState = new PlayerDeathState(this, animator, ActiveStats);
        m_playerHitState = new PlayerHitState(this, animator, ActiveStats);
        m_playerFallState = new PlayerFallState(this, animator, ActiveStats, rb);

        m_stateMachine.AddTransition(m_playerIdleState, m_playerDashState, new FuncPredicate(() => m_wantsDash));
        m_stateMachine.AddTransition(m_playerDashState, m_playerIdleState, new FuncPredicate(() => m_playerDashState.IsFinished));
        m_stateMachine.AddTransition(m_playerHitState, m_playerIdleState, new FuncPredicate(() => m_playerHitState.IsFinished));

        m_stateMachine.AddAnyTransition(m_playerDeathState, new FuncPredicate(() => m_isDead));
        m_stateMachine.AddAnyTransition(m_playerHitState, new FuncPredicate(() => m_hitRequested));
        m_stateMachine.AddAnyTransition(m_playerFallState, new FuncPredicate(() => !GroundCheck.IsGrounded()));

        m_stateMachine.SetState(m_playerIdleState);
    }

    #endregion

    #region Input Handlers

    private void HandleJoystickRelease(Vector2 dir, float ratio)
    {
        if (!CanAct()) return;
        
        Vector3 moveDir = ToWorldDirection(in dir);
        
        float distance = ComputeDashDistance(ratio);
        
        m_currentDashContext = new DashContext(in moveDir, distance);

        if (m_stateMachine.GetCurrentState() is PlayerDashState dashState)
        {
            dashState.UpdateDashParameters(moveDir, distance);
        }
        else
        {
            RequestDash();
        }
    }

    private void HandleChargeUpdate(Vector2 dir, float ratio)
    {
        if (dir == Vector2.zero || !CanAct())
        {
            DashIndicator.Hide();
            return;
        }

        Vector3 direction = ToWorldDirection(in dir);
        Vector3 origin = FeetTransform.position;
        float distance = ComputeDashDistance(ratio);

        TryRaycastObstacle(in origin, in direction, ref distance);

        Vector3 targetPos = origin + direction * distance;
        
        DashIndicator.Show(origin, targetPos);
    }

    private void HandleChargeEnd() => DashIndicator.Hide();

    #endregion

    #region Event Bus Handlers

    private void HandleActorPushed(ActorPushedEvent e)
    {
        if (e.Target != this) return;
        if (m_stateMachine.GetCurrentState() is PlayerHitState || !HitGate.CanTakeDamage()) return;

        m_pendingKnockbackDirection = e.Direction;
        m_pendingKnockbackForce = KnockbackUtility.CalculateKnockbackDistance(e.Force, ActiveStats.Weight, ActiveStats.DefaultScaling, GetStability());
        SetStability(KnockbackUtility.CalculateNewStability(e.Destabilization, e.Force, ActiveStats.Weight, GetStability()));
        RequestHit();
        DamagePopUp.Show(m_pendingKnockbackForce, TransformCache.position);
    }

    #endregion

    #region Public State Control

    public void RequestDash() => m_wantsDash = true;
    public void ConsumeDashRequest() => m_wantsDash = false;
    public void RequestHit() => m_hitRequested = true;
    public void ConsumeHitRequest()
    {
        m_hitRequested = false;
        PendingHitDealsDamage = true;
    }

    public void SetIdle() => m_stateMachine.SetState(m_playerIdleState);
    public void ResetDashDistance() => m_currentDashContext = new DashContext(m_currentDashContext.Direction, ActiveStats.DashMaxDistance);

    public override void Kill()
    {
        if (m_isDead) return;
        m_isDead = true;
        playerHud.SetActive(false);
        ServiceLocator.Get<CameraService>().RemoveTarget(transform);
        ServiceLocator.Get<GameService>().EndRun();
    }

    #endregion

    #region Pure Utilities

    public bool IsPreviousStateDash() => m_stateMachine.GetPreviousState() == m_playerDashState;
    public bool HasHitInDashState() => m_playerDashState.HasHit;

    private bool CanAct() => m_stateMachine.GetCurrentState() is not (PlayerHitState or PlayerFallState or PlayerDeathState);

    private float ComputeDashDistance(float ratio) => ActiveStats.DashMaxDistance * Mathf.Clamp01(ratio);

    private static Vector3 ToWorldDirection(in Vector2 dir) => new(dir.x, 0f, dir.y);

    private bool TryRaycastObstacle(in Vector3 origin, in Vector3 direction, ref float distance)
    {
        if (!Physics.Raycast(origin + Vector3.up * 0.5f, direction, out RaycastHit hit, distance,
                ActiveStats.ObstacleLayer, QueryTriggerInteraction.Ignore)) return false;
        distance = hit.distance;
        return true;
    }
    
    public void SetPersistentData(PlayerPersistentData data)
    {
        SetStability(data.Stability);
    }

    public PlayerPersistentData GetPersistentData() => new(GetStability());
    public float GetRuntimeStability() => ActiveStats.Stability;
    
    public void SetControlContext(PlayerControlContext context)
    {
        ControlContext = context;
        ActionPermissions = PlayerActionPermissions.FromContext(context);
        OnControlContextChanged?.Invoke(context);
    }
    
    private void HandleFloorStarted(FloorStartedEvent e) => SetControlContext(PlayerControlContext.RoundGameplay);
    
    private void HandleRunEnded(RunEndedEvent e) => SetControlContext(PlayerControlContext.RoundLose);

    #endregion

    private void OnDrawGizmos()
    {
        if (ActiveStats != null)
        {
            Gizmos.color = Color.red;
            
            Gizmos.DrawWireSphere(
                transform.position+ transform.forward * ActiveStats.DashAttackOffset,
                ActiveStats.DashAttackRadius);
            
            Gizmos.color = Color.yellow;
            
            Gizmos.DrawWireSphere(
                transform.position + transform.forward * ActiveStats.DashStrikeOffset,
                ActiveStats.DashStrikeRadius);
        }
    }

    #region IBounceable Implementation
    
    public void OnBounced(Vector3 direction, float distance)
    {
        BounceCount++;

        if (m_stateMachine.GetCurrentState() is PlayerHitState hitState)
        {
            hitState.Relaunch(direction, distance);
            return;
        }

        m_pendingKnockbackDirection = direction;
        m_pendingKnockbackForce = distance;
        PendingHitDealsDamage = false;
        RequestHit();
    }

    public bool CanBounce() => m_stateMachine.GetCurrentState() is PlayerHitState;

    #endregion

    public async UniTask DoDamageImageAsync(float duration, CancellationToken cts)
    {
        damageImage.gameObject.SetActive(true);

        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(duration),cancellationToken : cts);
            damageImage.gameObject.SetActive(false);
        }
        catch(OperationCanceledException)
        {
            damageImage.gameObject.SetActive(false);
        }
    }

    public void GlueUiEffect(bool enter)
    {
        if (m_tweenGlue.isAlive) m_tweenGlue.Stop();
        float targetAlpha = enter ? 1 : 0;
        float duration = 0.25f;
        m_tweenGlue = Tween.Alpha(glueAlpha, targetAlpha, duration,Ease.OutExpo);
    }

    public async UniTask JumpAsync(CancellationToken cancellationToken = default)
    {
        if (jumpAsync == null) return;

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            destroyCancellationToken,
            cancellationToken);

        try
        {
            await jumpAsync.ExecuteAsync(linkedCts.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            jumpAsync.StopJump();
            throw;
        }
        catch (OperationCanceledException) {}
    }
}