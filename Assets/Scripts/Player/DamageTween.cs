using DG.Tweening;
using DG.Tweening.Core;
using UnityEngine;
using UnityEngine.UI;

public class DamageTween : MonoBehaviour
{
    [Header("Visual Settings")]
    [SerializeField] private Color damageColor = Color.red;
    [SerializeField] private float tweenTime = 0.3f;
    [SerializeField] private int tweenLoops = 3;
    [Tooltip("Si está activo, también tiñe los Renderer de los hijos (útil para modelos con varias partes, como la torreta de un tanque). Si no, solo tiñe el Renderer del propio GameObject.")]
    [SerializeField] private bool includeChildRenderers = false;

    private SpriteRenderer spriteRenderer;
    private Graphic uiGraphic;
    private RendererTint renderers;

    private Color originalColor = Color.white;
    private Color tint = Color.clear;
    private float flash;

    private Tween damageTween;
    private bool isInitialized = false;
    private DOGetter<float> getFlash;
    private DOSetter<float> setFlash;
    private TweenCallback endFlash;

    private void Awake()
    {
        InitializeMaterial();
    }

    private void OnEnable()
    {
        if (!isInitialized) InitializeMaterial();
        CaptureOriginalColor();
    }

    private void OnDisable()
    {
        damageTween?.Kill();
        flash = 0f;
        tint = Color.clear;
        ApplyColors();
    }

    public void InitializeMaterial()
    {
        if (isInitialized) return;

        spriteRenderer = GetComponent<SpriteRenderer>();
        uiGraphic = GetComponent<Graphic>();

        if (spriteRenderer == null && uiGraphic == null)
        {
            renderers = new RendererTint(includeChildRenderers
                ? GetComponentsInChildren<Renderer>(true)
                : new[] { GetComponent<Renderer>() });
        }

        isInitialized = true;
        CaptureOriginalColor();
    }

    public bool Covers(Renderer target)
    {
        if (target == null) return false;
        return includeChildRenderers ? target.transform.IsChildOf(transform) : target.gameObject == gameObject;
    }

    public void SetTint(Color value)
    {
        if (!isInitialized) InitializeMaterial();
        tint = value;
        ApplyColors();
    }

    private void CaptureOriginalColor()
    {
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
        else if (uiGraphic != null) originalColor = uiGraphic.color;
    }

    public void TweenFx()
    {
        if (!isInitialized) InitializeMaterial();

        if (spriteRenderer == null && uiGraphic == null && (renderers == null || renderers.IsEmpty))
            return;

        if (damageTween != null && damageTween.IsActive() && damageTween.IsPlaying())
            return;

        damageTween?.Kill(true);

        if (getFlash == null)
        {
            getFlash = GetFlash;
            setFlash = SetFlash;
            endFlash = EndFlashIfAlive;
        }

        float adjustedTweenTime = tweenTime / Mathf.Max(1, tweenLoops);

        damageTween = DOTween.To(getFlash, setFlash, 1f, adjustedTweenTime)
            .SetLoops(tweenLoops, LoopType.Yoyo)
            .OnComplete(endFlash);
    }

    private float GetFlash()
    {
        return flash;
    }

    private void SetFlash(float value)
    {
        flash = value;
        ApplyColors();
    }

    private void EndFlashIfAlive()
    {
        if (this == null) return;

        flash = 0f;
        ApplyColors();
    }

    private void ApplyColors()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = RendererTint.Compose(originalColor, tint, damageColor, flash);
            return;
        }

        if (uiGraphic != null)
        {
            uiGraphic.color = RendererTint.Compose(originalColor, tint, damageColor, flash);
            return;
        }

        renderers?.Apply(tint, damageColor, flash);
    }
}
