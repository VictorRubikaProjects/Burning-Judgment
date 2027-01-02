using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class AugmentSummaryUI : MonoBehaviour
{
    public event Action OnContinueClicked;

    [Header("References")]
    [SerializeField] private CanvasGroup augmentsSummaryCanvasGroup;
    [SerializeField] private Button skipButton;
    [SerializeField] private CanvasGroup alphaSkipButton;
    [SerializeField] private ExplanationPanelUI explanationPanelUI;

    [Header("Data")]
    [SerializeField] private SO_AugmentsUI dataAugmentsUI;
    [SerializeField] private SO_CardThemeDatabase themeDatabase;

    [Header("Card ")]
    [SerializeField] private CardUI chosenCardUI;

    [Header("Augment Icons")]
    [SerializeField] private AugmentIconUI augmentIconDashDistanceMax;
    [SerializeField] private AugmentIconUI augmentIconDashAttackRadius;
    [SerializeField] private AugmentIconUI augmentIconDashSpeed;
    [SerializeField] private AugmentIconUI augmentIconPushForce;
    [SerializeField] private AugmentIconUI augmentIconMaxStamina;
    [SerializeField] private AugmentIconUI augmentIconRefillStaminaByTime;

    [Header("Duration Settings")]
    [SerializeField, Min(0f)] private float appearDuration = 1f;
    [SerializeField, Min(0f)] private float disappearDuration = 0.5f;
    [SerializeField, Min(0f)] private float iconDuration = 1f;

    [Header("Scale Settings")]
    [SerializeField, Min(0f)] private float desiredScaleIcon = 1.5f;
    [SerializeField, Min(0f)] private float positivePulseMultiplier = 1.2f;
    [SerializeField, Min(0f)] private float negativePulseMultiplier = 0.7f;

    private Tween m_alphaTween;
    private Tween m_disappearTween;
    private Tween m_augmentsIconTween;

    private AugmentService m_augmentService;
    private SO_Card m_currentCard;

    private readonly Dictionary<AugmentIconUI, Vector3> m_iconBaseScales = new();
    private readonly Dictionary<AugmentIconUI, Vector3> m_rectBaseScales = new();
    private readonly Dictionary<Button, UnityAction> m_iconButtonActions = new();
    private Vector3 m_chosenCardBaseScale = Vector3.one;

    private void Awake()
    {
        CacheBaseScales();
        SetSkipInteractable(false);

        if (skipButton != null)
        {
            skipButton.onClick.AddListener(HandleSkipButtonClicked);
        }

        if (explanationPanelUI != null)
        {
            explanationPanelUI.Closed += HandleExplanationClosed;
        }

        RegisterIconButtons();
    }

    private void OnDestroy()
    {
        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(HandleSkipButtonClicked);
        }

        if (explanationPanelUI != null)
        {
            explanationPanelUI.Closed -= HandleExplanationClosed;
        }

        UnregisterIconButtons();
    }

    private void OnDisable()
    {
        StopTweens();
        SetSkipInteractable(false);

        if (augmentsSummaryCanvasGroup != null)
        {
            augmentsSummaryCanvasGroup.alpha = 0f;
        }
    }

    private Button ResolveIconButton(AugmentIconUI iconUI)
    {
        if (iconUI == null) return null;

        if (iconUI.TryGetComponent(out Button button))
            return button;

        return iconUI.GetComponentInChildren<Button>(true);
    }

    private void RegisterIconButtons()
    {
        UnregisterIconButtons();

        BindIconButton(augmentIconDashDistanceMax, AugmentDeltas.DeltaType.DashDistance, dataAugmentsUI?.spriteDashDistanceIcon);
        BindIconButton(augmentIconDashAttackRadius, AugmentDeltas.DeltaType.DashRange, dataAugmentsUI?.spriteDashRangeIcon);
        BindIconButton(augmentIconDashSpeed, AugmentDeltas.DeltaType.DashSpeed, dataAugmentsUI?.spriteDashSpeedIcon);
        BindIconButton(augmentIconPushForce, AugmentDeltas.DeltaType.PushForce, dataAugmentsUI?.spritePushForceIcon);
        BindIconButton(augmentIconMaxStamina, AugmentDeltas.DeltaType.MaxStamina, dataAugmentsUI?.spriteMaxStaminaIcon);
        BindIconButton(augmentIconRefillStaminaByTime, AugmentDeltas.DeltaType.RefillStaminaByTime, dataAugmentsUI?.spriteRefillStaminaByTimeIcon);
    }

    private void BindIconButton(AugmentIconUI iconUI, AugmentDeltas.DeltaType deltaType, Sprite fallbackSprite)
    {
        Button button = ResolveIconButton(iconUI);
        if (button == null || m_iconButtonActions.ContainsKey(button)) return;

        UnityAction action = () => OpenExplanationFor(iconUI, deltaType, fallbackSprite);
        m_iconButtonActions[button] = action;
        button.onClick.AddListener(action);
    }

    private void UnregisterIconButtons()
    {
        foreach (KeyValuePair<Button, UnityAction> pair in m_iconButtonActions)
        {
            if (pair.Key != null)
            {
                pair.Key.onClick.RemoveListener(pair.Value);
            }
        }
        m_iconButtonActions.Clear();
    }

    private void OpenExplanationFor(AugmentIconUI iconUI, AugmentDeltas.DeltaType deltaType, Sprite fallbackSprite)
    {
        if (explanationPanelUI == null) return;

        (string title, string body) = GetExplanationCopy(deltaType);

        Sprite icon = fallbackSprite;
        if (iconUI != null && iconUI.GetMainImage() != null && iconUI.GetMainImage().sprite != null)
        {
            icon = iconUI.GetMainImage().sprite;
        }
        

        explanationPanelUI.Open(title, body, icon);
    }

    private (string title, string body) GetExplanationCopy(AugmentDeltas.DeltaType deltaType)
    {
        return deltaType switch
        {
            AugmentDeltas.DeltaType.DashDistance => ("Dash Distance", "Increases the maximum distance covered by your dash."),
            AugmentDeltas.DeltaType.DashRange => ("Dash Attack Radius", "Expands the area affected by your dash attack."),
            AugmentDeltas.DeltaType.DashSpeed => ("Dash Speed", "Increases how fast you travel during a dash."),
            AugmentDeltas.DeltaType.PushForce => ("Push Force", "Increases knockback applied to enemies on impact."),
            AugmentDeltas.DeltaType.MaxStamina => ("Max Stamina", "Raises your maximum stamina pool."),
            AugmentDeltas.DeltaType.RefillStaminaByTime => ("Stamina Regen", "Increases passive stamina regeneration over time."),
            _ => ("Augment", string.Empty)
        };
    }

    private void HandleExplanationClosed()
    {
        if (augmentsSummaryCanvasGroup != null && augmentsSummaryCanvasGroup.alpha > 0.99f)
        {
            SetSkipInteractable(true);
        }
    }

    private void HandleSkipButtonClicked()
    {
        SetSkipInteractable(false);
        OnContinueClicked?.Invoke();
    }

    public void SetSkipInteractable(bool interactable)
    {
        if (skipButton != null)
        {
            skipButton.interactable = interactable;
        }
    }

    public async UniTask FadeInSkip()
    {
        await Tween.Alpha(alphaSkipButton, 1f, 0.2f);

        if (skipButton != null)
        {
            skipButton.interactable = true;
        }
    }

    private void CacheBaseScales()
    {
        if (chosenCardUI != null)
        {
            Vector3 cardScale = chosenCardUI.transform.localScale;
            m_chosenCardBaseScale = cardScale != Vector3.zero ? cardScale : Vector3.one;
        }

        m_iconBaseScales.Clear();
        m_rectBaseScales.Clear();

        foreach (AugmentIconUI iconUI in GetAllIcons())
        {
            if (iconUI == null) continue;

            if (!m_iconBaseScales.ContainsKey(iconUI))
            {
                Vector3 iconScale = iconUI.transform.localScale;
                m_iconBaseScales[iconUI] = iconScale != Vector3.zero ? iconScale : Vector3.one;
            }

            if (!m_rectBaseScales.ContainsKey(iconUI))
            {
                Vector3 rectScale = iconUI.MainRectTransform != null
                    ? iconUI.MainRectTransform.localScale
                    : Vector3.one;
                m_rectBaseScales[iconUI] = rectScale != Vector3.zero ? rectScale : Vector3.one;
            }
        }
    }

    private Vector3 GetIconBaseScale(AugmentIconUI iconUI)
    {
        if (iconUI == null) return Vector3.one;
        if (m_iconBaseScales.TryGetValue(iconUI, out Vector3 scale)) return scale;

        scale = iconUI.transform.localScale;
        if (scale == Vector3.zero) scale = Vector3.one;
        m_iconBaseScales[iconUI] = scale;
        return scale;
    }

    private Vector3 GetRectBaseScale(AugmentIconUI iconUI)
    {
        if (iconUI == null) return Vector3.one;
        if (m_rectBaseScales.TryGetValue(iconUI, out Vector3 scale)) return scale;

        scale = iconUI.MainRectTransform != null ? iconUI.MainRectTransform.localScale : Vector3.one;
        if (scale == Vector3.zero) scale = Vector3.one;
        m_rectBaseScales[iconUI] = scale;
        return scale;
    }

    public void Setup(SO_Card data)
    {
        m_augmentService = ServiceLocator.Get<AugmentService>();
        m_currentCard = data;

        StopTweens();
        SetSkipInteractable(false);
        SetupChosenCard(data);

        SetupIcon(augmentIconDashDistanceMax, dataAugmentsUI.spriteDashDistanceIcon, AugmentDeltas.DeltaType.DashDistance, data);
        SetupIcon(augmentIconDashAttackRadius, dataAugmentsUI.spriteDashRangeIcon, AugmentDeltas.DeltaType.DashRange, data);
        SetupIcon(augmentIconDashSpeed, dataAugmentsUI.spriteDashSpeedIcon, AugmentDeltas.DeltaType.DashSpeed, data);
        SetupIcon(augmentIconPushForce, dataAugmentsUI.spritePushForceIcon, AugmentDeltas.DeltaType.PushForce, data);
        SetupIcon(augmentIconMaxStamina, dataAugmentsUI.spriteMaxStaminaIcon, AugmentDeltas.DeltaType.MaxStamina, data);
        SetupIcon(augmentIconRefillStaminaByTime, dataAugmentsUI.spriteRefillStaminaByTimeIcon, AugmentDeltas.DeltaType.RefillStaminaByTime, data);

        if (augmentsSummaryCanvasGroup != null)
        {
            augmentsSummaryCanvasGroup.alpha = 0f;
            augmentsSummaryCanvasGroup.interactable = true;
            augmentsSummaryCanvasGroup.blocksRaycasts = true;
        }

        if (alphaSkipButton != null)
        {
            alphaSkipButton.alpha = 0f;
        }
    }

    private void SetupChosenCard(SO_Card data)
    {
        if (chosenCardUI == null) return;

        bool hasCard = data != null;
        chosenCardUI.gameObject.SetActive(hasCard);

        if (!hasCard) return;

        chosenCardUI.Setup(data, themeDatabase);
        chosenCardUI.SetRotationBase();
        chosenCardUI.SetFaceVisible(true);
        chosenCardUI.SetInteractable(false);
        chosenCardUI.transform.localScale = Vector3.zero;
    }

    private bool IsStatUnlocked(AugmentDeltas.DeltaType type, SO_Card card)
    {
        int prevPoints = m_augmentService != null && m_augmentService.AugmentsPointsPrevious.TryGetValue(type, out int p)
            ? p
            : 0;
        int currentPoints = m_augmentService != null && m_augmentService.AugmentsPoints.TryGetValue(type, out int c)
            ? c
            : 0;

        bool modifiedByCard = false;
        if (card != null)
        {
            AugmentDeltas d = card.Deltas;
            modifiedByCard = type switch
            {
                AugmentDeltas.DeltaType.DashDistance => d.DashMaxDistance != 0f,
                AugmentDeltas.DeltaType.DashRange => d.DashAttackRadius != 0f,
                AugmentDeltas.DeltaType.DashSpeed => d.DashSpeed != 0f,
                AugmentDeltas.DeltaType.PushForce => d.PushForce != 0f,
                AugmentDeltas.DeltaType.MaxStamina => d.MaxStamina != 0f,
                AugmentDeltas.DeltaType.RefillStaminaByTime => d.RefillStaminaAmountByTime != 0f,
                _ => false
            };
        }

        return prevPoints > 0 || currentPoints > 0 || modifiedByCard;
    }

    private void SetupIcon(AugmentIconUI iconUI, Sprite sprite, AugmentDeltas.DeltaType type, SO_Card card)
    {
        if (iconUI == null) return;

        Button iconButton = ResolveIconButton(iconUI);

        if (!IsStatUnlocked(type, card))
        {
            iconUI.SetEmptyAugment();
            iconUI.transform.localScale = Vector3.zero;
            if (iconButton != null) iconButton.interactable = false;
            return;
        }

        int prevPoints = m_augmentService != null && m_augmentService.AugmentsPointsPrevious.TryGetValue(type, out int p)
            ? p
            : 0;

        iconUI.Setup(sprite, prevPoints.ToString());
        iconUI.transform.localScale = Vector3.zero;
        iconUI.UpdateColor(Color.white);
        if (iconButton != null) iconButton.interactable = true;
    }

    private void ApplyFinalCountsImmediate()
    {
        if (chosenCardUI != null)
        {
            Tween.StopAll(chosenCardUI.transform);
            chosenCardUI.transform.localScale = m_chosenCardBaseScale;
        }

        if (m_augmentService == null) return;

        foreach (AugmentDeltas.DeltaType type in Enum.GetValues(typeof(AugmentDeltas.DeltaType)))
        {
            AugmentIconUI iconUI = GetAugmentIconByDeltaType(type);
            if (iconUI == null) continue;

            Vector3 iconBaseScale = GetIconBaseScale(iconUI);
            Vector3 rectBaseScale = GetRectBaseScale(iconUI);

            if (!IsStatUnlocked(type, m_currentCard))
            {
                iconUI.SetEmptyAugment();
                Tween.StopAll(iconUI.transform);
                iconUI.transform.localScale = iconBaseScale;
                continue;
            }

            Tween.StopAll(iconUI.transform);
            iconUI.transform.localScale = iconBaseScale;

            if (iconUI.MainRectTransform != null)
            {
                Tween.StopAll(iconUI.MainRectTransform);
                iconUI.MainRectTransform.localScale = rectBaseScale;
            }

            Image mainImg = iconUI.GetMainImage();
            if (mainImg != null)
            {
                Tween.StopAll(mainImg);
                mainImg.color = Color.white;
            }

            if (m_augmentService.AugmentsPoints.TryGetValue(type, out int points))
            {
                iconUI.UpdateCount(points);
            }
        }
    }

    public async UniTask PlayAppearAsync(CancellationToken cancellationToken = default)
    {
        if (augmentsSummaryCanvasGroup == null) return;

        StopTweens();
        augmentsSummaryCanvasGroup.alpha = 0f;

        try
        {
            if (appearDuration > 0f)
            {
                m_alphaTween = Tween.Alpha(augmentsSummaryCanvasGroup, 1f, appearDuration, Ease.OutQuad);
                await m_alphaTween.ToUniTask(cancellationToken: cancellationToken);
            }
            else
            {
                augmentsSummaryCanvasGroup.alpha = 1f;
            }

            if (chosenCardUI != null && chosenCardUI.gameObject.activeSelf)
            {
                cancellationToken.ThrowIfCancellationRequested();
                m_augmentsIconTween = Tween.Scale(chosenCardUI.transform, m_chosenCardBaseScale, 0.2f, Ease.OutBack);
                await m_augmentsIconTween.ToUniTask(cancellationToken: cancellationToken);

                chosenCardUI.PlayLevitationCardEffect(destroyCancellationToken).Forget();
            }

            foreach (AugmentIconUI iconUI in GetAllIcons())
            {
                if (iconUI == null) continue;
                cancellationToken.ThrowIfCancellationRequested();

                Vector3 iconBaseScale = GetIconBaseScale(iconUI);
                m_augmentsIconTween = Tween.Scale(iconUI.transform, iconBaseScale, 0.15f, Ease.OutBack);
                await m_augmentsIconTween.ToUniTask(cancellationToken: cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            ApplyFinalCountsImmediate();
        }
    }

    public async UniTask PlayDisappearAsync(CancellationToken cancellationToken = default)
    {
        if (augmentsSummaryCanvasGroup == null) return;

        StopTweens();

        if (disappearDuration <= 0f)
        {
            augmentsSummaryCanvasGroup.alpha = 0f;
            return;
        }

        try
        {
            m_disappearTween = Tween.Alpha(augmentsSummaryCanvasGroup, 0f, disappearDuration, Ease.InQuad);
            await m_disappearTween.ToUniTask(cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException)
        {
            augmentsSummaryCanvasGroup.alpha = 0f;
        }
    }

    public void StopTweens()
    {
        if (m_alphaTween.isAlive) m_alphaTween.Stop();
        if (m_disappearTween.isAlive) m_disappearTween.Stop();
        if (m_augmentsIconTween.isAlive) m_augmentsIconTween.Stop();
    }

    public async UniTask HandleAugmentsIconAnimationAsync(SO_Card data, CancellationToken cancellationToken = default)
    {
        List<AugmentDeltas.DeltaType> deltaTypes = data.Deltas.GetAllDeltaTypeModified();
        List<UniTask> iconTasks = new(deltaTypes.Count);

        foreach (AugmentDeltas.DeltaType deltaType in deltaTypes)
        {
            AugmentIconUI iconUI = GetAugmentIconByDeltaType(deltaType);
            if (iconUI == null) continue;

            bool positive = deltaType switch
            {
                AugmentDeltas.DeltaType.DashDistance => data.Deltas.DashMaxDistance > 0,
                AugmentDeltas.DeltaType.DashRange => data.Deltas.DashAttackRadius > 0,
                AugmentDeltas.DeltaType.DashSpeed => data.Deltas.DashSpeed > 0,
                AugmentDeltas.DeltaType.PushForce => data.Deltas.PushForce > 0,
                AugmentDeltas.DeltaType.MaxStamina => data.Deltas.MaxStamina > 0,
                AugmentDeltas.DeltaType.RefillStaminaByTime => data.Deltas.RefillStaminaAmountByTime > 0,
                _ => throw new ArgumentOutOfRangeException(nameof(deltaType), deltaType, null)
            };

            iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, positive, cancellationToken));
        }

        try
        {
            if (iconTasks.Count > 0)
            {
                await UniTask.WhenAll(iconTasks);
            }

            await UniTask.Delay(TimeSpan.FromSeconds(1f), cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException)
        {
            ApplyFinalCountsImmediate();
        }
    }

    private IEnumerable<AugmentIconUI> GetAllIcons()
    {
        yield return augmentIconDashDistanceMax;
        yield return augmentIconDashAttackRadius;
        yield return augmentIconDashSpeed;
        yield return augmentIconPushForce;
        yield return augmentIconMaxStamina;
        yield return augmentIconRefillStaminaByTime;
    }

    private AugmentIconUI GetAugmentIconByDeltaType(AugmentDeltas.DeltaType deltaType)
    {
        return deltaType switch
        {
            AugmentDeltas.DeltaType.DashDistance => augmentIconDashDistanceMax,
            AugmentDeltas.DeltaType.DashRange => augmentIconDashAttackRadius,
            AugmentDeltas.DeltaType.DashSpeed => augmentIconDashSpeed,
            AugmentDeltas.DeltaType.PushForce => augmentIconPushForce,
            AugmentDeltas.DeltaType.MaxStamina => augmentIconMaxStamina,
            AugmentDeltas.DeltaType.RefillStaminaByTime => augmentIconRefillStaminaByTime,
            _ => throw new ArgumentOutOfRangeException(nameof(deltaType), deltaType, null)
        };
    }

    private async UniTask AnimateIconAugment(
        AugmentDeltas.DeltaType deltaType,
        float duration,
        bool positive,
        CancellationToken cancellationToken)
    {
        AugmentIconUI iconUI = GetAugmentIconByDeltaType(deltaType);
        if (iconUI == null) return;

        RectTransform targetRect = iconUI.MainRectTransform;
        Image targetImage = iconUI.GetMainImage();

        Vector3 iconBaseScale = GetIconBaseScale(iconUI);
        Vector3 rectBaseScale = GetRectBaseScale(iconUI);

        float pulseMultiplier = positive ? positivePulseMultiplier : negativePulseMultiplier;
        Vector3 pulseTargetScale = rectBaseScale * pulseMultiplier;
        Color targetColor = positive ? Color.green : Color.red;

        const int pulses = 2;
        float halfPulseDuration = (duration / pulses) * 0.5f;

        iconUI.transform.localScale = iconBaseScale;
        if (targetRect != null) targetRect.localScale = rectBaseScale;
        iconUI.UpdateColor(Color.white);

        try
        {
            await Tween.Scale(iconUI.transform, iconBaseScale * desiredScaleIcon, 0.4f, ease: Ease.InOutCirc)
                .ToUniTask(cancellationToken: cancellationToken);

            iconUI.UpdateCount(m_augmentService.AugmentsPoints[deltaType]);

            await Tween.Scale(iconUI.transform, iconBaseScale, 0.4f, ease: Ease.InOutCirc)
                .ToUniTask(cancellationToken: cancellationToken);

            for (int i = 0; i < pulses; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                UniTask scaleUp = targetRect != null
                    ? Tween.Scale(targetRect, rectBaseScale, pulseTargetScale, halfPulseDuration, Ease.OutQuad)
                        .ToUniTask(cancellationToken: cancellationToken)
                    : UniTask.CompletedTask;

                UniTask colorToTarget = targetImage != null
                    ? Tween.Color(targetImage, Color.white, targetColor, halfPulseDuration, Ease.OutQuad)
                        .ToUniTask(cancellationToken: cancellationToken)
                    : UniTask.CompletedTask;

                await UniTask.WhenAll(scaleUp, colorToTarget);

                cancellationToken.ThrowIfCancellationRequested();

                UniTask scaleDown = targetRect != null
                    ? Tween.Scale(targetRect, pulseTargetScale, rectBaseScale, halfPulseDuration, Ease.InQuad)
                        .ToUniTask(cancellationToken: cancellationToken)
                    : UniTask.CompletedTask;

                UniTask colorToWhite = targetImage != null
                    ? Tween.Color(targetImage, targetColor, Color.white, halfPulseDuration, Ease.InQuad)
                        .ToUniTask(cancellationToken: cancellationToken)
                    : UniTask.CompletedTask;

                await UniTask.WhenAll(scaleDown, colorToWhite);
            }
        }
        finally
        {
            Tween.StopAll(iconUI.transform);
            iconUI.transform.localScale = iconBaseScale;

            if (targetRect != null)
            {
                Tween.StopAll(targetRect);
                targetRect.localScale = rectBaseScale;
            }

            if (targetImage != null)
            {
                Tween.StopAll(targetImage);
                targetImage.color = Color.white;
            }
        }
    }
}
