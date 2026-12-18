using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Efek "juicy" untuk tombol: membesar saat di-hover / dipilih keyboard, mengecil saat ditekan,
// sedikit bergoyang saat diam (opsional), dan memutar suara hover/klik lewat MenuAudio.
public class MenuButtonFx : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler, ISubmitHandler, IPointerClickHandler
{
    public float HoverScale = 1.08f;
    public float PressScale = 0.94f;
    public float Speed = 18f;
    [Tooltip("Gerak naik-turun halus saat diam (untuk tombol utama seperti PLAY).")]
    public bool IdleBob = false;
    public float BobAmount = 0.025f;
    public enum ClickSound { Click, Confirm, Back, None }
    public ClickSound Sound = ClickSound.Click;

    private Vector3 baseScale;
    private bool hovered, pressed, selected;
    private Selectable selectable;

    void Awake()
    {
        baseScale = transform.localScale;
        selectable = GetComponent<Selectable>();
    }

    void OnDisable()
    {
        hovered = pressed = selected = false;
        transform.localScale = baseScale;
    }

    void Update()
    {
        bool interactable = selectable == null || selectable.IsInteractable();
        float target = 1f;
        if (interactable && (hovered || selected)) target = HoverScale;
        if (interactable && pressed) target = PressScale;
        if (IdleBob && !hovered && !selected) target += Mathf.Sin(Time.unscaledTime * 3f) * BobAmount;

        float current = transform.localScale.x / Mathf.Max(0.0001f, baseScale.x);
        float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime));
        transform.localScale = baseScale * next;
    }

    private bool Interactable => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData e)
    {
        hovered = true;
        if (Interactable)
        {
            MenuAudio.PlayHover();
            // Samakan pilihan keyboard dengan mouse supaya tidak ada dua tombol yang "menyala".
            if (selectable != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { if (Interactable) pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }

    public void OnSelect(BaseEventData e)
    {
        // Bunyi hanya saat pindah tombol dengan keyboard / gamepad (AxisEventData).
        // Pilihan otomatis dari script (misalnya saat layar baru terbuka) dan dari mouse tetap diam,
        // karena mouse sudah berbunyi di OnPointerEnter.
        if (!selected && !hovered && e is AxisEventData && Interactable) MenuAudio.PlayHover();
        selected = true;
    }

    public void OnDeselect(BaseEventData e) { selected = false; }

    public void OnPointerClick(PointerEventData e) { if (Interactable) PlaySound(); }

    public void OnSubmit(BaseEventData e)
    {
        if (!Interactable) return;
        PlaySound();
        transform.localScale = baseScale * PressScale;
    }

    private void PlaySound()
    {
        switch (Sound)
        {
            case ClickSound.Click: MenuAudio.PlayClick(); break;
            case ClickSound.Confirm: MenuAudio.PlayConfirm(); break;
            case ClickSound.Back: MenuAudio.PlayBack(); break;
        }
    }
}
