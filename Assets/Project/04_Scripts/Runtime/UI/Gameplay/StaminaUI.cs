using System;
using Event_Bus;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StaminaUI : MonoBehaviour
{
    [SerializeField] private Image m_radialFill;
    [SerializeField] private TMP_Text m_countText;

    [Header("Punch Scale")]
    [SerializeField] private float m_punchStrength = 0.25f;
    [SerializeField] private float m_punchDuration = 0.2f;
    [SerializeField] private float m_punchFrequency = 10f;

    private int m_currentPoints = -1;
    private Tween m_punchTween;
    
    public void Refresh(float stamina, int maxPoints, bool animateIfGained)
    {
        if (maxPoints <= 0) return;

        float clamped = Mathf.Clamp(stamina, 0f, maxPoints);
        int points = Mathf.Min(maxPoints, Mathf.FloorToInt(clamped + 0.0001f));
        float progress = points >= maxPoints ? 1f : Mathf.Clamp01(clamped - points);

        if (m_radialFill != null)
        {
            m_radialFill.fillAmount = progress;
        }

        if (points == m_currentPoints) return;

        bool gained = m_currentPoints >= 0 && points > m_currentPoints;
        m_currentPoints = points;

        if (m_countText != null)
        {
            m_countText.text = points.ToString();
        }

        if (gained && animateIfGained)
        {
            PlayPunch();
        }
    }

    private void PlayPunch()
    {
        if (m_countText == null) return;

        if (m_punchTween.isAlive)
        {
            m_punchTween.Stop();
        }

        m_countText.transform.localScale = Vector3.one;
        m_punchTween = Tween.PunchScale(
            m_countText.transform,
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