using UnityEngine;

[RequireComponent(typeof(Sc_FootVelocity), typeof(Sc_FootContactDetector))]
[DefaultExecutionOrder(100)]
public class Sc_FootRippleInput : MonoBehaviour
{
    [SerializeField] private Sc_RippleManager rippleManager;
    [SerializeField, Min(0f)] private float minImpactSpeed = 0.15f;
    [SerializeField, Min(0f)] private float maxImpactSpeed = 2f;
    [SerializeField, Range(0f, 1f)] private float minStrength = 0.2f;
    [SerializeField, Range(0f, 1f)] private float maxStrength = 1f;

    private Sc_FootVelocity velocity;
    private Sc_FootContactDetector detector;

    private void Awake()
    {
        velocity = GetComponent<Sc_FootVelocity>();
        detector = GetComponent<Sc_FootContactDetector>();
    }

    private void LateUpdate()
    {
        if (!velocity.isActiveAndEnabled || !detector.isActiveAndEnabled)
            return;

        Sc_FootVelocity.Sample sample = velocity.ReadSample(Time.deltaTime);
        if (!detector.DetectContact(sample, Time.time) || rippleManager == null || !rippleManager.CanStartRipple)
            return;

        Sc_Point point = rippleManager.FindClosestPointXZ(sample.Position.x, sample.Position.z);
        float t = Mathf.InverseLerp(minImpactSpeed, maxImpactSpeed, sample.DownwardSpeed);
        rippleManager.StartRipple(point, Mathf.Lerp(minStrength, maxStrength, t));
    }

    private void OnValidate()
    {
        maxImpactSpeed = Mathf.Max(maxImpactSpeed, minImpactSpeed + 0.001f);
        maxStrength = Mathf.Max(maxStrength, minStrength);
    }

    private void OnDisable()
    {
        velocity?.ResetSampling();
        detector?.ResetContact();
    }
}
