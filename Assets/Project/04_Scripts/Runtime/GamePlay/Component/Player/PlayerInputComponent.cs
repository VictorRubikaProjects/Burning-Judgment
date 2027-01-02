using System;
using Event_Bus;
using UnityEngine;
using UnityEngine.InputSystem;

public delegate void DirectionRatioHandler(Vector2 direction, float ratio);

public class PlayerInputComponent : ActorComponent
{
    private const float DefaultHelperDelaySeconds = 4f;

    private readonly SO_PlayerStats m_stats;
    private readonly RectTransform m_joystickTransform;
    private readonly CanvasGroup m_joystickGroup;
    private readonly Vector2 m_joystickRestPosition;
    private readonly GameObject m_helperInputUI;

    private PlayerActions m_inputActions;

    private Vector2 m_touchStartPosition;
    private Vector2 m_lastDirection;

    private float m_touchStartTime;
    private float m_idleTimer;

    private bool m_isTouching;
    private bool m_isJoystickVisible;
    private bool m_isStickEngaged;
    private bool m_isCharging;

    private bool m_isUIHidden;
    private bool m_isHelperUIHidden;

    public event DirectionRatioHandler OnJoystickRelease;
    public event DirectionRatioHandler OnChargeUpdate;
    public event DirectionRatioHandler OnSwipe;
    public event Action OnChargeEnd;
    public event Action OnChargeStarted;
    public event Action OnTouchPressed;
    public event Action OnHoldConfirmed;
    public event Action OnTouchReleased;

    private readonly PlayerCharacter m_pc;

    private bool m_isEnable;

    private readonly EventBinding<OnGameStateUpdate> m_eventBindingStateUpdate;

    private readonly SaveService m_saveService;

    public PlayerInputComponent(
        Actor owner,
        SO_PlayerStats stats,
        RectTransform joystickTransform,
        GameObject helperInputUI) : base(owner)
    {
        m_pc = owner as PlayerCharacter;
        m_stats = stats;
        m_joystickTransform = joystickTransform;
        m_joystickRestPosition = joystickTransform.position;
        m_helperInputUI = helperInputUI;

        m_joystickGroup = joystickTransform.TryGetComponent(out CanvasGroup group)
            ? group
            : joystickTransform.gameObject.AddComponent<CanvasGroup>();

        SetJoystickVisible(false);
        SetHelperUIVisible(false);

        if (m_pc != null)
        {
            m_pc.OnControlContextChanged += OnControlContextChanged;
        }

        m_eventBindingStateUpdate = new EventBinding<OnGameStateUpdate>(OnGameStateUpdated);
        EventBus<OnGameStateUpdate>.Register(m_eventBindingStateUpdate);

        m_saveService = ServiceLocator.Get<SaveService>();
    }

    public override void Initialize()
    {
        SetupInput();
        bool canInput = m_pc != null && PlayerActionPermissions.FromContext(m_pc.ControlContext).InputAvailable;
        SetInputEnabled(canInput);
        SetHelperUIVisible(ServiceLocator.Get<GameService>().CurrentFloor <= 1);
    }

    public override void Dispose()
    {
        StopInput();
        ResetIdleTimer();

        if (m_pc != null)
        {
            m_pc.OnControlContextChanged -= OnControlContextChanged;
        }
        EventBus<OnGameStateUpdate>.Unregister(m_eventBindingStateUpdate);
    }

    private void SetupInput()
    {
        if (m_inputActions != null) return;

        m_inputActions = new PlayerActions();

        m_inputActions.Gameplay.Touch.started += OnTouchStarted;
        m_inputActions.Gameplay.Touch.canceled += OnTouchCanceled;

        m_inputActions.Gameplay.Move.started += OnMoveStarted;
        m_inputActions.Gameplay.Move.performed += OnMovePerformed;
        m_inputActions.Gameplay.Move.canceled += OnMoveCanceled;

        m_inputActions.Gameplay.Disable();
        m_isEnable = false;
    }

    private void StopInput()
    {
        if (m_inputActions == null) return;

        SetInputEnabled(false);

        m_inputActions.Gameplay.Touch.started -= OnTouchStarted;
        m_inputActions.Gameplay.Touch.canceled -= OnTouchCanceled;

        m_inputActions.Gameplay.Move.started -= OnMoveStarted;
        m_inputActions.Gameplay.Move.performed -= OnMovePerformed;
        m_inputActions.Gameplay.Move.canceled -= OnMoveCanceled;

        m_inputActions.Dispose();
        m_inputActions = null;
    }

    private void SetInputEnabled(bool enabled)
    {
        if (m_inputActions == null || m_isEnable == enabled) return;

        m_isEnable = enabled;

        if (enabled)
        {
            m_inputActions.Gameplay.Enable();
        }
        else
        {
            m_inputActions.Gameplay.Disable();
            m_isTouching = false;
            m_isCharging = false;
            m_isJoystickVisible = false;
            m_isStickEngaged = false;
            m_joystickGroup.alpha = 0f;
            m_joystickTransform.position = m_joystickRestPosition;
        }
    }

    public override void Update()
    {
        ShowJoystickAfterHold();
        UpdateHelperTimer();

        if (!m_isCharging) return;

        OnChargeUpdate?.Invoke(m_lastDirection, GetChargeRatio());
    }

