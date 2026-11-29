using System;
using UnityEngine;
using UnityEngine.Events;

public class StrikeableElement : MonoBehaviour, IStrikeable
{
    [Header("Strikeable Settings")]
    [SerializeField] protected bool cancelsDash = true;
    [SerializeField] protected bool allowsChain = true;
    [SerializeField] protected UnityEvent onStruck;
    protected event Action<StrikeContext> OnStrike;

    public StrikeResult OnStruck(in StrikeContext context)
    {
        onStruck?.Invoke();
        OnStrike?.Invoke(context);
        return new StrikeResult(true, cancelsDash, allowsChain);
    }
}