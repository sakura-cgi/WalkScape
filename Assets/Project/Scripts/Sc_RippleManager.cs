using System.Collections.Generic;
using UnityEngine;

public class Sc_RippleManager : MonoBehaviour
{

    [Header("Reference")]
    [SerializeField] private Transform pointsParent;

    [Header("Ripple")]
    [SerializeField] private Sc_Ripple ripplePrefab;

    private List<Sc_Ripple> ripples = new List<Sc_Ripple>();

    private Sc_Point[] points;

    private int nextRippleId = 0;

    private void Start()
    {
        points = pointsParent.GetComponentsInChildren<Sc_Point>();
    }

    private void Update()
    {
        foreach (Sc_Point point in points)
        {
            // 前フレームの合成結果をリセット
            point.ResetOffset();

            // 全RippleのOffsetを合成
            foreach (Sc_Ripple ripple in ripples)
            {
                float offset = ripple.GetOffset(point);
                point.AddOffset(offset);
            }

            // 合成した結果をPointへ反映
            point.ApplyOffset();
        }
    }


    public void StartRipple(Sc_Point point, float strength)
    {
        //Debug.Log(
        //    $"Create Ripple : {point.name}\n" +
        //    $"Strength : {strength}"
        //);

        Sc_Ripple ripple = Instantiate(
            ripplePrefab,
            transform
            );

        // Rippleに番号を付ける
        ripple.name = $"Ripple_{nextRippleId}";
        nextRippleId++;

        ripples.Add(ripple);

        ripple.Initialize(pointsParent, this);
        ripple.StartRipple(point, strength);
    }

    public void RemoveRipple(Sc_Ripple ripple)
    {
        ripples.Remove(ripple);
        Destroy(ripple.gameObject);
    }

}
