using UnityEngine;

// Memutar objek UI terus-menerus (dipakai untuk sinar di belakang tulisan VICTORY!). Unscaled time.
public class UiSpin : MonoBehaviour
{
    [Tooltip("Derajat per detik. Negatif = searah jarum jam.")]
    public float Speed = -12f;

    void Update()
    {
        transform.Rotate(0f, 0f, Speed * Time.unscaledDeltaTime);
    }
}
