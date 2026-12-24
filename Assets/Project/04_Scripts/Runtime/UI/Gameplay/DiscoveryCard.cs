using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;


public class DiscoveryCard : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private List<SO_Card> baseCards = new();
    [SerializeField] private SO_CardThemeDatabase themeCards;

    [Header("Prefabs")]
    [SerializeField] private CardUI cardPrefab;

    [Header("References")]
    [SerializeField] private CanvasGroup discoveryCardGroup;
    [SerializeField] private RectTransform content;
    [Header("Dictionnary Not Found")]
    [SerializeField] private List<CardRarity> rarity;
    [SerializeField] private List<Sprite> spritesNotFound;

    private Dictionary<CardRarity, Sprite> m_dictionnarySpritesNotFound;

    private SaveService m_saveService;
    private readonly List<CardUI> m_spawnedCards = new();

    private void Awake()
    {
        m_saveService = ServiceLocator.Get<SaveService>();

        m_dictionnarySpritesNotFound = new Dictionary<CardRarity, Sprite>();

        for (int i = 0; i < rarity.Count; i++)
        {
            m_dictionnarySpritesNotFound.Add(rarity[i], spritesNotFound[i]);   
        }
    }

    public void OpenDiscoveryCard()
    {
        ClearCards();

        if (cardPrefab == null || content == null)
        {
            Debug.LogWarning($"{nameof(DiscoveryCard)}: cardPrefab or content is missing.", this);
            return;
        }

        m_saveService = ServiceLocator.Get<SaveService>();
        
        GameData gameData = m_saveService?.Game;

        foreach (SO_Card card in baseCards)
        {
            if (card == null) continue;

            CardUI cardUI = Instantiate(cardPrefab, content, false);
            m_spawnedCards.Add(cardUI);

            bool isDiscovered = gameData != null && gameData.HasDiscoveredCard(card.Id);

            if (isDiscovered)
            {
                cardUI.Setup(card, themeCards,false);
            }
            else
            {
                cardUI.SetupNotFound(m_dictionnarySpritesNotFound[card.Rarity], card);
            }
        }
    }

    public void ClearCards()
    {
        foreach (CardUI cardUI in m_spawnedCards)
        {
            if (cardUI != null)
            {
                Destroy(cardUI.gameObject);
            }
        }

        m_spawnedCards.Clear();
    }
    
    public void SetPanelOpen(bool isOpen, bool instantaneous = false)
    {
        if (discoveryCardGroup == null) return;

        if (isOpen)
        {
            OpenDiscoveryCard();
        }

        float targetAlpha = isOpen ? 1f : 0f;

        if (instantaneous)
        {
            discoveryCardGroup.alpha = targetAlpha;
            discoveryCardGroup.interactable = isOpen;
            discoveryCardGroup.blocksRaycasts = isOpen;
            if (!isOpen) ClearCards();
        }
        else
        {
            discoveryCardGroup.interactable = isOpen;
            discoveryCardGroup.blocksRaycasts = isOpen;
            Tween.Alpha(discoveryCardGroup, targetAlpha, 0.3f, Ease.OutQuad)
                .OnComplete(() =>
                {
                    if (!isOpen) ClearCards();
                });
        }
    }
}