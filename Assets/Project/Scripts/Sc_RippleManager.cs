using System.Collections.Generic;
using UnityEngine;

public class Sc_RippleManager : MonoBehaviour
{

    [Header("Reference")]
    [SerializeField] private Transform pointsParent;

    [Header("Ripple")]
    [SerializeField] private Sc_Ripple ripplePrefab;

    private List<Sc_Ripple> ripples = new List<Sc_Ripple>();

    private int nextRippleId = 0;


    public void StartRipple(Sc_Point point, float strength)
    {
        Debug.Log(
            $"Create Ripple : {point.name}\n" +
            $"Strength : {strength}"
        );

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
