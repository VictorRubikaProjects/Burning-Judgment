using Cysharp.Threading.Tasks;
using UnityEngine;

public class SniperAimVisual : MonoBehaviour
{
    [SerializeField] private Transform shootPoint;
    [SerializeField] private ParticleSystem mainPs;
    [SerializeField] private ParticleSystem[] subsPs;

    private float m_range;
    private LayerMask m_blockMask;
    private float m_currentLength;
    private int m_hideToken;

    private const float Delay = 0.3f;

    private void Awake() => Hide(hard: true);

    public void Configure(float range, LayerMask blockMask)
    {
        m_range = range;
        m_blockMask = blockMask;
        m_currentLength = range;
    }

    public void Show(float duration)
    {
        m_hideToken++;
        
        transform.SetParent(shootPoint);
        transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        
        ConfigureParticleSystem(duration - Delay, m_currentLength);
    }

    public void Hide(bool hard = true) => HideAsync(hard, ++m_hideToken).Forget();

    private async UniTask HideAsync(bool hard, int token)
    {
        if (mainPs == null) return;

        transform.SetParent(null);
        
        if (hard)
        {
            mainPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return;
        }

        mainPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        await UniTask.WaitUntil(() => token != m_hideToken || mainPs == null || !mainPs.IsAlive(true));
    }

    public void UpdateAim(Vector3 origin, Vector3 forward)
    {
        Vector3 dir = forward.normalized;
        float length = m_range;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, m_range, m_blockMask, QueryTriggerInteraction.Ignore))
        {
            length = hit.distance;
        }

        m_currentLength = length;
        transform.position = origin;

        ConfigureChildrenParticle(m_currentLength);
    }

    private void ConfigureChildrenParticle(float size, float duration)
    {
        if (subsPs == null) return;

        foreach (var ps in subsPs)
        {
            if (ps == null) continue;

            ParticleSystem.MainModule main = ps.main;
            main.startSize3D = true;
            main.startSizeY = size;
            main.startLifetime = duration;
        }
    }

    private void ConfigureChildrenParticle(float size)
    {
        if (subsPs == null) return;

        foreach (var ps in subsPs)
        {
            if (ps == null) continue;

            ParticleSystem.MainModule main = ps.main;
            main.startSize3D = true;
            main.startSizeY = size;
        }
    }

    private void ConfigureParticleSystem(float duration, float size)
    {
        if (mainPs == null) return;

        mainPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ConfigureChildrenParticle(size, duration);

        mainPs.Play(true);
    }
}