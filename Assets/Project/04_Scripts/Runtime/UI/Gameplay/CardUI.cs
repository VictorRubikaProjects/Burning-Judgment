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
    [Serializable]
    public class HighRaritySettings
    {
        public float ShakeDuration;
        public Vector3 ShakeStrength;
        public float ShakeFrequency;
        public float AnticipationScale;
        public float PunchDuration;
        public Vector3 PunchStrength;
        public float PunchFrequency;
    }

    [Header("References")]
    [SerializeField] private CanvasGroup alphaCard;
    [SerializeField] private Image imageIcon;
    [SerializeField] private Button buttonAction;
    [SerializeField] private TMP_Text textName;
    [SerializeField] private GameObject foreground;
    [SerializeField] private GameObject background;
    [SerializeField] private VerticalLayoutGroup layoutIconAugments;
    [SerializeField] private Material rarityEffectMaterial;
    [SerializeField] private Image rarityEffectImage;
    [SerializeField] private GameObject notFoundPart;
    [SerializeField] private Image lockImage;

    [Header("Prefabs")]
    [SerializeField] private AugmentIconUI augmentIconPrefab;

    [Header("Theming / Rarity Elements")]
    [SerializeField] private Image imageCardBackground;
    [SerializeField] private Image imageForeGround;
    [SerializeField] private List<CardRarity> rarity;
    [SerializeField] private List<Sprite> spritesNotFound;

    private Dictionary<CardRarity, Sprite> m_dictionnarySpritesNotFound;

    [Header("Data")]
    [SerializeField] private SO_AugmentsUI dataUI;

    [Header("Setup")]
    [SerializeField] private float defaultAlpha = 1f;
    [SerializeField] private Vector3 hiddenEulerAngles = new Vector3(0f, 180f, 0f);
    [SerializeField] private Vector3 shownEulerAngles = Vector3.zero;
    [SerializeField] private Vector3 hiddenScale = Vector3.zero;
    [SerializeField] private Vector3 shownScale = Vector3.one;

    [Header("High Rarity - Epic")]
    [SerializeField]
    private HighRaritySettings epicSettings = new HighRaritySettings
    {
        ShakeDuration = 0.75f,
        ShakeStrength = new Vector3(0f, 0f, 6f),
        ShakeFrequency = 16f,
        AnticipationScale = 1.06f,
        PunchDuration = 0.2f,
        PunchStrength = new Vector3(0.14f, 0.14f, 0f),
        PunchFrequency = 8f
    };

    [Header("High Rarity - Legendary")]
    [SerializeField]
    private HighRaritySettings legendarySettings = new HighRaritySettings
    {
        ShakeDuration = 1.5f,
        ShakeStrength = new Vector3(0f, 0f, 12f),
        ShakeFrequency = 23f,
        AnticipationScale = 1.12f,
        PunchDuration = 0.28f,
        PunchStrength = new Vector3(0.22f, 0.22f, 0f),
        PunchFrequency = 10f
    };

    [Header("High Rarity - Anticipation")]
    [SerializeField, Range(0f, 1f)] private float anticipationScaleUpRatio = 0.65f;
    [SerializeField, Range(0f, 1f)] private float anticipationScaleDownRatio = 0.35f;

    [Header("Flip")]
    [SerializeField] private float flipStartAngle = 180f;
    [SerializeField] private float flipEndAngle = 0f;
    [SerializeField] private float flipFaceSwapAngle = 90f;
    [SerializeField, Range(0f, 1f)] private float halfFlipDurationRatio = 0.5f;
    [SerializeField] private float minHalfFlipDuration = 0.05f;

    [Header("Rarity Effect")]
    [SerializeField] private float rarityRevealDuration = 1f;
    [SerializeField] private float rarityRevealStartAmount = 0f;
    [SerializeField] private float rarityRevealEndAmount = 1f;

    [Header("Select Animation")]
    [SerializeField] private float selectDefaultDuration = 0.4f;
    [SerializeField] private float selectPeakScale = 1.15f;
    [SerializeField] private float selectPeakDurationRatio = 0.3f;
    [SerializeField] private float selectShrinkDurationRatio = 0.7f;

    [Header("Non Select Animation")]
    [SerializeField] private float nonSelectDefaultDuration = 0.4f;
    [SerializeField] private float nonSelectTargetAlpha = 0f;

    [Header("Idle Levitation")]
    [SerializeField] private float levitationAmplitudeY = 8f;
    [SerializeField] private float levitationDuration = 1.8f;
    [SerializeField] private float levitationScaleDelta = 0.025f;
    [SerializeField] private Ease levitationEase = Ease.InOutSine;

    private Sequence m_levitationSequence;
    private Vector2 m_baseAnchoredPos;
    private bool m_hasBaseAnchoredPos;

    private SO_Card m_cardData;
    private Sequence m_activeSequence;
    private AugmentService m_augmentService;

    private Material m_materialRarityEffectInstance;
    private static readonly int RevealAmountId = Shader.PropertyToID("_RevealAmount");
    private static readonly int ColorHighLightId = Shader.PropertyToID("_Color_Highlight");
    private static readonly int ColorTrailId = Shader.PropertyToID("_Color_Trail");

    public SO_Card CardData => m_cardData;

    public event Action<CardUI, SO_Card> OnChosen;

    private CancellationTokenSource m_ctsIdleCard;

    private void Awake()
    {
        if (buttonAction != null)
        {
            buttonAction.onClick.AddListener(HandleClick);
        }

        m_augmentService = ServiceLocator.Get<AugmentService>();

        m_materialRarityEffectInstance = new Material(rarityEffectMaterial);
        rarityEffectImage.material = m_materialRarityEffectInstance;

        m_materialRarityEffectInstance.SetFloat(RevealAmountId, rarityRevealStartAmount);

        m_dictionnarySpritesNotFound = new Dictionary<CardRarity, Sprite>();

        for (int i = 0; i < rarity.Count; i++)
        {
            m_dictionnarySpritesNotFound.Add(rarity[i], spritesNotFound[i]);
        }

        m_ctsIdleCard = new CancellationTokenSource();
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

        StopLevitation();
    }

    public void Setup(SO_Card card, SO_CardThemeDatabase themeDatabase, bool hide = true)
    {
        m_cardData = card;

        if (alphaCard != null) alphaCard.alpha = defaultAlpha;

        if (imageIcon != null)
        {
            imageIcon.sprite = card.Icon;
            imageIcon.enabled = card.Icon != null;
        }

        notFoundPart.SetActive(false);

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
            transform.localEulerAngles = hiddenEulerAngles;
            transform.localScale = hiddenScale;
            SpawnIconAugment(card);
        }
        else
        {
            SetFaceVisible(showFront: true);
            transform.localEulerAngles = shownEulerAngles;
            transform.localScale = shownScale;
        }

        SetInteractable(false);
    }

    public void SetupNotFound(Sprite foregroundSprite, SO_Card data)
    {
        m_cardData = null;

        if (alphaCard != null) alphaCard.alpha = defaultAlpha;

        if (imageIcon != null)
        {
            imageIcon.sprite = null;
            imageIcon.enabled = false;
        }

        notFoundPart.SetActive(true);

        lockImage.sprite = m_dictionnarySpritesNotFound[data.Rarity];

        if (textName != null) textName.text = ""; // data.DisplayName;

        if (imageCardBackground != null) imageCardBackground.sprite = null;

        if (imageForeGround != null)
        {
            imageForeGround.sprite = foregroundSprite;
            imageForeGround.enabled = foregroundSprite != null;
            imageForeGround.gameObject.SetActive(true);
        }

        SetFaceVisible(showFront: true);
        transform.localEulerAngles = shownEulerAngles;
        transform.localScale = shownScale;

        SetInteractable(false);
    }

    public async UniTask FlipAndRevealAsync(float duration, CardRarity rarity, CancellationToken token)
    {
        if (this == null) return;

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, this.GetCancellationTokenOnDestroy());
        CancellationToken ct = linkedCts.Token;

        bool isHighRarity = rarity is CardRarity.Epic or CardRarity.Legendary;
        HighRaritySettings settings = rarity is CardRarity.Legendary ? legendarySettings : epicSettings;

        if (isHighRarity)
        {
            if (m_activeSequence.isAlive) m_activeSequence.Stop();

            transform.localScale = shownScale;
            transform.localRotation = Quaternion.identity;

            m_activeSequence = Sequence.Create()
                .Group(Tween.ShakeLocalRotation(transform, settings.ShakeStrength, settings.ShakeDuration, settings.ShakeFrequency))
                .Group(
                    Sequence.Create()
                        .Chain(Tween.Scale(transform, shownScale * settings.AnticipationScale, settings.ShakeDuration * anticipationScaleUpRatio, ease: Ease.OutQuad))
                        .Chain(Tween.Scale(transform, shownScale, settings.ShakeDuration * anticipationScaleDownRatio, ease: Ease.InBack))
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
        float halfFlipDuration = Mathf.Max(minHalfFlipDuration, duration * halfFlipDurationRatio);

        Sequence flipSeq = Sequence.Create()
            .Group(Tween.Scale(transform, shownScale, duration, ease: Ease.OutBack))
            .Chain(Tween.Custom(flipStartAngle, flipEndAngle, halfFlipDuration, ease: Ease.InOutQuad, onValueChange: angle =>
            {
                if (this == null) return;
                transform.localEulerAngles = new Vector3(0f, angle, 0f);

                if (!swapped && angle <= flipFaceSwapAngle)
                {
                    swapped = true;
                    SetFaceVisible(showFront: true);
                }
            }));

        if (isHighRarity)
        {
            flipSeq = flipSeq.Chain(
                Tween.PunchScale(transform, settings.PunchStrength, settings.PunchDuration, settings.PunchFrequency, easeBetweenShakes: Ease.OutQuad)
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

        transform.localEulerAngles = shownEulerAngles;
        transform.localScale = shownScale;
        SetFaceVisible(showFront: true);
        SetInteractable(true);

        await CardRarityEffectAnimation(rarityRevealDuration, ct);

        PlayLevitationCardEffect(ct).Forget();
    }

    public async UniTask PlaySelectAnimationAsync(float? duration = null)
    {
        StopLevitation();

        float resolvedDuration = duration ?? selectDefaultDuration;

        SetInteractable(false);

        if (m_activeSequence.isAlive)
        {
            m_activeSequence.Stop();
        }

        m_activeSequence = Sequence.Create()
            .Chain(Tween.Scale(transform, shownScale * selectPeakScale, resolvedDuration * selectPeakDurationRatio, ease: Ease.OutQuad))
            .Chain(Tween.Scale(transform, hiddenScale, resolvedDuration * selectShrinkDurationRatio, ease: Ease.InQuad));

        try
        {
            await m_activeSequence.ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());
        }
        catch (OperationCanceledException)
        {
            if (m_activeSequence.isAlive) m_activeSequence.Stop();
        }
    }

    public async UniTask PlayNonSelectAnimationAsync(float? duration = null)
    {
        StopLevitation();

        float resolvedDuration = duration ?? nonSelectDefaultDuration;

        SetInteractable(false);

        if (alphaCard == null) return;

        try
        {
            await Tween.Alpha(alphaCard, nonSelectTargetAlpha, resolvedDuration, Ease.OutCirc)
                .ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());
        }
        catch (OperationCanceledException)
        {
        }
    }

    public async UniTask PlayLevitationCardEffect(CancellationToken externalToken = default)
    {
        if (this == null) return;

        StopLevitation();
        m_ctsIdleCard = new CancellationTokenSource();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            m_ctsIdleCard.Token,
            externalToken,
            this.GetCancellationTokenOnDestroy()
        );
        CancellationToken ct = linkedCts.Token;

        RectTransform rectTransform = transform as RectTransform;
        if (rectTransform != null && !m_hasBaseAnchoredPos)
        {
            m_baseAnchoredPos = rectTransform.anchoredPosition;
            m_hasBaseAnchoredPos = true;
        }

        Vector3 baseScale = shownScale;
        Vector3 targetScale = baseScale * (1f + levitationScaleDelta);

        Tween yTween = Tween.UIAnchoredPositionY(
            rectTransform,
            m_baseAnchoredPos.y + levitationAmplitudeY,
            levitationDuration,
            ease: levitationEase,
            cycles: 2,
            cycleMode: CycleMode.Yoyo);

        Tween scaleTween = Tween.Scale(
            transform,
            targetScale,
            levitationDuration,
            ease: levitationEase,
            cycles: 2,
            cycleMode: CycleMode.Yoyo);

        m_levitationSequence = Sequence.Create()
            .Group(yTween)
            .Group(scaleTween);

        m_levitationSequence.SetRemainingCycles(-1);

        try
        {
            await UniTask.WaitUntilCanceled(ct);
        }
        catch (OperationCanceledException) { }
        finally
        {
            StopLevitation();

            if (this != null)
            {
                if (rectTransform != null && m_hasBaseAnchoredPos)
                {
                    rectTransform.anchoredPosition = m_baseAnchoredPos;
                }
                transform.localScale = shownScale;
            }
        }
    }

    private void StopLevitation()
    {
        if (m_levitationSequence.isAlive)
        {
            m_levitationSequence.Stop();
        }

        if (m_ctsIdleCard != null)
        {
            if (!m_ctsIdleCard.IsCancellationRequested)
            {
                m_ctsIdleCard.Cancel();
            }
            m_ctsIdleCard.Dispose();
            m_ctsIdleCard = null;
        }
    }

    public void SetInteractable(bool value)
    {
        if (buttonAction != null)
        {
            buttonAction.interactable = value;
        }
    }

    public void SetFaceVisible(bool showFront)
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
                    CreateAugmentIcon(
                        dataUI.spriteDashDistanceIcon,
                        m_augmentService.ComputeDelta(data.Deltas.DashMaxDistance).ToString(),
                        deltaType,
                        $"Dash Distance <color=green>+{data.Deltas.DashMaxDistance}%</color>");
                    break;
                case AugmentDeltas.DeltaType.DashRange:
                    CreateAugmentIcon(
                        dataUI.spriteDashRangeIcon,
                        m_augmentService.ComputeDelta(data.Deltas.DashAttackRadius).ToString(),
                        deltaType,
                        $"Attack Range <color=green>+{data.Deltas.DashAttackRadius}%</color>");
                    break;
                case AugmentDeltas.DeltaType.DashSpeed:
                    CreateAugmentIcon(
                        dataUI.spriteDashSpeedIcon,
                        m_augmentService.ComputeDelta(data.Deltas.DashSpeed).ToString(),
                        deltaType,
                        $"Speed <color=green>+{data.Deltas.DashSpeed}%</color>");
                    break;
                case AugmentDeltas.DeltaType.MaxStamina:
                    CreateAugmentIcon(
                        dataUI.spriteMaxStaminaIcon,
                        m_augmentService.ComputeDelta(data.Deltas.MaxStamina).ToString(),
                        deltaType,
                        $"Stamina <color=green>+{data.Deltas.MaxStamina}%</color>");
                    break;
                case AugmentDeltas.DeltaType.RefillStaminaByTime:
                    CreateAugmentIcon(
                        dataUI.spriteRefillStaminaByTimeIcon,
                        m_augmentService.ComputeDelta(data.Deltas.RefillStaminaAmountByTime).ToString(),
                        deltaType,
                        $"Refill Stamina <color=green>+{data.Deltas.RefillStaminaAmountByTime}%</color>");
                    break;
                case AugmentDeltas.DeltaType.PushForce:
                    CreateAugmentIcon(
                        dataUI.spritePushForceIcon,
                        m_augmentService.ComputeDelta(data.Deltas.PushForce).ToString(),
                        deltaType,
                        $"Strength <color=green>+{data.Deltas.PushForce}%</color>");
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }

    private AugmentIconUI CreateAugmentIcon(Sprite icon, string label, AugmentDeltas.DeltaType deltaType, string description)
    {
        AugmentIconUI instance = Instantiate(augmentIconPrefab, layoutIconAugments.transform);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        //instance.transform.localScale = Vector3.one; bad security but no choice for moment
        instance.Setup(icon, label, AugmentDeltas.GetDeltaNameByType(deltaType), description);
        return instance;
    }

    private async UniTask CardRarityEffectAnimation(float duration, CancellationToken cts)
    {
        float elapsedTime = 0;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float ratio = Mathf.Clamp01(elapsedTime / duration);

            if (m_materialRarityEffectInstance)
            {
                m_materialRarityEffectInstance.SetFloat(RevealAmountId, Mathf.Lerp(rarityRevealStartAmount, rarityRevealEndAmount, ratio));
                rarityEffectImage.SetMaterialDirty();
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: cts);
        }

        m_materialRarityEffectInstance.SetFloat(RevealAmountId, rarityRevealEndAmount);
    }

    public void SetRotationBase() => transform.localEulerAngles = shownEulerAngles;
}
