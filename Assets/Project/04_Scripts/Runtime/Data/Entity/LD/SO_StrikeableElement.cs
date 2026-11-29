using UnityEngine;

[CreateAssetMenu(fileName = "SO_StrikeableElement", menuName = "Gameplay/Strikeable/SO Strikeable Element")]
public class SO_StrikeableElement : ScriptableObject
{
    [Header("Strikeable Settings")]
    [SerializeField] private bool cancelsDash = true;
    [SerializeField] private bool allowsChain = true;

    public bool CancelsDash => cancelsDash;
    public bool AllowsChain => allowsChain;
}