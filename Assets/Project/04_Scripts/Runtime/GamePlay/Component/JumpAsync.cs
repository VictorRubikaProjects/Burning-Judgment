using System;
using System.Threading;
using UnityEngine;
using PrimeTween;
using Cysharp.Threading.Tasks;

public class JumpAsync : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform targetTransform;

    [Header("Animation")]
    [SerializeField, Min(0f)] private float anticipationTime = 0.25f;

    [Header("Tween")]
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField, Min(0.01f)] private float moveDuration = 0.45f;
    [SerializeField] private Ease ease = Ease.InQuad;

    private CancellationTokenSource _cts;
    private Tween _moveTween;

    protected static readonly int JumpHash = Animator.StringToHash("Jump");

    private void Awake()
    {
        if (targetTransform == null)
            targetTransform = transform;
    }

    public void PlayJump() => RestartAndExecuteAsync(destroyCancellationToken).Forget();

    private async UniTaskVoid RestartAndExecuteAsync(CancellationToken externalToken)
    {
        StopJump();

        _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);
        try
        {
            await ExecuteAsync(_cts.Token);
        }
        catch (OperationCanceledException)
        {
        }
    }

    public async UniTask ExecuteAsync(CancellationToken cancellationToken = default)
    {
        if (targetTransform == null) return;

        if (_moveTween.isAlive) _moveTween.Stop();

        if (animator != null) animator.Play(JumpHash);

        if (anticipationTime > 0f)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(anticipationTime),cancellationToken: cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();

        Vector3 startPos = targetTransform.localPosition;
        Vector3 endPos = startPos + Vector3.up * jumpHeight;

        ServiceLocator.Get<FxService>().PlayJumpEffect(targetTransform,1.5f);

        _moveTween = Tween.LocalPosition(targetTransform, endPos, moveDuration, ease);

        using var registration = cancellationToken.Register(() =>
        {
            if (_moveTween.isAlive) _moveTween.Stop();
        });

        await _moveTween.ToUniTask(cancellationToken: cancellationToken);
    }

    public void StopJump()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        if (_moveTween.isAlive)
            _moveTween.Stop();
    }

    private void OnDestroy() => StopJump();
}
