using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;
using System.Collections;

public class Package : MonoBehaviour
{
    public static Package Instance;

    public Vector2 carryOffset = new Vector2(0f, 0.9f);
    public float pickupDelay = 1.8f;   // the player who lost it can't regrab it for this long
    public float dropToss = 1.2f;      // small upward pop when dropped
    public PlayerMovement holder;    // null = nobody has it

    Coroutine blastRoutine;
    public float physicsHandoff = 0.2f;
    float baseGravity;

    Rigidbody2D rb;
    PlayerMovement lastHolder;
    float lastHolderBlockedUntil;

    public float stealCooldown = 1.5f;    // after any grab, nobody can steal it for this long
    public float stealDistance = 0.05f;   // how close the players' colliders must be to count as touching

    PlayerMovement[] players;
    float stealBlockedUntil;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        baseGravity = rb.gravityScale;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        // Only the SOLID collider ignores the players. The trigger must stay active to detect them.
        foreach (PlayerMovement p in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
            foreach (Collider2D pc in p.GetComponents<Collider2D>())
                foreach (Collider2D c in GetComponents<Collider2D>())
                    if (!c.isTrigger)
                        Physics2D.IgnoreCollision(c, pc);

        players = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
    }

    void Update()
    {
        if (holder == null || Time.time < stealBlockedUntil) return;

        Collider2D holderCol = holder.GetComponent<Collider2D>();

        foreach (PlayerMovement p in players)
        {
            if (p == holder || !p.gameObject.activeInHierarchy) continue;

            Collider2D otherCol = p.GetComponent<Collider2D>();
            if (holderCol.Distance(otherCol).distance <= stealDistance)
            {
                PickUp(p);   // takes it straight off the other player
                break;
            }
        }

    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (holder != null) return;

        PlayerMovement player = other.GetComponent<PlayerMovement>();
        if (player == null) return;
        if (player == lastHolder && Time.time < lastHolderBlockedUntil) return;

        PickUp(player);
    }

    void PickUp(PlayerMovement player)
    {
        if (blastRoutine != null)
        {
            StopCoroutine(blastRoutine);
            blastRoutine = null;
            rb.gravityScale = baseGravity;  
        }
        holder = player;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;   // no physics while carried
        transform.SetParent(player.transform);
        transform.localPosition = carryOffset;
        stealBlockedUntil = Time.time + stealCooldown;
    }

    public void BlastToward(Vector2 target, float flightTime)
    {
        if (holder != null) Drop();   // knock it loose first

        if (blastRoutine != null) StopCoroutine(blastRoutine);
        blastRoutine = StartCoroutine(BlastRoutine(target, flightTime));
    }

    IEnumerator BlastRoutine(Vector2 target, float flightTime)
    {
        Vector2 start = transform.position;
        float arcHeight = 2f;
        float handoff = Mathf.Clamp(physicsHandoff, 0.1f, 0.9f);
        float scriptedTime = flightTime * handoff;
        float dt = Time.fixedDeltaTime;

        rb.simulated = true;     // keep physics
        rb.gravityScale = 0f;    

        for (float t = 0f; t < scriptedTime; t += dt)
        {
            float k = (t + dt) / flightTime;
            Vector2 next = Vector2.Lerp(start, target, k);
            next.y += arcHeight * 2f * k * (1f - k);   // arc for the package

            rb.linearVelocity = (next - rb.position) / dt;   // steer along the arc using velocity
            yield return new WaitForFixedUpdate();
        }

        // Hand over to normal gravity, aimed so it still lands on the target
        rb.gravityScale = baseGravity;

        Vector2 here = rb.position;
        float remaining = flightTime - scriptedTime;
        float g = Physics2D.gravity.y * baseGravity;
        float vx = (target.x - here.x) / remaining;
        float vy = (target.y - here.y - 0.5f * g * remaining * remaining) / remaining;
        rb.linearVelocity = new Vector2(vx, vy);

        blastRoutine = null;
    }


    public void Drop()
    {
        if (holder == null) return;

        lastHolder = holder;
        lastHolderBlockedUntil = Time.time + pickupDelay;

        holder = null;
        transform.SetParent(null);
        rb.simulated = true;
        rb.linearVelocity = new Vector2(0.1f, 3f);
    }
}