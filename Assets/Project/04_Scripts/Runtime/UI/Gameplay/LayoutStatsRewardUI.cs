using TMPro;
using UnityEngine;

public class LayoutStatsRewardUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text dashMaxDistanceText;
    [SerializeField] private TMP_Text dashAttackRadiusText;
    [SerializeField] private TMP_Text dashSpeedText;
    [SerializeField] private TMP_Text pushForceText;
    [SerializeField] private TMP_Text comboMultiplierText;

    public void Setup()
    {
        PlayerCharacter player = ServiceLocator.Get<GameService>()?.Player;

        if (player == null)
        {
            Debug.LogError("No player found", this);
            return;
        }

        SO_PlayerStats data = player.ActiveStats;

        if (dashMaxDistanceText != null) dashMaxDistanceText.text = $"Dash Max Distance : {data.DashMaxDistance}";
        if (dashAttackRadiusText != null) dashAttackRadiusText.text = $"Dash Attack Radius : {data.DashAttackRadius}";
        if (dashSpeedText != null) dashSpeedText.text = $"Dash Speed : {data.DashSpeed}";
        if (pushForceText != null) pushForceText.text = $"Push Force : {data.PushForce}";
        if (comboMultiplierText != null) comboMultiplierText.text = $"Combo Multiplier : {data.ComboMultiplier}";
    }
}