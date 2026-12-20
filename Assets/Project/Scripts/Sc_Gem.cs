using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class Sc_Gem : MonoBehaviour
{
    [Header("Base Color")]
    [SerializeField] private Color baseColor = Color.white;

    [Header("Default Emission")]
    [SerializeField] private Color emissionColor = Color.cyan;

    [SerializeField, Min(0f)]
    private float emissionIntensity = 0.1f;

    private Renderer gemRenderer;
    private MaterialPropertyBlock propertyBlock;

    private Color currentColor;
    private Color currentEmissionColor;
    private float currentEmissionIntensity;

    private static readonly int BaseColorID =
        Shader.PropertyToID("_BaseColor");

    private static readonly int EmissionColorID =
        Shader.PropertyToID("_EmissionColor");

    [ContextMenu("Test Emission")]
    private void TestEmission()
    {
        SetEmission(Color.magenta, 3.0f);
    }

    [ContextMenu("Reset Emission")]
    private void TestReset()
    {
        ResetVisual();
    }

    private void Awake()
    {
        gemRenderer = GetComponent<Renderer>();
        propertyBlock = new MaterialPropertyBlock();

        ResetVisual();
    }

    // 宝石本体の色を変更
    public void SetColor(Color color)
    {
        currentColor = color;
        ApplyVisual();
    }

    // 発光色と発光強度を変更
    public void SetEmission(Color color, float intensity)
    {
        currentEmissionColor = color;
        currentEmissionIntensity = Mathf.Max(0f, intensity);

        ApplyVisual();
    }

    // 通常時の見た目に戻す
    public void ResetVisual()
    {
        currentColor = baseColor;
        currentEmissionColor = emissionColor;
        currentEmissionIntensity = emissionIntensity;

        ApplyVisual();
    }

    // Rendererに設定を反映
    private void ApplyVisual()
    {
        gemRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetColor(
            BaseColorID,
            currentColor
        );

        propertyBlock.SetColor(
            EmissionColorID,
            currentEmissionColor * currentEmissionIntensity
        );

        gemRenderer.SetPropertyBlock(propertyBlock);
    }
}