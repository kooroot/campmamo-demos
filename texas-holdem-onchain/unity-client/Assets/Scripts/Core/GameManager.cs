using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Dojo;
using Dojo.Starknet;
using Dojo.Torii;

namespace TexasHoldem
{
    public class GameManager : MonoBehaviour
    {
        private static GameManager _instance;
        public static GameManager Instance => _instance;

        [Header("Dojo Configuration")]
        [SerializeField] private string rpcUrl = "http://localhost:5050";
        [SerializeField] private string toriiUrl = "http://localhost:8080";
        [SerializeField] private string worldAddress = "0x047d8818083ce65727ab2cb8f2ee8ad740e914ebb5779a84042f61248d279ea0";
        [SerializeField] private string actionsAddress = "0x0";
        
        [Header("Game State")]
        [SerializeField] private TableManager currentTable;
        [SerializeField] private PlayerManager localPlayer;
        [SerializeField] private List<PlayerManager> allPlayers;
        
        [Header("UI References")]
        [SerializeField] private UIManager uiManager;
        [SerializeField] private TableUI tableUI;
        [SerializeField] private BettingUI bettingUI;
        
        // Dojo components
        private WorldManager worldManager;
        private SynchronizationMaster syncMaster;
        private Account playerAccount;
        private BurnerManager burnerManager;
        private JsonRpcClient provider;
        
        // Game state
        private ulong currentTableId;
        private uint currentHandNumber;
        private GamePhase currentPhase;
        private bool isInHand;
        
        public enum GamePhase
        {
            Waiting,
            PreFlop,
            Flop,
            Turn,
            River,
            Showdown
        }
        
        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private async void Start()
        {
            try
            {
                // Initialize Dojo connection
                await InitializeDojo();
                
                // Setup UI
                uiManager.Initialize();
                
                // Subscribe to events
                SubscribeToEvents();
                
                Debug.Log("Game Manager initialized successfully");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to initialize Game Manager: {e.Message}");
                uiManager.ShowError("Failed to connect to game server");
            }
        }
        
        private async Task InitializeDojo()
        {
            // Initialize provider
            provider = new JsonRpcClient(rpcUrl);
            
            // Initialize world manager
            worldManager = GetComponent<WorldManager>();
            if (worldManager == null)
            {
                worldManager = gameObject.AddComponent<WorldManager>();
            }
            
            // Initialize synchronization
            syncMaster = GetComponent<SynchronizationMaster>();
            if (syncMaster == null)
            {
                syncMaster = gameObject.AddComponent<SynchronizationMaster>();
            }
            
            // Setup burner manager for accounts
            var masterPrivateKey = PlayerPrefs.GetString("MasterPrivateKey", "");
            var masterAddress = PlayerPrefs.GetString("MasterAddress", "");
            
            if (!string.IsNullOrEmpty(masterPrivateKey))
            {
                var masterAccount = new Account(
                    provider,
                    new SigningKey(masterPrivateKey),
                    new FieldElement(masterAddress)
                );
                
                burnerManager = new BurnerManager(provider, masterAccount);
                playerAccount = await burnerManager.DeployBurner();
                
                Debug.Log($"Player account created: {playerAccount.Address.Hex()}");
            }
        }
        
        private void SubscribeToEvents()
        {
            if (syncMaster != null)
            {
                syncMaster.OnEventMessage.AddListener(HandleGameEvent);
            }
        }
        
        private void HandleGameEvent(string eventName, Dictionary<string, object> eventData)
        {
            switch (eventName)
            {
                case "TableCreated":
                    HandleTableCreated(eventData);
                    break;
                case "PlayerJoined":
                    HandlePlayerJoined(eventData);
                    break;
                case "HandStarted":
                    HandleHandStarted(eventData);
                    break;
                case "PlayerAction":
                    HandlePlayerAction(eventData);
                    break;
                case "PotWon":
                    HandlePotWon(eventData);
                    break;
            }
        }
        
