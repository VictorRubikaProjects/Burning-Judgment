using UnityEngine;

[CreateAssetMenu(fileName = "SO_StrikeableSpawnerEnemy", menuName = "Gameplay/Strikeable/SO Strikeable Spawner Enemy")]
public class SO_StrikeableSpawnerEnemy : SO_MoveableElement
{
    private const float MinFrequency = 0.01f;

    [Header("Spawner Settings")]
    [SerializeField, Min(MinFrequency)] private float frequency = 1f;
    [SerializeField] private float range = 5f;
    [SerializeField, Min(1)] private int maxAlive = 10;
    [SerializeField] private EnemyBase[] enemies;
    [SerializeField] private LayerMask layerGround;
    [SerializeField] private LayerMask layerBlocking;

    [Header("Visual Feedback (PrimeTween)")]
    [SerializeField] private float spinDuration = 3f;
    [SerializeField] private Vector3 spawnPunchScale = new(0.25f, -0.2f, 0.25f);
    [SerializeField] private float spawnPunchDuration = 0.25f;

    public float Frequency => Mathf.Max(MinFrequency, frequency);
    public float Range => range;
    public int MaxAlive => Mathf.Max(1, maxAlive);
    public EnemyBase[] Enemies => enemies;
    public LayerMask LayerGround => layerGround;
    public LayerMask LayerBlocking => layerBlocking;

    public float SpinDuration => spinDuration;
    public Vector3 SpawnPunchScale => spawnPunchScale;
    public float SpawnPunchDuration => spawnPunchDuration;
}