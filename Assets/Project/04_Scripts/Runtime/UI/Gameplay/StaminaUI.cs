using Event_Bus;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

public class StaminaUI : MonoBehaviour
{
    [SerializeField] private Image m_fill;
    [SerializeField] private Image m_background;
    [SerializeField] private Image m_icon;
    [SerializeField] private RectTransform m_shakeTarget;

    [Header("Flash")]
    [SerializeField] private Color m_failColor = Color.red;
    [SerializeField, Min(0f)] private float m_flashDuration = 0.1f;
    [SerializeField, Min(1)] private int m_flashCount = 3;

    [Header("Shake")]
    [SerializeField, Min(0f)] private float m_shakeAngle = 3f;
    [SerializeField, Min(0f)] private float m_shakeDuration = 0.2f;
    [SerializeField, Min(1f)] private float m_shakeFrequency = 30f;

    private Tween m_flashTween;
    private Tween m_iconTween;
    private Tween m_shakeTween;
    private Color m_baseColorBackground = Color.white;
    private Color m_baseColorIcon = Color.white;
    private Quaternion m_baseLocalRotation;

    private EventBinding<OnGameStateUpdate> m_bindingGameState;

    private void Awake()
    {
        if (m_background != null) m_baseColorBackground = m_background.color;
        if (m_background != null) m_baseColorIcon = m_icon.color;
        if (m_shakeTarget == null && m_fill != null) m_shakeTarget = m_fill.rectTransform;
        if (m_shakeTarget != null) m_baseLocalRotation = m_shakeTarget.localRotation;

        m_bindingGameState = new EventBinding<OnGameStateUpdate>(HandleGameStateChanged);
        EventBus<OnGameStateUpdate>.Register(m_bindingGameState);
    }


    private void OnDisable() => StopFeedback();

    private void OnDestroy() => EventBus<OnGameStateUpdate>.Unregister(m_bindingGameState);

    public void Refresh(float current, float max)
    {
        if (m_fill == null || max <= 0f) return;

        m_fill.fillAmount = Mathf.Clamp01(current / max);
    }

    public void FailStamina()
    {
        
        StopFeedback();

        m_flashTween = Tween.Color(
            m_background,
            m_baseColorBackground,
            m_failColor,
            m_flashDuration,
            Ease.Linear,
            m_flashCount * 2,
            CycleMode.Yoyo);

        m_shakeTween = Tween.ShakeLocalRotation(
            m_shakeTarget,
            new Vector3(0f, 0f, m_shakeAngle),
            m_shakeDuration,
            m_shakeFrequency);

        m_iconTween = Tween.Color(
            m_icon,
            m_baseColorIcon,
            m_failColor,
            m_flashDuration,
            Ease.Linear,
            m_flashCount * 2,
            CycleMode.Yoyo);
    }

    private void StopFeedback()
    {
        m_flashTween.Stop();
        m_shakeTween.Stop();
        m_iconTween.Stop();

        m_background.color = m_baseColorBackground;
        m_icon.color = m_baseColorIcon;
        m_shakeTarget.localRotation = m_baseLocalRotation;
    }

    private void HandleGameStateChanged(OnGameStateUpdate e)
    {
        if(e.NewState is (GameService.GameState.RoundEndWonCard or GameService.GameState.RoundEndWonNoCard))
        {
            gameObject.SetActive(false);
        }
    }
}