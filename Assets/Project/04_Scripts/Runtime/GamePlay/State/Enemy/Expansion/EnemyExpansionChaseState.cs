using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class EnemyExpansionChaseState : EnemyChaseState
{
    private EnemyExpansion m_expansion;

    private CancellationTokenSource m_cts;
    
    public EnemyExpansionChaseState(EnemyBase owner) : base(owner)
    {
        m_expansion = owner as EnemyExpansion;

        if (m_expansion == null)
        {
            Debug.LogError("Owner is not an expansion enemy");
        }
    }

    public override void OnEnter()
    {
        IsFinished = false;
        
        Owner.ConsumeChaseRequest();

        m_cts =  new CancellationTokenSource();
        
        AnimationChaseAsync(m_cts.Token).Forget();
    }

    public override void OnExit()
    {
        base.OnExit();
        
        m_cts.Cancel();
        m_cts.Dispose();
        m_cts = null;
    }

    private async UniTask AnimationChaseAsync(CancellationToken ct)
    {
        if (m_expansion.AttackState.FinishedAttacking)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(0.3f), cancellationToken: ct); //hard coded
        }
        
        if (Owner.Animator)
        {
            Owner.Animator.Play(LocomotionHash);
            Owner.Animator.CrossFade(LocomotionHash, 0.1f);
        }
    }
}