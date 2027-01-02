using System;
using System.Text;
using System.Threading;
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
        public Image Background;
        public TMP_Text Text;
        [NonSerialized] public Tween Fade;
        [NonSerialized] public Tween Move;
    }

    [Header("Configuration Asset")]
    [SerializeField] private SO_HudConfig hudConfig;

    [Header("UI Controllers & Components")]
    [SerializeField] private Button[] optionButtons;
    [SerializeField] private Toggle toggleStick;
    [SerializeField] private Button buttonMenu;

    [SerializeField] private CanvasGroup optionCanvasGroup;
    [SerializeField] private CanvasGroup floorIndicatorCanvasGroup;

    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider musicSlider;

    [SerializeField] private TMP_Text floorText;
    [SerializeField] private TMP_Text countdownText;

    [Header("Combo")]
    [SerializeField] private RectTransform comboPanel;
    [SerializeField] private CanvasGroup comboGroup;
    [SerializeField] private Image comboBackground;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private DamagePanel[] damagePanels = new DamagePanel[3];
    [SerializeField, Min(0f)] private float hideDelay = 2f;

    [Header("Combo Animation")]
    [SerializeField, Min(0f)] private float appearDuration = 0.2f;
    [SerializeField, Min(0f)] private float moveDuration = 0.2f;
    [SerializeField, Min(0f)] private float disappearDuration = 0.1f;
    [SerializeField, Min(0f)] private float hideDuration = 0.25f;
    [SerializeField] private Vector2 appearOffset = new(0f, -30f);
    [SerializeField] private Ease appearEase = Ease.OutCubic;
    [SerializeField] private Ease moveEase = Ease.OutCubic;
    [SerializeField, Range(0f, 1f)] private float backgroundColorAlpha = 0.35f;

    [Header("Combo Bump")]
    [SerializeField, Min(1f)] private float bumpScale = 1.12f;
    [SerializeField, Min(0f)] private float bumpDuration = 0.14f;
    [SerializeField] private Ease bumpEase = Ease.OutBack;

    [Header("Settings")]
    [SerializeField] private Image sfxLeft;
    [SerializeField] private Image sfxRight;
    [SerializeField] private Image volumeLeft;
    [SerializeField] private Image volumeRight;

    private OptionController m_optionController;

    private EventBinding<PlayerComboEvent> m_eventBindingCombo;
    private EventBinding<EnemyPushedConfirmed> m_eventBindingEnemyPushed;
    private EventBinding<RoundAnnouncement> m_eventBindingRoundAnnouncement;
    private EventBinding<OnGameStateUpdate> m_eventBindingStateUpdate;

    private readonly StringBuilder m_sbCombo = new(20);

    private Vector2[] m_slotPositions;
    private DamagePanel[] m_ordered;
    private Tween m_comboFade;
    private Tween m_comboBump;
    private Vector3 m_comboBaseScale = Vector3.one;
    private int m_damageCount;
    private float m_hideTimer;
    private bool m_isVisible;
    
    private CancellationTokenSource m_roundAnnouncementCts;
    
    private GameService m_gameService;

    private void Awake()
    {
        if (comboPanel != null)
        {
            m_comboBaseScale = comboPanel.localScale;
        }

        m_slotPositions = new Vector2[damagePanels.Length];
        m_ordered = new DamagePanel[damagePanels.Length];

        for (int i = 0; i < damagePanels.Length; i++)
        {
            m_slotPositions[i] = damagePanels[i].Rect.anchoredPosition;
            m_ordered[i] = damagePanels[i];
        }
        
        buttonMenu.onClick.AddListener(ReturnToMenu);

        m_optionController = new OptionController(
            optionButtons,
            optionCanvasGroup,
            sfxSlider,
            musicSlider,
            sfxLeft,
            sfxRight,
            volumeLeft,
            volumeRight,
            toggleStick);

        m_optionController.Init();

        ClearCombo();

        floorIndicatorCanvasGroup.alpha = 0;

        m_eventBindingCombo = new EventBinding<PlayerComboEvent>(OnShowCombo);
        m_eventBindingEnemyPushed = new EventBinding<EnemyPushedConfirmed>(OnEnemyPushed);
        m_eventBindingRoundAnnouncement = new EventBinding<RoundAnnouncement>(OnRoundAnnouncement);
        m_eventBindingStateUpdate = new EventBinding<OnGameStateUpdate>(OnStateChanged);

        EventBus<PlayerComboEvent>.Register(m_eventBindingCombo);
        EventBus<EnemyPushedConfirmed>.Register(m_eventBindingEnemyPushed);
        EventBus<RoundAnnouncement>.Register(m_eventBindingRoundAnnouncement);
        EventBus<OnGameStateUpdate>.Register(m_eventBindingStateUpdate);
        
        m_gameService = ServiceLocator.Get<GameService>();
    }

    private void Update()
    {
        if (!m_isVisible) return;

        m_hideTimer -= Time.deltaTime;
        if (m_hideTimer <= 0f) HideCombo();
    }

    private void OnDestroy()
    {
        StopComboTweens();
        m_optionController.Clean();
        EventBus<PlayerComboEvent>.Unregister(m_eventBindingCombo);
        EventBus<EnemyPushedConfirmed>.Unregister(m_eventBindingEnemyPushed);
        EventBus<RoundAnnouncement>.Unregister(m_eventBindingRoundAnnouncement);
        EventBus<OnGameStateUpdate>.Unregister(m_eventBindingStateUpdate);
        buttonMenu.onClick.RemoveListener(ReturnToMenu);
    }

    private void OnShowCombo(PlayerComboEvent e)
    {
        m_sbCombo.Clear().Append(e.Combo);
        Color comboColor = GetComboColor(e.Combo);
        ApplyPanelVisuals(comboBackground, comboText, m_sbCombo.ToString(), comboColor);

        if (comboGroup.alpha < 1f)
        {
            m_comboFade.Stop();
            m_comboFade = Tween.Alpha(comboGroup, endValue: 1f, duration: appearDuration, ease: appearEase);
        }

        PlayComboBump();

        m_isVisible = true;
        m_hideTimer = hideDelay;
    }

    private void PlayComboBump()
    {
        if (comboPanel == null || bumpDuration <= 0f) return;

        m_comboBump.Stop();
        comboPanel.localScale = m_comboBaseScale * bumpScale;
        m_comboBump = Tween.Scale(comboPanel, endValue: m_comboBaseScale, duration: bumpDuration, ease: bumpEase);
    }

    private void OnEnemyPushed(EnemyPushedConfirmed e)
    {
        int damage = Mathf.RoundToInt(e.Damage * 10f);
        string label = damage.ToString();
        Color damageColor = GetColorByDamageApplied(damage);
        int last = m_ordered.Length - 1;

        if (m_damageCount < m_ordered.Length)
        {
            DamagePanel panel = m_ordered[m_damageCount];
            ApplyPanelVisuals(panel.Background, panel.Text, label, damageColor);
            PlayAppear(panel, m_slotPositions[m_damageCount]);
            m_damageCount++;
        }
        else
        {
            DamagePanel panel = m_ordered[0];

            for (int i = 0; i < last; i++)
            {
                m_ordered[i] = m_ordered[i + 1];
                MoveToSlot(m_ordered[i], m_slotPositions[i]);
            }

            m_ordered[last] = panel;
            PlayRecycle(panel, label, damageColor, m_slotPositions[last]);
        }

        if (!m_isVisible)
        {
            m_isVisible = true;
            m_hideTimer = hideDelay;
        }
    }

    private void ApplyPanelVisuals(Image background, TMP_Text text, string label, Color color)
    {
        if (text != null)
        {
            text.text = label;
            text.color = color;
        }

        if (background != null)
        {
            Color bgColor = color;
            bgColor.a = backgroundColorAlpha;
            background.color = bgColor;
        }
    }

    private void PlayAppear(DamagePanel panel, Vector2 slotPosition)
    {
        panel.Fade.Stop();
        panel.Move.Stop();

        panel.Group.alpha = 0f;
        panel.Rect.anchoredPosition = slotPosition + appearOffset;

        panel.Fade = Tween.Alpha(panel.Group, endValue: 1f, duration: appearDuration, ease: appearEase);
        panel.Move = Tween.UIAnchoredPosition(panel.Rect, slotPosition, appearDuration, appearEase);
    }

    private void MoveToSlot(DamagePanel panel, Vector2 slotPosition)
    {
        panel.Move.Stop();
        panel.Move = Tween.UIAnchoredPosition(panel.Rect, slotPosition, moveDuration, moveEase);
    }

    private void PlayRecycle(DamagePanel panel, string label, Color color, Vector2 slotPosition)
    {
        panel.Fade.Stop();
        panel.Move.Stop();

        panel.Fade = Tween.Alpha(panel.Group, endValue: 0f, duration: disappearDuration, ease: Ease.Linear)
            .OnComplete(() =>
            {
                if (panel.Group == null || !m_isVisible) return;
                ApplyPanelVisuals(panel.Background, panel.Text, label, color);
                PlayAppear(panel, slotPosition);
            });
    }

    private void HideCombo()
    {
        m_isVisible = false;
        m_damageCount = 0;

        m_comboFade.Stop();
        m_comboFade = Tween.Alpha(comboGroup, endValue: 0f, duration: hideDuration, ease: appearEase);

        foreach (DamagePanel panel in damagePanels)
        {
            panel.Fade.Stop();
            panel.Fade = Tween.Alpha(panel.Group, endValue: 0f, duration: hideDuration, ease: appearEase);
        }
    }

    private void ClearCombo()
    {
        StopComboTweens();

        comboGroup.alpha = 0f;
        if (comboPanel != null)
        {
            comboPanel.localScale = m_comboBaseScale;
        }

        for (int i = 0; i < m_ordered.Length; i++)
        {
            m_ordered[i].Group.alpha = 0f;
            m_ordered[i].Rect.anchoredPosition = m_slotPositions[i];
        }

        m_damageCount = 0;
        m_isVisible = false;
    }

    private void StopComboTweens()
    {
        m_comboFade.Stop();
        m_comboBump.Stop();

        foreach (DamagePanel panel in damagePanels)
        {
            panel.Fade.Stop();
            panel.Move.Stop();
        }
    }

    private Color GetComboColor(int comboCount)
    {
        if (hudConfig == null) return Color.white;

        var colors = hudConfig.comboColors;
        return comboCount switch
        {
            >= 15 => colors.tier3Color,
            >= 7 => colors.tier2Color,
            >= 3 => colors.tier1Color,
            _ => colors.defaultColor
        };
    }

    private Color GetColorByDamageApplied(int damage)
    {
        var colors = hudConfig.comboColors;
        return damage switch
        {
            >= 150 => colors.tier3Color,
            >= 70 => colors.tier2Color,
            >= 30 => colors.tier1Color,
            _ => colors.defaultColor
        };
    }
    
    private async UniTask FadeFloorIndicator(float duration)
    {
        m_roundAnnouncementCts?.Cancel();
        m_roundAnnouncementCts?.Dispose();
        m_roundAnnouncementCts = new CancellationTokenSource();
        CancellationToken token = m_roundAnnouncementCts.Token;

        float durationFirstPart = (duration * (1f / 3f)) / 3f;
        float durationSecondPart = duration * (2f / 3f);

        try
        {
            floorText.text = $"{m_gameService.CurrentFloor}";
            await Tween.Alpha(floorIndicatorCanvasGroup, endValue: 1f, duration: durationFirstPart, ease: Ease.InOutCirc).ToUniTask(cancellationToken: token);
            await UniTask.Delay(TimeSpan.FromSeconds(durationFirstPart), cancellationToken: token);
            await Tween.Alpha(floorIndicatorCanvasGroup, endValue: 0f, duration: durationFirstPart, ease: Ease.InOutCirc).ToUniTask(cancellationToken: token);
            
            string[] steps = { "3", "2", "1", "FIGHT!" };
            float stepDuration = durationSecondPart / steps.Length;

            countdownText.gameObject.SetActive(true);

            for (int i = 0; i < steps.Length; i++)
            {
                bool isFight = i == steps.Length - 1;
                await PlayCountdownStep(countdownText, steps[i], stepDuration, isFight, token);
            }

            countdownText.gameObject.SetActive(false);
        }
        catch (OperationCanceledException)
        {
            if (countdownText != null)
            {
                countdownText.alpha = 0f;
                countdownText.gameObject.SetActive(false);
            }
        }
    }

    private async UniTask PlayCountdownStep(
    TMP_Text target,
    string label,
    float stepDuration,
    bool isFight,
    CancellationToken token)
    {
        float inDuration = stepDuration * 0.25f;
        float holdDuration = stepDuration * (isFight ? 0.45f : 0.50f);
        float outDuration = Mathf.Max(0.01f, stepDuration - inDuration - holdDuration);

        float startScale = isFight ? 1.8f : 1.45f;
        float punchScale = isFight ? 1.15f : 1.0f;

        target.text = label;
        target.alpha = 0f;
        target.transform.localScale = Vector3.one * startScale;

        Tween alphaIn = Tween.Alpha(target, endValue: 1f, duration: inDuration, ease: Ease.OutCubic);
        Tween scaleIn = Tween.Scale(target.transform, endValue: punchScale, duration: inDuration, ease: Ease.OutBack);
        
        await UniTask.WhenAll(
            alphaIn.ToUniTask(cancellationToken: token),
            scaleIn.ToUniTask(cancellationToken: token)
        );

        if (holdDuration > 0f)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(holdDuration), cancellationToken: token);
        }

        Tween alphaOut = Tween.Alpha(target, endValue: 0f, duration: outDuration, ease: Ease.InCubic);
        Tween scaleOut = Tween.Scale(target.transform, endValue: isFight ? 1.35f : 0.8f, duration: outDuration, ease: Ease.InCubic);
        await UniTask.WhenAll(
            alphaOut.ToUniTask(cancellationToken: token),
            scaleOut.ToUniTask(cancellationToken: token)
        );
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

    private void ReturnToMenu()
    {
        foreach (var button in optionButtons)
        {
            button.interactable = false;
        }

        buttonMenu.interactable = false;
        
        m_gameService.LoadMenuFromGameplay().Forget();    
    }
}
