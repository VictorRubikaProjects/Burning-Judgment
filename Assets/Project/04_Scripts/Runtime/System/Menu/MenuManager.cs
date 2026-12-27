using Cysharp.Threading.Tasks;
using PrimeTween;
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

    [Header("RectTransforms (Menu Principal)")]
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

    private SceneService m_sceneService;
    private AudioService m_audioService;

    private OptionController m_optionController;

    private void Awake()
    {
        m_sceneService = ServiceLocator.Get<SceneService>();
        m_audioService = ServiceLocator.Get<AudioService>();

        ServiceLocator.Get<GameService>().ChangeState(GameService.GameState.Menu);

        playButton.onClick.AddListener(LoadGame);
        settingsButton.onClick.AddListener(OpenSettings);
        creditsButton.onClick.AddListener(OpenCredits);
        
        if (discoveryButton != null)
        {
            discoveryButton.onClick.AddListener(OpenDiscovery);
        }

        if (closeDiscoveryButton != null)
        {
            closeDiscoveryButton.onClick.AddListener(CloseDiscovery);
        }

        if (discoveryCard != null)
        {
            discoveryCard.SetPanelOpen(false, instantaneous: true);
        }

        if (closeCreditsButton != null)
        {
            closeCreditsButton.onClick.AddListener(CloseCredits);
        }

        if (closeSettingsButton != null)
        {
            closeSettingsButton.onClick.AddListener(CloseSettings);
        }

        m_optionController = new OptionController(
            optionButtons,
            optionCanvasGroup,
            sfxSlider,
            musicSlider,
            toggleStick,
            pauseTime: false);

        m_optionController.Init();

        SetupCreditsPanel(false, instantaneous: true);

        PlayIntroAnimation();
    }

    private void OnDestroy()
    {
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
        await jumpAsync.ExecuteAsync();
        SetButtonsInteractivity(false);
        ServiceLocator.Get<GameService>().StartGame().Forget();
    }

    private void OpenSettings()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        optionCanvasGroup.alpha = 1f;
        optionCanvasGroup.interactable = true;
        optionCanvasGroup.blocksRaycasts = true;
    }

    public void CloseSettings()
    {
        optionCanvasGroup.alpha = 0f;
        optionCanvasGroup.interactable = false;
        optionCanvasGroup.blocksRaycasts = false;

        if (menuPanel != null)
        {
            menuPanel.SetActive(true);
        }
    }

    private void OpenCredits()
    {
        SetupCreditsPanel(true, instantaneous: false);
    }

    private void CloseCredits()
    {
        SetupCreditsPanel(false, instantaneous: false);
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


    private void SetButtonsInteractivity(bool state)
    {
        playButton.interactable = state;
        settingsButton.interactable = state;
        creditsButton.interactable = state;
    }

    private void OpenDiscovery()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        if (discoveryCard != null)
        {
            discoveryCard.SetPanelOpen(true, instantaneous: false);
        }
    }

    private void CloseDiscovery()
    {
        if (discoveryCard != null)
        {
            discoveryCard.SetPanelOpen(false, instantaneous: false);
        }

        if (menuPanel != null)
        {
            menuPanel.SetActive(true);
        }
    }
}