using UnityEngine;

public class HitFlash : MonoBehaviour
{
    public Color flashColor = Color.white;
    public float flashDuration = 0.15f;

    private Renderer[] renderers;
    private MaterialPropertyBlock propertyBlock;
    private float flashTimer;
    private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (flashTimer <= 0) return;

        flashTimer = flashTimer - Time.deltaTime;
        if (flashTimer <= 0)
        {
            ClearFlash();
        }
    }

    public void Flash()
    {
        flashTimer = flashDuration;

        foreach (Renderer renderer in renderers)
        {
            propertyBlock.SetColor(BaseColorID, flashColor);
            renderer.SetPropertyBlock(propertyBlock);
        }
    }

    private void ClearFlash()
    {
        foreach (Renderer renderer in renderers)
        {
            renderer.SetPropertyBlock(null);
        }
    }
}
