using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Dojo.Torii;
using Newtonsoft.Json;

namespace TexasHoldem
{
    public class SynchronizationMaster : MonoBehaviour
    {
        [Header("Sync Configuration")]
        [SerializeField] private float syncInterval = 0.5f;
        [SerializeField] private bool autoSync = true;
        
        [Header("Events")]
        public UnityEvent<string, Dictionary<string, object>> OnEventMessage;
        public UnityEvent<string> OnConnectionStatusChanged;
        
        private ToriiClient toriiClient;
        private float lastSyncTime;
        private bool isConnected;
        private Queue<GameEvent> eventQueue;
        
        private void Awake()
        {
            eventQueue = new Queue<GameEvent>();
            OnEventMessage = new UnityEvent<string, Dictionary<string, object>>();
            OnConnectionStatusChanged = new UnityEvent<string>();
        }
        
        private void Start()
        {
            var worldManager = GetComponent<WorldManager>();
            if (worldManager != null)
            {
                toriiClient = worldManager.ToriiClient;
                SubscribeToEvents();
            }
        }
        
        private void Update()
        {
            if (autoSync && Time.time - lastSyncTime > syncInterval)
            {
                ProcessEventQueue();
                lastSyncTime = Time.time;
            }
        }
        
        private void SubscribeToEvents()
        {
            if (toriiClient == null) return;
            
            // Subscribe to all game events
            toriiClient.OnMessage += HandleToriiMessage;
            
            // Subscribe to specific models
            toriiClient.Subscribe(new string[] {
                "Table",
                "Player",
                "Hand",
                "CommunityCards",
                "Pot"
            });
            
            Debug.Log("Subscribed to game events");
        }
        
        private void HandleToriiMessage(string message)
        {
            try
            {
                var gameEvent = ParseGameEvent(message);
                if (gameEvent != null)
                {
                    lock (eventQueue)
                    {
                        eventQueue.Enqueue(gameEvent);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to handle Torii message: {e.Message}");
            }
        }
        
        private GameEvent ParseGameEvent(string message)
        {
            try
            {
                var json = JsonConvert.DeserializeObject<Dictionary<string, object>>(message);
                
                if (json.ContainsKey("event") && json.ContainsKey("data"))
                {
                    return new GameEvent
                    {
                        EventName = json["event"].ToString(),
                        Data = json["data"] as Dictionary<string, object>
                    };
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to parse game event: {e.Message}");
            }
            
            return null;
        }
        
        private void ProcessEventQueue()
        {
            lock (eventQueue)
            {
                while (eventQueue.Count > 0)
                {
                    var gameEvent = eventQueue.Dequeue();
                    ProcessGameEvent(gameEvent);
                }
            }
        }
        
        private void ProcessGameEvent(GameEvent gameEvent)
        {
            Debug.Log($"Processing event: {gameEvent.EventName}");
            
            // Invoke Unity event for other components to handle
            OnEventMessage?.Invoke(gameEvent.EventName, gameEvent.Data);
            
            // Handle specific events
            switch (gameEvent.EventName)
            {
                case "TableCreated":
                    HandleTableCreated(gameEvent.Data);
                    break;
                case "PlayerJoined":
                    HandlePlayerJoined(gameEvent.Data);
                    break;
                case "HandStarted":
                    HandleHandStarted(gameEvent.Data);
                    break;
                case "CardsDealt":
                    HandleCardsDealt(gameEvent.Data);
                    break;
                case "PlayerAction":
                    HandlePlayerAction(gameEvent.Data);
                    break;
                case "CommunityCardsRevealed":
                    HandleCommunityCards(gameEvent.Data);
                    break;
                case "PotWon":
                    HandlePotWon(gameEvent.Data);
                    break;
            }
        }
        
        private void HandleTableCreated(Dictionary<string, object> data)
        {
            var tableId = Convert.ToUInt64(data["table_id"]);
            var maxPlayers = Convert.ToInt32(data["max_players"]);
            var smallBlind = Convert.ToUInt32(data["small_blind"]);
            var bigBlind = Convert.ToUInt32(data["big_blind"]);
            
            Debug.Log($"Table created: ID={tableId}, Max={maxPlayers}, Blinds={smallBlind}/{bigBlind}");
        }
        
        private void HandlePlayerJoined(Dictionary<string, object> data)
        {
            var tableId = Convert.ToUInt64(data["table_id"]);
            var playerAddress = data["player"].ToString();
            var seat = Convert.ToInt32(data["seat"]);
            var chips = Convert.ToUInt32(data["chips"]);
            
            Debug.Log($"Player joined: {playerAddress} at seat {seat} with {chips} chips");
        }
        
        private void HandleHandStarted(Dictionary<string, object> data)
        {
            var handNumber = Convert.ToUInt32(data["hand_number"]);
            var dealerSeat = Convert.ToInt32(data["dealer_seat"]);
            
            Debug.Log($"Hand #{handNumber} started, dealer at seat {dealerSeat}");
        }
        
        private void HandleCardsDealt(Dictionary<string, object> data)
        {
            // Handle hole cards being dealt
            // Note: Cards are encrypted/committed at this stage
            Debug.Log("Cards dealt to players");
        }
        
        private void HandlePlayerAction(Dictionary<string, object> data)
        {
            var player = data["player"].ToString();
            var action = data["action"].ToString();
            var amount = Convert.ToUInt32(data.ContainsKey("amount") ? data["amount"] : 0);
            
            Debug.Log($"Player {player} action: {action} {(amount > 0 ? $"${amount}" : "")}");
        }
        
        private void HandleCommunityCards(Dictionary<string, object> data)
        {
            var phase = data["phase"].ToString();
            var cards = data["cards"] as List<object>;
            
            Debug.Log($"Community cards revealed: {phase}");
        }
        
        private void HandlePotWon(Dictionary<string, object> data)
        {
            var winner = data["winner"].ToString();
            var amount = Convert.ToUInt32(data["amount"]);
            var handRank = data.ContainsKey("hand_rank") ? data["hand_rank"].ToString() : "";
            
            Debug.Log($"Pot won by {winner}: ${amount} with {handRank}");
        }
        
        public void ForceSync()
        {
            ProcessEventQueue();
        }
        
        public bool IsConnected => isConnected;
        
        private void OnDestroy()
        {
            if (toriiClient != null)
            {
                toriiClient.OnMessage -= HandleToriiMessage;
            }
        }
        
        private class GameEvent
        {
            public string EventName { get; set; }
            public Dictionary<string, object> Data { get; set; }
        }
    }
}