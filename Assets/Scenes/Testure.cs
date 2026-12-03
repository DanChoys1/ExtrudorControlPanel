using UnityEngine;

public class Testure : MonoBehaviour
{
    public Texture texture1;
    public Texture texture2;
    public Texture texture3;
    public float transitionValue;

    [Header("Цвет по правилам")]
    public Color extrudatColor = Color.gray;

    private Material material;
    private bool useExtrudatColor;

    void Start()
    {
        material = GetComponent<Renderer>().material;
        ApplyColor();
    }

    void Update()
    {
        float normalizedValue = Mathf.Clamp01(transitionValue / 100f);

        if (normalizedValue <= 0.5f)
        {
            // Transition between texture1 and texture2
            float blendValue = normalizedValue * 2f;
            material.SetTexture("_MainTex", texture1);
            material.SetTexture("_BlendTex", texture2);
            material.SetFloat("_Blend", blendValue);
        }
        else
        {
            // Transition between texture2 and texture3
            float blendValue = (normalizedValue - 0.5f) * 2f;
            material.SetTexture("_MainTex", texture2);
            material.SetTexture("_BlendTex", texture3);
            material.SetFloat("_Blend", blendValue);
        }

        ApplyColor();
    }

    public void SetExtrudatColor(Color color, bool enabled)
    {
        extrudatColor = color;
        useExtrudatColor = enabled;
        ApplyColor();
    }

    private void ApplyColor()
    {
        if (material == null) return;

        material.SetColor("_Color", extrudatColor);
        material.SetFloat("_ColorBlend", useExtrudatColor ? 1f : 0f);
    }
}
