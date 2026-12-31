using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

public class RewardTreasureUI : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private List<SO_Card> cards;
    [SerializeField] private SO_RarityDropTable dropTable;
    [SerializeField] private SO_CardThemeDatabase themeDatabase;

    [Header("Prefabs")]
    [SerializeField] private CardUI cardUIPrefab;

    [Header("Settings")]
    [SerializeField, Min(0)] private int numberCards = 2;
    [SerializeField, Min(0f)] private float spawnDuration = 0.45f;
    [SerializeField, Min(0f)] private float staggerDelay = 0.12f;
    [SerializeField, Min(0f)] private float rewardGroupHideDuration = 0.25f;

    [Header("Phase Announcer")]
    [SerializeField] private Image augmentPhaseAnnoucerImage;
    [SerializeField] private CanvasGroup phaseAnnouncerCanvasGroup;
    [SerializeField] private Vector3 phaseAnnouncerStartLocalPos = new Vector3(0f, 600f, 0f);
    [SerializeField] private float phaseAnnouncerDropDuration = 0.35f;
    [SerializeField] private float phaseAnnouncerBumpScale = 1.08f;
    [SerializeField] private float phaseAnnouncerBumpDuration = 0.12f;
    [SerializeField] private float phaseAnnouncerHoldDuration = 0.5f;
    [SerializeField] private float phaseAnnouncerFadeOutDuration = 0.25f;

    [Header("References")]
    [SerializeField] private CanvasGroup backgroundCanvasGroup;
    [SerializeField] private CanvasGroup rewardPartCanvasGroup;
    [SerializeField] private VerticalLayoutGroup layoutGroup;

    [Header("Externals Scripts")]
    [SerializeField] private LayoutStatsRewardUI layoutStatsRewardUI;
    [SerializeField] private AugmentSummaryUI augmentSummaryUI;

    private AugmentService m_augmentService;
    private readonly List<CardUI> m_spawned = new();

    private CancellationTokenSource m_ctReward;
    private CancellationTokenSource m_animCts;
    private Tween m_backgroundTween;
    private Tween m_rewardPartTween;
    private Sequence m_phaseAnnouncerSequence;
    private bool m_isChoosing;
    private bool m_isClosingSummary;

    private void Awake()
    {
        m_augmentService = ServiceLocator.Get<AugmentService>();
        if (backgroundCanvasGroup != null)
        {
            backgroundCanvasGroup.alpha = 0f;
        }
        if (phaseAnnouncerCanvasGroup != null)
        {
            phaseAnnouncerCanvasGroup.alpha = 1f;
            phaseAnnouncerCanvasGroup.interactable = false;
            phaseAnnouncerCanvasGroup.blocksRaycasts = false;
        }
        if (augmentPhaseAnnoucerImage != null)
        {
            augmentPhaseAnnoucerImage.transform.localPosition = phaseAnnouncerStartLocalPos;
            augmentPhaseAnnoucerImage.gameObject.SetActive(false);
        }
        if (augmentSummaryUI != null)
        {
            augmentSummaryUI.OnContinueClicked += HandleSummaryContinueClicked;
        }
    }

    private void OnDisable()
    {
        StopAnimations();
        Clear();
        m_isClosingSummary = false;
    }

    private void OnDestroy()
    {
        if (augmentSummaryUI != null)
        {
            augmentSummaryUI.OnContinueClicked -= HandleSummaryContinueClicked;
        }

        StopAnimations();
        Clear();
    }

    public async void Setup(CancellationTokenSource cts)
    {
        StopAnimations();
        Clear();

        m_ctReward = cts;
        m_isChoosing = false;
        m_isClosingSummary = false;
        m_animCts = CancellationTokenSource.CreateLinkedTokenSource(
            this.GetCancellationTokenOnDestroy(),
            cts?.Token ?? CancellationToken.None
        );
        CancellationToken token = m_animCts.Token;

        if (rewardPartCanvasGroup != null)
        {
            rewardPartCanvasGroup.alpha = 0f;
            rewardPartCanvasGroup.interactable = false;
            rewardPartCanvasGroup.blocksRaycasts = false;
        }

        if (backgroundCanvasGroup != null)
        {
            backgroundCanvasGroup.alpha = 0f;
            m_backgroundTween = Tween.Alpha(backgroundCanvasGroup, 1f, 0.35f, Ease.OutCirc);
        }

        try
        {
            await PlayPhaseAnnouncerAsync(token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (this == null) return;

        if (rewardPartCanvasGroup != null)
        {
            rewardPartCanvasGroup.alpha = 0f;
            rewardPartCanvasGroup.interactable = true;
            rewardPartCanvasGroup.blocksRaycasts = true;
            m_rewardPartTween = Tween.Alpha(rewardPartCanvasGroup, 1f, 0.25f, Ease.OutQuad);
        }

        List<SO_Card> drawnCards = m_augmentService.DrawCards(cards, dropTable, numberCards);

        if (drawnCards == null || drawnCards.Count == 0)
        {
            gameObject.SetActive(false);
            return;
        }

        foreach (SO_Card card in drawnCards)
        {
            CardUI cardUI = Instantiate(cardUIPrefab, layoutGroup.transform);
            cardUI.Setup(card, themeDatabase);
            cardUI.OnChosen += HandleCardChosen;
            m_spawned.Add(cardUI);
        }

        AnimateSpawnAsync(token).Forget();

        if (layoutStatsRewardUI != null)
        {
            layoutStatsRewardUI.Setup(drawnCards);
        }
    }

    private async UniTask PlayPhaseAnnouncerAsync(CancellationToken token)
    {
        if (augmentPhaseAnnoucerImage == null || phaseAnnouncerCanvasGroup == null) return;

        Transform announcerTransform = augmentPhaseAnnoucerImage.transform;

        augmentPhaseAnnoucerImage.gameObject.SetActive(true);
        announcerTransform.localPosition = phaseAnnouncerStartLocalPos;
        announcerTransform.localScale = Vector3.one;
        phaseAnnouncerCanvasGroup.alpha = 1f;
        phaseAnnouncerCanvasGroup.interactable = false;
        phaseAnnouncerCanvasGroup.blocksRaycasts = false;

        m_phaseAnnouncerSequence = Sequence.Create()
            .Chain(Tween.LocalPosition(announcerTransform, Vector3.zero, phaseAnnouncerDropDuration, Ease.OutCubic))
            .Chain(Tween.Scale(announcerTransform, Vector3.one * phaseAnnouncerBumpScale, phaseAnnouncerBumpDuration, Ease.OutQuad))
            .Chain(Tween.Scale(announcerTransform, Vector3.one, phaseAnnouncerBumpDuration, Ease.InQuad))
            .ChainDelay(phaseAnnouncerHoldDuration)
            .Chain(Tween.Alpha(phaseAnnouncerCanvasGroup, 0f, phaseAnnouncerFadeOutDuration, Ease.InQuad));

        await m_phaseAnnouncerSequence.ToUniTask(cancellationToken: token);

        augmentPhaseAnnoucerImage.gameObject.SetActive(false);
    }

    private void StopAnimations()
    {
        if (m_backgroundTween.isAlive)
        {
            m_backgroundTween.Stop();
        }

        if (m_rewardPartTween.isAlive)
        {
            m_rewardPartTween.Stop();
        }

        if (m_phaseAnnouncerSequence.isAlive)
        {
            m_phaseAnnouncerSequence.Stop();
        }

        if (augmentPhaseAnnoucerImage != null)
        {
            augmentPhaseAnnoucerImage.gameObject.SetActive(false);
        }

        if (m_animCts != null)
        {
            if (!m_animCts.IsCancellationRequested)
            {
                m_animCts.Cancel();
            }
            m_animCts.Dispose();
            m_animCts = null;
        }

        if (augmentSummaryUI != null)
        {
            augmentSummaryUI.StopTweens();
        }
    }

    private void Clear()
    {
        foreach (CardUI card in m_spawned)
        {
            if (card != null)
            {
                card.OnChosen -= HandleCardChosen;
                Destroy(card.gameObject);
            }
        }
        m_spawned.Clear();
    }

    private void HandleCardChosen(CardUI clickedCard, SO_Card card)
    {
        HandleCardChosenAsync(clickedCard, card).Forget();
    }

    private async UniTaskVoid HandleCardChosenAsync(CardUI clickedCard, SO_Card card)
    {
        if (m_isChoosing || this == null) return;
        m_isChoosing = true;

        CancellationToken token = m_animCts?.Token ?? this.GetCancellationTokenOnDestroy();

        List<UniTask> tasks = new(m_spawned.Count);

        foreach (CardUI spawned in m_spawned)
        {
            if (spawned == null) continue;
            spawned.SetInteractable(false);

            tasks.Add(spawned == clickedCard
                ? spawned.PlaySelectAnimationAsync()
                : spawned.PlayNonSelectAnimationAsync());
        }

        try
        {
            await UniTask.WhenAll(tasks);
            await UniTask.Delay(TimeSpan.FromSeconds(0.25f), cancellationToken: token);

            if (this == null) return;

            m_augmentService.AddCard(card);

            if (rewardPartCanvasGroup != null)
            {
                rewardPartCanvasGroup.interactable = false;
                rewardPartCanvasGroup.blocksRaycasts = false;

                if (rewardGroupHideDuration > 0f)
                {
                    if (m_rewardPartTween.isAlive) m_rewardPartTween.Stop();
                    m_rewardPartTween = Tween.Alpha(rewardPartCanvasGroup, 0f, rewardGroupHideDuration, Ease.InQuad);
                    await m_rewardPartTween.ToUniTask(cancellationToken: token);
                }
                else
                {
                    rewardPartCanvasGroup.alpha = 0f;
                }
            }

            if (this == null) return;

            if (augmentSummaryUI != null)
            {
                augmentSummaryUI.gameObject.SetActive(true);
                augmentSummaryUI.Setup(card);
                augmentSummaryUI.SetSkipInteractable(false);

                await augmentSummaryUI.PlayAppearAsync(token);
                await augmentSummaryUI.HandleAugmentsIconAnimationAsync(card, token);

                if (this == null || m_isClosingSummary) return;
                await augmentSummaryUI.FadeInSkip();
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void HandleSummaryContinueClicked()
    {
        CloseSummaryAndRewardAsync().Forget();
    }

    private async UniTaskVoid CloseSummaryAndRewardAsync()
    {
        if (m_isClosingSummary || this == null) return;
        m_isClosingSummary = true;

        if (augmentSummaryUI != null)
        {
            augmentSummaryUI.SetSkipInteractable(false);
        }

        CancellationToken token = m_animCts?.Token ?? this.GetCancellationTokenOnDestroy();

        try
        {
            if (augmentSummaryUI != null)
            {
                await augmentSummaryUI.PlayDisappearAsync(token);

                if (this != null && augmentSummaryUI != null)
                {
                    augmentSummaryUI.gameObject.SetActive(false);
                }
            }

            if (this == null) return;

            if (backgroundCanvasGroup != null)
            {
                if (m_backgroundTween.isAlive) m_backgroundTween.Stop();
                m_backgroundTween = Tween.Alpha(backgroundCanvasGroup, 0f, 0.25f);
                await m_backgroundTween.ToUniTask(cancellationToken: m_ctReward?.Token ?? token);
            }

            if (m_ctReward is { IsCancellationRequested: false })
            {
                m_ctReward.Cancel();
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async UniTaskVoid AnimateSpawnAsync(CancellationToken token)
    {
        try
        {
            for (int i = 0; i < m_spawned.Count; i++)
            {
                token.ThrowIfCancellationRequested();

                CardUI card = m_spawned[i];
                if (card == null) continue;

                SO_Card cardData = card.CardData;
                if (cardData == null) continue;

                card.FlipAndRevealAsync(spawnDuration, cardData.Rarity, token).Forget();

                if (staggerDelay > 0f && i < m_spawned.Count - 1)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(staggerDelay), cancellationToken: token);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
