using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AugmentIconUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text augmentCount;
    [SerializeField] private TMP_Text augmentName;
    [SerializeField] private TMP_Text description;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image circleImage;
    [SerializeField] private Image emptyAugments;
    [SerializeField] private Image containerCount;
    [field: SerializeField] public RectTransform MainRectTransform { get; private set; }

    public void Setup(Sprite sprite, string count)
    {
        RestoreAugmentElements();
        if (iconImage != null) iconImage.sprite = sprite;
        if (augmentCount != null) augmentCount.text = count;
    }

    public void Setup(Sprite sprite, string count, AugmentDeltas.DeltaType deltaType)
    {
        RestoreAugmentElements();
        if (iconImage != null) iconImage.sprite = sprite;
        if (augmentCount != null) augmentCount.text = count;
        if (augmentName != null) augmentName.text = AugmentDeltas.GetDeltaNameByType(deltaType);
    }

    public void Setup(Sprite sprite, string count, AugmentDeltas.DeltaType deltaType, bool _description)
    {
        RestoreAugmentElements();
        if (iconImage != null) iconImage.sprite = sprite;
        if (augmentCount != null) augmentCount.text = count;
        if (augmentName != null) augmentName.text = AugmentDeltas.GetDeltaNameByType(deltaType);
        if (description != null) description.text = _description ? "cc" : string.Empty;
    }

    public void Setup(Sprite sprite, string count, string name, string desc)
    {
        RestoreAugmentElements();
        if (iconImage != null) iconImage.sprite = sprite;
        if (augmentCount != null) augmentCount.text = count;
        if (augmentName != null) augmentName.text = name;
        if (description != null) description.text = desc;
    }

    public void SetEmptyAugment()
    {
        if (augmentCount != null) augmentCount.gameObject.SetActive(false);
        if (augmentName != null) augmentName.gameObject.SetActive(false);
        if (description != null) description.gameObject.SetActive(false);
        if (iconImage != null) iconImage.gameObject.SetActive(false);
        if (containerCount != null) containerCount.gameObject.SetActive(false);

        if (emptyAugments != null) emptyAugments.gameObject.SetActive(true);
    }

    public void RestoreAugmentElements()
    {
        if (emptyAugments != null) emptyAugments.gameObject.SetActive(false);

        if (augmentCount != null) augmentCount.gameObject.SetActive(true);
        if (augmentName != null) augmentName.gameObject.SetActive(true);
        if (description != null) description.gameObject.SetActive(true);
        if (iconImage != null) iconImage.gameObject.SetActive(true);
        if (circleImage != null) circleImage.gameObject.SetActive(true);
    }

    public void UpdateCount(int count)
    {
        if (augmentCount != null) augmentCount.text = count.ToString();
    }

    public void UpdateColor(Color color)
    {
        if (iconImage != null) iconImage.color = color;
    }

    public Image GetMainImage() => circleImage;
}
