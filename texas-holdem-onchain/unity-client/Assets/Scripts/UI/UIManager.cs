using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TexasHoldem
{
    public class UIManager : MonoBehaviour
    {
        private static UIManager _instance;
        public static UIManager Instance => _instance;
        
        [Header("Main Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject lobbyPanel;
        [SerializeField] private GameObject gamePanel;
        [SerializeField] private GameObject settingsPanel;
        
        [Header("Dialogs")]
        [SerializeField] private GameObject createTableDialog;
        [SerializeField] private GameObject joinTableDialog;
        [SerializeField] private GameObject buyInDialog;
        [SerializeField] private GameObject errorDialog;
        [SerializeField] private GameObject notificationPanel;
        
        [Header("Create Table UI")]
        [SerializeField] private TMP_InputField maxPlayersInput;
        [SerializeField] private TMP_InputField smallBlindInput;
        [SerializeField] private TMP_InputField bigBlindInput;
        [SerializeField] private TMP_InputField minBuyInInput;
        [SerializeField] private TMP_InputField maxBuyInInput;
        
        [Header("Join Table UI")]
        [SerializeField] private TMP_Dropdown seatDropdown;
        [SerializeField] private Slider buyInSlider;
        [SerializeField] private TextMeshProUGUI buyInAmountText;
        
        [Header("Notification UI")]
        [SerializeField] private TextMeshProUGUI notificationText;
        [SerializeField] private Image notificationBackground;
        [SerializeField] private float notificationDuration = 3f;
        
        [Header("Error UI")]
        [SerializeField] private TextMeshProUGUI errorText;
        [SerializeField] private Button errorOkButton;
        
        [Header("Game HUD")]
        [SerializeField] private TextMeshProUGUI playerNameText;
        [SerializeField] private TextMeshProUGUI playerChipsText;
        [SerializeField] private TextMeshProUGUI tableInfoText;
        [SerializeField] private Button leaveTableButton;
        [SerializeField] private Button settingsButton;
        
        [Header("Connection Status")]
        [SerializeField] private GameObject connectionIndicator;
        [SerializeField] private TextMeshProUGUI connectionStatusText;
        [SerializeField] private Image connectionIcon;
        
        private Queue<NotificationData> notificationQueue;
        private Coroutine notificationCoroutine;
        private ulong currentTableId;
        private int selectedSeat;
        
        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
                notificationQueue = new Queue<NotificationData>();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        public void Initialize()
        {
            SetupButtonListeners();
            ShowMainMenu();
            UpdateConnectionStatus(false);
        }
        
        private void SetupButtonListeners()
        {
            // Main menu buttons
            if (mainMenuPanel != null)
            {
                var playButton = mainMenuPanel.transform.Find("PlayButton")?.GetComponent<Button>();
                playButton?.onClick.AddListener(ShowLobby);
                
                var settingsBtn = mainMenuPanel.transform.Find("SettingsButton")?.GetComponent<Button>();
                settingsBtn?.onClick.AddListener(ShowSettings);
                
                var quitButton = mainMenuPanel.transform.Find("QuitButton")?.GetComponent<Button>();
                quitButton?.onClick.AddListener(QuitGame);
            }
            
            // Lobby buttons
            if (lobbyPanel != null)
            {
                var createButton = lobbyPanel.transform.Find("CreateTableButton")?.GetComponent<Button>();
                createButton?.onClick.AddListener(ShowCreateTableDialog);
                
                var backButton = lobbyPanel.transform.Find("BackButton")?.GetComponent<Button>();
                backButton?.onClick.AddListener(ShowMainMenu);
            }
            
            // Game panel buttons
            if (leaveTableButton != null)
                leaveTableButton.onClick.AddListener(OnLeaveTableClicked);
            
            if (settingsButton != null)
                settingsButton.onClick.AddListener(ShowSettings);
            
            // Dialog buttons
            if (errorOkButton != null)
                errorOkButton.onClick.AddListener(CloseErrorDialog);
        }
        
        // Panel Management
        public void ShowMainMenu()
        {
            HideAllPanels();
            if (mainMenuPanel != null)
                mainMenuPanel.SetActive(true);
        }
        
        public void ShowLobby()
        {
            HideAllPanels();
            if (lobbyPanel != null)
            {
                lobbyPanel.SetActive(true);
                RefreshTableList();
            }
        }
        
        public void ShowGame()
        {
            HideAllPanels();
            if (gamePanel != null)
                gamePanel.SetActive(true);
        }
        
        public void ShowSettings()
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(true);
        }
        
        private void HideAllPanels()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (lobbyPanel != null) lobbyPanel.SetActive(false);
            if (gamePanel != null) gamePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }
        
        // Dialog Management
        public void ShowCreateTableDialog()
        {
            if (createTableDialog != null)
            {
                createTableDialog.SetActive(true);
                SetDefaultTableValues();
            }
        }
        
        private void SetDefaultTableValues()
        {
            if (maxPlayersInput != null) maxPlayersInput.text = "6";
            if (smallBlindInput != null) smallBlindInput.text = "10";
            if (bigBlindInput != null) bigBlindInput.text = "20";
            if (minBuyInInput != null) minBuyInInput.text = "400";
            if (maxBuyInInput != null) maxBuyInInput.text = "2000";
        }
        
        public async void OnCreateTableConfirm()
        {
            var config = new TableConfig
            {
                maxPlayers = uint.Parse(maxPlayersInput.text),
                smallBlind = uint.Parse(smallBlindInput.text),
                bigBlind = uint.Parse(bigBlindInput.text),
                minBuyIn = uint.Parse(minBuyInInput.text),
                maxBuyIn = uint.Parse(maxBuyInInput.text)
            };
            
            if (createTableDialog != null)
                createTableDialog.SetActive(false);
            
            await GameManager.Instance.CreateTable(config);
        }
        
        public void ShowJoinSeatDialog(int seatIndex)
        {
            selectedSeat = seatIndex;
            
            if (joinTableDialog != null)
            {
                joinTableDialog.SetActive(true);
                
                // Update seat dropdown to show selected seat
                if (seatDropdown != null)
                {
                    seatDropdown.value = seatIndex;
                }
                
                // Setup buy-in slider
                UpdateBuyInSlider();
            }
        }
        
        private void UpdateBuyInSlider()
        {
            // Get table limits from current table
            // For now using defaults
            float minBuyIn = 400;
            float maxBuyIn = 2000;
            
            if (buyInSlider != null)
            {
                buyInSlider.minValue = minBuyIn;
                buyInSlider.maxValue = maxBuyIn;
                buyInSlider.value = (minBuyIn + maxBuyIn) / 2;
                
                buyInSlider.onValueChanged.RemoveAllListeners();
                buyInSlider.onValueChanged.AddListener(OnBuyInSliderChanged);
            }
            
            UpdateBuyInDisplay();
        }
        
        private void OnBuyInSliderChanged(float value)
        {
            UpdateBuyInDisplay();
        }
        
        private void UpdateBuyInDisplay()
        {
            if (buyInAmountText != null && buyInSlider != null)
            {
                buyInAmountText.text = $"${(uint)buyInSlider.value}";
            }
        }
        
        public async void OnJoinTableConfirm()
        {
            uint buyIn = (uint)buyInSlider.value;
            
            if (joinTableDialog != null)
                joinTableDialog.SetActive(false);
            
            await GameManager.Instance.JoinTable(currentTableId, (uint)selectedSeat, buyIn);
            ShowGame();
        }
        
        // Notifications
        public void ShowNotification(string message, NotificationType type = NotificationType.Info)
        {
            var notification = new NotificationData
            {
                message = message,
                type = type
            };
            
            notificationQueue.Enqueue(notification);
            
            if (notificationCoroutine == null)
            {
                notificationCoroutine = StartCoroutine(ProcessNotificationQueue());
            }
        }
        
        private IEnumerator ProcessNotificationQueue()
        {
            while (notificationQueue.Count > 0)
            {
                var notification = notificationQueue.Dequeue();
                DisplayNotification(notification);
                yield return new WaitForSeconds(notificationDuration);
            }
            
            if (notificationPanel != null)
                notificationPanel.SetActive(false);
            
            notificationCoroutine = null;
        }
        
        private void DisplayNotification(NotificationData notification)
        {
            if (notificationPanel != null)
            {
                notificationPanel.SetActive(true);
                
                if (notificationText != null)
                    notificationText.text = notification.message;
                
                if (notificationBackground != null)
                {
                    notificationBackground.color = GetNotificationColor(notification.type);
                }
            }
        }
        
        private Color GetNotificationColor(NotificationType type)
        {
            return type switch
            {
                NotificationType.Success => new Color(0.2f, 0.8f, 0.2f, 0.9f),
                NotificationType.Warning => new Color(0.9f, 0.7f, 0.1f, 0.9f),
                NotificationType.Error => new Color(0.9f, 0.2f, 0.2f, 0.9f),
                _ => new Color(0.2f, 0.2f, 0.8f, 0.9f)
            };
        }
        
        public void ShowError(string message)
        {
            if (errorDialog != null)
            {
                errorDialog.SetActive(true);
                
                if (errorText != null)
                    errorText.text = message;
            }
            
            ShowNotification(message, NotificationType.Error);
        }
        
        private void CloseErrorDialog()
        {
            if (errorDialog != null)
                errorDialog.SetActive(false);
        }
        
        // Game HUD Updates
        public void UpdatePlayerInfo(string name, uint chips)
        {
            if (playerNameText != null)
                playerNameText.text = name;
            
            if (playerChipsText != null)
                playerChipsText.text = ChipFactory.FormatChipAmount(chips);
        }
        
        public void UpdateTableInfo(string info)
        {
            if (tableInfoText != null)
                tableInfoText.text = info;
        }
        
        // Connection Status
        public void UpdateConnectionStatus(bool connected)
        {
            if (connectionIndicator != null)
            {
                connectionIndicator.SetActive(true);
                
                if (connectionStatusText != null)
                    connectionStatusText.text = connected ? "Connected" : "Disconnected";
                
                if (connectionIcon != null)
                    connectionIcon.color = connected ? Color.green : Color.red;
            }
        }
        
        // Table Management
        public void RefreshTableList()
        {
            // This would fetch available tables from the server
            // For now, just a placeholder
            Debug.Log("Refreshing table list...");
        }
        
        private async void OnLeaveTableClicked()
        {
            await GameManager.Instance.LeaveTable();
            ShowLobby();
        }
        
        // Application
        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        
        // Data structures
        private struct NotificationData
        {
            public string message;
            public NotificationType type;
        }
        
        public enum NotificationType
        {
            Info,
            Success,
            Warning,
            Error
        }
    }
}