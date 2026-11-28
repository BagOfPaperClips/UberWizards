using UnityEngine;

public class MushroomPad : MonoBehaviour, ISpell
{
    public float bounceForce = 22f;      // how high it launches players
    public float lifetime = 8f;          // how long the pad stays
    public float extraDistance = 1f;     // how far in front of the caster it appears
    public AudioClip bounceSound;
    public float volume = 1f;

    float nextBounceTime;
    Vector3 baseScale;
    float squashUntil;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    public void Init(Vector2 direction, GameObject caster)
    {
        // Place it a little further in front of the caster
        Vector3 pos = transform.position + new Vector3(direction.x * extraDistance, 0f, 0f);

        // Find the ground below that point and sit on it
        RaycastHit2D[] hits = Physics2D.RaycastAll(pos, Vector2.down, 30f);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider.isTrigger) continue;
            if (hit.collider.GetComponent<PlayerMovement>() != null) continue;
            if (hit.collider.GetComponentInParent<Package>() != null) continue;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            float halfHeight = sr != null ? sr.bounds.extents.y : 0.25f;
            pos = new Vector3(hit.point.x, hit.point.y + halfHeight, 0f);
            break;
        }

        transform.position = pos;
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        // Quick squash when someone bounces, then back to normal
        float squash = Time.time < squashUntil ? 0.6f : 1f;
        Vector3 target = new Vector3(baseScale.x * (2f - squash), baseScale.y * squash, baseScale.z);
        transform.localScale = Vector3.Lerp(transform.localScale, target, 25f * Time.deltaTime);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (Time.time < nextBounceTime) return;

        PlayerMovement player = other.GetComponent<PlayerMovement>();
        Rigidbody2D rb = other.attachedRigidbody;
        if (player == null || rb == null) return;

        // Only bounce players who are falling or standing, not ones already flying up
        if (rb.linearVelocity.y > 0.5f) return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceForce);
        nextBounceTime = Time.time + 0.2f;
        squashUntil = Time.time + 0.12f;

        if (bounceSound != null)
            AudioSource.PlayClipAtPoint(bounceSound, Camera.main.transform.position, volume);
    }
}