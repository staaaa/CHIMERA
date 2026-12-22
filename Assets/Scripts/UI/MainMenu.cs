using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    /// <summary>The first scene of the game: start, options and exit.</summary>
    public class MainMenu : MonoBehaviour
    {
        private const float SensitivityStep = 0.1f;

        [SerializeField] private string gameScene = "SampleScene";

        [Header("Main page")]
        [SerializeField] private GameObject mainPage;
        [SerializeField] private Button startButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button exitButton;

        [Header("Options page")]
        [SerializeField] private GameObject optionsPage;
        [SerializeField] private TMP_Text sensitivityText;
        [SerializeField] private Button lessButton;
        [SerializeField] private Button moreButton;
        [SerializeField] private Button fullscreenButton;
        [SerializeField] private Button backButton;

        private void Awake()
        {
            startButton.onClick.AddListener(() => SceneManager.LoadScene(gameScene));
            optionsButton.onClick.AddListener(() => ShowOptions(true));
            exitButton.onClick.AddListener(Exit);
            lessButton.onClick.AddListener(() => ChangeSensitivity(-SensitivityStep));
            moreButton.onClick.AddListener(() => ChangeSensitivity(SensitivityStep));
            fullscreenButton.onClick.AddListener(ToggleFullscreen);
            backButton.onClick.AddListener(() => ShowOptions(false));
        }

        private void Start()
        {
            // The game hides the cursor and can stop the time
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ShowOptions(false);
        }

        private void ShowOptions(bool isShown)
        {
            mainPage.SetActive(!isShown);
            optionsPage.SetActive(isShown);
            if (isShown) Refresh(Screen.fullScreen);
            else PlayerPrefs.Save();
        }

        private void ChangeSensitivity(float change)
        {
            GameSettings.MouseSensitivity = Mathf.Round((GameSettings.MouseSensitivity + change) * 10f) / 10f;
            Refresh(Screen.fullScreen);
        }

        // Unity remembers this one on its own
        private void ToggleFullscreen()
        {
            bool isFullscreen = !Screen.fullScreen;
            Screen.fullScreen = isFullscreen;
            // The screen changes at the end of the frame
            Refresh(isFullscreen);
        }

        private void Refresh(bool isFullscreen)
        {
            sensitivityText.text = $"mouse {Mathf.RoundToInt(GameSettings.MouseSensitivity * 100f)}%";
            fullscreenButton.GetComponent<TMP_Text>().text = isFullscreen ? "fullscreen on" : "fullscreen off";
        }

        private static void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
