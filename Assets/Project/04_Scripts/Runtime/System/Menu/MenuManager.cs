using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button closeSettingsButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button[] optionButtons;
    [SerializeField] private Toggle toggleStick;

    [Header("Panels / Canvas Groups")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private CanvasGroup optionCanvasGroup;
    [SerializeField] private CanvasGroup creditsCanvasGroup;
    [SerializeField] private Button closeCreditsButton;

    [Header("Slider")]
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider musicSlider;

    [Header("RectTransforms")]
    [SerializeField] private RectTransform[] menuButtonRects;
    [SerializeField] private RectTransform m_canvasRT;

    [Header("Intro Animation")]
    [SerializeField] private float slideDuration = 0.5f;
    [SerializeField] private float staggerDelay = 0.1f;
    [SerializeField] private float offScreenMargin = 50f;
    [SerializeField] private Ease slideEase = Ease.OutCubic;
    [SerializeField] private JumpAsync jumpAsync;

    [Header("Discovery")]
    [SerializeField] private DiscoveryCard discoveryCard;
    [SerializeField] private Button discoveryButton;
    [SerializeField] private Button closeDiscoveryButton;

    [Header("Settings")]
    [SerializeField] private Image sfxLeft;
    [SerializeField] private Image sfxRight;
    [SerializeField] private Image volumeLeft;
    [SerializeField] private Image volumeRight;
    
    [Header("Text")]
    [SerializeField] private TMP_Text textBestFloorReached;

    private SceneService m_sceneService;
    private AudioService m_audioService;
    private TransitionService m_transitionService;

    private OptionController m_optionController;

    private bool m_isTransitioning;
    private CancellationTokenSource m_transitionCts;

    private void Awake()
    {
        m_sceneService = ServiceLocator.Get<SceneService>();
        m_audioService = ServiceLocator.Get<AudioService>();
        m_transitionService = ServiceLocator.Get<TransitionService>();

        ServiceLocator.Get<GameService>().ChangeState(GameService.GameState.Menu);

        playButton.onClick.AddListener(LoadGame);
        settingsButton.onClick.AddListener(() => OpenSettingsAsync().Forget());
        creditsButton.onClick.AddListener(() => OpenCreditsAsync().Forget());

        if (discoveryButton != null)
        {
            discoveryButton.onClick.AddListener(() => OpenDiscoveryAsync().Forget());
        }

        if (closeDiscoveryButton != null)
        {
            closeDiscoveryButton.onClick.AddListener(() => CloseDiscoveryAsync().Forget());
        }

        if (discoveryCard != null)
        {
            discoveryCard.SetPanelOpen(false, instantaneous: true);
        }

        if (closeCreditsButton != null)
        {
            closeCreditsButton.onClick.AddListener(() => CloseCreditsAsync().Forget());
        }

        if (closeSettingsButton != null)
        {
            closeSettingsButton.onClick.AddListener(() => CloseSettingsAsync().Forget());
        }

        m_optionController = new OptionController(
        System.Array.Empty<Button>(), //secu pour null ref
        optionCanvasGroup,
        sfxSlider,
        musicSlider,
        sfxLeft,
        sfxRight,
        volumeLeft,
        volumeRight,
        toggleStick,
        pauseTime: false);

        m_optionController.Init();
        m_optionController.SetOpenInstant(false, notifyGameService: false);


        m_optionController.Init();

        SetCanvasGroupState(optionCanvasGroup, isOpen: false);

        SetupCreditsPanel(false, instantaneous: true);


        PlayIntroAnimation();

        textBestFloorReached.text = ServiceLocator.Get<SaveService>().Game.MaxFloorReached.ToString();
    }

    private void OnDestroy()
    {
        m_transitionCts?.Cancel();
        m_transitionCts?.Dispose();
        m_optionController.Clean();
    }

    private void PlayIntroAnimation()
    {
        for (int i = 0; i < menuButtonRects.Length; i++)
        {
            RectTransform rt = menuButtonRects[i];
            Vector2 targetPos = rt.anchoredPosition;

            bool comeFromLeft = (i % 2 == 0);
            float offScreenX = comeFromLeft ?
                -(m_canvasRT.rect.width * 0.5f + rt.rect.width * 0.5f + offScreenMargin) :
                 (m_canvasRT.rect.width * 0.5f + rt.rect.width * 0.5f + offScreenMargin);

            rt.anchoredPosition = new Vector2(offScreenX, targetPos.y);

            float delay = i * staggerDelay;
            Tween.UIAnchoredPosition(rt, targetPos, slideDuration, slideEase, startDelay: delay);
        }
    }

    private void LoadGame() => LoadGameAsync().Forget();

    private async UniTask LoadGameAsync()
    {
        if (m_isTransitioning) return;

        m_isTransitioning = true;
        SetButtonsInteractivity(false);

        await jumpAsync.ExecuteAsync();
        ServiceLocator.Get<GameService>().StartGame().Forget();
    }


    private async UniTask OpenSettingsAsync()
    {
        PlayUiButtonSound();

        await RunPanelTransitionAsync(() =>
        {
            if (menuPanel != null)
            {
                menuPanel.SetActive(false);
            }

            m_optionController.SetOpenInstant(true, notifyGameService: false);
        });
    }

    public void CloseSettings() => CloseSettingsAsync().Forget();

    public async UniTask CloseSettingsAsync()
    {
        PlayUiButtonSound();

        await RunPanelTransitionAsync(() =>
        {
            m_optionController.SetOpenInstant(false, notifyGameService: false);

            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
            }
        });
    }

    private void PlayUiButtonSound()
    {
        if (m_audioService != null && m_audioService.Bank != null)
        {
            m_audioService.PlaySfx(m_audioService.Bank.UIButtonEvent);
        }
    }


    private async UniTask OpenCreditsAsync()
    {
        await RunPanelTransitionAsync(() => SetupCreditsPanel(true, instantaneous: true));
    }

    private async UniTask CloseCreditsAsync()
    {
        await RunPanelTransitionAsync(() => SetupCreditsPanel(false, instantaneous: true));
    }

    private void SetupCreditsPanel(bool isOpen, bool instantaneous)
    {
        if (creditsCanvasGroup == null) return;

        float targetAlpha = isOpen ? 1f : 0f;

        if (instantaneous)
        {
            creditsCanvasGroup.alpha = targetAlpha;
            creditsCanvasGroup.interactable = isOpen;
            creditsCanvasGroup.blocksRaycasts = isOpen;
        }
        else
        {
            creditsCanvasGroup.interactable = isOpen;
            creditsCanvasGroup.blocksRaycasts = isOpen;
            Tween.Alpha(creditsCanvasGroup, targetAlpha, 0.3f, Ease.OutQuad);
        }
    }


    private async UniTask OpenDiscoveryAsync()
    {
        await RunPanelTransitionAsync(() =>
        {
            if (menuPanel != null)
            {
                menuPanel.SetActive(false);
            }

            if (discoveryCard != null)
            {
                discoveryCard.SetPanelOpen(true, instantaneous: true);
            }
        });
    }

    private async UniTask CloseDiscoveryAsync()
    {
        await RunPanelTransitionAsync(() =>
        {
            if (discoveryCard != null)
            {
                discoveryCard.SetPanelOpen(false, instantaneous: true);
            }

            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
            }
        });
    }


    private async UniTask RunPanelTransitionAsync(System.Action swapPanelAction)
    {
        if (m_isTransitioning) return;

        m_isTransitioning = true;
        SetButtonsInteractivity(false);

        CancellationToken token = ResetTransitionToken();

        try
        {
            if (m_transitionService != null)
            {
                await m_transitionService.CircleTransitionFadeIn().AttachExternalCancellation(token);
            }

            swapPanelAction?.Invoke();

            if (m_transitionService != null)
            {
                await m_transitionService.CircleTransitionFadeOut().AttachExternalCancellation(token);
            }
        }
        finally
        {
            m_isTransitioning = false;
            SetButtonsInteractivity(true);
        }
    }

    private static void SetCanvasGroupState(CanvasGroup group, bool isOpen)
    {
        if (group == null) return;

        group.alpha = isOpen ? 1f : 0f;
        group.interactable = isOpen;
        group.blocksRaycasts = isOpen;
    }

    private void SetButtonsInteractivity(bool state)
    {
        playButton.interactable = state;
        settingsButton.interactable = state;
        creditsButton.interactable = state;

        if (discoveryButton != null)
        {
            discoveryButton.interactable = state;
        }
    }

    private CancellationToken ResetTransitionToken()
    {
        m_transitionCts?.Cancel();
        m_transitionCts?.Dispose();
        m_transitionCts = new CancellationTokenSource();
        return m_transitionCts.Token;
    }
}
