using UnityEngine;

[CreateAssetMenu(fileName = "SO_Rock", menuName = "Gameplay/Strikeable/SO Rock")]
public class SO_Rock : SO_MoveableElement
{
    [Header("Rock Strike Settings")]
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private float strikeRadius = 1.5f;
    [SerializeField] private float actorPushForce = 100f;
    [SerializeField] [Range(-1f, 1f)] private float minForwardDot = 0.2f;

    public LayerMask TargetLayer => targetLayer;
    public float StrikeRadius => strikeRadius;
    public float ActorPushForce => actorPushForce;
    public float MinForwardDot => minForwardDot;
}