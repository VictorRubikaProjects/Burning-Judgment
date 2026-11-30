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

    [Header("Icon")]
    [SerializeField] private Image iconObject;

    [Header("Augment Icon")]
    [SerializeField] private Image augmentIconDashDistanceMax;
    [SerializeField] private Image augmentIconDashAttackRadius;
    [SerializeField] private Image augmentIconDashSpeed;
    [SerializeField] private Image augmentIconPushForce;
    [SerializeField] private Image augmentIconComboMultiplier;

    [Header("Text")]
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text descriptionName;

    [Header("Collection")]
    [SerializeField] private RectTransform[] augmentsRect;

    [Header("Orbit Settings")]
    [SerializeField] private float orbitSpeedDegPerSec = 22.5f;
    [SerializeField] private bool clockwise = true;

    [Header("Fade Settings")]
    [SerializeField, Min(0f)] private float appearDuration = 1f;
    [SerializeField, Min(0f)] private float disappearDuration = 1f;

    private const int AugmentsCount = 5;
    private const float AugmentsIconRadius = 350f;

    private float m_orbitAngle;
    private bool m_shouldOrbit;
    
    private Tween m_alphaTween;
    private Tween m_disappearTween;
    private Tween m_augmentsIconTween;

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
        StopTweens();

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

        foreach (RectTransform rect in augmentsRect)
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

        foreach (RectTransform rect in augmentsRect)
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
        if (augmentsRect == null || augmentsRect.Length < AugmentsCount)
        {
            Debug.LogWarning($"{nameof(AugmentSummaryUI)}: augmentsRect is null or has fewer than {AugmentsCount} elements.", this);
            return;
        }

        float angleStep = 360f / AugmentsCount;

        for (int i = 0; i < AugmentsCount; i++)
        {
            if (augmentsRect[i] == null) continue;

            float angle = baseAngleDeg - i * angleStep;
            float rad = angle * Mathf.Deg2Rad;

            augmentsRect[i].localPosition = new Vector3(
                Mathf.Cos(rad) * AugmentsIconRadius,
                Mathf.Sin(rad) * AugmentsIconRadius,
                0f
            );
        }
    }

    public async UniTask HandleAugmentsIconAnimationAsync(SO_Card data, CancellationToken cancellationToken = default)
    {
        List<AugmentDeltas.DeltaType> deltaTypes = data.Deltas.GetAllDeltaTypeModified();
        const float durationIcon = 3f;

        List<UniTask> iconTasks = new(deltaTypes.Count);

        foreach (AugmentDeltas.DeltaType deltaType in deltaTypes)
        {
            switch (deltaType)
            {
                case AugmentDeltas.DeltaType.DashDistance:
                    if (augmentIconDashDistanceMax != null)
                        iconTasks.Add(AnimateIconAugment(augmentIconDashDistanceMax, durationIcon, data.Deltas.DashMaxDistance > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.DashRange:
                    if (augmentIconDashAttackRadius != null)
                        iconTasks.Add(AnimateIconAugment(augmentIconDashAttackRadius, durationIcon, data.Deltas.DashAttackRadius > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.DashSpeed:
                    if (augmentIconDashSpeed != null)
                        iconTasks.Add(AnimateIconAugment(augmentIconDashSpeed, durationIcon, data.Deltas.DashSpeed > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.PushForce:
                    if (augmentIconPushForce != null)
                        iconTasks.Add(AnimateIconAugment(augmentIconPushForce, durationIcon, data.Deltas.PushForce > 0, cancellationToken));
                    break;
                case AugmentDeltas.DeltaType.ComboMultiplier:
                    if (augmentIconComboMultiplier != null)
                        iconTasks.Add(AnimateIconAugment(augmentIconComboMultiplier, durationIcon, data.Deltas.ComboMultiplier > 0, cancellationToken));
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

    private async UniTask AnimateIconAugment(Image augmentIcon, float duration, bool positive, CancellationToken cancellationToken)
    {
        RectTransform target = augmentIcon.rectTransform;
        float targetScale = positive ? 1.5f : 0.7f;
        Color targetColor = positive ? Color.green : Color.red;

        const int pulses = 5;
        float halfPulseDuration = (duration / pulses) * 0.5f;

        target.localScale = Vector3.one;
        augmentIcon.color = Color.white;

        try
        {
            for (int i = 0; i < pulses; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                UniTask scaleUp = Tween.Scale(
                    target,
                    startValue: Vector3.one,
                    endValue: Vector3.one * targetScale,
                    duration: halfPulseDuration,
                    ease: Ease.OutQuad
                ).ToUniTask(cancellationToken: cancellationToken);

                UniTask colorToTarget = Tween.Color(
                    augmentIcon,
                    startValue: Color.white,
                    endValue: targetColor,
                    duration: halfPulseDuration,
                    ease: Ease.OutQuad
                ).ToUniTask(cancellationToken: cancellationToken);

                await UniTask.WhenAll(scaleUp, colorToTarget);

                cancellationToken.ThrowIfCancellationRequested();

                UniTask scaleDown = Tween.Scale(
                    target,
                    startValue: Vector3.one * targetScale,
                    endValue: Vector3.one,
                    duration: halfPulseDuration,
                    ease: Ease.InQuad
                ).ToUniTask(cancellationToken: cancellationToken);

                UniTask colorToWhite = Tween.Color(
                    augmentIcon,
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
            if (target != null)
            {
                Tween.StopAll(target);
                target.localScale = Vector3.one;
            }

            if (augmentIcon != null)
            {
                Tween.StopAll(augmentIcon);
                augmentIcon.color = Color.white;
            }
        }
    }
}