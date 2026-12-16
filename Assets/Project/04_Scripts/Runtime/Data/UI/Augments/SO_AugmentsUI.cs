using UnityEngine;

[CreateAssetMenu(fileName = "SO_AugmentsUI", menuName = "UI/SO_AugmentsUI")]
public class SO_AugmentsUI : ScriptableObject
{
    [field: SerializeField] public Sprite spriteDashDistanceIcon;
    [field: SerializeField] public Sprite spriteDashRangeIcon;
    [field: SerializeField] public Sprite spriteDashSpeedIcon;
    [field: SerializeField] public Sprite spritePushForceIcon;
    [field: SerializeField] public Sprite spriteMaxStaminaIcon;
    [field: SerializeField] public Sprite spriteRefillStaminaByTimeIcon;
    [field: SerializeField] public Sprite spriteRefillStaminaByEnemyPushedIcon;
    [field: SerializeField] public Sprite spriteRefillStaminaByEnemyKilledIcon;
}