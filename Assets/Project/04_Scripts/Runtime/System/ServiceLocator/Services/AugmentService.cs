using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class AugmentService : IGameService
{
    private readonly List<SO_Card> m_ownedCards = new();
    private readonly List<SO_Card> m_availableBuffer = new();

    public Dictionary<AugmentDeltas.DeltaType, int> AugmentsPoints { get; private set; } = new();
    public Dictionary<AugmentDeltas.DeltaType, int> AugmentsPointsPrevious { get; private set; } = new();

    private AugmentDeltas m_total;

    public event Action<AugmentDeltas> OnTotalChanged;

    public AugmentDeltas Total => m_total;

    public IReadOnlyList<SO_Card> OwnedCards => m_ownedCards;

    #region IGameService region

    public void Dispose()
    {
        OnTotalChanged = null;
        m_ownedCards.Clear();
        m_availableBuffer.Clear();
    }

    public UniTask InitializeService()
    {
        Reset();

        return UniTask.CompletedTask;
    }

    public void ShutDownService()
    {
        Reset();
    }

    public void Tick() { }

    public bool IsInitialized { get; set; }

    #endregion

    public bool AddCard(SO_Card card)
    {
        if (!card) return false;
        if (!card.IsStackable && m_ownedCards.Contains(card)) return false;

        m_ownedCards.Add(card);

        RecomputeTotal();
        RecomputePointsFromOwnedCards();

        var saveService = ServiceLocator.Get<SaveService>();

        bool isNewDiscovery = saveService.Game.TryAddDiscoveredCard(card.Id);

        if (isNewDiscovery) saveService.SaveGame().Forget();

        return true;
    }

    public bool RemoveCard(SO_Card card)
    {
        if (!m_ownedCards.Remove(card)) return false;

        RecomputeTotal();
        RecomputePointsFromOwnedCards();

        return true;
    }

    public void Reset()
    {
        m_ownedCards.Clear();

        RecomputeTotal();
        RecomputePointsFromOwnedCards();
    }

    public void FillAvailableCards(IEnumerable<SO_Card> catalog, List<SO_Card> results)
    {
        results.Clear();

        foreach (SO_Card card in catalog)
        {
            if (!card) continue;
            if (!card.IsStackable && m_ownedCards.Contains(card)) continue;

            results.Add(card);
        }
    }

    public List<SO_Card> DrawCards(IEnumerable<SO_Card> catalog, SO_RarityDropTable dropTable, int count)
    {
        FillAvailableCards(catalog, m_availableBuffer);

        List<SO_Card> result = new List<SO_Card>(count);

        Dictionary<CardRarity, List<SO_Card>> poolsByRarity = new();
        foreach (SO_Card card in m_availableBuffer)
        {
            if (!poolsByRarity.TryGetValue(card.Rarity, out List<SO_Card> list))
            {
                list = new List<SO_Card>();
                poolsByRarity[card.Rarity] = list;
            }
            list.Add(card);
        }

        for (int i = 0; i < count; i++)
        {
            if (poolsByRarity.Count == 0) break;

            CardRarity rolledRarity = dropTable ? dropTable.RollRarity() : CardRarity.Common;

            if (!poolsByRarity.TryGetValue(rolledRarity, out List<SO_Card> targetPool) || targetPool.Count == 0)
            {
                rolledRarity = poolsByRarity.Keys.First();
                targetPool = poolsByRarity[rolledRarity];
            }

            int randomIndex = UnityEngine.Random.Range(0, targetPool.Count);
            SO_Card chosenCard = targetPool[randomIndex];

            result.Add(chosenCard);

            targetPool.RemoveAt(randomIndex);
            if (targetPool.Count == 0)
            {
                poolsByRarity.Remove(rolledRarity);
            }
        }

        return result;
    }

    private void RecomputeTotal()
    {
        AugmentDeltas total = default;

        foreach (SO_Card card in m_ownedCards)
        {
            if (!card) continue;
            total += card.Deltas;
        }

        m_total = total;
        OnTotalChanged?.Invoke(m_total);
    }

    public void RecomputePointsFromOwnedCards()
    {
        AugmentsPointsPrevious = new Dictionary<AugmentDeltas.DeltaType, int>(AugmentsPoints);

        AugmentsPoints.Clear();

        AugmentsPoints[AugmentDeltas.DeltaType.DashDistance] = 0;
        AugmentsPoints[AugmentDeltas.DeltaType.DashRange] = 0;
        AugmentsPoints[AugmentDeltas.DeltaType.DashSpeed] = 0;
        AugmentsPoints[AugmentDeltas.DeltaType.PushForce] = 0;
        AugmentsPoints[AugmentDeltas.DeltaType.ComboMultiplier] = 0;
        AugmentsPoints[AugmentDeltas.DeltaType.MaxStamina] = 0;
        AugmentsPoints[AugmentDeltas.DeltaType.RefillStaminaByEnemyPushed] = 0;
        AugmentsPoints[AugmentDeltas.DeltaType.RefillStaminaByTime] = 0;

        foreach (SO_Card card in m_ownedCards)
        {
            if (!card) continue;
            AccumulateDeltaPoints(card.Deltas);
        }
    }

    private void AccumulateDeltaPoints(AugmentDeltas delta)
    {
        AugmentsPoints[AugmentDeltas.DeltaType.DashDistance] += ComputeDelta(delta.DashMaxDistance);
        AugmentsPoints[AugmentDeltas.DeltaType.DashRange] += ComputeDelta(delta.DashAttackRadius);
        AugmentsPoints[AugmentDeltas.DeltaType.DashSpeed] += ComputeDelta(delta.DashSpeed);
        AugmentsPoints[AugmentDeltas.DeltaType.PushForce] += ComputeDelta(delta.PushForce);
        AugmentsPoints[AugmentDeltas.DeltaType.MaxStamina] += ComputeDelta(delta.MaxStamina);
        AugmentsPoints[AugmentDeltas.DeltaType.RefillStaminaByEnemyPushed] += ComputeDelta(delta.RefillStaminaAmountByEnemyPushed);
        AugmentsPoints[AugmentDeltas.DeltaType.RefillStaminaByTime] += ComputeDelta(delta.RefillStaminaAmountByTime);
        AugmentsPoints[AugmentDeltas.DeltaType.ComboMultiplier] += ComputeDelta(delta.ComboMultiplier, isComboMultiplier: true);
    }

    //ugly hard coded
    public int ComputeDelta(float value, bool isComboMultiplier = false)
    {
        if (!isComboMultiplier)
        {
            switch (value)
            {
                case 0:
                    return 0;
                case < 0:
                    return -1;
                case < 13:
                    return 1;
                case < 25:
                    return 2;
                default:
                    return 2;
            }
        }
        else
        {
            switch (value)
            {
                case 0:
                    return 0;
                case < 0:
                    return -1;
            }

            if (Mathf.Approximately(value, 25)) return 1;
            if (Mathf.Approximately(value, 50)) return 2;
        }

        return 0;
    }

    public bool IsModificationOnAugmentsValueSinceRecompute(AugmentDeltas.DeltaType deltaType)
    {
        if (AugmentsPoints.ContainsKey(deltaType) && AugmentsPointsPrevious.ContainsKey(deltaType))
        {
            return AugmentsPoints[deltaType] != AugmentsPointsPrevious[deltaType];
        }
        
        Debug.LogError("No delta correspond to this type in Augments Table");
        
        return false;

    }
}