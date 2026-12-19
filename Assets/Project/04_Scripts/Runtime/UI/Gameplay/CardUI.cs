using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardUI : MonoBehaviour
{
    
    [Header("References")]
    [SerializeField] private CanvasGroup alphaCard;
    [SerializeField] private Image imageIcon;
    [SerializeField] private Button buttonAction;
    [SerializeField] private TMP_Text textName;
    [SerializeField] private GameObject foreground;
    [SerializeField] private GameObject background;
    [SerializeField] private HorizontalLayoutGroup layoutIconAugments;
    [SerializeField] private Material rarityEffectMaterial;
    [SerializeField] private Image rarityEffectImage;

    [Header("Prefabs")]
    [SerializeField] private AugmentIconUI augmentIconPrefab;
    
    [Header("Theming / Rarity Elements")]
    [SerializeField] private Image imageCardBackground;
    [SerializeField] private Image imageForeGround;

    [Header("Data")] [SerializeField] private SO_AugmentsUI dataUI;

    private SO_Card m_cardData;
    private Sequence m_activeSequence;
    private AugmentService m_augmentService;

    private Material m_materialRarityEffectInstance;
    private static readonly int RevealAmountId = Shader.PropertyToID("_RevealAmount");
    private static readonly int ColorHighLightId = Shader.PropertyToID("_Color_Highlight");
    private static readonly int ColorTrailId = Shader.PropertyToID("_Color_Trail");


    public SO_Card CardData => m_cardData;

    public event Action<CardUI, SO_Card> OnChosen;

    private void Awake()
    {
        if (buttonAction != null)
        {
            buttonAction.onClick.AddListener(HandleClick);
        }
        
        m_augmentService = ServiceLocator.Get<AugmentService>();

        m_materialRarityEffectInstance = new Material(rarityEffectMaterial);
        rarityEffectImage.material = m_materialRarityEffectInstance;

        m_materialRarityEffectInstance.SetFloat(RevealAmountId, 0);
    }

    private void OnDestroy()
    {
        if (m_activeSequence.isAlive)
        {
            m_activeSequence.Stop();
        }

        if (buttonAction != null)
        {
            buttonAction.onClick.RemoveListener(HandleClick);
        }

        Destroy(m_materialRarityEffectInstance);
        m_materialRarityEffectInstance = null;
    }

    public void Setup(SO_Card card, SO_CardThemeDatabase themeDatabase, bool hide = true)
    {
        m_cardData = card;

        if (alphaCard != null) alphaCard.alpha = 1f;

        if (imageIcon != null)
        {
            imageIcon.sprite = card.Icon;
            imageIcon.enabled = card.Icon != null;
        }

        if (textName != null) textName.text = card.DisplayName;

        if (themeDatabase != null)
        {
            SO_CardRarityTheme theme = themeDatabase.GetTheme(card.Rarity);
            if (theme != null)
            {
                if (textName != null) textName.color = theme.TitleTextColor;

                if (imageCardBackground != null && theme.BackgroundSprite != null)
                {
                    imageCardBackground.sprite = theme.BackgroundSprite;
                }

                if (imageForeGround != null && theme.ForegroundSprite != null)
                {
                    imageForeGround.sprite = theme.ForegroundSprite;
                }

                m_materialRarityEffectInstance.SetColor(ColorHighLightId, theme.HighlightColor);
                m_materialRarityEffectInstance.SetColor(ColorTrailId, theme.TrailColor);
            }
        }

        if (hide)
        {
            SetFaceVisible(showFront: false);
            transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            transform.localScale = Vector3.zero;
            SpawnIconAugment(card);
        }
        else
        {
            SetFaceVisible(showFront: true);
            transform.localEulerAngles = new Vector3(0f,0, 0f);
            transform.localScale = Vector3.one;
        }
        
        SetInteractable(false);
    }

    public void SetupNotFound(Sprite foregroundSprite, SO_Card data)
    {
        m_cardData = null;

        if (alphaCard != null) alphaCard.alpha = 1f;

        if (imageIcon != null)
        {
            imageIcon.sprite = null;
            imageIcon.enabled = false;
        }

        if (textName != null) textName.text = data.DisplayName;

        if (imageCardBackground != null) imageCardBackground.sprite = null;

        if (imageForeGround != null)
        {
            imageForeGround.sprite = foregroundSprite;
            imageForeGround.enabled = foregroundSprite != null;
            imageForeGround.gameObject.SetActive(true);
        }

        SetFaceVisible(showFront: true);
        transform.localEulerAngles = Vector3.zero;
        transform.localScale = Vector3.one;

        SetInteractable(false);
    }

    public async UniTask FlipAndRevealAsync(float duration, CardRarity rarity, CancellationToken token)
    {
        if (this == null) return;

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, this.GetCancellationTokenOnDestroy());
        CancellationToken ct = linkedCts.Token;

        bool isHighRarity = rarity is CardRarity.Epic or CardRarity.Legendary;

        if (isHighRarity)
        {
            float durationShake = rarity is CardRarity.Legendary ? 1.5f : 0.75f;
            Vector3 strength = rarity is CardRarity.Legendary ? new Vector3(0f, 0f, 12f) : new Vector3(0f, 0f, 6f);
            float frequency = rarity is CardRarity.Legendary ? 23f : 16f;

            float anticipationScale = rarity is CardRarity.Legendary ? 1.12f : 1.06f;

            if (m_activeSequence.isAlive) m_activeSequence.Stop();

            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;

            m_activeSequence = Sequence.Create()
                .Group(Tween.ShakeLocalRotation(transform, strength, durationShake, frequency))
                .Group(
                    Sequence.Create()
                        .Chain(Tween.Scale(transform, Vector3.one * anticipationScale, durationShake * 0.65f, ease: Ease.OutQuad))
                        .Chain(Tween.Scale(transform, Vector3.one, durationShake * 0.35f, ease: Ease.InBack))
                );

            try
            {
                await m_activeSequence.ToUniTask(cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
                if (m_activeSequence.isAlive) m_activeSequence.Stop();
                return;
            }
        }

        if (this == null) return;
        if (m_activeSequence.isAlive) m_activeSequence.Stop();

        bool swapped = false;
        float halfFlipDuration = Mathf.Max(0.05f, duration * 0.5f);

        Sequence flipSeq = Sequence.Create()
            .Group(Tween.Scale(transform, Vector3.one, duration, ease: Ease.OutBack))
            .Chain(Tween.Custom(180f, 0f, halfFlipDuration, ease: Ease.InOutQuad, onValueChange: angle =>
            {
                if (this == null) return;
                transform.localEulerAngles = new Vector3(0f, angle, 0f);

                if (!swapped && angle <= 90f)
                {
                    swapped = true;
                    SetFaceVisible(showFront: true);
                }
            }));

        if (isHighRarity)
        {
            float punchDuration = rarity is CardRarity.Legendary ? 0.28f : 0.2f;
            Vector3 punchStrength = rarity is CardRarity.Legendary
                ? new Vector3(0.22f, 0.22f, 0f)
                : new Vector3(0.14f, 0.14f, 0f);
            float punchFrequency = rarity is CardRarity.Legendary ? 10f : 8f;

            flipSeq = flipSeq.Chain(
                Tween.PunchScale(transform, punchStrength, punchDuration, punchFrequency, easeBetweenShakes: Ease.OutQuad)
            );
        }

        m_activeSequence = flipSeq;

        try
        {
            await m_activeSequence.ToUniTask(cancellationToken: ct);
        }
        catch (OperationCanceledException)
        {
            if (m_activeSequence.isAlive) m_activeSequence.Stop();
            return;
        }

     
        if (this == null) return;

        transform.localEulerAngles = Vector3.zero;
        transform.localScale = Vector3.one;
        SetFaceVisible(showFront: true);
        SetInteractable(true);

        await CardRarityEffectAnimation(1f, ct);
    }


    public async UniTask PlaySelectAnimationAsync(float duration = 0.4f)
    {
        SetInteractable(false);

        if (m_activeSequence.isAlive)
        {
            m_activeSequence.Stop();
        }

        m_activeSequence = Sequence.Create()
            .Chain(Tween.Scale(transform, Vector3.one * 1.15f, duration * 0.3f, ease: Ease.OutQuad))
            .Chain(Tween.Scale(transform, Vector3.zero, duration * 0.7f, ease: Ease.InQuad));

        try
        {
            await m_activeSequence.ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());
        }
        catch (OperationCanceledException)
        {
            if (m_activeSequence.isAlive) m_activeSequence.Stop();
        }
    }

    public async UniTask PlayNonSelectAnimationAsync(float duration = 0.4f)
    {
        SetInteractable(false);

        if (alphaCard == null) return;

        try
        {
            await Tween.Alpha(alphaCard, 0f, duration, Ease.OutCirc)
                .ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());
        }
        catch (OperationCanceledException)
        {
        }
    }

    public void SetInteractable(bool value)
    {
        if (buttonAction != null)
        {
            buttonAction.interactable = value;
        }
    }

    private void SetFaceVisible(bool showFront)
    {
        if (foreground != null) foreground.SetActive(showFront);
        if (background != null) background.SetActive(!showFront);
    }

    private void HandleClick() => OnChosen?.Invoke(this, m_cardData);

    private void SpawnIconAugment(SO_Card data)
    {
        List<AugmentDeltas.DeltaType> modifiedAugments = data.Deltas.GetAllDeltaTypeModified();

        foreach (AugmentDeltas.DeltaType deltaType in modifiedAugments)
        {
            switch (deltaType)
            {
                case AugmentDeltas.DeltaType.DashDistance:
                    CreateAugmentIcon(dataUI.spriteDashDistanceIcon, m_augmentService.ComputeDelta(data.Deltas.DashMaxDistance).ToString());
                    break;
                case AugmentDeltas.DeltaType.DashRange:
                    CreateAugmentIcon(dataUI.spriteDashRangeIcon, m_augmentService.ComputeDelta(data.Deltas.DashAttackRadius).ToString());
                    break;
                case AugmentDeltas.DeltaType.DashSpeed:
                    CreateAugmentIcon(dataUI.spriteDashSpeedIcon, m_augmentService.ComputeDelta(data.Deltas.DashSpeed).ToString());
                    break;
                case AugmentDeltas.DeltaType.MaxStamina:
                    CreateAugmentIcon(dataUI.spriteMaxStaminaIcon, m_augmentService.ComputeDelta(data.Deltas.MaxStamina).ToString());
                    break;
                case AugmentDeltas.DeltaType.RefillStaminaByTime:
                    CreateAugmentIcon(dataUI.spriteRefillStaminaByTimeIcon, m_augmentService.ComputeDelta(data.Deltas.RefillStaminaAmountByTime).ToString());
                    break;
                case AugmentDeltas.DeltaType.RefillStaminaByEnemyPushed:
                    CreateAugmentIcon(dataUI.spriteRefillStaminaByEnemyPushedIcon, m_augmentService.ComputeDelta(data.Deltas.RefillStaminaAmountByEnemyPushed).ToString());
                    break;
                case AugmentDeltas.DeltaType.PushForce:
                    CreateAugmentIcon(dataUI.spritePushForceIcon, m_augmentService.ComputeDelta(data.Deltas.PushForce).ToString());
                    break;
                case AugmentDeltas.DeltaType.RefillStaminaByEnemyKilled:
                    CreateAugmentIcon(dataUI.spriteRefillStaminaByEnemyKilledIcon, m_augmentService.ComputeDelta(data.Deltas.RefillStaminaAmountByEnemyKilled).ToString());
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
    
    private AugmentIconUI CreateAugmentIcon(Sprite icon, string label)
    {
        AugmentIconUI instance = Instantiate(augmentIconPrefab, layoutIconAugments.transform);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        instance.Setup(icon, label);
        return instance;
    }

    private async UniTask CardRarityEffectAnimation(float duration, CancellationToken cts)
    {
        float elapsedTime = 0;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float ratio = Mathf.Clamp01(elapsedTime / duration);

            if (m_materialRarityEffectInstance){
                m_materialRarityEffectInstance.SetFloat(RevealAmountId, ratio);
                rarityEffectImage.SetMaterialDirty();
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: cts);
        }

        m_materialRarityEffectInstance.SetFloat(RevealAmountId, 1);


    }
}