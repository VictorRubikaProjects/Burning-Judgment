using System;
using System.Collections.Generic;

[Serializable]
public class GameData
{
    public List<int> DiscoveredCardsId = new();

    public static GameData CreateDefault()
    {
        return new GameData
        {
            DiscoveredCardsId = new List<int>()
        };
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