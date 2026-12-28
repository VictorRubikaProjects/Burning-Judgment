using Cysharp.Threading.Tasks;
using FMODUnity;
using UnityEngine;
using UnityEngine.UI;
using PrimeTween;

public class OptionController
{
    private Button[] m_optionButtons;

    private Slider m_sliderSfx;
    private Slider m_sliderMusic;

    private Image m_sfxLeftImage;
    private Image m_sfxRightImage;
    private Image m_musicLeftImage;
    private Image m_musicRightImage;

    private CanvasGroup m_optionPanel;

    private bool m_isOpen;
    private bool m_pauseTime;

    private float m_durationOptionTween = 0.3f;

    Tween m_optionTween;

    private AudioService m_audioService;
    private SaveService m_saveService;
    private GameService m_gameService;

    private float m_lastSliderSoundTime;
    private float m_sliderSoundCooldown = 0.1f;

    private Toggle m_toggleDirectionStick;

    public OptionController(
        Button[] optionButtons,
        CanvasGroup optionPanel,
        Slider sliderSfx,
        Slider sliderMusic,
        Image sfxLeftImage,
        Image sfxRightImage,
        Image musicLeftImage,
        Image musicRightImage,
        Toggle toggleDirectionStick,
        bool pauseTime = true,
        float startingAlpha = 0,
        EventReference uiButtonEvent = default,
        EventReference uiSliderEvent = default)
    {
        m_optionButtons = optionButtons;
        m_optionPanel = optionPanel;
        m_pauseTime = pauseTime;
        m_optionPanel.alpha = startingAlpha;

        if (startingAlpha == 0) m_optionPanel.blocksRaycasts = false;

        m_sliderSfx = sliderSfx;
        m_sliderMusic = sliderMusic;

        m_sfxLeftImage = sfxLeftImage;
        m_sfxRightImage = sfxRightImage;
        m_musicLeftImage = musicLeftImage;
        m_musicRightImage = musicRightImage;

        m_toggleDirectionStick = toggleDirectionStick;

        m_audioService = ServiceLocator.Get<AudioService>();
        m_saveService = ServiceLocator.Get<SaveService>();
        m_gameService = ServiceLocator.Get<GameService>();
    }

    public void Init()
    {
        BindUIEvents();
        UpdateUIFromSave();
    }

    public void Clean()
    {
        UnbindUIEvents();
    }

    public bool IsOpen => m_isOpen;

    public void SetOpenInstant(bool open, bool notifyGameService = false)
    {
        if (m_optionTween.isAlive)
            m_optionTween.Stop();

        m_isOpen = open;

        if (open)
        {
            if (notifyGameService)
                m_gameService?.TogglePause();

            UpdateUIFromSave();

            if (m_optionPanel != null)
            {
                m_optionPanel.alpha = 1f;
                m_optionPanel.blocksRaycasts = true;
                m_optionPanel.interactable = true;
            }

            if (m_pauseTime) Time.timeScale = 0f;
        }
        else
        {
            if (notifyGameService)
                m_gameService?.TogglePause();

            SaveSettings();

            if (m_optionPanel != null)
            {
                m_optionPanel.alpha = 0f;
                m_optionPanel.blocksRaycasts = false;
                m_optionPanel.interactable = false;
            }

            if (m_pauseTime) Time.timeScale = 1f;
        }
    }

    private void ToggleOption()
    {
        PlayButtonSound();

        if (m_optionTween.isAlive)
            m_optionTween.Stop();

        m_isOpen = !m_isOpen;

        if (m_isOpen)
            OpenOptions();
        else
            CloseOptions();
    }

    private void OpenOptions()
    {
        m_gameService.TogglePause();

        UpdateUIFromSave();

        m_optionPanel.blocksRaycasts = true;
        if (m_pauseTime) Time.timeScale = 0;

        m_optionTween = Tween.Alpha(m_optionPanel, 1f, m_durationOptionTween, Ease.Linear, useUnscaledTime: true);
    }

