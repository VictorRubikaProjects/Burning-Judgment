using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

public class StaminaUI : MonoBehaviour
{
    [SerializeField] private Image m_fill;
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
    private Color m_baseColor = Color.white;
    private Quaternion m_baseLocalRotation;

    private void Awake()
    {
        if (m_fill != null) m_baseColor = m_fill.color;
        if (m_shakeTarget == null && m_fill != null) m_shakeTarget = m_fill.rectTransform;
        if (m_shakeTarget != null) m_baseLocalRotation = m_shakeTarget.localRotation;
    }

    private void OnDisable()
    {
        if (m_fill != null) StopFeedback();
    }

    public void Refresh(float current, float max)
    {
        if (m_fill == null || max <= 0f) return;

        m_fill.fillAmount = Mathf.Clamp01(current / max);
    }

    public void FailStamina()
    {
        if (m_fill == null) return;

        StopFeedback();

        m_flashTween = Tween.Color(
            m_fill,
            m_baseColor,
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
            m_baseColor,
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

        m_fill.color = m_baseColor;
        m_shakeTarget.localRotation = m_baseLocalRotation;
    }
}