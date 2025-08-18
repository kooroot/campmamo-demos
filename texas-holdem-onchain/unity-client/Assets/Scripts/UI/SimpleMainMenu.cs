using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TexasHoldem
{
    public class SimpleMainMenu : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button createTableButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI statusText;
        
        private GameManager gameManager;
        
        private void Start()
        {
            // Setup basic UI if references are missing
            if (titleText == null)
            {
                CreateBasicUI();
            }
            
            gameManager = FindObjectOfType<GameManager>();
            if (gameManager == null)
            {
                CreateGameManager();
            }
            
            SetupButtons();
            UpdateStatus("Ready to play!");
        }
        
        private void CreateBasicUI()
        {
            // Create Canvas
            GameObject canvasGO = new GameObject("Canvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
            
            // Create Title
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(canvasGO.transform, false);
            titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.text = "Texas Hold'em Onchain";
            titleText.fontSize = 48;
            titleText.alignment = TextAlignmentOptions.Center;
            RectTransform titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 0.8f);
            titleRect.anchorMax = new Vector2(0.5f, 0.8f);
            titleRect.sizeDelta = new Vector2(600, 100);
            titleRect.anchoredPosition = Vector2.zero;
            
            // Create Play Button
            GameObject playGO = new GameObject("PlayButton");
            playGO.transform.SetParent(canvasGO.transform, false);
            Image playImage = playGO.AddComponent<Image>();
            playImage.color = new Color(0.2f, 0.7f, 0.2f);
            playButton = playGO.AddComponent<Button>();
            RectTransform playRect = playGO.GetComponent<RectTransform>();
            playRect.anchorMin = new Vector2(0.5f, 0.5f);
            playRect.anchorMax = new Vector2(0.5f, 0.5f);
            playRect.sizeDelta = new Vector2(200, 60);
            playRect.anchoredPosition = new Vector2(0, 50);
            
            GameObject playTextGO = new GameObject("Text");
            playTextGO.transform.SetParent(playGO.transform, false);
            TextMeshProUGUI playText = playTextGO.AddComponent<TextMeshProUGUI>();
            playText.text = "Play Game";
            playText.fontSize = 24;
            playText.alignment = TextAlignmentOptions.Center;
            playText.color = Color.white;
            RectTransform playTextRect = playTextGO.GetComponent<RectTransform>();
            playTextRect.anchorMin = Vector2.zero;
            playTextRect.anchorMax = Vector2.one;
            playTextRect.sizeDelta = Vector2.zero;
            playTextRect.anchoredPosition = Vector2.zero;
            
            // Create Table Button
            GameObject createGO = new GameObject("CreateTableButton");
            createGO.transform.SetParent(canvasGO.transform, false);
            Image createImage = createGO.AddComponent<Image>();
            createImage.color = new Color(0.2f, 0.5f, 0.8f);
            createTableButton = createGO.AddComponent<Button>();
            RectTransform createRect = createGO.GetComponent<RectTransform>();
            createRect.anchorMin = new Vector2(0.5f, 0.5f);
            createRect.anchorMax = new Vector2(0.5f, 0.5f);
            createRect.sizeDelta = new Vector2(200, 60);
            createRect.anchoredPosition = new Vector2(0, -20);
            
            GameObject createTextGO = new GameObject("Text");
            createTextGO.transform.SetParent(createGO.transform, false);
            TextMeshProUGUI createText = createTextGO.AddComponent<TextMeshProUGUI>();
            createText.text = "Create Table";
            createText.fontSize = 24;
            createText.alignment = TextAlignmentOptions.Center;
            createText.color = Color.white;
            RectTransform createTextRect = createTextGO.GetComponent<RectTransform>();
            createTextRect.anchorMin = Vector2.zero;
            createTextRect.anchorMax = Vector2.one;
            createTextRect.sizeDelta = Vector2.zero;
            createTextRect.anchoredPosition = Vector2.zero;
            
            // Create Quit Button
            GameObject quitGO = new GameObject("QuitButton");
            quitGO.transform.SetParent(canvasGO.transform, false);
            Image quitImage = quitGO.AddComponent<Image>();
            quitImage.color = new Color(0.8f, 0.2f, 0.2f);
            quitButton = quitGO.AddComponent<Button>();
            RectTransform quitRect = quitGO.GetComponent<RectTransform>();
            quitRect.anchorMin = new Vector2(0.5f, 0.5f);
            quitRect.anchorMax = new Vector2(0.5f, 0.5f);
            quitRect.sizeDelta = new Vector2(200, 60);
            quitRect.anchoredPosition = new Vector2(0, -90);
            
            GameObject quitTextGO = new GameObject("Text");
            quitTextGO.transform.SetParent(quitGO.transform, false);
            TextMeshProUGUI quitText = quitTextGO.AddComponent<TextMeshProUGUI>();
            quitText.text = "Quit";
            quitText.fontSize = 24;
            quitText.alignment = TextAlignmentOptions.Center;
            quitText.color = Color.white;
            RectTransform quitTextRect = quitTextGO.GetComponent<RectTransform>();
            quitTextRect.anchorMin = Vector2.zero;
            quitTextRect.anchorMax = Vector2.one;
            quitTextRect.sizeDelta = Vector2.zero;
            quitTextRect.anchoredPosition = Vector2.zero;
            
            // Create Status Text
            GameObject statusGO = new GameObject("StatusText");
            statusGO.transform.SetParent(canvasGO.transform, false);
            statusText = statusGO.AddComponent<TextMeshProUGUI>();
            statusText.text = "Connecting...";
            statusText.fontSize = 18;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = Color.gray;
            RectTransform statusRect = statusGO.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0.2f);
            statusRect.anchorMax = new Vector2(0.5f, 0.2f);
            statusRect.sizeDelta = new Vector2(400, 50);
            statusRect.anchoredPosition = Vector2.zero;
        }
        
        private void CreateGameManager()
        {
            GameObject gmGO = new GameObject("GameManager");
            gameManager = gmGO.AddComponent<GameManager>();
            gmGO.AddComponent<WorldManager>();
            gmGO.AddComponent<SynchronizationMaster>();
            DontDestroyOnLoad(gmGO);
        }
        
        private void SetupButtons()
        {
            if (playButton != null)
                playButton.onClick.AddListener(OnPlayClicked);
            
            if (createTableButton != null)
                createTableButton.onClick.AddListener(OnCreateTableClicked);
            
            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitClicked);
        }
        
        private async void OnPlayClicked()
        {
            UpdateStatus("Joining game...");
            
            // For demo, join table with ID 1, seat 0
            await gameManager.JoinTable(1, 0, 1000);
            
            UpdateStatus("Joined table!");
            
            // Hide menu
            gameObject.SetActive(false);
        }
        
        private async void OnCreateTableClicked()
        {
            UpdateStatus("Creating table...");
            
            var config = new TableConfig
            {
                maxPlayers = 6,
                smallBlind = 10,
                bigBlind = 20,
                minBuyIn = 400,
                maxBuyIn = 2000
            };
            
            await gameManager.CreateTable(config);
            
            UpdateStatus("Table created! Joining...");
            
            // Auto-join the created table
            await gameManager.JoinTable(1, 0, 1000);
            
            // Hide menu
            gameObject.SetActive(false);
        }
        
        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        
        private void UpdateStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
            
            Debug.Log($"Status: {message}");
        }
    }
}