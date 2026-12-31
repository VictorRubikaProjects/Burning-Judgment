using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LayoutStatsRewardUI : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private SO_AugmentsUI dataAugmentsUI;

    [Header("Augment Icons")]
    [SerializeField] private AugmentIconUI augmentIconDashDistanceMax;
    [SerializeField] private AugmentIconUI augmentIconDashAttackRadius;
    [SerializeField] private AugmentIconUI augmentIconDashSpeed;
    [SerializeField] private AugmentIconUI augmentIconPushForce;
    [SerializeField] private AugmentIconUI augmentIconMaxStamina;
    [SerializeField] private AugmentIconUI augmentIconRefillStaminaByTime;

    [Header("Explanation Panel")]
    [SerializeField] private GameObject explanationPanel;
    [SerializeField] private TMP_Text explanationTitleText;
    [SerializeField] private TMP_Text explanationBodyText;
    [SerializeField] private Button closeExplanationButton;

    private AugmentService m_augmentService;

    private void Awake()
    {
        if (closeExplanationButton != null)
        {
            closeExplanationButton.onClick.AddListener(CloseExplanationPanel);
        }

        if (explanationPanel != null)
        {
            explanationPanel.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (closeExplanationButton != null)
        {
            closeExplanationButton.onClick.RemoveListener(CloseExplanationPanel);
        }
    }

    public void Setup(IReadOnlyList<SO_Card> drawnCards = null)
    {
        m_augmentService = ServiceLocator.Get<AugmentService>();

        HashSet<AugmentDeltas.DeltaType> drawnTypes = CollectDrawnDeltaTypes(drawnCards);

        SetupIcon(
            augmentIconDashDistanceMax,
            dataAugmentsUI.spriteDashDistanceIcon,
            AugmentDeltas.DeltaType.DashDistance,
            "Distance de dash",
            "Augmente la distance maximale parcourue lors d'un dash.",
            drawnTypes
        );

        SetupIcon(
            augmentIconDashAttackRadius,
            dataAugmentsUI.spriteDashRangeIcon,
            AugmentDeltas.DeltaType.DashRange,
            "Portée d'attaque du dash",
            "Élargit la zone d'effet de l'attaque pendant le dash.",
            drawnTypes
        );

        SetupIcon(
            augmentIconDashSpeed,
            dataAugmentsUI.spriteDashSpeedIcon,
            AugmentDeltas.DeltaType.DashSpeed,
            "Vitesse de dash",
            "Accélère le déplacement pendant le dash.",
            drawnTypes
        );

        SetupIcon(
            augmentIconPushForce,
            dataAugmentsUI.spritePushForceIcon,
            AugmentDeltas.DeltaType.PushForce,
            "Force de poussée",
            "Augmente l'impact et le recul appliqués aux cibles.",
            drawnTypes
        );

        SetupIcon(
            augmentIconMaxStamina,
            dataAugmentsUI.spriteMaxStaminaIcon,
            AugmentDeltas.DeltaType.MaxStamina,
            "Endurance max",
            "Augmente la réserve totale d'endurance.",
            drawnTypes
        );

        SetupIcon(
            augmentIconRefillStaminaByTime,
            dataAugmentsUI.spriteRefillStaminaByTimeIcon,
            AugmentDeltas.DeltaType.RefillStaminaByTime,
            "Régénération d'endurance",
            "Accélère la récupération d'endurance dans le temps.",
            drawnTypes
        );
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
        if (iconUI == null)
        {
            Debug.LogWarning($"[{name}] IconUI manquant pour {type}", this);
            return;
        }

        int points = m_augmentService != null && m_augmentService.AugmentsPoints.TryGetValue(type, out int p)
            ? p
            : 0;

        bool isOwned = points > 0;
        bool isDrawn = drawnTypes != null && drawnTypes.Contains(type);
        bool isInteractable = isOwned || isDrawn;

        string valueLabel = points.ToString();

        Button button = iconUI.GetComponent<Button>();
        if (button == null)
        {
            button = iconUI.GetComponentInChildren<Button>();
        }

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

        if (sprite == null)
        {
            Debug.LogWarning($"[{name}] Sprite manquant dans SO_AugmentsUI pour {type}", this);
        }

        iconUI.Setup(sprite, valueLabel, type);

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = true;
            button.onClick.AddListener(() => OpenExplanationPanel(title, description, valueLabel));
        }
    }

    private void OpenExplanationPanel(string title, string description, string points)
    {
        if (explanationPanel == null) return;

        if (explanationTitleText != null)
        {
            explanationTitleText.text = $"{title} (+{points})";
        }

        if (explanationBodyText != null)
        {
            explanationBodyText.text = description;
        }

        explanationPanel.SetActive(true);
    }

    public void CloseExplanationPanel()
    {
        if (explanationPanel != null)
        {
            explanationPanel.SetActive(false);
        }
    }
}
