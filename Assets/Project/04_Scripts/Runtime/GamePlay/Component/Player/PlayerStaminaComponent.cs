using Event_Bus;
using UnityEngine;

public class PlayerStaminaComponent : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private StaminaUI staminaUI;
    [SerializeField] private PlayerCharacter pc;

    private SO_PlayerStats m_stats;
    private bool m_isInitialized;

    private EventBinding<EnemyPushedConfirmed> m_bindActorPushedEvent;
    private EventBinding<EnemyDiedEvent> m_bindEnemyDiedEvent;
    private EventBinding<OnGameStateUpdate> m_eventBindingGameState;

    public float Stamina { get; private set; }
    public bool CanDash => m_stats != null && Stamina >= m_stats.DashStaminaCost;

    public void Initialize(SO_PlayerStats stats)
    {
        m_stats = stats;
        Stamina = m_stats.MaxStamina;
        m_isInitialized = true;
        RefreshUI();
    }

    private void OnEnable()
    {
        m_bindActorPushedEvent = new EventBinding<EnemyPushedConfirmed>(OnEnemyPush);
        m_bindEnemyDiedEvent = new EventBinding<EnemyDiedEvent>(OnEnemyDied);
        m_eventBindingGameState = new EventBinding<OnGameStateUpdate>(OnGameStateUpdated);

        EventBus<EnemyPushedConfirmed>.Register(m_bindActorPushedEvent);
        EventBus<EnemyDiedEvent>.Register(m_bindEnemyDiedEvent);
        EventBus<OnGameStateUpdate>.Register(m_eventBindingGameState);
    }

    private void OnDisable()
    {
        EventBus<EnemyPushedConfirmed>.Unregister(m_bindActorPushedEvent);
        EventBus<EnemyDiedEvent>.Unregister(m_bindEnemyDiedEvent);
        EventBus<OnGameStateUpdate>.Unregister(m_eventBindingGameState);
    }

    private void Update()
    {
        if (!m_isInitialized || Stamina >= m_stats.MaxStamina) return;

        UpdateStaminaAmount(m_stats.RefillStaminaAmountByTime * Time.deltaTime);
    }

    public void UpdateStaminaAmount(float amount)
    {
        if (!m_isInitialized || Mathf.Approximately(amount, 0f)) return;

        float previousStamina = Stamina;
        Stamina = Mathf.Clamp(Stamina + amount, 0f, m_stats.MaxStamina);

        if (!Mathf.Approximately(Stamina, previousStamina))
        {
            RefreshUI();
        }
    }

    public bool TryDash()
    {
        if (!CanDash) 
        {
            staminaUI.FailStamina();
            return false; 
        }

        UpdateStaminaAmount(-m_stats.DashStaminaCost);
        return true;
    }

    private void OnEnemyPush(EnemyPushedConfirmed e)
    {
        if (!m_isInitialized) return;

        UpdateStaminaAmount(m_stats.RefillStaminaAmountByEnemyPushed * pc.Chain.GetStaminaMultiplier);
    }

    private void OnEnemyDied(EnemyDiedEvent e)
    {
        if (!m_isInitialized) return;

        UpdateStaminaAmount(m_stats.RefillStaminaAmountByKill);
    }

    private void RefreshUI()
    {
        if (staminaUI == null) return;

        staminaUI.Refresh(Stamina, m_stats.MaxStamina);
    }

    private void OnGameStateUpdated(OnGameStateUpdate e)
    {
        if (staminaUI == null) return;

        bool shouldHide = GameService.ShouldHideUIGameplay(e.NewState)
                          || e.NewState is GameService.GameState.Pause;

        staminaUI.gameObject.SetActive(!shouldHide);
    }
}