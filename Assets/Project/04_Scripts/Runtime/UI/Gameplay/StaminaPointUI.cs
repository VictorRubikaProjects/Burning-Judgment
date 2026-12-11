using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

public class StaminaPointUI : MonoBehaviour
{
    [SerializeField] private Image m_iconImage;
    [SerializeField] private Sprite m_onSprite;
    [SerializeField] private Sprite m_offSprite;

    [Header("Punch Scale")]
    [SerializeField] private float m_punchStrength = 0.25f;
    [SerializeField] private float m_punchDuration = 0.2f;
    [SerializeField] private float m_punchFrequency = 10f;

    private bool m_isFull = true;
    private Tween m_punchTween;

    public void SetState(bool isFull, bool animateIfRefilled = false)
    {
        bool justRefilled = isFull && !m_isFull && animateIfRefilled;
        m_isFull = isFull;

        if (m_iconImage != null)
        {
            m_iconImage.sprite = isFull ? m_onSprite : m_offSprite;
        }

        if (justRefilled)
        {
            PlayRefillPunch();
        }
    }

    public void PlayRefillPunch()
    {
        if (m_punchTween.isAlive)
        {
            m_punchTween.Stop();
        }

        transform.localScale = Vector3.one;
        m_punchTween = Tween.PunchScale(
            transform,
            strength: Vector3.one * m_punchStrength,
            duration: m_punchDuration,
            frequency: m_punchFrequency
        );
    }

    private void OnDestroy()
    {
        if (m_punchTween.isAlive)
        {
            m_punchTween.Stop();
        }
    }
}