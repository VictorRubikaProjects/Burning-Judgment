using UnityEngine;

public class WorldSpaceBillboard : MonoBehaviour
{
    [SerializeField] private bool m_lockYAxis;

    private Transform m_cameraTransform;

    private void Start() => CacheCamera();

    private void LateUpdate()
    {
        if (m_cameraTransform == null)
        {
            CacheCamera();
            if (m_cameraTransform == null) return;
        }

        Vector3 forward = m_cameraTransform.forward;

        if (m_lockYAxis)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) return;
        }

        transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    private void CacheCamera()
    {
        Camera main = Camera.main;
        m_cameraTransform = main != null ? main.transform : null;
    }
}