        // Table Management
        public async Task CreateTable(TableConfig config)
        {
            try
            {
                var tx = await CallContract("create_table", new object[] {
                    config.maxPlayers,
                    config.smallBlind,
                    config.bigBlind,
                    config.minBuyIn,
                    config.maxBuyIn
                });
                
                await tx.Wait();
                uiManager.ShowNotification("Table created successfully!");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to create table: {e.Message}");
                uiManager.ShowError("Failed to create table");
            }
        }
        
        public async Task JoinTable(ulong tableId, uint seat, uint buyIn)
        {
            try
            {
                currentTableId = tableId;
                
                var tx = await CallContract("join_table", new object[] {
                    tableId,
                    seat,
                    buyIn
                });
                
                await tx.Wait();
                
                // Update local state
                localPlayer.SetSeat(seat);
                localPlayer.SetChips(buyIn);
                
                uiManager.ShowNotification("Joined table successfully!");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to join table: {e.Message}");
                uiManager.ShowError("Failed to join table");
            }
        }
        
        public async Task LeaveTable()
        {
            try
            {
                var tx = await CallContract("leave_table", new object[] {
                    currentTableId
                });
                
                await tx.Wait();
                
                // Reset local state
                currentTableId = 0;
                isInHand = false;
                
                uiManager.ShowNotification("Left table");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to leave table: {e.Message}");
            }
        }
        
        // Game Actions
        public async Task StartHand()
        {
            try
            {
                var tx = await CallContract("start_hand", new object[] {
                    currentTableId
                });
                
                await tx.Wait();
                isInHand = true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to start hand: {e.Message}");
                uiManager.ShowError("Failed to start hand");
            }
        }
        
        public async Task CommitHoleCards(string commitment)
        {
            try
            {
                var tx = await CallContract("commit_hole_cards", new object[] {
                    currentTableId,
                    commitment
                });
                
                await tx.Wait();
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to commit hole cards: {e.Message}");
            }
        }
        
        public async Task RevealHoleCards(Card card1, Card card2, string nonce)
        {
            try
            {
                var tx = await CallContract("reveal_hole_cards", new object[] {
                    currentTableId,
                    card1.suit,
                    card1.rank,
                    card2.suit,
                    card2.rank,
                    nonce
                });
                
                await tx.Wait();
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to reveal hole cards: {e.Message}");
            }
        }
        
        // Betting Actions
        public async Task Fold()
        {
            try
            {
                var tx = await CallContract("fold", new object[] { currentTableId });
                await tx.Wait();
                
                localPlayer.SetFolded(true);
                bettingUI.DisableActions();
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to fold: {e.Message}");
            }
        }
        
        public async Task Check()
        {
            try
            {
                var tx = await CallContract("check", new object[] { currentTableId });
                await tx.Wait();
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to check: {e.Message}");
            }
        }
        
        public async Task Call()
        {
            try
            {
                var tx = await CallContract("call", new object[] { currentTableId });
                await tx.Wait();
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to call: {e.Message}");
            }
        }
        
        public async Task Bet(uint amount)
        {
            try
            {
                var tx = await CallContract("bet", new object[] { 
                    currentTableId,
                    amount
                });
                await tx.Wait();
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to bet: {e.Message}");
            }
        }
        
        public async Task Raise(uint amount)
        {
            try
            {
                var tx = await CallContract("raise_bet", new object[] { 
                    currentTableId,
                    amount
                });
                await tx.Wait();
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to raise: {e.Message}");
            }
        }
        
        public async Task AllIn()
        {
            try
            {
                var tx = await CallContract("all_in", new object[] { currentTableId });
                await tx.Wait();
                
                localPlayer.SetAllIn(true);
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to go all-in: {e.Message}");
            }
        }
        
