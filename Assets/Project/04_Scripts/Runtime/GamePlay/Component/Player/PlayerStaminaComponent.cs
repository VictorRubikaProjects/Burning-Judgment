using Event_Bus;
using UnityEngine;

public class PlayerStaminaComponent : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private StaminaPointUI staminaPointPrefab;
    [SerializeField] private RectTransform container;
    [SerializeField] private PlayerCharacter pc;

    private SO_PlayerStats m_stats;
    private StaminaPointUI[] m_staminaPoints;
    private bool m_isInitialized;

    private EventBinding<EnemyPushedConfirmed> m_bindActorPushedEvent;
    private EventBinding<EnemyDiedEvent> m_bindEnemyDiedEvent;

    public float Stamina { get; private set; } = 1f;
    public bool CanDash => m_stats != null && Stamina >= m_stats.DashStaminaCost;

    public void Initialize(SO_PlayerStats stats)
    {
        m_stats = stats;
        RebuildPoints();
        m_isInitialized = true;
        RefreshUI(animateRefill: false);
    }

    private void OnEnable()
    {
        m_bindActorPushedEvent = new EventBinding<EnemyPushedConfirmed>(OnEnemyPush);
        m_bindEnemyDiedEvent = new EventBinding<EnemyDiedEvent>(OnEnemyDied);

        EventBus<EnemyPushedConfirmed>.Register(m_bindActorPushedEvent);
        EventBus<EnemyDiedEvent>.Register(m_bindEnemyDiedEvent);
    }

    private void OnDisable()
    {
        EventBus<EnemyPushedConfirmed>.Unregister(m_bindActorPushedEvent);
        EventBus<EnemyDiedEvent>.Unregister(m_bindEnemyDiedEvent);
    }

    private void Update()
    {
        if (!m_isInitialized || m_stats == null) return;

        if (Stamina < 1f)
        {
            UpdateStaminaAmount(m_stats.RefillStaminaAmountByTime * Time.deltaTime);
        }
    }

    private void RebuildPoints()
    {
        Transform parent = container != null ? container : transform;

        if (m_staminaPoints != null)
        {
            for (int i = 0; i < m_staminaPoints.Length; i++)
            {
                if (m_staminaPoints[i] != null)
                {
                    Destroy(m_staminaPoints[i].gameObject);
                }
            }
        }

        int pointCount = m_stats != null ? Mathf.Max(0, m_stats.MaxStamina) : 0;
        m_staminaPoints = new StaminaPointUI[pointCount];

        if (pointCount == 0 || staminaPointPrefab == null) return;

        for (int i = 0; i < pointCount; i++)
        {
            StaminaPointUI pointUI = Instantiate(staminaPointPrefab, parent);
            pointUI.transform.localPosition = Vector3.zero;
            pointUI.transform.localRotation = Quaternion.identity;
            pointUI.transform.localScale = Vector3.one;
            m_staminaPoints[i] = pointUI;
        }
    }

    public void UpdateStaminaAmount(float amount)
    {
        if (!m_isInitialized || m_stats == null || Mathf.Approximately(amount, 0f)) return;

        float previousStamina = Stamina;
        Stamina = Mathf.Clamp01(Stamina + amount);

        if (!Mathf.Approximately(Stamina, previousStamina))
        {
            RefreshUI(animateRefill: true);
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

    private void RefreshUI(bool animateRefill)
    {
        if (m_staminaPoints == null || m_staminaPoints.Length == 0) return;

        int count = m_staminaPoints.Length;
        float pointSize = 1f / count;

        for (int i = 0; i < count; i++)
        {
            StaminaPointUI pointUI = m_staminaPoints[i];
            if (pointUI == null) continue;

            float pointEnd = (i + 1) * pointSize;
            bool isFull = Stamina >= pointEnd - 0.0001f;
            pointUI.SetState(isFull, animateIfRefilled: animateRefill);
        }
    }
}