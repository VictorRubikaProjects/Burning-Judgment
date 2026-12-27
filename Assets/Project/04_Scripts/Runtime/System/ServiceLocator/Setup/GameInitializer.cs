using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class GameInitializer
{
    private SO_GameConfig m_gameConfig;
    private SO_AudioConfig m_audioConfig;
    private SO_EntityPooling m_entityPoolConfig;
    private SO_ConfigVfx m_configVfx;

    private RewardTreasureUI m_treasureCard;
    
    private SceneService m_sceneService;
    private SaveService m_saveService;
    private CameraService m_cameraService;
    private FxService m_fxService;
    private AudioService m_audioService;
    private GameService m_gameService;
    private TransitionService m_transitionService;
    private AugmentService m_augmentService;

    public bool IsInitialized { get; private set; } = false;

    public void Initialize(SO_GameConfig gameConfig, SO_AudioConfig audioConfig, SO_EntityPooling entityPoolConfig, SO_ConfigVfx configVfx, RewardTreasureUI treasureCard)
    {
        m_gameConfig = gameConfig;
        m_audioConfig = audioConfig;
        m_entityPoolConfig = entityPoolConfig;
        m_configVfx =  configVfx;
        
        m_treasureCard = treasureCard;
        
        CreateServices();
        
        InitializeAsync().Forget();
    }

    private async UniTask InitializeAsync()
    {
        try
        {
            await RegisterServices();

            await m_audioService.SafeInitializeAudio();

            await m_sceneService.LoadSceneAsync(m_gameConfig.MenuScene.Name, setAsActiveScene: true);

            await m_transitionService.CircleTransitionFadeOut();
            
            IsInitialized = true;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            throw;
        }
    }

    private void CreateServices()
    {
        m_saveService = new SaveService();

        m_audioService = new AudioService(m_audioConfig, m_saveService);
        
        m_transitionService = new TransitionService(m_audioService);
        
        m_sceneService = new SceneService(m_gameConfig);
        
        m_cameraService = new CameraService(m_gameConfig.CameraConfig);

        m_fxService = new FxService(m_configVfx);

        m_augmentService =  new AugmentService();
        
        m_gameService = new GameService(m_entityPoolConfig, m_augmentService,m_audioService,m_treasureCard,m_fxService);
        
    }
    

    private async UniTask RegisterServices()
    {
        UniTask transitionTaskRegister = ServiceLocator.Register(m_transitionService);
        UniTask sceneTaskRegister = ServiceLocator.Register(m_sceneService);
        UniTask saveTaskRegister = ServiceLocator.Register(m_saveService);
        UniTask cameraTaskRegister = ServiceLocator.Register(m_cameraService);
        UniTask fxTaskRegister = ServiceLocator.Register(m_fxService);
        UniTask audioTaskRegister = ServiceLocator.Register(m_audioService);
        UniTask augmentTaskRegister = ServiceLocator.Register(m_augmentService);
        UniTask gameTaskRegister = ServiceLocator.Register(m_gameService);
        
        await UniTask.WhenAll(
            sceneTaskRegister,
            saveTaskRegister, 
            cameraTaskRegister,
            fxTaskRegister,
            audioTaskRegister,
            gameTaskRegister,
            transitionTaskRegister,
            augmentTaskRegister);
    }
}