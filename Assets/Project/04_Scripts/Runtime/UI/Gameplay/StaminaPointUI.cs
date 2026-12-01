using UnityEngine;
using UnityEngine.UI;

public class StaminaPointUI : MonoBehaviour
{
    [SerializeField] private Image m_fillImage;

    public void SetFillColor(Color fillColor)
    {
        if (m_fillImage != null) m_fillImage.color = fillColor;
    }

    public void UpdateFill(float ratio)
    {
        if (m_fillImage != null) m_fillImage.fillAmount = Mathf.Clamp01(ratio);
    }
}