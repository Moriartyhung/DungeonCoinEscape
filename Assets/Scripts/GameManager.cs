using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Rules")]
    [SerializeField] private int maxHp = 3;
    [SerializeField] private int requiredCoins;

    [Header("Scene References")]
    [SerializeField] private ExitDoor exitDoor;
    [SerializeField] private Text coinText;
    [SerializeField] private Text hpText;
    [SerializeField] private Text messageText;
    [SerializeField] private GameObject endPanel;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip coinClip;
    [SerializeField] private AudioClip damageClip;
    [SerializeField] private AudioClip doorOpenClip;
    [SerializeField] private AudioClip gameEndClip;

    private int currentHp;
    private int collectedCoins;
    private bool isPlaying = true;

    public bool IsPlaying => isPlaying;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        currentHp = maxHp;

        if (requiredCoins <= 0)
        {
            requiredCoins = FindObjectsByType<Coin>(FindObjectsSortMode.None).Length;
        }

        if (exitDoor != null)
        {
            exitDoor.SetOpen(false);
        }

        if (endPanel != null)
        {
            endPanel.SetActive(false);
        }

        UpdateUi();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            RestartLevel();
        }
    }

    public void CollectCoin()
    {
        if (!isPlaying)
        {
            return;
        }

        collectedCoins++;
        PlayClip(coinClip);

        if (collectedCoins >= requiredCoins && exitDoor != null)
        {
            exitDoor.SetOpen(true);
            PlayClip(doorOpenClip);
        }

        UpdateUi();
    }

    public void DamagePlayer(int damage)
    {
        if (!isPlaying)
        {
            return;
        }

        currentHp = Mathf.Max(0, currentHp - damage);
        PlayClip(damageClip);
        UpdateUi();

        if (currentHp <= 0)
        {
            EndGame("Game Over");
        }
    }

    public void WinGame()
    {
        if (!isPlaying)
        {
            return;
        }

        EndGame("You Win!");
    }

    private void EndGame(string message)
    {
        isPlaying = false;
        PlayClip(gameEndClip);

        if (endPanel != null)
        {
            endPanel.SetActive(true);
        }

        if (messageText != null)
        {
            messageText.text = message + "\nPress R to restart";
        }
    }

    private void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateUi()
    {
        if (coinText != null)
        {
            coinText.text = "Coins: " + collectedCoins + " / " + requiredCoins;
        }

        if (hpText != null)
        {
            hpText.text = "HP: " + currentHp + " / " + maxHp;
        }
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
}
