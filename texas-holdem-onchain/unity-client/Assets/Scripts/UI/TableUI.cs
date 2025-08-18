using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TexasHoldem
{
    public class TableUI : MonoBehaviour
    {
        [Header("Table List")]
        [SerializeField] private Transform tableListContainer;
        [SerializeField] private GameObject tableListItemPrefab;
        [SerializeField] private Button refreshButton;
        
        [Header("Table Info")]
        [SerializeField] private TextMeshProUGUI tableNameText;
        [SerializeField] private TextMeshProUGUI blindsText;
        [SerializeField] private TextMeshProUGUI playersText;
        [SerializeField] private TextMeshProUGUI potText;
        
        [Header("Hand Info")]
        [SerializeField] private TextMeshProUGUI handNumberText;
        [SerializeField] private TextMeshProUGUI gamePhaseText;
        
        [Header("Action Log")]
        [SerializeField] private Transform actionLogContainer;
        [SerializeField] private GameObject actionLogItemPrefab;
        [SerializeField] private int maxLogItems = 10;
        
        [Header("Winner Display")]
        [SerializeField] private GameObject winnerPanel;
        [SerializeField] private TextMeshProUGUI winnerNameText;
        [SerializeField] private TextMeshProUGUI winnerAmountText;
        [SerializeField] private TextMeshProUGUI winnerHandText;
        
        private List<GameObject> tableListItems;
        private List<GameObject> actionLogItems;
        private TableManager tableManager;
        
        private void Awake()
        {
            tableListItems = new List<GameObject>();
            actionLogItems = new List<GameObject>();
            
            if (refreshButton != null)
                refreshButton.onClick.AddListener(RefreshTableList);
            
            tableManager = FindObjectOfType<TableManager>();
        }
        
        public void RefreshTableList()
        {
            // Clear existing items
            foreach (var item in tableListItems)
            {
                if (item != null)
                    Destroy(item);
            }
            tableListItems.Clear();
            
            // Fetch tables from server (placeholder for now)
            // This would typically come from GameManager or a server query
            var tables = GetAvailableTables();
            
            foreach (var table in tables)
            {
                CreateTableListItem(table);
            }
        }
        
        private List<TableInfo> GetAvailableTables()
        {
            // Placeholder - would fetch from server
            var tables = new List<TableInfo>
            {
                new TableInfo { id = 1, name = "Beginner Table", blinds = "10/20", players = "3/6", minBuyIn = 400 },
                new TableInfo { id = 2, name = "High Stakes", blinds = "100/200", players = "5/6", minBuyIn = 4000 }
            };
            
            return tables;
        }
        
        private void CreateTableListItem(TableInfo table)
        {
            if (tableListItemPrefab == null || tableListContainer == null) return;
            
            GameObject item = Instantiate(tableListItemPrefab, tableListContainer);
            tableListItems.Add(item);
            
            // Set table info
            var nameText = item.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            if (nameText != null) nameText.text = table.name;
            
            var blindsText = item.transform.Find("BlindsText")?.GetComponent<TextMeshProUGUI>();
            if (blindsText != null) blindsText.text = $"Blinds: {table.blinds}";
            
            var playersText = item.transform.Find("PlayersText")?.GetComponent<TextMeshProUGUI>();
            if (playersText != null) playersText.text = $"Players: {table.players}";
            
            var buyInText = item.transform.Find("BuyInText")?.GetComponent<TextMeshProUGUI>();
            if (buyInText != null) buyInText.text = $"Min: ${table.minBuyIn}";
            
            // Add join button listener
            var joinButton = item.transform.Find("JoinButton")?.GetComponent<Button>();
            if (joinButton != null)
            {
                ulong tableId = table.id;
                joinButton.onClick.AddListener(() => OnJoinTableClicked(tableId));
            }
        }
        
        private void OnJoinTableClicked(ulong tableId)
        {
            // Show seat selection dialog
            UIManager.Instance?.ShowJoinSeatDialog(0);
        }
        
        public void UpdateTableInfo(string name, string blinds, int currentPlayers, int maxPlayers)
        {
            if (tableNameText != null)
                tableNameText.text = name;
            
            if (blindsText != null)
                blindsText.text = $"Blinds: {blinds}";
            
            if (playersText != null)
                playersText.text = $"Players: {currentPlayers}/{maxPlayers}";
        }
        
        public void UpdatePot(uint amount)
        {
            if (potText != null)
                potText.text = $"Pot: {ChipFactory.FormatChipAmount(amount)}";
            
            if (tableManager != null)
                tableManager.UpdatePot(amount);
        }
        
        public void UpdateHandInfo(uint handNumber, string phase)
        {
            if (handNumberText != null)
                handNumberText.text = $"Hand #{handNumber}";
            
            if (gamePhaseText != null)
                gamePhaseText.text = phase;
        }
        
        public void AddPlayer(string playerAddress, uint seat, uint chips)
        {
            if (tableManager != null)
            {
                tableManager.AddPlayer(playerAddress, (int)seat, chips);
            }
        }
        
        public void RemovePlayer(uint seat)
        {
            if (tableManager != null)
            {
                tableManager.RemovePlayer((int)seat);
            }
        }
        
        public void SetDealerButton(uint seat)
        {
            if (tableManager != null)
            {
                tableManager.SetDealerButton((int)seat);
            }
        }
        
        public void StartNewHand()
        {
            if (tableManager != null)
            {
                tableManager.ClearTable();
            }
            
            ClearActionLog();
            HideWinnerDisplay();
        }
        
        public void ShowPlayerAction(string playerName, string action, uint amount = 0)
        {
            AddActionLogEntry($"{playerName} {action}" + (amount > 0 ? $" ${amount}" : ""));
            
            // Show visual action on table
            // This would find the player's seat and show the action
        }
        
        private void AddActionLogEntry(string message)
        {
            if (actionLogItemPrefab == null || actionLogContainer == null) return;
            
            // Remove oldest item if at max
            if (actionLogItems.Count >= maxLogItems)
            {
                var oldestItem = actionLogItems[0];
                actionLogItems.RemoveAt(0);
                Destroy(oldestItem);
            }
            
            // Create new log item
            GameObject item = Instantiate(actionLogItemPrefab, actionLogContainer);
            actionLogItems.Add(item);
            
            var text = item.GetComponent<TextMeshProUGUI>();
            if (text != null)
            {
                text.text = message;
            }
            
            // Scroll to bottom if using scroll view
            var scrollRect = actionLogContainer.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 0;
            }
        }
        
        private void ClearActionLog()
        {
            foreach (var item in actionLogItems)
            {
                if (item != null)
                    Destroy(item);
            }
            actionLogItems.Clear();
        }
        
        public void ShowWinner(string playerName, uint amount, string handDescription = "")
        {
            if (winnerPanel != null)
            {
                winnerPanel.SetActive(true);
                
                if (winnerNameText != null)
                    winnerNameText.text = playerName;
                
                if (winnerAmountText != null)
                    winnerAmountText.text = ChipFactory.FormatChipAmount(amount);
                
                if (winnerHandText != null && !string.IsNullOrEmpty(handDescription))
                    winnerHandText.text = handDescription;
                
                StartCoroutine(HideWinnerAfterDelay(5f));
            }
            
            AddActionLogEntry($"{playerName} wins {ChipFactory.FormatChipAmount(amount)}!");
        }
        
        private IEnumerator HideWinnerAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            HideWinnerDisplay();
        }
        
        private void HideWinnerDisplay()
        {
            if (winnerPanel != null)
                winnerPanel.SetActive(false);
        }
        
        public void ResetTable()
        {
            if (tableManager != null)
            {
                tableManager.ClearTable();
            }
            
            UpdateHandInfo(0, "Waiting");
            UpdatePot(0);
        }
        
        // Data structure for table info
        private struct TableInfo
        {
            public ulong id;
            public string name;
            public string blinds;
            public string players;
            public uint minBuyIn;
        }
    }
}