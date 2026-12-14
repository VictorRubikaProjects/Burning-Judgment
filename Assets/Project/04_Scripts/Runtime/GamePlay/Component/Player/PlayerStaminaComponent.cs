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
        RefreshUI(animateGain: false);
    }

    private void OnEnable()
    {
        m_bindActorPushedEvent = new EventBinding<EnemyPushedConfirmed>(OnEnemyPush);
        m_bindEnemyDiedEvent = new EventBinding<EnemyDiedEvent>(OnEnemyDied);

        EventBus<EnemyPushedConfirmed>.Register(m_bindActorPushedEvent);
        EventBus<EnemyDiedEvent>.Register(m_bindEnemyDiedEvent);
        
        m_eventBindingGameState = new EventBinding<OnGameStateUpdate>(OnGameStateUpdated);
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
        if (!m_isInitialized || m_stats == null) return;

        if (Stamina < m_stats.MaxStamina)
        {
            UpdateStaminaAmount(m_stats.RefillStaminaAmountByTime * Time.deltaTime);
        }
    }

    public void UpdateStaminaAmount(float amount)
    {
        if (!m_isInitialized || m_stats == null || Mathf.Approximately(amount, 0f)) return;

        float previousStamina = Stamina;
        Stamina = Mathf.Clamp(Stamina + amount, 0f, m_stats.MaxStamina);

        if (!Mathf.Approximately(Stamina, previousStamina))
        {
            RefreshUI(animateGain: true);
        }
    }

    public bool TryDash()
    {
        if (!CanDash) return false;
        UpdateStaminaAmount(-m_stats.DashStaminaCost);
        return true;
    }

    private void OnEnemyPush(EnemyPushedConfirmed e)
    {
        if (m_stats != null)
        {
            UpdateStaminaAmount(m_stats.RefillStaminaAmountByEnemyPushed * pc.Chain.GetStaminaMultiplier);
        }
    }

    private void OnEnemyDied(EnemyDiedEvent e)
    {
        if (m_stats != null)
        {
            UpdateStaminaAmount(m_stats.RefillStaminaAmountByKill);
        }
    }

    private void RefreshUI(bool animateGain)
    {
        if (staminaUI == null || m_stats == null) return;
        staminaUI.Refresh(Stamina, Mathf.Max(0, m_stats.MaxStamina), animateGain);
    }
    
    private void OnGameStateUpdated(OnGameStateUpdate e)
    {
        staminaUI.gameObject.SetActive(!GameService.ShouldHideUIGameplay(e.NewState));

        if (e.NewState is GameService.GameState.Pause)
        {
            staminaUI.gameObject.SetActive(false);
        }
    }
}