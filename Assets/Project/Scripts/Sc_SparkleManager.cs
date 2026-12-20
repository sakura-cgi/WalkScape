using UnityEngine;
using System.Collections.Generic;

public class Sc_SparkleManager : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private Transform gemsParent;

    [Header("Sparkle Settings")]
    [SerializeField, Min(0f)]
    private float maxRadius = 5f;

    [SerializeField, Min(0.01f)]
    private float duration = 2f;

    [SerializeField, Min(0f)]
    private float fadeDuration = 0.5f;

    [SerializeField, Min(0f)]
    private float intensity = 3f;

    [Header("Sparkle Colors")]
    [SerializeField]
    private Color weakColor =
        new Color(0.25f, 0.8f, 1f);

    [SerializeField]
    private Color mediumColor =
        new Color(0.7f, 0.25f, 1f);

    [SerializeField]
    private Color strongColor =
        new Color(1f, 0.82f, 0.25f);


    private List<Sc_Sparkle> sparkles
        = new List<Sc_Sparkle>();

    private Sc_Gem[] gems;
    private bool[] wasGlowing;


    //===== Unity =====

    private void LateUpdate()
    {
        if (gems == null)
            InitializeGems();

        float currentTime = Time.time;

        // 終了したSparkleを削除
        for (int i = sparkles.Count - 1; i >= 0; i--)
        {
            if (sparkles[i].IsFinished(currentTime))
            {
                sparkles.RemoveAt(i);
            }
        }

        // 各宝石の発光状態を更新
        for (int i = 0; i < gems.Length; i++)
        {
            Sc_Gem gem = gems[i];

            if (gem == null)
                continue;

            float bestIntensity = 0f;
            Color bestColor = Color.white;

            foreach (Sc_Sparkle sparkle in sparkles)
            {
                float value = sparkle.GetIntensity(
                    gem.transform.position,
                    currentTime
                );

                // 最も強い発光を採用
                if (value > bestIntensity)
                {
                    bestIntensity = value;
                    bestColor = sparkle.SparkleColor;
                }
            }

            if (bestIntensity > 0f)
            {
                gem.SetEmission(
                    bestColor,
                    bestIntensity
                );

                wasGlowing[i] = true;
            }
            else if (wasGlowing[i])
            {
                gem.ResetVisual();

                wasGlowing[i] = false;
            }
        }
    }


    //===== Public =====

    public void InitializeGems()
    {
        if (gemsParent == null)
        {
            gems = System.Array.Empty<Sc_Gem>();
        }
        else
        {
            gems = gemsParent
                .GetComponentsInChildren<Sc_Gem>();
        }

        wasGlowing = new bool[gems.Length];

        Debug.Log($"Sparkle : {gems.Length} Gems detected.");
    }


    public void StartSparkle(
        Vector3 center,
        float strength,
        float waveSpeed
        )
    {
        strength = Mathf.Clamp01(strength);

        if (strength <= 0f)
            return;

        float radius = maxRadius * strength;

        Color color = GetSparkleColor(strength);

        Sc_Sparkle sparkle = new Sc_Sparkle(
            center,
            strength,
            radius,
            waveSpeed,
            Time.time,
            duration,
            fadeDuration,
            color,
            intensity
        );

        sparkles.Add(sparkle);
    }


    public void ClearSparkles()
    {
        sparkles.Clear();

        if (gems == null)
            return;

        for (int i = 0; i < gems.Length; i++)
        {
            if (gems[i] != null && wasGlowing[i])
            {
                gems[i].ResetVisual();
            }

            wasGlowing[i] = false;
        }
    }


    //===== Private =====

    private Color GetSparkleColor(float strength)
    {
        if (strength < 0.33f)
            return weakColor;

        if (strength < 0.66f)
            return mediumColor;

        return strongColor;
    }
}