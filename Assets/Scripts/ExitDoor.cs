using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ExitDoor : MonoBehaviour
{
    [SerializeField] private Color closedColor = new Color(0.45f, 0.12f, 0.08f);
    [SerializeField] private Color openColor = new Color(0.1f, 0.75f, 0.25f);

    private bool isOpen;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    public void SetOpen(bool open)
    {
        isOpen = open;

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = isOpen ? openColor : closedColor;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isOpen || other.GetComponent<PlayerController>() == null)
        {
            return;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.WinGame();
        }
    }
}
