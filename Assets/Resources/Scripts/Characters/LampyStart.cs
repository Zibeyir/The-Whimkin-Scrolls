using UnityEngine;

public class LampyStart : MonoBehaviour
{
    public float speed = 200f;
    public float changeInterval = 2f;

    [Header("Referencias")]
    public Canvas mainCanvas;                 // <-- Ahora pública
    public ParticleSystem particles;          // <-- Público
    public AudioSource audioSource;           // <-- Público

    public Vector2 direction;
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
        bool changed = false;

        // Üfüqi (X) yoxlan??
        if (pos.x - halfSize.x < -canvasHalf.x) // Sol t?r?f
        {
            pos.x = -canvasHalf.x + halfSize.x; // ?ç?ri it?l?
            direction.x = Mathf.Abs(direction.x); // Müsb?t istiqam?t? yön?lt
            changed = true;
        }
        else if (pos.x + halfSize.x > canvasHalf.x) // Sa? t?r?f
        {
            pos.x = canvasHalf.x - halfSize.x; // ?ç?ri it?l?
            direction.x = -Mathf.Abs(direction.x); // M?nfi istiqam?t? yön?lt
            changed = true;
        }

        // ?aquli (Y) yoxlan??
        if (pos.y - halfSize.y < -canvasHalf.y) // A?a?? t?r?f
        {
            pos.y = -canvasHalf.y + halfSize.y;
            direction.y = Mathf.Abs(direction.y);
            changed = true;
        }
        else if (pos.y + halfSize.y > canvasHalf.y) // Yuxar? t?r?f
        {
            pos.y = canvasHalf.y - halfSize.y;
            direction.y = -Mathf.Abs(direction.y);
            changed = true;
        }

        if (changed)
        {
            rectTransform.anchoredPosition = pos; // Yeni pozisiyan? t?tbiq et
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
        rectTransform.localScale = new Vector3(-Mathf.Sign(direction.x), 1f, 1f); // Voltea horizontalmente según la dirección
        //rectTransform.rotation = Quaternion.Euler(0f, angle + 180, 0f);
    }

    public void OnClick()
    {
        if (particles != null)
            particles.Play();

        if (audioSource != null)
            audioSource.Play();
    }
}
