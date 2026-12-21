using System;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TransitionService : IGameService
{
    #region Variables
    private GameObject m_transitionCircle;
    private GameObject m_floorLabelGo;

    private TMP_Text m_floorLabelText; 

    private Material m_transitionMaterialInstance;

    private const float m_transitionCircleFadeInValue = 1;
    private const float m_transitionCircleFadeOutValue = 0;

    private int m_transitionShaderParam = Shader.PropertyToID("_PowerSlider");

    private const float m_circleDuration = 0.5f;
    private const float m_floorHoldDuration = 1.5f;
    private const float m_floorFadeDuration = 0.3f;

    private readonly AudioService m_audioService;

    private TransitionSystem m_transitionSystem;

    #endregion

    #region IGameService Core

    public TransitionService(AudioService audioService)
    {
        m_audioService = audioService;
    }
    
    public bool IsInitialized { get; set; }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(m_transitionMaterialInstance);
    }

    public UniTask InitializeService()
    {
        m_transitionCircle = GameObject.Find("PF_Transition_Circle");
        m_floorLabelGo = GameObject.Find("PF_FloorLabel");


        if (m_transitionCircle == null)
        {
            Debug.LogError("[TransitionService] Circle Transition object not found.");
        }

        if (m_floorLabelGo == null)
        {
            Debug.LogError("[TransitionService] FloorLabel object not found.");
        }

        Image transitionCircle = m_transitionCircle.GetComponent<Image>();
        
        Material transitionMaterial = transitionCircle.material;
        
        m_transitionMaterialInstance = new Material(transitionMaterial);
        
        transitionCircle.material = m_transitionMaterialInstance;
        
        m_transitionMaterialInstance.SetFloat(m_transitionShaderParam, m_transitionCircleFadeOutValue);

        m_transitionSystem = m_floorLabelGo.GetComponent<TransitionSystem>();

        return UniTask.CompletedTask;
    }

    public void ShutDownService() { }

    public void Tick() { }

    #endregion

    #region Circle Transition

    public async UniTask CircleTransitionFadeIn() => await CircleTransition(m_transitionCircleFadeInValue);
    public async UniTask CircleTransitionFadeOut() => await CircleTransition(m_transitionCircleFadeOutValue);

    private async UniTask CircleTransition(float target)
    {
        await Tween.MaterialProperty(
            m_transitionMaterialInstance,
            m_transitionShaderParam,
            target,
            m_circleDuration,
            Ease.InOutQuad);

        await UniTask.Delay(TimeSpan.FromSeconds(0.1f));
    }

    #endregion

    #region Floor Announcement

    public async UniTask ShowFloorAsync(int floor)
    {
        await m_transitionSystem.FadeInAsync();
        await m_transitionSystem.FakeLoadingAsync();
        await m_transitionSystem.FadeOutAsync();
    }

    #endregion
}