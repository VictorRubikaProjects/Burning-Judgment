using TMPro;
using UnityEngine;

public class LayoutStatsRewardUI : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private AugmentIconUI augmentIconPrefab;

    [Header("Data")]
    [SerializeField] private SO_AugmentsUI dataAugmentsUI;

    [Header("References")]
    [SerializeField] private RectTransform augmentsContainer;
    
    [Header("Settings")]
    [SerializeField] private float augmentsIconRadius = 300f;
    [SerializeField] private float yOffset = 0;
    [SerializeField] private float xOffset = 0;
    [SerializeField] private float orbitAngle;

    private AugmentIconUI m_augmentIconDashDistanceMax;
    private AugmentIconUI m_augmentIconDashAttackRadius;
    private AugmentIconUI m_augmentIconDashSpeed;
    private AugmentIconUI m_augmentIconPushForce;
    private AugmentIconUI m_augmentIconMaxStamina;
    private AugmentIconUI m_augmentIconRefillStaminaByTime;
    private AugmentIconUI m_augmentIconRefillStaminaByEnemyPushed;
    private AugmentIconUI m_augmentIconRefillStaminaByEnemyKilled;
    
    private AugmentService m_augmentService;

    private const int AugmentsCount = 8;
    

    public void Setup()
    {
        m_augmentService = ServiceLocator.Get<AugmentService>();

        m_augmentIconDashDistanceMax = CreateAugmentIcon(
            dataAugmentsUI.spriteDashDistanceIcon,
            m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.DashDistance].ToString(),
            AugmentDeltas.DeltaType.DashDistance
        );

        m_augmentIconDashAttackRadius = CreateAugmentIcon(
            dataAugmentsUI.spriteDashRangeIcon,
            m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.DashRange].ToString(),
            AugmentDeltas.DeltaType.DashRange
        );

        m_augmentIconDashSpeed = CreateAugmentIcon(
            dataAugmentsUI.spriteDashSpeedIcon,
            m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.DashSpeed].ToString(),
            AugmentDeltas.DeltaType.DashSpeed
        );

        m_augmentIconPushForce = CreateAugmentIcon(
            dataAugmentsUI.spritePushForceIcon,
            m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.PushForce].ToString(),
            AugmentDeltas.DeltaType.PushForce
        );
        
        m_augmentIconMaxStamina = CreateAugmentIcon(
            dataAugmentsUI.spriteMaxStaminaIcon,
            m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.MaxStamina].ToString(),
            AugmentDeltas.DeltaType.MaxStamina
        );

        m_augmentIconRefillStaminaByTime = CreateAugmentIcon(
            dataAugmentsUI.spriteRefillStaminaByTimeIcon,
            m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.RefillStaminaByTime].ToString(),
            AugmentDeltas.DeltaType.RefillStaminaByTime
        );

        m_augmentIconRefillStaminaByEnemyPushed = CreateAugmentIcon(
            dataAugmentsUI.spriteRefillStaminaByEnemyPushedIcon,
            m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.RefillStaminaByEnemyPushed].ToString(),
            AugmentDeltas.DeltaType.RefillStaminaByEnemyPushed
        );
        
        m_augmentIconRefillStaminaByEnemyKilled = CreateAugmentIcon(
            dataAugmentsUI.spriteRefillStaminaByEnemyKilledIcon,
            m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.RefillStaminaByEnemyKilled].ToString(),
            AugmentDeltas.DeltaType.RefillStaminaByEnemyKilled
        );
        
        RotateIcons();

        foreach (RectTransform augment  in augmentsContainer)
        {
            augment.localPosition += new Vector3(xOffset,yOffset, 0);
        }
    }
    

    [ContextMenu("Setup Icon")]
    private void RotateIcons()
    {
        float angleStep = 360f / AugmentsCount;

        for (int i = 0; i < AugmentsCount; i++)
        {
            if (i >= augmentsContainer.childCount) continue;

            Transform child = augmentsContainer.GetChild(i);
            if (child == null) continue;

            float angle = orbitAngle - i * angleStep;
            float rad = angle * Mathf.Deg2Rad;

            child.localPosition = new Vector3(
                Mathf.Cos(rad) * augmentsIconRadius,
                Mathf.Sin(rad) * augmentsIconRadius,
                0f
            );
        }
        
        foreach (RectTransform augment  in augmentsContainer)
        {
            augment.localPosition += new Vector3(xOffset,yOffset, 0);
        }
    }
    

    private AugmentIconUI CreateAugmentIcon(Sprite icon, string label, AugmentDeltas.DeltaType type)
    {
        AugmentIconUI instance = Instantiate(augmentIconPrefab, augmentsContainer);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        instance.Setup(icon, label,type);
        return instance;
    }
}