using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AugmentIconUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text augmentCount;
    [SerializeField] private TMP_Text augmentName;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image circleImage;
    [field:SerializeField] public RectTransform MainRectTransform {get; private set;}

    public void Setup(Sprite sprite, string count)
    {
        iconImage.sprite = sprite;
        augmentCount.text = count;
    }

    public void Setup(Sprite sprite, string count, AugmentDeltas.DeltaType deltaType)
    {
        iconImage.sprite = sprite;
        augmentCount.text = count;
        augmentName.text = AugmentDeltas.GetDeltaNameByType(deltaType);
    }
    
    public void UpdateCount(int count) => augmentCount.text = count.ToString();
    
    public void UpdateColor(Color color) => iconImage.color = color;
    
    public Image GetMainImage() => circleImage;
}
