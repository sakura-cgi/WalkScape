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
    [SerializeField] private float amplitude = 2.0f;
    [SerializeField] private float frequency = 0.5f;
    [SerializeField] private float decay = 0.3f;
    [SerializeField] private float stopThreshold = 0.005f;

    [Header("Distance Attenuation")]
    [SerializeField, Min(0f)]
    private float distanceDecay = 0.3f;

    private Dictionary<Sc_Point, float> offsets
    = new Dictionary<Sc_Point, float>();

    private float endTime;

    private Dictionary<Sc_Point, float> arrivalTimes
        = new Dictionary<Sc_Point, float>();

    public float WaveSpeed => waveSpeed;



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

                // 時間減衰：到達後の振動を徐々に収束させる
                float timeDamping = Mathf.Exp(-decay * waveTime);

                // 距離減衰：波紋の発生地点から遠いほど弱くする
                float distance = Vector3.Distance(
                    sourcePoint.transform.position,
                    point.transform.position
                );

                float distanceDamping = Mathf.Exp(-distanceDecay * distance);

                // 最終的なオフセット
                float offset =
                    wave
                    * amplitude
                    * waveStrength
                    * timeDamping
                    * distanceDamping;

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

        
        //Debug.Log($"Ripple : {points.Length} Points detected.");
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

        float maxEndTime = 0f;

        foreach (Sc_Point point in points)
        {
            float distance = Vector3.Distance(
                sourcePoint.transform.position,
                point.transform.position
            );

            // 波がPointへ到達するまでの時間
            float arrivalTime = distance / waveSpeed;
            arrivalTimes.Add(point, arrivalTime);

            // 距離減衰後の到達時点の振幅
            float initialAmplitude =
                amplitude
                * waveStrength
                * Mathf.Exp(-distanceDecay * distance);

            // 閾値以下なら、到達時点で終了扱い
            float decayTime = 0f;

            if (initialAmplitude > stopThreshold && decay > 0f)
            {
                decayTime =
                    Mathf.Log(initialAmplitude / stopThreshold)
                    / decay;
            }

            // このPointの振幅が閾値以下になる時刻
            float pointEndTime = arrivalTime + decayTime;

            if (pointEndTime > maxEndTime)
            {
                maxEndTime = pointEndTime;
            }
        }

        endTime = maxEndTime;

        //Debug.Log($"Ripple End Time: {endTime:F2}s");
    }
}