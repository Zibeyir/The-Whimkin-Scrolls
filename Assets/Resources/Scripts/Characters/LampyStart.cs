using UnityEngine;

public class LampyStart : MonoBehaviour
{
    public float speed = 200f;
    public float changeInterval = 2f;

    [Header("Referencias")]
    public Canvas mainCanvas;                 // <-- Ahora pública
    public ParticleSystem particles;          // <-- Público
    public AudioSource audioSource;           // <-- Público

    private Vector2 direction;
    private float timePassed;

    private RectTransform rectTransform;
    private RectTransform canvasRect;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasRect = mainCanvas.GetComponent<RectTransform>(); // usamos el Canvas asignado

        direction = GetRandomDirection();
        RotateToDirection();
    }

    void Update()
    {
        timePassed += Time.deltaTime;

        rectTransform.anchoredPosition += direction * speed * Time.deltaTime;

        if (timePassed > changeInterval)
        {
            direction = GetRandomDirection();
            timePassed = 0f;
            RotateToDirection();
        }

        CheckBounds();
    }

    void CheckBounds()
    {
        Vector2 pos = rectTransform.anchoredPosition;
        Vector2 halfSize = rectTransform.rect.size * 0.5f;
        Vector2 canvasHalf = canvasRect.rect.size * 0.5f;

        if (pos.x - halfSize.x < -canvasHalf.x || pos.x + halfSize.x > canvasHalf.x)
        {
            direction.x *= -1;
            RotateToDirection();
        }

        if (pos.y - halfSize.y < -canvasHalf.y || pos.y + halfSize.y > canvasHalf.y)
        {
            direction.y *= -1;
            RotateToDirection();
        }
    }

    Vector2 GetRandomDirection()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)).normalized;
    }

    void RotateToDirection()
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        rectTransform.rotation = Quaternion.Euler(0f, angle + 180, 0f);
    }

    public void OnClick()
    {
        if (particles != null)
            particles.Play();

        if (audioSource != null)
            audioSource.Play();
    }
}