    private void UpdateHelperTimer()
    {
        if (m_isHelperUIHidden)
        {
            ResetIdleTimer();
            return;
        }
        
        if (m_isTouching || m_isCharging) return;

        m_idleTimer += Time.unscaledDeltaTime;

        if (m_idleTimer >= DefaultHelperDelaySeconds)
        {
            SetHelperUIVisible(true);
        }
    }

    private void ResetIdleTimer()
    {
        m_idleTimer = 0f;
        SetHelperUIVisible(false);
        Debug.Log("Reset Idle Timer");
    }

    private void SetHelperUIVisible(bool visible)
    {
        if (m_helperInputUI == null) return;
        if (m_helperInputUI.activeSelf == visible) return;

        m_helperInputUI.SetActive(visible);
    }

    private void OnTouchStarted(InputAction.CallbackContext context)
    {
        ResetIdleTimer();

        m_touchStartPosition = m_inputActions.Gameplay.Position.ReadValue<Vector2>();
        m_joystickTransform.position = m_touchStartPosition;

        m_touchStartTime = Time.unscaledTime;
        m_isTouching = true;
        m_isStickEngaged = false;

        SetJoystickVisible(false);

        OnTouchPressed?.Invoke();
    }

    private void OnTouchCanceled(InputAction.CallbackContext context)
    {
        m_isTouching = false;
        SetJoystickVisible(false);
        m_joystickTransform.position = m_joystickRestPosition;

        if (m_isCharging)
        {
            m_isCharging = false;

            if (m_lastDirection != Vector2.zero)
            {
                OnJoystickRelease?.Invoke(m_lastDirection, GetChargeRatio());
            }

            OnChargeEnd?.Invoke();
        }
        else if (!m_isStickEngaged)
        {
            TryEmitSwipe();
        }

        OnTouchReleased?.Invoke();
    }

    private void ShowJoystickAfterHold()
    {
        if (m_isUIHidden) return;
        if (!m_isTouching || m_isJoystickVisible) return;
        if (touchElapsed < m_stats.MaxSwipeDuration) return;

        SetJoystickVisible(true);
        OnHoldConfirmed?.Invoke();
    }

    private void SetJoystickVisible(bool visible)
    {
        m_isJoystickVisible = visible;
        m_joystickGroup.alpha = visible ? 1f : 0f;
    }

    private float touchElapsed => Time.unscaledTime - m_touchStartTime;

    private void TryEmitSwipe()
    {
        Vector2 currentPosition = m_inputActions.Gameplay.Position.ReadValue<Vector2>();
        Vector2 swipeVector = currentPosition - m_touchStartPosition;

        bool isQuickEnough = touchElapsed <= m_stats.MaxSwipeDuration;

        if (!isQuickEnough) return;

        float ratio = Mathf.Clamp01(swipeVector.magnitude / m_stats.MaxSwipeDistance);

        ResetIdleTimer();
        OnSwipe?.Invoke(swipeVector.normalized, ratio);
    }

    private void OnMoveStarted(InputAction.CallbackContext context)
    {
        if (!m_isJoystickVisible) return;

        ResetIdleTimer();
        BeginCharge();
    }

    private void OnMovePerformed(InputAction.CallbackContext context)
    {
        if (!m_isJoystickVisible) return;

        Vector2 stickValue = context.ReadValue<Vector2>();

        if (stickValue.magnitude < m_stats.MinStickMagnitude) return;

        ResetIdleTimer();

        if (!m_isStickEngaged) EngageStick();
        if (!m_isCharging) BeginCharge();

        Vector2 direction = stickValue.normalized;

        m_lastDirection = m_saveService.Settings.IsInvertedStick ? -direction : direction;
    }

    private void OnMoveCanceled(InputAction.CallbackContext context)
    {
        if (!m_isCharging) return;

        m_lastDirection = Vector2.zero;
    }

    private void BeginCharge()
    {
        m_isCharging = true;
        m_lastDirection = Vector2.zero;
    }

    private void EngageStick()
    {
        m_isStickEngaged = true;

        OnChargeStarted?.Invoke();
    }

    private float GetChargeRatio()
    {
        Vector2 currentPosition = m_inputActions.Gameplay.Position.ReadValue<Vector2>();
        float stretchMagnitude = (currentPosition - m_touchStartPosition).magnitude;
        float ratio = stretchMagnitude / m_stats.MaxSwipeDistance;

        return Mathf.Clamp(ratio, m_stats.MinChargeRatio, 1f);
    }

    private void OnControlContextChanged(PlayerControlContext context)
    {
        SetInputEnabled(PlayerActionPermissions.FromContext(context).InputAvailable);
    }

    private void OnGameStateUpdated(OnGameStateUpdate e)
    {
        m_isUIHidden = GameService.ShouldHideUIGameplay(e.NewState)
                       || e.NewState is GameService.GameState.Pause;

        if (m_isUIHidden) SetJoystickVisible(false);

        m_isHelperUIHidden = m_isUIHidden;

        if (ServiceLocator.Get<GameService>().CurrentFloor <= 1 && e.NewState is 
                (GameService.GameState.GameplayStarted or GameService.GameState.GameplayNotStarted))
        {
            m_isHelperUIHidden = false;
            return;
        }

        if (m_isHelperUIHidden) ResetIdleTimer();
    }
}
