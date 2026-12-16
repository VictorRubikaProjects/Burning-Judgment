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

    [field: Space, Header("Stamina")]
    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation en % de la stamina max.")]
    public float MaxStamina { get; private set; }

    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation en % de la régénération de stamina par seconde.")]
    public float RefillStaminaAmountByTime { get; private set; }

    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation en % du gain de stamina par ennemi poussé.")]
    public float RefillStaminaAmountByEnemyPushed { get; private set; }
    [field: SerializeField, Range(-90f, 100f)]
    [field: Tooltip("Variation en % du gain de stamina par ennemi tué.")]
    public float RefillStaminaAmountByEnemyKilled { get; private set; }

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

    private const string DashDistanceName = "Dash Distance";
    private const string DashAttackRadiusName = "Attack Range";
    private const string DashSpeedName = "Speed";
    private const string MaxStaminaName = "Max Stamina";
    private const string RefillTimeName = "Stamina Regen";
    private const string RefillPushName = "Push Stamina";
    private const string RefillKillName = "Kill Stamina";
    private const string PushForceName = "Strenght";

    public List<Tuple<string, float>> GetAllAugmentFromDelta()
    {
        return new List<Tuple<string, float>>
        {
            new(DashDistanceName, DashMaxDistance),
            new(DashAttackRadiusName, DashAttackRadius),
            new(DashSpeedName, DashSpeed),
            new(MaxStaminaName, MaxStamina),
            new(RefillTimeName, RefillStaminaAmountByTime),
            new(RefillPushName, RefillStaminaAmountByEnemyPushed),
            new(RefillKillName, RefillStaminaAmountByEnemyKilled),
            new(PushForceName, PushForce),
            new("Weight", Weight),
            new("Crit Chance", CriticalChance),
            new("Crit Damage", CriticalDamage),
        };
    }

    public static AugmentDeltas operator +(AugmentDeltas a, AugmentDeltas b)
    {
        return new AugmentDeltas
        {
            DashMaxDistance = a.DashMaxDistance + b.DashMaxDistance,
            DashAttackRadius = a.DashAttackRadius + b.DashAttackRadius,
            DashSpeed = a.DashSpeed + b.DashSpeed,
            MaxStamina = a.MaxStamina + b.MaxStamina,
            RefillStaminaAmountByTime = a.RefillStaminaAmountByTime + b.RefillStaminaAmountByTime,
            RefillStaminaAmountByEnemyPushed = a.RefillStaminaAmountByEnemyPushed + b.RefillStaminaAmountByEnemyPushed,
            RefillStaminaAmountByEnemyKilled = a.RefillStaminaAmountByEnemyKilled + b.RefillStaminaAmountByEnemyKilled,
            PushForce = a.PushForce + b.PushForce,
            Weight = a.Weight + b.Weight,
            CriticalChance = a.CriticalChance + b.CriticalChance,
            CriticalDamage = a.CriticalDamage + b.CriticalDamage,
        };
    }

    public List<DeltaType> GetAllDeltaTypeModified()
    {
        List<Tuple<string, float>> deltas = GetAllAugmentFromDelta();
        List<DeltaType> deltaTypes = new List<DeltaType>();

        foreach (Tuple<string, float> delta in deltas)
        {
            if (Mathf.Approximately(delta.Item2, 0f)) continue;

            switch (delta.Item1)
            {
                case DashDistanceName:
                    deltaTypes.Add(DeltaType.DashDistance);
                    break;
                case DashAttackRadiusName:
                    deltaTypes.Add(DeltaType.DashRange);
                    break;
                case DashSpeedName:
                    deltaTypes.Add(DeltaType.DashSpeed);
                    break;
                case MaxStaminaName:
                    deltaTypes.Add(DeltaType.MaxStamina);
                    break;
                case RefillTimeName:
                    deltaTypes.Add(DeltaType.RefillStaminaByTime);
                    break;
                case RefillPushName:
                    deltaTypes.Add(DeltaType.RefillStaminaByEnemyPushed);
                    break;
                case RefillKillName:
                    deltaTypes.Add(DeltaType.RefillStaminaByEnemyKilled);
                    break;
                case PushForceName:
                    deltaTypes.Add(DeltaType.PushForce);
                    break;
            }
        }

        return deltaTypes;
    }
    
    public static string GetDeltaNameByType(DeltaType deltaType)
    {
        return deltaType switch
        {
            DeltaType.DashDistance => DashDistanceName,
            DeltaType.DashRange => DashAttackRadiusName,
            DeltaType.DashSpeed => DashSpeedName,
            DeltaType.MaxStamina => MaxStaminaName,
            DeltaType.RefillStaminaByTime => RefillTimeName,
            DeltaType.RefillStaminaByEnemyPushed => RefillPushName,
            DeltaType.RefillStaminaByEnemyKilled => RefillKillName,
            DeltaType.PushForce => PushForceName,
            _ => throw new ArgumentOutOfRangeException(nameof(deltaType), deltaType, null)
        };
    }

    public enum DeltaType
    {
        DashDistance,
        DashRange,
        DashSpeed,
        MaxStamina,
        RefillStaminaByTime,
        RefillStaminaByEnemyPushed,
        RefillStaminaByEnemyKilled,
        PushForce,
    }
}