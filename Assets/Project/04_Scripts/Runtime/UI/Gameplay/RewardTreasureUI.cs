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
    
    [Header("References")]
    [SerializeField] private CanvasGroup backgroundCanvasGroup;
    [SerializeField] private VerticalLayoutGroup layoutGroup;

    [Header("Externals Scripts")]
    [SerializeField] private LayoutStatsRewardUI layoutStatsRewardUI;
    [SerializeField] private AugmentSummaryUI augmentSummaryUI;
    
    private AugmentService m_augmentService;
    private readonly List<CardUI> m_spawned = new();

    private CancellationTokenSource m_ctReward;
    private CancellationTokenSource m_animCts;
    private Tween m_backgroundTween;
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
        
        layoutStatsRewardUI.Setup();
    }

    private void StopAnimations()
    {
        if (m_backgroundTween.isAlive)
        {
            m_backgroundTween.Stop();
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

    private async void HandleCardChosen(CardUI clickedCard, SO_Card card)
    {
        if (m_isChoosing || this == null) return;
        m_isChoosing = true;

        List<UniTask> tasks = new(m_spawned.Count);

        foreach (CardUI spawned in m_spawned)
        {
            if (spawned == null) continue;
            spawned.SetInteractable(false);

            if (spawned == clickedCard)
            {
                tasks.Add(spawned.PlaySelectAnimationAsync());
            }
            else
            {
                tasks.Add(spawned.PlayNonSelectAnimationAsync());
            }
        }

        try
        {
            await UniTask.WhenAll(tasks);
            await UniTask.Delay(TimeSpan.FromSeconds(0.25f), cancellationToken: this.GetCancellationTokenOnDestroy());
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (this == null) return;

        m_augmentService.AddCard(card);
        
        layoutStatsRewardUI.gameObject.SetActive(false);
        augmentSummaryUI.gameObject.SetActive(true);
        
        augmentSummaryUI.Setup(card);

        await augmentSummaryUI.HandleAugmentsIconAnimationAsync(data: card);
        
        augmentSummaryUI.gameObject.SetActive(false);
        
        if (m_ctReward is { IsCancellationRequested: false })
        {
            m_ctReward.Cancel();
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