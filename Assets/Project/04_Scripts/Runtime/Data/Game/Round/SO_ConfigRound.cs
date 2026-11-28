using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Config/Game/RoundConfig", fileName = "SO_ConfigRound")]
public class SO_ConfigRound : ScriptableObject
{
    [field: Header("Round")]
    [field: SerializeField, FormerlySerializedAs("<RoundData>k__BackingField")]
    [field: Tooltip("Map et équipes d'ennemis possibles pour ce round.")]
    public RoundData RoundData { get; private set; }

    [field: Space, Header("Spawn")]
    [field: SerializeField, FormerlySerializedAs("<PlayerSpawnPosition>k__BackingField")]
    [field: Tooltip("Position d'apparition du joueur dans la map.")]
    public Vector3 PlayerSpawnPosition { get; private set; }

    [field: SerializeField, FormerlySerializedAs("<EnemySpawningPositions>k__BackingField")]
    [field: Tooltip("Points d'apparition des ennemis dans la map.")]
    public Vector3[] EnemySpawnPositions { get; private set; }

    [field: SerializeField, FormerlySerializedAs("<PositionRadius>k__BackingField")]
    [field: Tooltip("Rayon autour de chaque point d'apparition où l'ennemi peut apparaître. 0 = exactement sur le point.")]
    public float SpawnRadius { get; private set; }

    [field: Space, Header("Camera")]
    [field: SerializeField]
    [field: Tooltip("Prefab du GameObject utilisé comme Confiner 3D pour Cinemachine (instancié au chargement du round).")]
    public GameObject CameraConfinerPrefab { get; private set; }

    [field: SerializeField]
    [field: Tooltip("Position de la caméra en début de round.")]
    public Vector3 StartCameraPosition { get; private set; }

    [field: SerializeField]
    [field: Tooltip("Rotation de la caméra en début de round (optionnel).")]
    public Vector3 StartCameraEulerAngles { get; private set; }

    public int EnemySpawnPositionsCount => EnemySpawnPositions != null ? EnemySpawnPositions.Length : 0;

    public Quaternion StartCameraRotation => Quaternion.Euler(StartCameraEulerAngles);

    public GameObject InstantiateCameraConfiner(Transform parent = null)
    {
        if (CameraConfinerPrefab == null)
        {
            Debug.LogWarning($"[{name}] CameraConfinerPrefab n'est pas assigné.", this);
            return null;
        }

        return Instantiate(CameraConfinerPrefab, Vector3.zero, Quaternion.identity, parent);
    }

    public Vector3 GetRandomPosition()
    {
        if (EnemySpawnPositionsCount == 0) return Vector3.zero;
        return GetPosition(Random.Range(0, EnemySpawnPositionsCount));
    }

    public Vector3 GetPosition(int index)
    {
        if (EnemySpawnPositionsCount == 0) return Vector3.zero;

        Vector3 basePosition = EnemySpawnPositions[index % EnemySpawnPositions.Length];
        Vector2 randomOffset = Random.insideUnitCircle * SpawnRadius;

        return basePosition + new Vector3(randomOffset.x, 0f, randomOffset.y);
    }
}