using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class SnakeActionController : MonoBehaviour
{
    [Header("Movement and Idle")]
    public float moveSpeed = 6f;
    private Rigidbody2D rb;
    private Animator anim;
    private Vector2 moveInput;
    private Vector2 lastFacingDir = Vector2.down;

    [Header("Tail Management")]
    public GameObject segmentPrefab;
    public int initialSegments = 3;
    public float segmentDistance = 0.5f;
    private const float RecordStep = 0.05f;
    private List<Transform> segments = new List<Transform>();
    private List<Vector3> positionHistory = new List<Vector3>();
    private Vector3 lastRecordedPos;

    [Header("Attack moves")]
    public LayerMask enemyLayer;
    public float dashSpeed = 16f;
    public float dashDuration = 0.2f;
    public float tailWhipRadius = 1.2f;
    public GameObject projectilePrefab;
    private bool isDashing = false;
    private float cooldownTimer = 0f;

    [Header("Player Stats")]
    public int score = 0;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
    }

    void Start()
    {
        lastRecordedPos = transform.position;
        for (int i = 0; i < 200; i++)
        {
            positionHistory.Add(transform.position - (Vector3)lastFacingDir * (i * RecordStep));
        }

        for (int i = 0; i < initialSegments; i++)
        {
            AddSegment();
        }
    }

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        ReadMovementInput();
        ReadCombatInput();
        UpdateAnimations();
    }

    void FixedUpdate()
    {
        if (isDashing) return;

        // se moveInput è zero, il personaggio si ferma in Idle
        rb.linearVelocity = moveInput * moveSpeed;

        // registra la posizione SOLO se il personaggio si sta effettivamente spostando
        if (Vector3.Distance(transform.position, lastRecordedPos) >= RecordStep)
        {
            positionHistory.Insert(0, transform.position);
            lastRecordedPos = transform.position;

            int maxHistory = Mathf.CeilToInt((segments.Count + 2) * (segmentDistance / RecordStep));
            if (positionHistory.Count > maxHistory)
            {
                positionHistory.RemoveAt(positionHistory.Count - 1);
            }

            UpdateSegmentsPosition();
        }
    }

    private void ReadMovementInput()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float x = 0f;
        float y = 0f;

        if (kb.leftArrowKey.isPressed) x -= 1f;
        if (kb.rightArrowKey.isPressed) x += 1f;
        if (kb.upArrowKey.isPressed) y += 1f;
        if (kb.downArrowKey.isPressed) y -= 1f;

        moveInput = new Vector2(x, y).normalized;

        if (moveInput != Vector2.zero)
        {
            lastFacingDir = moveInput;
        }
    }

    private void ReadCombatInput()
    {
        var kb = Keyboard.current;
        if (kb == null || cooldownTimer > 0f) return;

        // MOSSA 1: Scatto Offensivo (Tasto Z o Spazio)
        if (kb.zKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
        {
            StartCoroutine(PerformDashAttack());
        }
        // MOSSA 2: Frustata di Coda ad area (Tasto X) - Più sei lungo, più colpisci!
        else if (kb.xKey.wasPressedThisFrame)
        {
            PerformTailWhip();
        }
        // MOSSA 3: Sputo Proiettile (Tasto C) - Consuma 1 segmento se ne hai più di 1
        else if (kb.cKey.wasPressedThisFrame)
        {
            PerformSpitAttack();
        }
    }

    private System.Collections.IEnumerator PerformDashAttack()
    {
        isDashing = true;
        cooldownTimer = 0.6f;
        if (anim != null) anim.SetTrigger("AttackDash");

        rb.linearVelocity = lastFacingDir * dashSpeed;

        // controllo impatto durante lo scatto
        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 0.8f, enemyLayer);
            foreach (var hit in hits)
            {
                hit.GetComponent<EnemyAI>()?.TakeDamage(2);
            }
            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = Vector2.zero;
        isDashing = false;
    }

    private void PerformTailWhip()
    {
        cooldownTimer = 0.8f;
        if (anim != null) anim.SetTrigger("AttackWhip");

        // ogni segmento della coda genera un'onda d'urto intorno a se
        HashSet<EnemyAI> damagedEnemies = new HashSet<EnemyAI>();
        foreach (Transform seg in segments)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(seg.position, tailWhipRadius, enemyLayer);
            foreach (var hit in hits)
            {
                EnemyAI enemy = hit.GetComponent<EnemyAI>();
                if (enemy != null && !damagedEnemies.Contains(enemy))
                {
                    enemy.TakeDamage(1);
                    damagedEnemies.Add(enemy);
                }
            }
        }
    }

    private void PerformSpitAttack()
    {
        if (projectilePrefab == null) return;
        cooldownTimer = 0.5f;
        if (anim != null) anim.SetTrigger("AttackSpit");

        int damage = 1;
        // se hai piu di 1 segmento, sacrifichi l'ultimo per un colpo potenziato
        if (segments.Count > 1)
        {
            RemoveSegment();
            damage = 3;
        }

        GameObject proj = Instantiate(projectilePrefab, transform.position + (Vector3)lastFacingDir * 0.6f, Quaternion.identity);
        proj.GetComponent<SnakeProjectile>()?.Initialize(lastFacingDir, damage);
    }

    private void UpdateSegmentsPosition()
    {
        int gapIndex = Mathf.Max(1, Mathf.RoundToInt(segmentDistance / RecordStep));

        for (int i = 0; i < segments.Count; i++)
        {
            int targetIndex = Mathf.Min((i + 1) * gapIndex, positionHistory.Count - 1);
            segments[i].position = positionHistory[targetIndex];
        }
    }

    public void AddSegment()
    {
        Vector3 spawnPos = segments.Count > 0 ? segments[segments.Count - 1].position : transform.position;
        GameObject newSeg = Instantiate(segmentPrefab, spawnPos, Quaternion.identity);
        segments.Add(newSeg.transform);
    }

    public void RemoveSegment()
    {
        if (segments.Count == 0) return;
        Transform last = segments[segments.Count - 1];
        segments.RemoveAt(segments.Count - 1);
        Destroy(last.gameObject);
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        StartCoroutine(SpeedBoostRoutine(multiplier, duration));
    }

    private System.Collections.IEnumerator SpeedBoostRoutine(float multiplier, float duration)
    {
        moveSpeed *= multiplier;
        yield return new WaitForSeconds(duration);
        moveSpeed /= multiplier;
    }

    private void UpdateAnimations()
    {
        if (anim == null) return;
        bool isMoving = moveInput.sqrMagnitude > 0.01f;
        anim.SetBool("IsMoving", isMoving); // false = stato Idle
        anim.SetFloat("MoveX", lastFacingDir.x);
        anim.SetFloat("MoveY", lastFacingDir.y);
    }
}