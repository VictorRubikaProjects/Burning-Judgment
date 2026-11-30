using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct AugmentDeltas
{
    [field: Header("Dash")]
    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation en % de la longueur maximale du dash.")]
    public float DashMaxDistance { get; private set; } 

    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation en % de la largeur du dash.")]
    public float DashAttackRadius { get; private set; } 

    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation en % de la vitesse du dash.")]
    public float DashSpeed { get; private set; } 

    [field: Space, Header("Combat & Stats")]
    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation de la force de poussée.")]
    public float PushForce { get; private set; } 

    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation du poids.")]
    public float Weight { get; private set; } 

    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation de la chance critique.")]
    public float CriticalChance { get; private set; }

    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation des dégâts critiques.")]
    public float CriticalDamage { get; private set; }

    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation du multiplicateur du combo.")]
    public float ComboMultiplier { get; private set; }
    
    private const string DashDistanceName = "Dash Distance";
    private const string DashAttackRadiusName = "Attack Range";
    private const string DashSpeedName = "Speed";
    private const string PushForceName = "Strenght";
    private const string ComboMultiplierName = "Combo Multiplier";

    public List<Tuple<string, float>> GetAllAugmentFromDelta()
    {
        List<Tuple<string, float>> delta = new List<Tuple<string, float>>
        {
            new(DashDistanceName, DashMaxDistance), //still in game
            new(DashAttackRadiusName, DashAttackRadius), //still in game
            new(DashSpeedName, DashSpeed), //still in game
            new(PushForceName, PushForce),  //still in game
            new("Weight", Weight),
            new("Crit Chance", CriticalChance),
            new("Crit Damage", CriticalDamage),
            new(ComboMultiplierName, ComboMultiplier) //still in game
        };
        return delta;
    }

    public static AugmentDeltas operator +(AugmentDeltas a, AugmentDeltas b)
    {
        return new AugmentDeltas
        {
            DashMaxDistance = a.DashMaxDistance + b.DashMaxDistance,
            DashAttackRadius = a.DashAttackRadius + b.DashAttackRadius,
            DashSpeed = a.DashSpeed + b.DashSpeed,
            PushForce = a.PushForce + b.PushForce,
            Weight = a.Weight + b.Weight,
            CriticalChance = a.CriticalChance + b.CriticalChance,
            CriticalDamage = a.CriticalDamage + b.CriticalDamage,
            ComboMultiplier = a.ComboMultiplier + b.ComboMultiplier
        };
    }

    public List<DeltaType> GetAllDeltaTypeModified()
    {
        List<Tuple<string, float>> deltas = GetAllAugmentFromDelta();
        List<DeltaType> deltaTypes = new List<DeltaType>();

        foreach (Tuple<string, float> delta in deltas)
        {
            if (delta.Item2 == 0) continue;

            switch (delta.Item1)
            {
                case DashDistanceName :
                    deltaTypes.Add(DeltaType.DashDistance);
                    break;
                
                case DashAttackRadiusName :
                    deltaTypes.Add(DeltaType.DashRange);
                    break;
                
                case DashSpeedName :
                    deltaTypes.Add(DeltaType.DashSpeed);
                    break;
                
                case PushForceName :
                    deltaTypes.Add(DeltaType.PushForce);
                    break;
                
                case ComboMultiplierName :
                    deltaTypes.Add(DeltaType.ComboMultiplier);
                    break;
            }
        }

        return deltaTypes;
    }
    
    public enum DeltaType
    {
        DashDistance,
        DashRange,
        DashSpeed,
        PushForce,
        ComboMultiplier
    }
}