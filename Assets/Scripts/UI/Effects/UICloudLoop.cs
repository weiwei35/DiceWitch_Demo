using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>在入场 Image 内水平循环云图，保留父层的入场位移和淡入。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class UICloudLoop : MonoBehaviour
{
    public Shader loopShader;
    [Min(0f)] public float pixelsPerSecond = 12f;
    [Range(0.01f, 0.2f)] public float overlap = 0.08f;

    private static readonly int OffsetId = Shader.PropertyToID("_CloudOffset");
    private static readonly int OverlapId = Shader.PropertyToID("_Overlap");
    private static readonly int SourceUId = Shader.PropertyToID("_SourceU");

    private Image _image;
    private Material _originalMaterial;
    private Material _loopMaterial;
    private float _phase;

    private void OnEnable()
    {
        _image = GetComponent<Image>();
        if (loopShader == null || _image.sprite == null) return;

        _phase = 0f;
        _originalMaterial = _image.material;
        _loopMaterial = new Material(loopShader) { hideFlags = HideFlags.HideAndDontSave };
        Vector4 uv = DataUtility.GetOuterUV(_image.sprite);
        _loopMaterial.SetVector(SourceUId, new Vector4(uv.x, uv.z - uv.x, 0f, 0f));
        _loopMaterial.SetFloat(OverlapId, overlap);
        _image.material = _loopMaterial;
    }

    private void Update()
    {
        if (_loopMaterial == null) return;
        float width = Mathf.Max(1f, _image.rectTransform.rect.width);
        _phase = Mathf.Repeat(_phase + pixelsPerSecond * Time.unscaledDeltaTime / width, 1f);
        _loopMaterial.SetFloat(OffsetId, _phase);
    }

    private void OnDisable()
    {
        if (_loopMaterial == null) return;
        _image.material = _originalMaterial;
        Destroy(_loopMaterial);
        _loopMaterial = null;
    }
}
