using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LayoutStatsRewardUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject layoutStatsPanel;

    [Header("Data")]
    [SerializeField] private SO_AugmentsUI dataAugmentsUI;

    [Header("Augment Icons")]
    [SerializeField] private AugmentIconUI augmentIconDashDistanceMax;
    [SerializeField] private AugmentIconUI augmentIconDashAttackRadius;
    [SerializeField] private AugmentIconUI augmentIconDashSpeed;
    [SerializeField] private AugmentIconUI augmentIconPushForce;
    [SerializeField] private AugmentIconUI augmentIconMaxStamina;
    [SerializeField] private AugmentIconUI augmentIconRefillStaminaByTime;

    [Header("Icon Pulse Animation")]
    [SerializeField] private float pulseScaleMultiplier = 1.05f;
    [SerializeField] private float pulseDuration = 0.8f;

    [Header("Explanation Panel")]
    [SerializeField] private GameObject explanationPanel;
    [SerializeField] private TMP_Text explanationTitleText;
    [SerializeField] private TMP_Text explanationBodyText;
    [SerializeField] private Button closeExplanationButton;
    [SerializeField] private Image iconImage;

    private AugmentService m_augmentService;
    private readonly List<Tween> m_pulseTweens = new();

    private void Awake()
    {
        if (closeExplanationButton != null)
            closeExplanationButton.onClick.AddListener(CloseExplanationPanel);

        if (explanationPanel != null)
            explanationPanel.SetActive(false);
    }

    private void OnDisable() => StopPulses();

    private void OnDestroy()
    {
        if (closeExplanationButton != null)
            closeExplanationButton.onClick.RemoveListener(CloseExplanationPanel);

        StopPulses();
    }

    public void Setup(IReadOnlyList<SO_Card> drawnCards = null)
    {
        m_augmentService = ServiceLocator.Get<AugmentService>();
        StopPulses();

        HashSet<AugmentDeltas.DeltaType> drawnTypes = CollectDrawnDeltaTypes(drawnCards);

        SetupIcon(augmentIconDashDistanceMax, dataAugmentsUI.spriteDashDistanceIcon, AugmentDeltas.DeltaType.DashDistance,
            "Dash Distance", "Increases the maximum distance traveled during a dash.", drawnTypes);
        SetupIcon(augmentIconDashAttackRadius, dataAugmentsUI.spriteDashRangeIcon, AugmentDeltas.DeltaType.DashRange,
            "Dash Attack Range", "Widens the area of effect of the attack during a dash.", drawnTypes);
        SetupIcon(augmentIconDashSpeed, dataAugmentsUI.spriteDashSpeedIcon, AugmentDeltas.DeltaType.DashSpeed,
            "Dash Speed", "Speeds up movement during a dash.", drawnTypes);
        SetupIcon(augmentIconPushForce, dataAugmentsUI.spritePushForceIcon, AugmentDeltas.DeltaType.PushForce,
            "Push Force", "Increases impact and knockback applied to targets.", drawnTypes);
        SetupIcon(augmentIconMaxStamina, dataAugmentsUI.spriteMaxStaminaIcon, AugmentDeltas.DeltaType.MaxStamina,
            "Max Stamina", "Increases total stamina capacity.", drawnTypes);
        SetupIcon(augmentIconRefillStaminaByTime, dataAugmentsUI.spriteRefillStaminaByTimeIcon, AugmentDeltas.DeltaType.RefillStaminaByTime,
            "Stamina Regeneration", "Speeds up stamina recovery over time.", drawnTypes);
    }

    private HashSet<AugmentDeltas.DeltaType> CollectDrawnDeltaTypes(IReadOnlyList<SO_Card> drawnCards)
    {
        HashSet<AugmentDeltas.DeltaType> result = new();
        if (drawnCards == null) return result;

        foreach (SO_Card card in drawnCards)
        {
            if (card == null) continue;
            AugmentDeltas d = card.Deltas;

            if (d.DashMaxDistance != 0f) result.Add(AugmentDeltas.DeltaType.DashDistance);
            if (d.DashAttackRadius != 0f) result.Add(AugmentDeltas.DeltaType.DashRange);
            if (d.DashSpeed != 0f) result.Add(AugmentDeltas.DeltaType.DashSpeed);
            if (d.PushForce != 0f) result.Add(AugmentDeltas.DeltaType.PushForce);
            if (d.MaxStamina != 0f) result.Add(AugmentDeltas.DeltaType.MaxStamina);
            if (d.RefillStaminaAmountByTime != 0f) result.Add(AugmentDeltas.DeltaType.RefillStaminaByTime);
        }

        return result;
    }

    private void SetupIcon(
        AugmentIconUI iconUI,
        Sprite sprite,
        AugmentDeltas.DeltaType type,
        string title,
        string description,
        HashSet<AugmentDeltas.DeltaType> drawnTypes)
    {
        

        int points = m_augmentService != null && m_augmentService.AugmentsPoints.TryGetValue(type, out int p) ? p : 0;
        bool isInteractable = points > 0 || (drawnTypes != null && drawnTypes.Contains(type));

        Button button = iconUI.GetComponent<Button>() ?? iconUI.GetComponentInChildren<Button>();
        //iconUI.transform.localScale = Vector3.one;

        if (!isInteractable)
        {
            iconUI.SetEmptyAugment();
            
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.interactable = false;
            }
            return;
        }

        iconUI.Setup(sprite, points.ToString(), type);
        StartPulseAsync(iconUI.transform, UnityEngine.Random.Range(0f, pulseDuration)).Forget();

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = true;
            button.onClick.AddListener(() => OpenExplanationPanel(title, description, sprite));
        }
    }

    private async UniTaskVoid StartPulseAsync(Transform target, float initialDelay)
    {
        var token = this.GetCancellationTokenOnDestroy();

        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(initialDelay), DelayType.UnscaledDeltaTime, cancellationToken: token);

            if (target == null || !isActiveAndEnabled) return;

            Tween tween = Tween.Scale(
                target,
                endValue: Vector3.one * 1.4f * pulseScaleMultiplier,
                duration: pulseDuration,
                ease: Ease.InOutSine,
                cycles: -1,
                cycleMode: CycleMode.Yoyo,
                useUnscaledTime: true
            );

            m_pulseTweens.Add(tween);
        }
        catch (OperationCanceledException) { }
    }

    private void StopPulses()
    {
        foreach (Tween tween in m_pulseTweens)
        {
            if (tween.isAlive)
                tween.Stop();
        }
        m_pulseTweens.Clear();
    }

    private void OpenExplanationPanel(string title, string description,Sprite sprite)
    {
        if (explanationPanel == null) return;

        if (explanationTitleText != null) explanationTitleText.text = title;
        if (explanationBodyText != null) explanationBodyText.text = description;
        if (iconImage != null) iconImage.sprite = sprite;

        explanationPanel.SetActive(true);
        layoutStatsPanel.SetActive(false);
    }

    public void CloseExplanationPanel()
    {
        if (explanationPanel != null) explanationPanel.SetActive(false);
        layoutStatsPanel.SetActive(true);
    }
}
