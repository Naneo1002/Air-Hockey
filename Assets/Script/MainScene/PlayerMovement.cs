using UnityEngine;

// Striker pemain selalu mengikuti posisi mouse (tanpa perlu klik), tanpa batas kecepatan,
// dan hanya dibatasi pada setengah arena pemain (Balancing Sheet tab "Player Striker").
//
// Catatan latensi:
// - Posisi mouse dibaca langsung di FixedUpdate. Input sudah diproses di awal frame sebelum
//   FixedUpdate berjalan, jadi striker memakai posisi mouse frame ini (sebelumnya dibaca di
//   Update, yang berjalan SETELAH FixedUpdate, sehingga striker selalu tertinggal satu frame).
// - Rigidbody striker sengaja TANPA interpolasi: interpolasi menggambar striker satu langkah
//   fisika di belakang posisi aslinya, dan itulah yang terasa seperti "mengikuti" cursor.
// - Cursor OS disembunyikan selama bermain supaya striker itu sendiri yang menjadi cursor.
public class PlayerMovement : MonoBehaviour
{
    Rigidbody2D rb;
    Camera mainCamera;
    Vector2 startingPosition;
    public Transform BoundaryHolder;
    Boundary playerBoundary;

    [Tooltip("Sembunyikan cursor OS dan kunci di dalam jendela selama pertandingan berjalan.")]
    public bool HideCursorWhilePlaying = true;
    bool cursorHidden;
    CharacterSkill skill; // terkena stun Volt -> striker diam

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.None;
        skill = GetComponent<CharacterSkill>();
        mainCamera = Camera.main;
        startingPosition = rb.position;

        playerBoundary = new Boundary(
            BoundaryHolder.GetChild(0).position.y,
            BoundaryHolder.GetChild(1).position.y,
            BoundaryHolder.GetChild(2).position.x,
            BoundaryHolder.GetChild(3).position.x);
    }

    void Update()
    {
        // Saat layar hasil muncul, UiManager memasang Time.timeScale = 0: cursor dimunculkan lagi.
        SetCursorHidden(HideCursorWhilePlaying && Time.timeScale > 0f && Application.isFocused);
    }

    void FixedUpdate()
    {
        if (skill && skill.IsStunned) return;
        rb.MovePosition(MouseTarget());
    }

    Vector2 MouseTarget()
    {
        Vector2 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        return new Vector2(
            Mathf.Clamp(mousePos.x, playerBoundary.Left, playerBoundary.Right),
            Mathf.Clamp(mousePos.y, playerBoundary.Down, playerBoundary.Up));
    }

    void SetCursorHidden(bool hidden)
    {
        if (hidden == cursorHidden) return;
        cursorHidden = hidden;
        Cursor.visible = !hidden;
        Cursor.lockState = hidden ? CursorLockMode.Confined : CursorLockMode.None;
    }

    void OnDisable()
    {
        // Kembalikan cursor saat pindah ke menu / scene ditutup.
        SetCursorHidden(false);
    }

    public void ResetPosition()
    {
        rb.position = startingPosition;
    }
}
