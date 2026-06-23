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
    [SerializeField] private string levelName = "Level 1";

    [Header("Scene References")]
    [SerializeField] private ExitDoor exitDoor;
    [SerializeField] private Text coinText;
    [SerializeField] private Text hpText;
    [SerializeField] private Text levelText;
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
    private bool canAdvanceLevel;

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
        if (WasKeyPressed(Key.R, KeyCode.R))
        {
            RestartLevel();
        }

        if (WasKeyPressed(Key.Escape, KeyCode.Escape) || WasKeyPressed(Key.Q, KeyCode.Q))
        {
            QuitGame();
        }

        if (canAdvanceLevel && WasKeyPressed(Key.N, KeyCode.N))
        {
            LoadNextLevel();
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

        int nextBuildIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextBuildIndex < SceneManager.sceneCountInBuildSettings)
        {
            canAdvanceLevel = true;
            EndGame("Level Clear!");
        }
        else
        {
            EndGame("You Win!");
        }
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
            messageText.text = message + "\nPress R to restart" + (canAdvanceLevel ? "\nPress N for next level" : "") + "\nPress Q or Esc to quit";
        }
    }

    private void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void LoadNextLevel()
    {
        int nextBuildIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextBuildIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextBuildIndex);
        }
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void UpdateUi()
    {
        if (levelText != null)
        {
            levelText.text = levelName;
        }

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

    private static bool WasKeyPressed(Key inputSystemKey, KeyCode legacyKey)
    {
        Keyboard keyboard = Keyboard.current;
        bool inputSystemPressed = keyboard != null && keyboard[inputSystemKey].wasPressedThisFrame;
        return inputSystemPressed || Input.GetKeyDown(legacyKey);
    }
}