    private void CloseOptions()
    {
        m_gameService.TogglePause();

        SaveSettings();

        m_optionPanel.blocksRaycasts = false;
        if (m_pauseTime) Time.timeScale = 1;

        m_optionTween = Tween.Alpha(m_optionPanel, 0f, m_durationOptionTween, Ease.Linear, useUnscaledTime: true);
    }

    private void UpdateUIFromSave()
    {
        if (m_saveService == null)
            return;

        SettingsData settings = m_saveService.Settings;

        if (m_sliderMusic)
            m_sliderMusic.SetValueWithoutNotify(settings.MusicVolume);

        if (m_sliderSfx)
            m_sliderSfx.SetValueWithoutNotify(settings.SfxVolume);

        if (m_toggleDirectionStick)
            m_toggleDirectionStick.SetIsOnWithoutNotify(settings.IsInvertedStick);

        UpdateVolumeImages(settings.SfxVolume, m_sfxLeftImage, m_sfxRightImage);
        UpdateVolumeImages(settings.MusicVolume, m_musicLeftImage, m_musicRightImage);
    }

    private void UpdateVolumeImages(float value, Image leftImage, Image rightImage, float epsilon = 0.001f)
    {
        bool isMuted = value <= epsilon;

        if (leftImage != null)
            leftImage.color = isMuted ? Color.red : Color.white;

        if (rightImage != null)
            rightImage.color = isMuted ? Color.white : Color.green;
    }

    private void OnMasterVolumeChanged(float value)
    {
        PlaySliderSound();

        if (m_saveService == null)
            return;

        m_saveService.Settings.MasterVolume = value;
        m_audioService.SetVolume(AudioService.BusEnum.MASTER, value);
    }

    private void OnMusicVolumeChanged(float value)
    {
        PlaySliderSound();

        if (m_saveService == null)
            return;

        m_saveService.Settings.MusicVolume = value;
        m_audioService.SetVolume(AudioService.BusEnum.MUSIC, value);
        UpdateVolumeImages(value, m_musicLeftImage, m_musicRightImage);
    }

    private void OnSfxVolumeChanged(float value)
    {
        PlaySliderSound();

        if (m_saveService == null)
            return;

        m_saveService.Settings.SfxVolume = value;
        m_audioService.SetVolume(AudioService.BusEnum.SFX, value);
        UpdateVolumeImages(value, m_sfxLeftImage, m_sfxRightImage);
    }

    private void PlayButtonSound() => m_audioService.PlaySfx(m_audioService.Bank.UIButtonEvent);

    private void PlaySliderSound()
    {
        if (!(Time.unscaledTime - m_lastSliderSoundTime >= m_sliderSoundCooldown)) return;

        m_audioService.PlaySfx(m_audioService.Bank.UISliderEvent);
        m_lastSliderSoundTime = Time.unscaledTime;
    }

    private void BindUIEvents()
    {
        foreach (Button button in m_optionButtons)
            button.onClick.AddListener(ToggleOption);

        if (m_sliderSfx != null) m_sliderSfx.onValueChanged.AddListener(OnSfxVolumeChanged);
        if (m_sliderMusic != null) m_sliderMusic.onValueChanged.AddListener(OnMusicVolumeChanged);

        if (m_toggleDirectionStick != null)
        {
            m_toggleDirectionStick.onValueChanged.AddListener(OnToggleStickDirection);
        }
    }

    private void OnToggleStickDirection(bool direction)
    {
        m_saveService.Settings.IsInvertedStick = direction;
    }

    private void UnbindUIEvents()
    {
        foreach (Button button in m_optionButtons)
            button.onClick.RemoveListener(ToggleOption);

        if (m_sliderSfx != null) m_sliderSfx.onValueChanged.RemoveListener(OnSfxVolumeChanged);
        if (m_sliderMusic != null) m_sliderMusic.onValueChanged.RemoveListener(OnMusicVolumeChanged);

        if (m_toggleDirectionStick != null)
        {
            m_toggleDirectionStick.onValueChanged.RemoveListener(OnToggleStickDirection);
        }
    }

    private void SaveSettings() => m_saveService?.SaveSettings().Forget();
}