        // Community Cards
        public async Task RevealFlop()
        {
            if (currentPhase != GamePhase.PreFlop) return;
            
            try
            {
                var tx = await CallContract("reveal_flop", new object[] { currentTableId });
                await tx.Wait();
                
                currentPhase = GamePhase.Flop;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to reveal flop: {e.Message}");
            }
        }
        
        public async Task RevealTurn()
        {
            if (currentPhase != GamePhase.Flop) return;
            
            try
            {
                var tx = await CallContract("reveal_turn", new object[] { currentTableId });
                await tx.Wait();
                
                currentPhase = GamePhase.Turn;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to reveal turn: {e.Message}");
            }
        }
        
        public async Task RevealRiver()
        {
            if (currentPhase != GamePhase.Turn) return;
            
            try
            {
                var tx = await CallContract("reveal_river", new object[] { currentTableId });
                await tx.Wait();
                
                currentPhase = GamePhase.River;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to reveal river: {e.Message}");
            }
        }
        
        public async Task Showdown()
        {
            try
            {
                var tx = await CallContract("showdown", new object[] { currentTableId });
                await tx.Wait();
                
                currentPhase = GamePhase.Showdown;
                isInHand = false;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to showdown: {e.Message}");
            }
        }
        
        // Event Handlers
        private void HandleTableCreated(Dictionary<string, object> data)
        {
            var tableId = Convert.ToUInt64(data["table_id"]);
            Debug.Log($"Table created: {tableId}");
            tableUI.RefreshTableList();
        }
        
        private void HandlePlayerJoined(Dictionary<string, object> data)
        {
            var tableId = Convert.ToUInt64(data["table_id"]);
            var player = data["player"] as string;
            var seat = Convert.ToUInt32(data["seat"]);
            var chips = Convert.ToUInt32(data["chips"]);
            
            if (tableId == currentTableId)
            {
                tableUI.AddPlayer(player, seat, chips);
            }
        }
        
        private void HandleHandStarted(Dictionary<string, object> data)
        {
            currentHandNumber = Convert.ToUInt32(data["hand_number"]);
            var dealerSeat = Convert.ToUInt32(data["dealer_seat"]);
            
            currentPhase = GamePhase.PreFlop;
            tableUI.SetDealerButton(dealerSeat);
            tableUI.StartNewHand();
        }
        
        private void HandlePlayerAction(Dictionary<string, object> data)
        {
            var player = data["player"] as string;
            var action = data["action"] as string;
            var amount = Convert.ToUInt32(data["amount"]);
            
            tableUI.ShowPlayerAction(player, action, amount);
        }
        
        private void HandlePotWon(Dictionary<string, object> data)
        {
            var winner = data["winner"] as string;
            var amount = Convert.ToUInt32(data["amount"]);
            
            tableUI.ShowWinner(winner, amount);
            StartCoroutine(ResetForNextHand());
        }
        
        private IEnumerator ResetForNextHand()
        {
            yield return new WaitForSeconds(5f);
            
            currentPhase = GamePhase.Waiting;
            tableUI.ResetTable();
            bettingUI.Reset();
        }
        
        // Utility
        private async Task<Transaction> CallContract(string method, object[] args)
        {
            if (playerAccount == null)
            {
                throw new Exception("Player account not initialized");
            }
            
            // Build the contract call
            var contractCall = new ContractCall
            {
                ContractAddress = actionsAddress,
                EntryPoint = method,
                Calldata = args
            };
            
            // Execute the transaction
            return await playerAccount.Execute(contractCall);
        }
        
        // Getters
        public bool IsInHand => isInHand;
        public GamePhase CurrentPhase => currentPhase;
        public ulong CurrentTableId => currentTableId;
        public string LocalPlayerAddress => playerAccount?.Address.Hex();
    }
    
    [Serializable]
    public class TableConfig
    {
        public uint maxPlayers = 6;
        public uint smallBlind = 10;
        public uint bigBlind = 20;
        public uint minBuyIn = 400;
        public uint maxBuyIn = 2000;
    }
}