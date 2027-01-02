using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExplanationPanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Button closeButton;

    public event Action Closed;

    private GameObject m_panelToHideWhileOpen;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    private void Awake()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);
    }

    public void Open(string title, string body, Sprite icon, GameObject panelToHideWhileOpen = null)
    {
        if (panelRoot == null) return;

        m_panelToHideWhileOpen = panelToHideWhileOpen;

        if (titleText != null) titleText.text = title;
        if (bodyText != null) bodyText.text = body;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.gameObject.SetActive(icon != null);
        }

        if (m_panelToHideWhileOpen != null)
            m_panelToHideWhileOpen.SetActive(false);

        panelRoot.SetActive(true);
    }

    public void Close()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (m_panelToHideWhileOpen != null)
        {
            m_panelToHideWhileOpen.SetActive(true);
            m_panelToHideWhileOpen = null;
        }

        Closed?.Invoke();
    }
}