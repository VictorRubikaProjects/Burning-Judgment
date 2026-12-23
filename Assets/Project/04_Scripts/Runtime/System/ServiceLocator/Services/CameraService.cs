using Cysharp.Threading.Tasks;
using Event_Bus;
using Unity.Cinemachine;
using UnityEngine;

public class CameraService : IGameService
{
    private readonly CameraConfig m_config;
    private CinemachineBrain m_cinemachineBrain;
    private Camera m_camera;
    private CameraRig m_cameraRig;
    private CameraShake m_cameraShake;
    private GameObject m_activeConfinerInstance;

    public Camera MainCamera => m_camera;
    public CinemachineCamera CinemachineCamera => m_cameraRig.CinemachineCamera;
    private CinemachineFollow m_cinemachineFollow;

    private EventBinding<OnGameStateUpdate> m_bindingEvent;

    private CinemachineConfiner3D m_confiner;
    private Vector3 m_basePosition;
    private Quaternion m_baseRotation;

    private const int GameplayLivePriority = 20;
    private const int GameplayIdlePriority = 0;

    public CameraService(CameraConfig config)
    {
        m_config = config;
    }

    public UniTask InitializeService()
    {
        m_cinemachineBrain = Object.FindFirstObjectByType<CinemachineBrain>();

        if (m_cinemachineBrain == null)
        {
            Debug.LogError("CameraService: no CinemachineBrain found in scene.");
            return UniTask.CompletedTask;
        }

        m_camera = m_cinemachineBrain.GetComponent<Camera>();

        m_cameraRig = Object.Instantiate(m_config.CameraRigPrefab);
        m_cameraShake = new CameraShake(CinemachineCamera, m_config);

        m_cinemachineFollow = CinemachineCamera.GetComponent<CinemachineFollow>();

        m_confiner = m_cameraRig.GetComponentInChildren<CinemachineConfiner3D>();
        m_basePosition = CinemachineCamera.transform.position;
        m_baseRotation = CinemachineCamera.transform.rotation;

        CinemachineCamera.Priority.Value = GameplayIdlePriority;

        m_bindingEvent = new EventBinding<OnGameStateUpdate>(OnGameStateUpdate);
        EventBus<OnGameStateUpdate>.Register(m_bindingEvent);

        IsInitialized = true;
        return UniTask.CompletedTask;
    }

    public void SetupRoundCamera(SO_ConfigRound roundConfig)
    {
        if (roundConfig == null)
        {
            Debug.LogError("CameraService: roundConfig is null.");
            return;
        }

        if (!IsInitialized || m_cameraRig == null || CinemachineCamera == null)
        {
            Debug.LogWarning("CameraService: cannot setup round camera before initialization.");
            return;
        }

        SetupConfiner(roundConfig);
        SetupCameraPosition(roundConfig);
    }

    private void SetupConfiner(SO_ConfigRound roundConfig)
    {
        if (m_activeConfinerInstance != null)
        {
            Object.Destroy(m_activeConfinerInstance);
            m_activeConfinerInstance = null;
        }

        if (m_confiner == null)
        {
            Debug.LogWarning("CameraService: no CinemachineConfiner3D found on CameraRig.");
            return;
        }

        GameObject confinerPrefab = roundConfig.CameraConfinerPrefab;
        if (confinerPrefab == null)
        {
            m_confiner.BoundingVolume = null;
            return;
        }

        Transform confinerParent = CinemachineCamera.transform.parent;
        
        m_activeConfinerInstance = Object.Instantiate(confinerPrefab, confinerParent, false);
        
        m_activeConfinerInstance.transform.SetLocalPositionAndRotation(
            confinerPrefab.transform.localPosition,
            confinerPrefab.transform.localRotation
        );

        Collider boundingVolume = m_activeConfinerInstance.GetComponent<Collider>();
        if (boundingVolume == null)
        {
            boundingVolume = m_activeConfinerInstance.GetComponentInChildren<Collider>();
        }

        if (boundingVolume == null)
        {
            Debug.LogError($"CameraService: confiner prefab '{m_activeConfinerInstance.name}' has no Collider.");
            return;
        }

        m_confiner.BoundingVolume = boundingVolume;
    }

    private void SetupCameraPosition(SO_ConfigRound roundConfig)
    {
        Quaternion targetRotation = roundConfig.StartCameraRotation;
        CinemachineCamera.ForceCameraPosition(roundConfig.StartCameraPosition, targetRotation);
    }

    public void AddTarget(Transform target, float weight)
    {
        m_cameraRig.TargetGroup.AddMember(target, weight, 0f);
    }

    public void RemoveTarget(Transform target)
    {
        m_cameraRig.TargetGroup.RemoveMember(target);
    }

    public void Dispose() { }

    public void ShutDownService()
    {
        if (m_activeConfinerInstance != null)
        {
            Object.Destroy(m_activeConfinerInstance);
            m_activeConfinerInstance = null;
        }

        if (m_cameraRig != null)
        {
            Object.Destroy(m_cameraRig.gameObject);
        }

        EventBus<OnGameStateUpdate>.Unregister(m_bindingEvent);
    }

    public void Tick() { }

    public bool IsInitialized { get; set; }

    public void Shake() => m_cameraShake.Shake().Forget();

    private void OnGameStateUpdate(OnGameStateUpdate e)
    {
        if (!IsInitialized) return;

        bool useSceneCamera = e.NewState is (GameService.GameState.Menu or GameService.GameState.RoundEndLoose);
        CinemachineCamera.Priority.Value = useSceneCamera ? GameplayIdlePriority : GameplayLivePriority;

        if (useSceneCamera)
        {
            Debug.Log("Use camera scene");
        }
    }
}