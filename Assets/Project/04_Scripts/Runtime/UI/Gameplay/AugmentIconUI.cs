using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AugmentIconUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text augmentCount;
    [SerializeField] private Image iconImage;
    [field:SerializeField] public Image MainImage {get; private set;}

    public void Setup(Sprite sprite, string count)
    {
        iconImage.sprite = sprite;
        augmentCount.text = count;
    }
    
    public void UpdateCount(int count)
    {
        augmentCount.text = count.ToString();
    }
}
