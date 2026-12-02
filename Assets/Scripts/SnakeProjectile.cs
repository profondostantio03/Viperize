using UnityEngine;

public class SnakeProjectile : MonoBehaviour
{
    public float speed = 14f;
    private int damage;
    private Rigidbody2D rb;

    public void Initialize(Vector2 direction, int dmg)
    {
        rb = GetComponent<Rigidbody2D>();
        damage = dmg;
        rb.linearVelocity = direction * speed;
        Destroy(gameObject, 3f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            other.GetComponent<EnemyAI>()?.TakeDamage(damage);
            Destroy(gameObject);
        }
        else if (!other.CompareTag("Player") && !other.isTrigger)
        {
            // si distrugge colpendo i muri del quadrato
            Destroy(gameObject);
        }
    }
}