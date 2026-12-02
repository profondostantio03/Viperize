using UnityEngine;

public enum ArenaItemType 
{ 
    StandardFood,
    EnergyFood,
    Poison,
    SpikeTrap
}

public class ArenaAtion : MonoBehaviour
{
    public ArenaItemType itemType;
    public int pointsValue = 10;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        SnakeActionController player = other.GetComponent<SnakeActionController>();
        if(player == null) return;

        switch (itemType)
        {
            case ArenaItemType.StandardFood:
                player.AddSegment();
                player.score += pointsValue;
                Destroy(gameObject);
                break;

            case ArenaItemType.EnergyFood:
                player.AddSegment();
                player.AddSegment();
                player.ApplySpeedBoost(1.4f, 4f);
                player.score += pointsValue * 2;
                Destroy(gameObject);
                break;

            case ArenaItemType.Poison:
                player.RemoveSegment();
                player.score = Mathf.Max(0, player.score - pointsValue);
                Destroy(gameObject);
                break;

            case ArenaItemType.SpikeTrap:
                player.RemoveSegment();
                player.RemoveSegment();
                break;
        }
    }
}
