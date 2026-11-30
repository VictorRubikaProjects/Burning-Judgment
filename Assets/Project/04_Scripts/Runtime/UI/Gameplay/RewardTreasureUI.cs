using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TMPro;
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
    private bool m_isChoosing;

    private void Awake()
    {
        m_augmentService = ServiceLocator.Get<AugmentService>();
        if (backgroundCanvasGroup != null)
        {
            backgroundCanvasGroup.alpha = 0f;
        }
    }

    private void OnDisable()
    {
        StopAnimations();
        Clear();
    }

    private void OnDestroy()
    {
        StopAnimations();
        Clear();
    }

    public void Setup(CancellationTokenSource cts)
    {
        StopAnimations();
        Clear();

        m_ctReward = cts;
        m_isChoosing = false;
        m_animCts = CancellationTokenSource.CreateLinkedTokenSource(
            this.GetCancellationTokenOnDestroy(),
            cts?.Token ?? CancellationToken.None
        );

        if (rewardPartCanvasGroup != null)
        {
            rewardPartCanvasGroup.alpha = 1f;
            rewardPartCanvasGroup.interactable = true;
            rewardPartCanvasGroup.blocksRaycasts = true;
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

        if (backgroundCanvasGroup != null)
        {
            backgroundCanvasGroup.alpha = 0f;
            m_backgroundTween = Tween.Alpha(backgroundCanvasGroup, 1f, 0.35f, Ease.OutCirc);
        }

        AnimateSpawnAsync(m_animCts.Token).Forget();

        if (layoutStatsRewardUI != null)
        {
            layoutStatsRewardUI.Setup();
        }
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

        CancellationToken token = m_animCts != null
            ? m_animCts.Token
            : this.GetCancellationTokenOnDestroy();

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

            if (layoutStatsRewardUI != null)
            {
                layoutStatsRewardUI.Setup();
                layoutStatsRewardUI.gameObject.SetActive(false);
            }

            if (rewardPartCanvasGroup != null)
            {
                rewardPartCanvasGroup.interactable = false;
                rewardPartCanvasGroup.blocksRaycasts = false;

                if (rewardGroupHideDuration > 0f)
                {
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

                await augmentSummaryUI.PlayAppearAsync(token);
                await augmentSummaryUI.HandleAugmentsIconAnimationAsync(card, token);
                await augmentSummaryUI.PlayDisappearAsync(token);

                if (this != null && augmentSummaryUI != null)
                {
                    augmentSummaryUI.gameObject.SetActive(false);
                }
            }

            if (this == null) return;

            if (m_ctReward is { IsCancellationRequested: false })
            {
                m_ctReward.Cancel();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Debug.LogException(ex, this);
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

                card.FlipAndRevealAsync(spawnDuration, token).Forget();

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