using UnityEngine;
using UnityEngine.UI;

public class StaminaUI : MonoBehaviour
{
    [SerializeField] private Image m_fill;

    public void Refresh(float current, float max)
    {
        if (m_fill == null || max <= 0f) return;

        m_fill.fillAmount = Mathf.Clamp01(current / max);
    }
}