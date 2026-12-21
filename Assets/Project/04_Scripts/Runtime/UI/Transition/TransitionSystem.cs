using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

public class TransitionSystem : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image loadingFill;

    [SerializeField, Min(0f)] private float fadeDuration = 0.3f;
    [SerializeField, Min(0f)] private float fakeLoadingDuration = 1.5f;
    [SerializeField] private Ease fadeEase = Ease.InOutQuad;
    [SerializeField] private Ease loadingEase = Ease.InOutQuad;

    private Tween m_fadeTween;
    private Tween m_fillTween;

    private void Awake()
    {
        loadingFill.type = Image.Type.Filled;
        loadingFill.fillMethod = Image.FillMethod.Horizontal;
        loadingFill.fillOrigin = (int)Image.OriginHorizontal.Left;

        ResetState();
    }

    private void OnDestroy()
    {
        m_fadeTween.Stop();
        m_fillTween.Stop();
    }

    public async UniTask FadeInAsync()
    {
        canvasGroup.blocksRaycasts = true;

        m_fadeTween.Stop();
        m_fadeTween = Tween.Alpha(canvasGroup, endValue: 1f, duration: fadeDuration, ease: fadeEase);
        await m_fadeTween;
    }

    public async UniTask FakeLoadingAsync()
    {
        m_fillTween.Stop();
        loadingFill.fillAmount = 0f;

        m_fillTween = Tween.Custom(0f, 1f, fakeLoadingDuration, v => loadingFill.fillAmount = v, loadingEase);
        await m_fillTween;
    }

    public async UniTask FadeOutAsync()
    {
        m_fadeTween.Stop();
        m_fadeTween = Tween.Alpha(canvasGroup, endValue: 0f, duration: fadeDuration, ease: fadeEase);
        await m_fadeTween;

        ResetState();
    }

    private void ResetState()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        loadingFill.fillAmount = 0f;
    }
}