using UnityEngine;
using System.Collections.Generic;

public class Sc_Ripple : MonoBehaviour
{
    [Header("Speed")]
    [SerializeField, Min(0.01f)] private float waveSpeed = 1.0f;

    private Sc_Point[] points;

    private Transform pointsParent;

    private Sc_RippleManager rippleManager;

    // 波を発生させるPoint
    private Sc_Point sourcePoint;

    private float rippleTime;
    private bool isRippling;

    private float waveStrength;

    [Header("Wave")]
    [SerializeField] private float amplitude = 3.0f;
    [SerializeField] private float frequency = 0.5f;
    [SerializeField] private float decay = 0.5f;
    [SerializeField] private float stopThreshold = 0.01f;

    private Dictionary<Sc_Point, float> offsets
    = new Dictionary<Sc_Point, float>();

    private float endTime;

    private Dictionary<Sc_Point, float> arrivalTimes
        = new Dictionary<Sc_Point, float>();



    //=====Unity=====
    private void Update()
    {
        if (!isRippling)
            return;

        rippleTime += Time.deltaTime;

        //Debug.Log($"Ripple Time : {rippleTime:F2}s");

        foreach (var pair in arrivalTimes)
        {
            Sc_Point point = pair.Key;
            float arrivalTime = pair.Value;

            if (rippleTime >= arrivalTime)
            {
                float waveTime = rippleTime - arrivalTime;
               
                //振動
                float wave = Mathf.Sin(
                        waveTime * frequency * Mathf.PI * 2f
                    );

                //減衰
                float damping = Mathf.Exp(-decay * waveTime);

                //最終的なオフセット
                float offset = 
                    wave
                    * amplitude
                    * waveStrength
                    * damping;

                offsets[point] = offset;

                /*
                if (point == sourcePoint)
                {
                    Debug.Log($"{point.name} : {offset:F3}");
                }
                */
            }
        }

        if (rippleTime >= endTime)
        {
            rippleManager.RemoveRipple(this);
        }
    }

    //=====Public=====

    public float GetOffset(Sc_Point point)
    {
        if (offsets.TryGetValue(point, out float offset))
        {
            return offset;
        }

        return 0f;
    }

    // Grid生成後に呼び出す
    public void Initialize(
        Transform parent,
        Sc_RippleManager manager
        )
    {
        pointsParent = parent;

        points = pointsParent.GetComponentsInChildren<Sc_Point>();

        rippleManager = manager;

        Debug.Log($"Ripple : {points.Length} Points detected.");
    }


    // 波を開始
    public void StartRipple(Sc_Point point, float strength)
    {
        sourcePoint = point;

        waveStrength = strength;

        offsets.Clear();

        rippleTime = 0f;
        isRippling = true;

        Debug.Log(
            $"Ripple Start : {sourcePoint.name}\n" +
            $"Strength : {strength}"
            );

        CalculateDistances();
    }


    //=====Private=====

    private void CalculateDistances()
    {
        arrivalTimes.Clear();

        float maxArrivalTime = 0f;

        foreach (Sc_Point point in points)
        {
            float distance = Vector3.Distance(
                sourcePoint.transform.position,
                point.transform.position
            );

            float arrivalTime = distance / waveSpeed;

            arrivalTimes.Add(point, arrivalTime);

            if (arrivalTime > maxArrivalTime)
            {
                maxArrivalTime = arrivalTime;
            }

            //Debug.Log(
            //    $"{point.name} : {distance:F2}m"
            //);
        }

        // 波が十分小さくなるまでの時間
        float initialAmplitude = amplitude * waveStrength;

        float decayTime = 0f;

        if (initialAmplitude > stopThreshold)
        {
            decayTime =
                -Mathf.Log(stopThreshold / initialAmplitude)
                / decay;
        }

        endTime = maxArrivalTime + decayTime;
    }

}