using Event_Bus;
using UnityEngine;

public class PlayerStaminaComponent : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private StaminaPointUI staminaPointPrefab;
    [SerializeField] private PlayerCharacter pc;
    [SerializeField] private RectTransform container;

    [Header("Settings")]
    [SerializeField] private int maxStamina = 4;
    [SerializeField] private float dashStaminaCost = 0.25f;
    [SerializeField] private float refillStaminaAmountByTime = 0.125f;
    [SerializeField] private float refillStaminaAmountByKill = 0.25f;
    [SerializeField] private float refillStaminaAmountByEnemyPushed = 0.1f;

    private readonly Color m_fillColorFull = Color.white;
    private readonly Color m_fillColorNotFull = Color.grey;

    private StaminaPointUI[] m_staminaPoints;

    private EventBinding<EnemyPushedConfirmed> m_bindActorPushedEvent;
    private EventBinding<EnemyDiedEvent> m_bindEnemyDiedEvent;

    public float Stamina { get; private set; } = 1f;
    public bool CanDash => Stamina >= dashStaminaCost;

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

    private void Awake() => Setup();

    private void Update()
    {
        if (Stamina < 1f)
        {
            UpdateStaminaAmount(refillStaminaAmountByTime * Time.deltaTime);
        }
    }

    private void Setup()
    {
        int pointCount = Mathf.Max(0, maxStamina);
        m_staminaPoints = new StaminaPointUI[pointCount];

        if (pointCount == 0 || staminaPointPrefab == null)
        {
            RefreshUI();
            return;
        }

        Transform parent = container != null ? container : transform;

        for (int i = 0; i < pointCount; i++)
        {
            StaminaPointUI staminaPointUI = Instantiate(staminaPointPrefab, parent);
            m_staminaPoints[i] = staminaPointUI;
            staminaPointUI.transform.localPosition = Vector3.zero;
            staminaPointUI.transform.rotation = Quaternion.identity;
            staminaPointUI.transform.localScale = Vector3.one;
        }

        RefreshUI();
    }

    public void UpdateStaminaAmount(float amount)
    {
        if (Mathf.Approximately(amount, 0f)) return;

        float previousStamina = Stamina;
        Stamina = Mathf.Clamp01(Stamina + amount);

        if (!Mathf.Approximately(Stamina, previousStamina)) RefreshUI();
    }

    public bool TryDash()
    {
        if (!CanDash) return false;
        UpdateStaminaAmount(-dashStaminaCost);
        return true;
    }

    private void OnEnemyPush(EnemyPushedConfirmed e) => UpdateStaminaAmount(refillStaminaAmountByEnemyPushed);

    private void OnEnemyDied(EnemyDiedEvent e) => UpdateStaminaAmount(refillStaminaAmountByKill);

    private void RefreshUI()
    {
        if (m_staminaPoints == null || m_staminaPoints.Length == 0) return;

        float pointSize = 1f / m_staminaPoints.Length;

        for (int i = 0; i < m_staminaPoints.Length; i++)
        {
            StaminaPointUI pointUI = m_staminaPoints[i];
            if (pointUI == null) continue;

            float pointStart = i * pointSize;
            float ratio = Mathf.Clamp01((Stamina - pointStart) / pointSize);
            pointUI.UpdateFill(ratio);
            pointUI.SetFillColor(Mathf.Approximately(ratio, 1f) ? m_fillColorFull : m_fillColorNotFull);
        }
    }
}