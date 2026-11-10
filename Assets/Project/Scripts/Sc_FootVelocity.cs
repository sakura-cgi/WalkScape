using UnityEngine;

public class Sc_FootVelocity : MonoBehaviour
{
    [SerializeField] private Transform foot;
    [SerializeField] private Transform sole;
    [SerializeField] private Vector3 localSoleOffset = new Vector3(0f, -0.5f, 0f);
    [Tooltip("Weight of the previous velocity sample. Zero disables smoothing.")]
    [SerializeField, Range(0f, 0.99f)] private float smoothing = 0.25f;
    [Tooltip("Treat samples faster than this as tracking jumps, in metres per second. Zero disables the limit.")]
    [SerializeField, Min(0f)] private float maxSampleSpeed = 15f;

    public readonly struct Sample
    {
        public readonly Vector3 Position;
        public readonly float DownwardSpeed;
        public readonly bool IsDescending;
        public readonly bool IsContinuous;

        public Sample(Vector3 position, float downwardSpeed, bool isDescending, bool isContinuous)
        {
            Position = position;
            DownwardSpeed = downwardSpeed;
            IsDescending = isDescending;
            IsContinuous = isContinuous;
        }
    }

    private Transform previousAnchor;
    private Vector3 previousPosition;
    private float filteredSpeed;
    private bool hasVelocity;

    public Sample ReadSample(float deltaTime)
    {
        Transform anchor = sole != null ? sole : foot != null ? foot : transform;
        Vector3 position = sole != null ? sole.position : anchor.TransformPoint(localSoleOffset);
        Vector3 displacement = position - previousPosition;
        bool continuous = anchor == previousAnchor && deltaTime > 0f;
        previousAnchor = anchor;
        previousPosition = position;

        float maxStep = maxSampleSpeed * deltaTime;
        if (!continuous || (maxSampleSpeed > 0f && displacement.sqrMagnitude > maxStep * maxStep))
        {
            hasVelocity = false;
            return new Sample(position, 0f, false, false);
        }

        float rawSpeed = -displacement.y / deltaTime;
        float descendingSpeed = Mathf.Max(0f, rawSpeed);
        filteredSpeed = descendingSpeed > 0f && hasVelocity
            ? Mathf.Lerp(descendingSpeed, filteredSpeed, smoothing)
            : descendingSpeed;
        hasVelocity = true;
        return new Sample(position, filteredSpeed, rawSpeed > 0f, true);
    }

    internal void ResetSampling()
    {
        previousAnchor = null;
        hasVelocity = false;
    }

    private void OnDisable() => ResetSampling();
}
