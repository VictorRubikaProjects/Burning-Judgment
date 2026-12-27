using UnityEngine;
using UnityEngine.Serialization;

public class SO_ConfigEnemy : SO_ActorsStats
{
    [field: Header("Movement")]
    [field: SerializeField, FormerlySerializedAs("<Speed>k__BackingField")]
    [field: Tooltip("Vitesse de déplacement de l'ennemi, en unités par seconde.")]
    public float Speed { get; private set; }

    [field: SerializeField, FormerlySerializedAs("<RotationSpeed>k__BackingField")]
    [field: Tooltip("Vitesse à laquelle l'ennemi se tourne vers sa cible. Plus c'est haut, plus il pivote vite.")]
    public float RotationSpeed { get; private set; }

    [field: Space, Header("Distances")]
    [field: SerializeField, FormerlySerializedAs("<DistanceMin>k__BackingField")]
    [field: Tooltip("Distance minimale au joueur pour que l'ennemi agisse (attaque). En dessous, il n'agit pas.")]
    public float DistanceMin { get; private set; }

    [field: SerializeField, FormerlySerializedAs("<DistanceMax>k__BackingField")]
    [field: Tooltip("Distance maximale au joueur pour que l'ennemi agisse (attaque). Au-delà, il se rapproche.")]
    public float DistanceMax { get; private set; }

    [field: Space, Header("Hit Detection")]
    [field: SerializeField, FormerlySerializedAs("<HitRadius>k__BackingField")]
    [field: Tooltip("Rayon de la zone dans laquelle l'ennemi peut être touché par le joueur.")]
    public float HitRadius { get; private set; } = 1f;

    [field: SerializeField, FormerlySerializedAs("<EnemyLayer>k__BackingField")]
    [field: Tooltip("Layer des ennemis. Sert à détecter les autres ennemis autour de celui-ci.")]
    public LayerMask EnemyLayer { get; private set; }

    [field: Space, Header("Sight")]
    [field: SerializeField]
    [field: Tooltip("Hauteur au-dessus des pieds d'où part le rayon de vue vers le joueur. Un obstacle plus bas que cette hauteur ne bloque pas la vue.")]
    public float SightHeight { get; private set; } = 0.5f;

    [field: Space, Header("Combo")]
    [field: SerializeField]
    [field: Tooltip("Valeur qui sera perdu par le combo du player si l'enemy touche le player"), Range(0, 5f)]
    public float ComboPlayerDecrease { get; private set; } = 0.5f;

    [field: Space, Header("Scaling")]
    [field: SerializeField]
    [field: Tooltip("Vitesse maximale après scaling, en multiple de la vitesse de base.")]
    public float MaxSpeedMultiplier { get; private set; } = 1.5f;

    [field: SerializeField]
    [field: Tooltip("Vitesse de rotation maximale après scaling, en multiple de la base.")]
    public float MaxRotationSpeedMultiplier { get; private set; } = 1.3f;

    [field : Space, Header("Scaling")]

    [field: SerializeField]
    [field: Tooltip("Intensité du scaling des stats par niveau.")]
    public float ScaleCoefficient { get; private set; } = 0.02f;

    [field: SerializeField]
    [field: Tooltip("Courbe de progression. 1 = linéaire, au-dessus de 1 = de plus en plus fort.")]
    public float ScaleExponent { get; private set; } = 1.5f;

    public SO_ConfigEnemy CreateScaledCopy(int level)
    {
        SO_ConfigEnemy copy = Instantiate(this);
        copy.ApplyScaling(Mathf.Pow(level, ScaleExponent) * ScaleCoefficient);
        return copy;
    }

    public virtual void ApplyScaling(float factor)
    {
        Speed = Augment(Speed, factor, Speed * MaxSpeedMultiplier);
        RotationSpeed = Augment(RotationSpeed, factor, RotationSpeed * MaxRotationSpeedMultiplier);
    }

    protected static float Reduce(float value, float factor, float min)
    {
        return Mathf.Max(value / (1f + factor), Mathf.Min(value, min));
    }

    protected static float Augment(float value, float factor, float max)
    {
        return Mathf.Min(value * (1f + factor), Mathf.Max(value, max));
    }
}