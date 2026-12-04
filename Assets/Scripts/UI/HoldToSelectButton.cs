using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class HoldToSelectButton : MonoBehaviour, IUpdateable, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("References")]
    [SerializeField] private Image fillOverlayImage;
    [Tooltip("Margen del relleno respecto al borde de la tarjeta, para que no tape el contorno.")]
    [SerializeField] private Vector2 fillInset = Vector2.zero;

    [Header("Hold Settings")]
    [SerializeField] private float holdDuration = 0.5f;

    [Header("Colores del relleno")]
    [Tooltip("Color del relleno al mantener pulsada una mejora normal. Se usa aunque la tarjeta se configure antes de activarse.")]
    [SerializeField] private Color normalFillColor = new Color(0.098f, 0.659f, 0.902f, 0.78f);
    [Tooltip("Color del relleno para mejoras especiales/premium: más brillante para no perderse contra el fondo arcoiris.")]
    [SerializeField] private Color premiumFillColor = new Color(1f, 0.95f, 0.6f, 0.9f);
    [Tooltip("Velocidad del brillo pulsante del relleno en mejoras especiales.")]
    [SerializeField] private float premiumShimmerSpeed = 6f;

    private bool isHolding = false;
    private float holdTimer = 0f;
    private Button button;
    private bool isPremiumStyle;
    private SFXHoldCue holdSound;
    private SFXCue completeSound;
    private SFXHandle holdVoice;
    private int holdRepeatsPlayed;

    public System.Action OnHoldComplete;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (fillOverlayImage != null)
        {
            fillOverlayImage.raycastTarget = false;
            fillOverlayImage.color = isPremiumStyle ? premiumFillColor : normalFillColor;
            SetFill(0f);

            fillOverlayImage.gameObject.SetActive(false);
        }
    }

    private void SetFill(float progress)
    {
        RectTransform rt = fillOverlayImage.rectTransform;
        RectTransform parent = rt.parent as RectTransform;
        float width = parent != null ? Mathf.Max(0f, parent.rect.width - fillInset.x * 2f) : 0f;

        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.offsetMin = new Vector2(fillInset.x, fillInset.y);
        rt.offsetMax = new Vector2(fillInset.x + width * progress, -fillInset.y);
    }

    public void SetPremiumStyle(bool premium)
    {
        isPremiumStyle = premium;

        if (fillOverlayImage != null)
        {
            fillOverlayImage.color = premium ? premiumFillColor : normalFillColor;
        }
    }

    public void SetSounds(SFXHoldCue hold, SFXCue complete)
    {
        holdSound = hold;
        completeSound = complete;
    }

    private SFXHoldCue HoldSound => holdSound ?? SFXDatabase.Instance.holdUpgradeSFX;
    private SFXCue CompleteSound => completeSound ?? SFXDatabase.Instance.completeUpgradeSFX;

    public bool IsActive => isActiveAndEnabled;
    private void OnEnable() => UpdateManager.Instance?.Register(this);
    private void OnDisable() { UpdateManager.Instance?.Unregister(this); ResetHold(); }
    public void OnUpdate(float deltaTime)
    {
        if (isHolding && button != null && button.interactable)
        {
            holdTimer += Time.unscaledDeltaTime;

            if (fillOverlayImage != null)
            {
                float fillProgress = Mathf.Clamp01(holdTimer / holdDuration);
                SetFill(fillProgress);

                if (isPremiumStyle)
                {
                    float shimmerT = (Mathf.Sin(holdTimer * premiumShimmerSpeed) + 1f) * 0.5f;
                    Color shimmerColor = Color.Lerp(premiumFillColor, Color.white, shimmerT * 0.5f);
                    shimmerColor.a = premiumFillColor.a;
                    fillOverlayImage.color = shimmerColor;
                }
            }

            int repeatsDue = HoldSound.RepeatsDue(holdTimer / holdDuration);
            if (repeatsDue > holdRepeatsPlayed)
            {
                holdRepeatsPlayed = repeatsDue;
                PlayHoldSound();
            }

            if (holdTimer >= holdDuration)
            {
                CompleteHold();
            }
        }
    }

    private void PlayHoldSound()
    {
        SFXHoldCue sound = HoldSound;
        holdVoice = SFXPlayer.Play(sound, sound.PitchAt(holdRepeatsPlayed));
    }

    private void StopHoldSound()
    {
        SFXPlayer.Stop(holdVoice, SFXDatabase.Instance.holdSFXFadeOut);
        holdVoice = default;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button == null || !button.interactable)
            return;

        isHolding = true;
        holdTimer = 0f;

        if (fillOverlayImage != null)
        {
            fillOverlayImage.gameObject.SetActive(true);
            fillOverlayImage.transform.SetAsLastSibling();
            SetFill(0f);
            fillOverlayImage.color = isPremiumStyle ? premiumFillColor : normalFillColor;
        }

        holdRepeatsPlayed = 0;
        StopHoldSound();
        PlayHoldSound();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ResetHold();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ResetHold();
    }

    private void CompleteHold()
    {
        isHolding = false;

        holdVoice = default;
        SFXPlayer.Play(CompleteSound);

        OnHoldComplete?.Invoke();

        if (fillOverlayImage != null)
        {
            fillOverlayImage.gameObject.SetActive(false);
            SetFill(0f);
        }
    }

    private void ResetHold()
    {
        if (!isHolding)
            return;

        isHolding = false;
        holdTimer = 0f;
        StopHoldSound();

        if (fillOverlayImage != null)
        {
            fillOverlayImage.gameObject.SetActive(false);
            SetFill(0f);
        }
    }

    public void SetInteractable(bool interactable)
    {
        if (!interactable)
        {
            ResetHold();
        }
    }
}
