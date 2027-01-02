using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Event_Bus;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class GameService : IGameService
{
    public bool IsInitialized { get; set; }
    public int CurrentFloor { get; private set; }
    public int CountFloorCleared { get; private set; }

    private SceneService m_sceneService;
    private TransitionService m_transitionService;
    private CameraService m_cameraService;
    private FxService m_fxService;

    private EnemySystem m_enemySystem;

    private SO_EntityPooling m_entityConfig;
    public PlayerCharacter Player { get; private set; }

    private readonly AugmentService m_augmentService;
    private readonly AudioService m_audioService;

    private PlayerCharacter.PlayerPersistentData m_playerDataPersistent;

    private RewardTreasureUI m_rewardCard;

    private EventBinding<FloorClearedEvent> m_eventBindingFloorCleared;

    private const float RoundAnnouncementDuration = 3f;

    private const float BaseRewardChance = 0.3f;
    private const float PityStep = 0.35f;

    private float m_pity = 0;

    private GameState m_currentGameState = GameState.BootStrap;
    private GameState m_previousGameState = GameState.BootStrap;

    public GameState CurrentGameState => m_currentGameState;

    private string m_currentMapName;
    private bool m_isGameOverLoaded;

    public GameService(SO_EntityPooling entityConfig, AugmentService augmentService, AudioService audioService, RewardTreasureUI rewardCard, FxService fxService)
    {
        m_entityConfig = entityConfig;
        m_augmentService = augmentService;
        m_audioService = audioService;
        m_fxService = fxService;

        m_rewardCard = rewardCard;
    }

    public void Dispose()
    {
        m_enemySystem?.Dispose();
    }

    public UniTask InitializeService()
    {
        m_sceneService = ServiceLocator.Get<SceneService>();
        m_transitionService = ServiceLocator.Get<TransitionService>();
        m_cameraService = ServiceLocator.Get<CameraService>();

        m_enemySystem = new EnemySystem(m_entityConfig, this);
        m_enemySystem.Initialize();

        m_eventBindingFloorCleared = new EventBinding<FloorClearedEvent>(OnFloorCleared);
        EventBus<FloorClearedEvent>.Register(m_eventBindingFloorCleared);

        return UniTask.CompletedTask;
    }

    private void OnFloorCleared(FloorClearedEvent e) => FloorClearedAsync().Forget();

    private async UniTask FloorClearedAsync()
    {
        CountFloorCleared++;

        float rewardChance = Mathf.Clamp01(BaseRewardChance + m_pity);
        bool cardSpawned = Random.value < rewardChance;
        float timeWaiting = cardSpawned ? 0.5f : 1.5f;

        Player.SetControlContext(PlayerControlContext.RoundWon);

        if (cardSpawned)
        {
            ChangeState(GameState.RoundEndWonCard);

            RewardTreasureUI reward = Object.Instantiate(m_rewardCard);
            using CancellationTokenSource ctsReward = new CancellationTokenSource();
            reward.Setup(ctsReward);
            m_pity = 0f;

            await UniTask.WaitUntilCanceled(ctsReward.Token);
        }
        else
        {
            ChangeState(GameState.RoundEndWonNoCard);
            m_pity = Mathf.Clamp01(m_pity + PityStep);
        }

        await Player.JumpAsync();

        await UniTask.Delay(TimeSpan.FromSeconds(timeWaiting));

        m_playerDataPersistent = Player.GetPersistentData();

        EventBus<FloorCompletedEvent>.Raise(new FloorCompletedEvent(CurrentFloor));

        InternalPortalTransition().Forget();
    }


    public void ShutDownService()
    {
        m_enemySystem?.Dispose();
        EventBus<FloorClearedEvent>.Unregister(m_eventBindingFloorCleared);
    }

    public void Tick() { }

    public TStats GetScaledConfig<TStats>(TStats config) where TStats : SO_ConfigEnemy => m_enemySystem.Scaling.Get(config);


    private async UniTask InternalStartGame(System.Func<UniTask> unloadPreviousSceneAction)
    {
        m_audioService.PlaySfx(m_audioService.Bank.StartGameEvent);

        CurrentFloor = 0;
        CountFloorCleared = 0;
        m_pity = 0f;
        m_augmentService.Reset();

        ChangeState(GameState.GameplayNotStarted);
        EventBus<RunStartedEvent>.Raise(new RunStartedEvent());

        await m_transitionService.CircleTransitionFadeIn();
        await unloadPreviousSceneAction();
        await StartFloor(true);
    }

    private async UniTask StartFloor(bool isFirstFloor = false)
    {
        CurrentFloor++;

        List<Actor> actors = new List<Actor>();

        UniTask taskDeloadGameplay = isFirstFloor
        ? UniTask.CompletedTask
        : m_sceneService.UnloadScene(m_currentMapName);

        m_enemySystem.SetupRound();

        m_currentMapName = m_enemySystem.ConfigCurrentRound.RoundData.Map.Name;

        UniTask taskLoadGameplay = m_sceneService.LoadSceneAsync(m_currentMapName, true);

        await UniTask.WhenAll(taskLoadGameplay, taskDeloadGameplay);

        m_cameraService.SetupRoundCamera(m_enemySystem.ConfigCurrentRound);

        PlayerCharacter player = await SpawnPlayer(isFirstFloor);
        actors.Add(player);

        //await m_transitionService.ShowFloorAsync(CurrentFloor);

        actors.AddRange(m_enemySystem.SetupFloor(Player));

        await m_transitionService.CircleTransitionFadeOut();

        await SpawnActors(actors);

        EventBus<RoundAnnouncement>.Raise(new RoundAnnouncement(RoundAnnouncementDuration));

        await UniTask.Delay(TimeSpan.FromSeconds(RoundAnnouncementDuration));

        EventBus<FloorStartedEvent>.Raise(new FloorStartedEvent(CurrentFloor));

        ChangeState(GameState.GameplayStarted);
    }

    public void OnPortalTaken()
    {
        m_playerDataPersistent = Player.GetPersistentData();
        EventBus<FloorCompletedEvent>.Raise(new FloorCompletedEvent(CurrentFloor));
        InternalPortalTransition().Forget();
    }

    private async UniTaskVoid InternalPortalTransition()
    {
        await m_transitionService.CircleTransitionFadeIn();

        await StartFloor();

        await m_transitionService.CircleTransitionFadeOut();
    }

    public void EndRun()
    {
        EventBus<RunEndedEvent>.Raise(new RunEndedEvent(CurrentFloor));
        ServiceLocator.Get<SaveService>().Game.TryUpdateMaxFloorReached(CurrentFloor);
        ChangeState(GameState.RoundEndLoose);
        m_enemySystem.Reset();
        LoadGameOverAsync().Forget();
    }

    private async UniTask LoadGameOverAsync()
    {
        if (m_isGameOverLoaded) return;

        m_isGameOverLoaded = true;
        await m_transitionService.CircleTransitionFadeIn();
        await m_sceneService.LoadGameOver();
        await m_sceneService.UnloadScene(m_currentMapName);
        await m_transitionService.CircleTransitionFadeOut();

        m_currentMapName = null;
    }

    private async UniTask UnloadGameplayScenes()
    {
        List<UniTask> tasks = new();

        if (!string.IsNullOrEmpty(m_currentMapName))
        {
            tasks.Add(m_sceneService.UnloadScene(m_currentMapName));
        }

        if (m_isGameOverLoaded)
        {
            tasks.Add(m_sceneService.UnloadGameOver());
        }

        m_currentMapName = null;
        m_isGameOverLoaded = false;

        await UniTask.WhenAll(tasks);
    }


    private async UniTask<PlayerCharacter> SpawnPlayer(bool isFirstFloor = false)
    {
        if (Player == null)
        {
            Player = Object.Instantiate(m_entityConfig.Player);
        }

        if (isFirstFloor)
        {
            m_playerDataPersistent = new PlayerCharacter.PlayerPersistentData(Player.GetRuntimeStability());
        }

        Player.SetControlContext(PlayerControlContext.RoundCountdown);
        Player.SetPersistentData(m_playerDataPersistent);
        Player.SetIdle();
        Player.gameObject.SetActive(false);

        await UniTask.WaitForFixedUpdate();

        Player.TransformCache.position = m_enemySystem.ConfigCurrentRound.PlayerSpawnPosition;
        Player.TransformCache.rotation = Quaternion.identity;

        return Player;
    }

    private async UniTask SpawnActors(List<Actor> actors)
    {
        float duration = 1f;

        foreach (var actor in actors)
        {
            SpawnActor(actor, duration).Forget();
        }

        await UniTask.Delay(TimeSpan.FromSeconds(duration));
    }

    private async UniTask SpawnActor(Actor actor, float duration)
    {
        m_fxService.PlaySpawnEffect(actor.FeetTransform, 5f);
        await UniTask.Delay(TimeSpan.FromSeconds(duration));
        actor.gameObject.SetActive(true);
    }

    public async UniTask StartGame() => await InternalStartGame(async () => await m_sceneService.UnloadMenu());

    public async UniTask StartGameFromGameOver() => await InternalStartGame(UnloadGameplayScenes);

    public async UniTask LoadMenuFromGameplay()
    {
        EventBus<OnExitGameplay>.Raise(new OnExitGameplay());
        Time.timeScale = 1f;
        await m_transitionService.CircleTransitionFadeIn();
        await UnloadGameplayScenes();
        await m_sceneService.LoadMenu();
        await m_transitionService.CircleTransitionFadeOut();
        ChangeState(GameState.Menu);
    }

    public void ChangeState(GameState state)
    {
        if (m_currentGameState == state) return;

        m_previousGameState = m_currentGameState;
        m_currentGameState = state;

        EventBus<OnGameStateUpdate>.Raise(new OnGameStateUpdate(state, m_previousGameState));
    }

    public void TogglePause()
    {
        ChangeState(m_currentGameState == GameState.Pause ? m_previousGameState : GameState.Pause);
    }

    public enum GameState
    {
        BootStrap,
        Menu,
        GameplayNotStarted,
        GameplayStarted,
        RoundEndWonCard,
        RoundEndWonNoCard,
        RoundEndLoose,
        Pause
    }

    public bool IsPlayerDead() => Player == null || Player.GetPlayerState() is (PlayerFallState or PlayerDeathState);

    public static bool ShouldHideUIGameplay(GameState state)
    {
        return state is (GameState.RoundEndLoose or GameState.GameplayNotStarted or GameState.RoundEndWonCard);
    }
}