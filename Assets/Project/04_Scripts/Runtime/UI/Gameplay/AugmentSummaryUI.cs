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
    
    private const int AugmentsCount = 5;
    private const float AugmentsIconRadius = 350;
    
    public void Setup(SO_Card data)
    {
        //iconObject.sprite = spriteIconObject;
        
        Vector3[] finalPositionsIconAugment = new Vector3[AugmentsCount];
        float angleStep = 360f / AugmentsCount;

        for (int i = 0; i < AugmentsCount; i++)
        {
            float angle = - i * angleStep;
            
            float rad = angle * Mathf.Deg2Rad;
            
            finalPositionsIconAugment[i] = new Vector3(
                Mathf.Cos(rad) * AugmentsIconRadius,
                Mathf.Sin(rad) * AugmentsIconRadius,
                0f
            );
        }

        for (int i = 0; i < AugmentsCount; i++)
        {
            augmentsRect[i].localPosition = finalPositionsIconAugment[i];
        }
        
        descriptionText.text = data.Description;
        descriptionName.text = data.DisplayName;
    }


    public async UniTask HandleAugmentsIconAnimationAsync(SO_Card data)
    {
        List<AugmentDeltas.DeltaType> deltaTypes = data.Deltas.GetAllDeltaTypeModified();

        float durationIcon = 3f;
        
        foreach (var deltaType in deltaTypes)
        {
            switch (deltaType)
            {
                case AugmentDeltas.DeltaType.DashDistance:
                    AnimateIconAugment(augmentIconDashDistanceMax,durationIcon, data.Deltas.DashMaxDistance > 0).Forget();
                    break;
                case AugmentDeltas.DeltaType.DashRange:
                    AnimateIconAugment(augmentIconDashAttackRadius, durationIcon, data.Deltas.DashAttackRadius > 0).Forget();
                    break;
                case AugmentDeltas.DeltaType.DashSpeed:
                    AnimateIconAugment(augmentIconDashSpeed,durationIcon, data.Deltas.DashSpeed > 0).Forget();
                    break;
                case AugmentDeltas.DeltaType.PushForce:
                    AnimateIconAugment(augmentIconPushForce,durationIcon, data.Deltas.PushForce > 0).Forget();
                    break;
                case AugmentDeltas.DeltaType.ComboMultiplier:
                    AnimateIconAugment(augmentIconComboMultiplier, durationIcon,data.Deltas.ComboMultiplier > 0).Forget();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        
        await UniTask.Delay(TimeSpan.FromSeconds(durationIcon + 1));
    }

    private async UniTask AnimateIconAugment(Image augmentIcon, float duration, bool positive)
    {
        float targetScale = positive ? 1.5f : 0.7f;
        
        int count = 10;

        //Tween.Color(augmentIcon, positive ? Color.lawnGreen : Color.red);
        
        for (int i = 0; i < count; i++)
        {
            await Tween.Scale(
                augmentIcon.rectTransform,
                Vector3.one,
                Vector3.one * targetScale,
                duration/10,
                Ease.OutQuad,
                cycles: -1,
                cycleMode:CycleMode.Yoyo);
        }
        
    }

}
