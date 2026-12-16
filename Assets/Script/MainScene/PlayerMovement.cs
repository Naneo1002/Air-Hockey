using UnityEngine;

// Striker pemain selalu mengikuti posisi mouse (tanpa perlu klik), dibatasi pada
// setengah arena pemain dan kecepatan maksimum (Balancing Sheet tab "Player Striker").
public class PlayerMovement : MonoBehaviour
{
    [Tooltip("Kecepatan maksimum striker pemain (unit/detik).")]
    [Min(0.1f)] public float MaxMovementSpeed = 10f;

    Rigidbody2D rb;
    Camera mainCamera;
    Vector2 startingPosition;
    Vector2 targetPosition;
    public Transform BoundaryHolder;
    Boundary playerBoundary;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;
        startingPosition = rb.position;
        targetPosition = startingPosition;

        playerBoundary = new Boundary(
            BoundaryHolder.GetChild(0).position.y,
            BoundaryHolder.GetChild(1).position.y,
            BoundaryHolder.GetChild(2).position.x,
            BoundaryHolder.GetChild(3).position.x);
    }

    void Update()
    {
        Vector2 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        targetPosition = new Vector2(
            Mathf.Clamp(mousePos.x, playerBoundary.Left, playerBoundary.Right),
            Mathf.Clamp(mousePos.y, playerBoundary.Down, playerBoundary.Up));
    }

    void FixedUpdate()
    {
        rb.MovePosition(Vector2.MoveTowards(
            rb.position, targetPosition, MaxMovementSpeed * Time.fixedDeltaTime));
    }

    public void ResetPosition()
    {
        rb.position = startingPosition;
        targetPosition = startingPosition;
    }
}
