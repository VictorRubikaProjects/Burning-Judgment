using System;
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
    [SerializeField] private TMP_Text textDescription;
    [SerializeField] private TMP_Text statsSummary;
    [SerializeField] private GameObject foreground;
    [SerializeField] private GameObject background;

    [Header("Theming / Rarity Elements")]
    [SerializeField] private Image imageCardBackground;
    [SerializeField] private Image imageForeGround;

    private SO_Card m_cardData;
    private Sequence m_activeSequence;

    public event Action<CardUI, SO_Card> OnChosen;

    private void Awake()
    {
        if (buttonAction != null)
        {
            buttonAction.onClick.AddListener(HandleClick);
        }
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
        if (textDescription != null) textDescription.text = card.Description;

        if (themeDatabase != null)
        {
            SO_CardRarityTheme theme = themeDatabase.GetTheme(card.Rarity);
            if (theme != null)
            {
                if (textName != null) textName.color = theme.TitleTextColor;
                if (textDescription != null) textDescription.color = theme.DescriptionTextColor;

                if (imageCardBackground != null && theme.BackgroundSprite != null)
                {
                    imageCardBackground.sprite = theme.BackgroundSprite;
                }

                if (imageForeGround != null && theme.ForegroundSprite != null)
                {
                    imageForeGround.sprite = theme.ForegroundSprite;
                }
            }

            if (statsSummary != null)
            {
                statsSummary.text = themeDatabase.GetStatsSummaryByDeltas(m_cardData.Deltas);
            }
        }
        else if (statsSummary != null)
        {
            statsSummary.text = string.Empty;
        }

        if (hide)
        {
            SetFaceVisible(showFront: false);
            transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            transform.localScale = Vector3.zero;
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

        if (textDescription != null) textDescription.text = string.Empty;
        if (statsSummary != null) statsSummary.text = string.Empty;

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

    public async UniTask FlipAndRevealAsync(float duration, CancellationToken token)
    {
        if (m_activeSequence.isAlive)
        {
            m_activeSequence.Stop();
        }

        bool swapped = false;
        float halfFlipDuration = Mathf.Max(0.05f, duration * 0.5f);

        m_activeSequence = Sequence.Create()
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

        try
        {
            await m_activeSequence.ToUniTask(cancellationToken: token);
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
}