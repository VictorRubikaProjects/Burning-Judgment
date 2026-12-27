using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AugmentSummaryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup augmentsSummaryCanvasGroup;
    
    [Header("Data")]
    [SerializeField] private SO_AugmentsUI dataAugmentsUI;

    [Header("Prefabs")]
    [SerializeField] private AugmentIconUI augmentIconUIPrefab;
    
    [Header("Icon")]
    [SerializeField] private Image iconObject;

    private AugmentIconUI m_augmentIconDashDistanceMax;
    private AugmentIconUI m_augmentIconDashAttackRadius;
    private AugmentIconUI m_augmentIconDashSpeed;
    private AugmentIconUI m_augmentIconPushForce;
    private AugmentIconUI m_augmentIconMaxStamina;
    private AugmentIconUI m_augmentIconRefillStaminaByTime;
    private AugmentIconUI m_augmentIconRefillStaminaByEnemyPushed;
    private AugmentIconUI m_augmentIconRefillStaminaByEnemyKilled;

    [Header("Text")]
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text descriptionName;

    [Header("Collection")]
    [SerializeField] private RectTransform augmentsContainer;

    [Header("Orbit Settings")]
    [SerializeField] private float orbitSpeedDegPerSec = 22.5f;
    [SerializeField] private bool clockwise = true;

    [Header("Duration Settings")]
    [SerializeField, Min(0f)] private float appearDuration = 1f;
    [SerializeField, Min(0f)] private float disappearDuration = 1f;
    [SerializeField, Min(0f)] private float iconDuration = 1f;

    private const int AugmentsCount = 8;
    private const float AugmentsIconRadius = 350f;

    private float m_orbitAngle;
    private bool m_shouldOrbit;
    
    private Tween m_alphaTween;
    private Tween m_disappearTween;
    private Tween m_augmentsIconTween;
    
    private AugmentService m_augmentService;

    private void Update() => OrbitAugmentsPosition();

    private void OnDisable()
    {
        m_shouldOrbit = false;
        StopTweens();
        if (augmentsSummaryCanvasGroup != null)
        {
            augmentsSummaryCanvasGroup.alpha = 0f;
        }
    }

    public void Setup(SO_Card data)
    {
        m_augmentService = ServiceLocator.Get<AugmentService>();
        
        StopTweens();

        m_augmentIconDashDistanceMax = Instantiate(augmentIconUIPrefab, augmentsContainer);
        m_augmentIconDashDistanceMax.Setup(dataAugmentsUI.spriteDashDistanceIcon,m_augmentService.AugmentsPointsPrevious[AugmentDeltas.DeltaType.DashDistance].ToString());
        
        m_augmentIconDashAttackRadius = Instantiate(augmentIconUIPrefab, augmentsContainer);
        m_augmentIconDashAttackRadius.Setup(dataAugmentsUI.spriteDashRangeIcon,m_augmentService.AugmentsPointsPrevious[AugmentDeltas.DeltaType.DashRange].ToString());
        
        m_augmentIconDashSpeed = Instantiate(augmentIconUIPrefab, augmentsContainer);
        m_augmentIconDashSpeed.Setup(dataAugmentsUI.spriteDashSpeedIcon,m_augmentService.AugmentsPointsPrevious[AugmentDeltas.DeltaType.DashSpeed].ToString());
        
        m_augmentIconPushForce = Instantiate(augmentIconUIPrefab, augmentsContainer);
        m_augmentIconPushForce.Setup(dataAugmentsUI.spritePushForceIcon,m_augmentService.AugmentsPointsPrevious[AugmentDeltas.DeltaType.PushForce].ToString());
        
        m_augmentIconMaxStamina = Instantiate(augmentIconUIPrefab, augmentsContainer);
        m_augmentIconMaxStamina.Setup(dataAugmentsUI.spriteMaxStaminaIcon, m_augmentService.AugmentsPointsPrevious[AugmentDeltas.DeltaType.MaxStamina].ToString());

        m_augmentIconRefillStaminaByTime = Instantiate(augmentIconUIPrefab, augmentsContainer);
        m_augmentIconRefillStaminaByTime.Setup(dataAugmentsUI.spriteRefillStaminaByTimeIcon, m_augmentService.AugmentsPointsPrevious[AugmentDeltas.DeltaType.RefillStaminaByTime].ToString());

        m_augmentIconRefillStaminaByEnemyPushed = Instantiate(augmentIconUIPrefab, augmentsContainer);
        m_augmentIconRefillStaminaByEnemyPushed.Setup(dataAugmentsUI.spriteRefillStaminaByEnemyPushedIcon, m_augmentService.AugmentsPointsPrevious[AugmentDeltas.DeltaType.RefillStaminaByEnemyPushed].ToString());
        
        m_augmentIconRefillStaminaByEnemyKilled = Instantiate(augmentIconUIPrefab, augmentsContainer);
        m_augmentIconRefillStaminaByEnemyKilled.Setup(dataAugmentsUI.spriteRefillStaminaByEnemyKilledIcon, m_augmentService.AugmentsPointsPrevious[AugmentDeltas.DeltaType.RefillStaminaByEnemyKilled].ToString());
        
        if (augmentsSummaryCanvasGroup != null)
        {
            augmentsSummaryCanvasGroup.alpha = 0f;
        }

        if (iconObject != null)
        {
            iconObject.sprite = data.Icon;
        }

        m_orbitAngle = 0f;
        m_shouldOrbit = true;
        
        UpdateAugmentsPositions(m_orbitAngle);

        foreach (RectTransform rect in augmentsContainer)
        {
            rect.localScale = Vector3.zero;
        }

        if (descriptionText != null) descriptionText.text = data.Description;
        if (descriptionName != null) descriptionName.text = data.DisplayName;
    }

    public async UniTask PlayAppearAsync(CancellationToken cancellationToken = default)
    {
        if (augmentsSummaryCanvasGroup == null) return;

        if (m_alphaTween.isAlive)
        {
            m_alphaTween.Stop();
        }

        augmentsSummaryCanvasGroup.alpha = 0f;

        if (appearDuration <= 0f)
        {
            augmentsSummaryCanvasGroup.alpha = 1f;
            return;
        }

        m_alphaTween = Tween.Alpha(augmentsSummaryCanvasGroup, 1f, appearDuration, Ease.OutQuad);
        await m_alphaTween.ToUniTask(cancellationToken: cancellationToken);

        foreach (RectTransform rect in augmentsContainer)
        {
            m_augmentsIconTween = Tween.Scale(rect, Vector3.one, 0.15f);
            await m_augmentsIconTween.ToUniTask(cancellationToken: cancellationToken);
        }
    }
    
    public async UniTask PlayDisappearAsync(CancellationToken cancellationToken = default)
    {
        if (augmentsSummaryCanvasGroup == null) return;

        if (m_alphaTween.isAlive)
        {
            m_alphaTween.Stop();
        }

        if (m_disappearTween.isAlive)
        {
            m_disappearTween.Stop();
        }

        if (disappearDuration <= 0f)
        {
            augmentsSummaryCanvasGroup.alpha = 0f;
            return;
        }

        m_disappearTween = Tween.Alpha(augmentsSummaryCanvasGroup, 0f, disappearDuration, Ease.InQuad);
        await m_disappearTween.ToUniTask(cancellationToken: cancellationToken);
    }

    public void StopTweens()
    {
        if (m_alphaTween.isAlive)
        {
            m_alphaTween.Stop();
        }

        if (m_disappearTween.isAlive)
        {
            m_disappearTween.Stop();
        }

        if (m_augmentsIconTween.isAlive)
        {
            m_augmentsIconTween.Stop();
        }
    }

    private void OrbitAugmentsPosition()
    {
        if (!m_shouldOrbit) return;

        float direction = clockwise ? -1f : 1f;
        m_orbitAngle = (m_orbitAngle + direction * orbitSpeedDegPerSec * Time.deltaTime) % 360f;
        UpdateAugmentsPositions(m_orbitAngle);
    }

    private void UpdateAugmentsPositions(float baseAngleDeg)
    {
        if (augmentsContainer == null || augmentsContainer.childCount < AugmentsCount)
        {
            Debug.LogWarning($"{nameof(AugmentSummaryUI)}: augmentsRect is null or has fewer than {AugmentsCount} elements.", this);
            return;
        }

        float angleStep = 360f / AugmentsCount;

        for (int i = 0; i < AugmentsCount; i++)
        {
            if (augmentsContainer.GetChild(i) == null) continue;

            float angle = baseAngleDeg - i * angleStep;
            float rad = angle * Mathf.Deg2Rad;

            augmentsContainer.GetChild(i).localPosition = new Vector3(
                Mathf.Cos(rad) * AugmentsIconRadius,
                Mathf.Sin(rad) * AugmentsIconRadius,
                0f
            );
        }
    }

    public async UniTask HandleAugmentsIconAnimationAsync(SO_Card data, CancellationToken cancellationToken = default)
    {
        List<AugmentDeltas.DeltaType> deltaTypes = data.Deltas.GetAllDeltaTypeModified();
       
        
        List<UniTask> iconTasks = new(deltaTypes.Count);
        
        foreach (AugmentDeltas.DeltaType deltaType in deltaTypes)
        {
            switch (deltaType)
            {
                case AugmentDeltas.DeltaType.DashDistance:
                    if (m_augmentIconDashDistanceMax != null)
                        iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, data.Deltas.DashMaxDistance > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.DashRange:
                    if (m_augmentIconDashAttackRadius != null)
                        iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, data.Deltas.DashAttackRadius > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.DashSpeed:
                    if (m_augmentIconDashSpeed != null)
                        iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, data.Deltas.DashSpeed > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.PushForce:
                    if (m_augmentIconPushForce != null)
                        iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, data.Deltas.PushForce > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.MaxStamina:
                    if (m_augmentIconMaxStamina != null)
                        iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, data.Deltas.MaxStamina > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.RefillStaminaByTime:
                    if (m_augmentIconRefillStaminaByTime != null)
                        iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, data.Deltas.RefillStaminaAmountByTime > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.RefillStaminaByEnemyPushed:
                    if (m_augmentIconRefillStaminaByEnemyPushed != null)
                        iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, data.Deltas.RefillStaminaAmountByEnemyPushed > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.RefillStaminaByEnemyKilled:
                    if (m_augmentIconRefillStaminaByEnemyKilled != null)
                        iconTasks.Add(AnimateIconAugment(deltaType, iconDuration, data.Deltas.RefillStaminaAmountByEnemyKilled > 0, cancellationToken));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(deltaType), deltaType, null);
            }
        }

        if (iconTasks.Count > 0)
        {
            await UniTask.WhenAll(iconTasks);
        }

        await UniTask.Delay(TimeSpan.FromSeconds(1f), cancellationToken: cancellationToken);
    }

    private AugmentIconUI GetAugmentIconByDeltaType(AugmentDeltas.DeltaType deltaType)
    {
        switch (deltaType)
        {
            case AugmentDeltas.DeltaType.DashDistance:
                return m_augmentIconDashDistanceMax;
            case AugmentDeltas.DeltaType.DashRange:
                return m_augmentIconDashAttackRadius;
            case AugmentDeltas.DeltaType.DashSpeed:
                return m_augmentIconDashSpeed;
            case AugmentDeltas.DeltaType.PushForce:
                return m_augmentIconPushForce;
            case AugmentDeltas.DeltaType.MaxStamina:
                return m_augmentIconMaxStamina;
            case AugmentDeltas.DeltaType.RefillStaminaByTime:
                return m_augmentIconRefillStaminaByTime;
            case AugmentDeltas.DeltaType.RefillStaminaByEnemyPushed:
                return m_augmentIconRefillStaminaByEnemyPushed;
            case AugmentDeltas.DeltaType.RefillStaminaByEnemyKilled:
                return m_augmentIconRefillStaminaByEnemyKilled;
            default:
                throw new ArgumentOutOfRangeException(nameof(deltaType), deltaType, null);
        }
    }

    private async UniTask AnimateIconAugment(AugmentDeltas.DeltaType deltaType, float duration, bool positive, CancellationToken cancellationToken)
    {
        AugmentIconUI iconUI = GetAugmentIconByDeltaType(deltaType);
        
        RectTransform targetRect = iconUI.MainRectTransform;
        
        Image targetImage = iconUI.GetMainImage();
        
        float targetScale = positive ? 1.5f : 0.7f;
        Color targetColor = positive ? Color.green : Color.red;

        const int pulses = 2;
        float halfPulseDuration = (duration / pulses) * 0.5f;

        targetRect.localScale = Vector3.one;
        iconUI.UpdateColor(Color.white);
        
        try
        {
            await Tween.Scale(iconUI.transform, Vector3.one * 1.5f, 0.4f,ease: Ease.InOutCirc);
            
            iconUI.UpdateCount(m_augmentService.AugmentsPoints[deltaType]);
            
            await Tween.Scale(iconUI.transform, Vector3.one * 1f, 0.4f,ease: Ease.InOutCirc);
            
            for (int i = 0; i < pulses; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                UniTask scaleUp = Tween.Scale(
                    targetRect,
                    startValue: Vector3.one,
                    endValue: Vector3.one * targetScale,
                    duration: halfPulseDuration,
                    ease: Ease.OutQuad
                ).ToUniTask(cancellationToken: cancellationToken);

                UniTask colorToTarget = Tween.Color(
                    targetImage,
                    startValue: Color.white,
                    endValue: targetColor,
                    duration: halfPulseDuration,
                    ease: Ease.OutQuad
                ).ToUniTask(cancellationToken: cancellationToken);

                await UniTask.WhenAll(scaleUp, colorToTarget);

                cancellationToken.ThrowIfCancellationRequested();

                UniTask scaleDown = Tween.Scale(
                    targetRect,
                    startValue: Vector3.one * targetScale,
                    endValue: Vector3.one,
                    duration: halfPulseDuration,
                    ease: Ease.InQuad
                ).ToUniTask(cancellationToken: cancellationToken);

                UniTask colorToWhite = Tween.Color(
                    targetImage,
                    startValue: targetColor,
                    endValue: Color.white,
                    duration: halfPulseDuration,
                    ease: Ease.InQuad
                ).ToUniTask(cancellationToken: cancellationToken);

                await UniTask.WhenAll(scaleDown, colorToWhite);
            }
        }
        finally
        {
            if (targetRect != null)
            {
                Tween.StopAll(targetRect);
                targetRect.localScale = Vector3.one;
            }

            if (targetImage != null)
            {
                Tween.StopAll(targetImage);
                targetImage.color = Color.white;
            }
        }
    }
}