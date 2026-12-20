using UnityEngine;

public class Sc_Sparkle
{
    //===== Parameters =====

    private readonly Vector3 center;

    private readonly float strength;
    private readonly float radius;
    private readonly float waveSpeed;

    private readonly float startTime;
    private readonly float duration;
    private readonly float fadeDuration;

    private readonly Color color;
    private readonly float intensity;


    //===== Properties =====

    public float Strength => strength;
    public Color SparkleColor => color;


    //===== Constructor =====

    public Sc_Sparkle(
        Vector3 center,
        float strength,
        float radius,
        float waveSpeed,
        float startTime,
        float duration,
        float fadeDuration,
        Color color,
        float intensity
        )
    {
        this.center = center;

        this.strength = Mathf.Clamp01(strength);
        this.radius = Mathf.Max(0f, radius);
        this.waveSpeed = Mathf.Max(0.01f, waveSpeed);

        this.startTime = startTime;
        this.duration = Mathf.Max(0.01f, duration);

        this.fadeDuration = Mathf.Clamp(
            fadeDuration, 0f, this.duration
        );

        this.color = color;
        this.intensity = Mathf.Max(0f, intensity);
    }


    //===== Public =====

    // 指定座標における発光強度を取得
    public float GetIntensity(
        Vector3 position,
        float currentTime
        )
    {
        float distance = CalculateDistanceXZ(position);

        // 最大発光範囲の外側
        if (distance > radius)
            return 0f;

        // 波紋の到達時刻
        float arrivalTime =
            startTime + distance / waveSpeed;

        // 到達後の経過時間
        float localTime =
            currentTime - arrivalTime;

        // 未到達、または発光終了
        if (localTime < 0f || localTime >= duration)
            return 0f;

        // フェードアウト
        if (fadeDuration > 0f &&
            localTime >= duration - fadeDuration)
        {
            float remainingTime =
                duration - localTime;

            return intensity
                * Mathf.Clamp01(
                    remainingTime / fadeDuration
                );
        }

        // 通常発光
        return intensity;
    }


    // Sparkle全体の終了判定
    public bool IsFinished(float currentTime)
    {
        float endTime =
            startTime
            + radius / waveSpeed
            + duration;

        return currentTime >= endTime;
    }


    //===== Private =====

    private float CalculateDistanceXZ(Vector3 position)
    {
        float dx = position.x - center.x;
        float dz = position.z - center.z;

        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}