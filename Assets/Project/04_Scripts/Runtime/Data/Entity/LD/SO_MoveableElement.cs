using UnityEngine;

[CreateAssetMenu(fileName = "SO_MoveableElement", menuName = "Gameplay/Strikeable/SO Moveable Element")]
public class SO_MoveableElement : SO_StrikeableElement
{
    [Header("Movement & Ground Settings")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private AnimationCurve animationCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
    [SerializeField] private float pushDuration = 0.3f;
    [SerializeField] private float pushDistance = 6f;
    [SerializeField] private float bounceDistance = 5f;
    [SerializeField] private float fallDestroyDelay = 1f;

    public LayerMask ObstacleMask => obstacleMask;
    public LayerMask GroundLayer => groundLayer;
    public AnimationCurve AnimationCurve => animationCurve;
    public float PushDuration => pushDuration;
    public float PushDistance => pushDistance;
    public float BounceDistance => bounceDistance;
    public float FallDestroyDelay => fallDestroyDelay;
}