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

    private AugmentIconUI m_augmentIconDashDistanceMax;
    private AugmentIconUI m_augmentIconDashAttackRadius;
    private AugmentIconUI m_augmentIconDashSpeed;
    private AugmentIconUI m_augmentIconPushForce;
    private AugmentIconUI m_augmentIconComboMultiplier;

    private AugmentService m_augmentService;

    private const int AugmentsCount = 5;
    private const float AugmentsIconRadius = 350f;

    private float m_orbitAngle;

    public void Setup()
    {
        PlayerCharacter player = ServiceLocator.Get<GameService>()?.Player;

        if (player == null)
        {
            Debug.LogError("No player found", this);
            return;
        }

        SO_PlayerStats data = player.ActiveStats;
        
        m_augmentService = ServiceLocator.Get<AugmentService>();

        m_augmentIconDashDistanceMax = CreateAugmentIcon(
            dataAugmentsUI.spriteDashDistanceIcon,
            m_augmentService.ComputeDelta(m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.DashDistance]).ToString()
        );

        m_augmentIconDashAttackRadius = CreateAugmentIcon(
            dataAugmentsUI.spriteDashRangeIcon,
            m_augmentService.ComputeDelta(m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.DashRange]).ToString()
        );

        m_augmentIconDashSpeed = CreateAugmentIcon(
            dataAugmentsUI.spriteDashSpeedIcon,
            m_augmentService.ComputeDelta(m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.DashSpeed]).ToString()
        );

        m_augmentIconPushForce = CreateAugmentIcon(
            dataAugmentsUI.spritePushForceIcon,
            m_augmentService.ComputeDelta(m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.PushForce]).ToString()
        );

        m_augmentIconComboMultiplier = CreateAugmentIcon(
            dataAugmentsUI.spriteComboMultiplierIcon,
            m_augmentService.ComputeDelta(m_augmentService.AugmentsPoints[AugmentDeltas.DeltaType.ComboMultiplier], true).ToString()
        );

        float angleStep = 360f / AugmentsCount;

        for (int i = 0; i < AugmentsCount; i++)
        {
            if (i >= augmentsContainer.childCount) continue;

            Transform child = augmentsContainer.GetChild(i);
            if (child == null) continue;

            float angle = m_orbitAngle - i * angleStep;
            float rad = angle * Mathf.Deg2Rad;

            child.localPosition = new Vector3(
                Mathf.Cos(rad) * AugmentsIconRadius,
                Mathf.Sin(rad) * AugmentsIconRadius,
                0f
            );
        }
    }

    private AugmentIconUI CreateAugmentIcon(Sprite icon, string label)
    {
        AugmentIconUI instance = Instantiate(augmentIconPrefab, augmentsContainer);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        instance.Setup(icon, label);
        return instance;
    }
}