using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[CreateAssetMenu(menuName = "Config/Game/Entity Pooling", fileName = "SO_EntityPooling")]
public class SO_EntityPooling : ScriptableObject
{
    [field: SerializeField]
    [field: Tooltip("Prefab du joueur instancié au début de chaque round.")]
    public PlayerCharacter Player { get; private set; }

    [field: SerializeField]
    [field: Tooltip("Groupes de rounds disponibles selon l'étage (floor).")]
    private List<RoundInfo> RoundInfos { get; set; }

    public SO_ConfigRound GetRandomRound(int floor)
    {
        if (RoundInfos == null || RoundInfos.Count == 0)
        {
            Debug.LogWarning("Aucun RoundInfo configuré dans SO_EntityPooling.", this);
            return null;
        }

        List<SO_ConfigRound> availableRounds = new List<SO_ConfigRound>();

        foreach (RoundInfo roundInfo in RoundInfos)
        {
            if (roundInfo == null || roundInfo.Rounds == null) continue;
            if (!roundInfo.IsRoundAvailableForCurrentFloor(floor)) continue;

            foreach (SO_ConfigRound round in roundInfo.Rounds)
            {
                if (round != null)
                {
                    availableRounds.Add(round);
                }
            }
        }

        if (availableRounds.Count == 0)
        {
            Debug.LogWarning($"Aucun round disponible pour le floor {floor}.", this);
            return null;
        }

        return availableRounds[Random.Range(0, availableRounds.Count)];
    }

    [Serializable]
    private class RoundInfo
    {
        public List<SO_ConfigRound> Rounds;
        public Vector2Int RoundRange;
        public bool AlwaysAvailableFromMin;

        public bool IsRoundAvailableForCurrentFloor(int floor)
        {
            if (floor <= RoundRange.y && floor >= RoundRange.x) return true;

            if (AlwaysAvailableFromMin && floor >= RoundRange.x) return true;

            return false;
        }
    }
}
