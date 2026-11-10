using UnityEngine;

public class Sc_FootContactDetector : MonoBehaviour
{
    private enum ContactState { Airborne, Grounded }

    [Tooltip("Optional reference at the undisturbed water height.")]
    [SerializeField] private Transform waterSurface;
    [SerializeField] private float waterSurfaceY;
    [SerializeField] private float contactThreshold = 0.015f;
    [SerializeField] private float releaseThreshold = 0.06f;
    [SerializeField, Min(0f)] private float minimumDownwardSpeed = 0.15f;
    [SerializeField, Min(0f)] private float minimumAirborneDuration = 0f;
    [SerializeField, Min(0f)] private float cooldown = 0f;

    private const float MinimumThresholdGap = 0.001f;
    private ContactState state;
    private bool initialized;
    private float airborneSince;
    private float lastContactTime = float.NegativeInfinity;

    public bool DetectContact(Sc_FootVelocity.Sample sample, float time)
    {
        float waterY = waterSurface != null ? waterSurface.position.y : waterSurfaceY;
        float height = sample.Position.y - waterY;
        float releaseHeight = Mathf.Max(releaseThreshold, contactThreshold + MinimumThresholdGap);

        if (!initialized || !sample.IsContinuous)
        {
            state = height >= releaseHeight ? ContactState.Airborne : ContactState.Grounded;
            airborneSince = time;
            initialized = true;
            return false;
        }

        if (state == ContactState.Grounded)
        {
            if (height >= releaseHeight)
            {
                state = ContactState.Airborne;
                airborneSince = time;
            }

            return false;
        }

        if (height > contactThreshold)
            return false;

        // An unqualified landing still requires a release before another contact.
        state = ContactState.Grounded;
        if (!sample.IsDescending || sample.DownwardSpeed < minimumDownwardSpeed
            || time - airborneSince < minimumAirborneDuration || time - lastContactTime < cooldown)
            return false;

        lastContactTime = time;
        return true;
    }

    private void OnValidate()
    {
        releaseThreshold = Mathf.Max(releaseThreshold, contactThreshold + MinimumThresholdGap);
    }

    internal void ResetContact()
    {
        initialized = false;
        lastContactTime = float.NegativeInfinity;
    }

    private void OnDisable() => ResetContact();
}
