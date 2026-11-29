using System;
using UnityEngine;
using UnityEngine.Events;

public class StrikeableElement : MonoBehaviour, IStrikeable
{
    [SerializeField] protected SO_StrikeableElement strikeableData;
    [SerializeField] protected UnityEvent onStruck;

    protected event Action<StrikeContext> OnStrike;

    protected T GetData<T>() where T : SO_StrikeableElement => strikeableData as T;
    
    protected virtual void Awake()
    {
    }

    public StrikeResult OnStruck(in StrikeContext context)
    {
        onStruck?.Invoke();
        OnStrike?.Invoke(context);

        bool cancelsDash = strikeableData != null && strikeableData.CancelsDash;
        bool allowsChain = strikeableData == null || strikeableData.AllowsChain;
        return new StrikeResult(true, cancelsDash, allowsChain);
    }
}