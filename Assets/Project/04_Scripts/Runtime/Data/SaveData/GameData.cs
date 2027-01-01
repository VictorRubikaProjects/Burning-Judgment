using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;

[Serializable]
public class GameData
{
    public List<int> DiscoveredCardsId = new();
    public int MaxFloorReached;

    public static GameData CreateDefault()
    {
        return new GameData
        {
            DiscoveredCardsId = new List<int>(),
            MaxFloorReached = 0
        };
    }

    public void TryUpdateMaxFloorReached(int currentFloorReached)
    {
        if (currentFloorReached > MaxFloorReached)
        {
            MaxFloorReached = currentFloorReached;
            ServiceLocator.Get<SaveService>().SaveGame().Forget();
        }
    }

    public bool HasDiscoveredCard(int cardId)
    {
        return DiscoveredCardsId != null && DiscoveredCardsId.Contains(cardId);
    }

    public bool TryAddDiscoveredCard(int cardId)
    {
        DiscoveredCardsId ??= new List<int>();

        if (DiscoveredCardsId.Contains(cardId))
        {
            return false;
        }

        DiscoveredCardsId.Add(cardId);
        return true;
    }
}