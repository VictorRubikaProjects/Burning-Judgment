using System;
using System.Text;
using Cysharp.Threading.Tasks;
using Event_Bus;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HudManager : MonoBehaviour
{
    [Serializable]
    private class DamagePanel
    {
        public RectTransform Rect;
        public CanvasGroup Group;
        public TMP_Text Text;
    }

    [Header("Configuration Asset")]
    [SerializeField] private SO_HudConfig hudConfig;

    [Header("UI Controllers & Components")]
    [SerializeField] private Button[] optionButtons;
    [SerializeField] private Toggle toggleStick;

    [SerializeField] private CanvasGroup optionCanvasGroup;
    [SerializeField] private CanvasGroup floorIndicatorCanvasGroup;

    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider musicSlider;

    [SerializeField] private TMP_Text floorText;

    [Header("Combo")]
    [SerializeField] private CanvasGroup comboGroup;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private DamagePanel[] damagePanels = new DamagePanel[3];
    [SerializeField, Min(0f)] private float hideDelay = 2f;

    private OptionController m_optionController;

    private EventBinding<PlayerComboEvent> m_eventBindingCombo;
    private EventBinding<EnemyPushedConfirmed> m_eventBindingEnemyPushed;
    private EventBinding<RoundAnnouncement> m_eventBindingRoundAnnouncement;
    private EventBinding<OnGameStateUpdate> m_eventBindingStateUpdate;

    private readonly StringBuilder m_sbCombo = new(20);

    private Vector2[] m_slotPositions;
    private DamagePanel[] m_ordered;
    private int m_damageCount;
    private float m_hideTimer;
    private bool m_isVisible;

    private void Awake()
    {
        m_slotPositions = new Vector2[damagePanels.Length];
        m_ordered = new DamagePanel[damagePanels.Length];

        for (int i = 0; i < damagePanels.Length; i++)
        {
            m_slotPositions[i] = damagePanels[i].Rect.anchoredPosition;
            m_ordered[i] = damagePanels[i];
        }

        m_optionController = new OptionController(
            optionButtons,
            optionCanvasGroup,
            sfxSlider,
            musicSlider,
            toggleStick);

        m_optionController.Init();

        ClearCombo();

        floorText.text = $"FLOOR {ServiceLocator.Get<GameService>().CurrentFloor}";
        floorIndicatorCanvasGroup.alpha = 0;

        m_eventBindingCombo = new EventBinding<PlayerComboEvent>(OnShowCombo);
        m_eventBindingEnemyPushed = new EventBinding<EnemyPushedConfirmed>(OnEnemyPushed);
        m_eventBindingRoundAnnouncement = new EventBinding<RoundAnnouncement>(OnRoundAnnouncement);
        m_eventBindingStateUpdate = new EventBinding<OnGameStateUpdate>(OnStateChanged);

        EventBus<PlayerComboEvent>.Register(m_eventBindingCombo);
        EventBus<EnemyPushedConfirmed>.Register(m_eventBindingEnemyPushed);
        EventBus<RoundAnnouncement>.Register(m_eventBindingRoundAnnouncement);
        EventBus<OnGameStateUpdate>.Register(m_eventBindingStateUpdate);
    }

    private void Update()
    {
        if (!m_isVisible) return;

        m_hideTimer -= Time.deltaTime;
        if (m_hideTimer <= 0f) ClearCombo();
    }

    private void OnDestroy()
    {
        m_optionController.Clean();
        EventBus<PlayerComboEvent>.Unregister(m_eventBindingCombo);
        EventBus<EnemyPushedConfirmed>.Unregister(m_eventBindingEnemyPushed);
        EventBus<RoundAnnouncement>.Unregister(m_eventBindingRoundAnnouncement);
        EventBus<OnGameStateUpdate>.Unregister(m_eventBindingStateUpdate);
    }

    private void OnShowCombo(PlayerComboEvent e)
    {
        m_sbCombo.Clear().Append(e.Combo);
        comboText.text = m_sbCombo.ToString();
        comboText.color = GetComboColor(e.Combo);
        comboGroup.alpha = 1f;

        m_isVisible = true;
        m_hideTimer = hideDelay;
    }

    private void OnEnemyPushed(EnemyPushedConfirmed e)
    {
        DamagePanel panel;

        if (m_damageCount < m_ordered.Length)
        {
            panel = m_ordered[m_damageCount];
            m_damageCount++;
        }
        else
        {
            panel = m_ordered[0];

            for (int i = 0; i < m_ordered.Length - 1; i++)
            {
                m_ordered[i] = m_ordered[i + 1];
            }

            m_ordered[m_ordered.Length - 1] = panel;
        }

        int damage = (int)(e.Damage * 10);
        panel.Text.text = Mathf.RoundToInt(damage).ToString();
        panel.Group.alpha = 1f;

        ApplyPositions();

        if (!m_isVisible)
        {
            m_isVisible = true;
            m_hideTimer = hideDelay;
        }
    }

    private void ApplyPositions()
    {
        for (int i = 0; i < m_ordered.Length; i++)
        {
            m_ordered[i].Rect.anchoredPosition = m_slotPositions[i];
        }
    }

    private void ClearCombo()
    {
        comboGroup.alpha = 0f;

        foreach (DamagePanel panel in damagePanels)
        {
            panel.Group.alpha = 0f;
        }

        m_damageCount = 0;
        m_isVisible = false;
    }

    private Color GetComboColor(int comboCount)
    {
        var colors = hudConfig.comboColors;
        return comboCount switch
        {
            >= 15 => colors.tier3Color,
            >= 7 => colors.tier2Color,
            >= 3 => colors.tier1Color,
            _ => colors.defaultColor
        };
    }

    private async UniTask FadeFloorIndicator(float duration)
    {
        duration /= 3;
        await Tween.Alpha(floorIndicatorCanvasGroup, endValue: 1f, duration: duration, ease: Ease.InOutCirc);
        await UniTask.Delay(TimeSpan.FromSeconds(duration));
        await Tween.Alpha(floorIndicatorCanvasGroup, endValue: 0f, duration: duration, ease: Ease.InOutCirc);
    }

    private void OnRoundAnnouncement(RoundAnnouncement e) => FadeFloorIndicator(e.Duration).Forget();

    private void OnStateChanged(OnGameStateUpdate e)
    {
        bool hideGameplayUI = GameService.ShouldHideUIGameplay(e.NewState);
        bool isPause = e.NewState is GameService.GameState.Pause;

        foreach (Button button in optionButtons)
        {
            button.interactable = !hideGameplayUI || isPause;
        }

        if (hideGameplayUI || isPause)
        {
            ClearCombo();
        }
    }
}