using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TexasHoldem
{
    public class BettingUI : MonoBehaviour
    {
        [Header("Action Buttons")]
        [SerializeField] private Button foldButton;
        [SerializeField] private Button checkButton;
        [SerializeField] private Button callButton;
        [SerializeField] private Button betButton;
        [SerializeField] private Button raiseButton;
        [SerializeField] private Button allInButton;
        
        [Header("Bet Amount Controls")]
        [SerializeField] private Slider betSlider;
        [SerializeField] private TMP_InputField betInput;
        [SerializeField] private TextMeshProUGUI minBetText;
        [SerializeField] private TextMeshProUGUI maxBetText;
        [SerializeField] private TextMeshProUGUI potSizeText;
        
        [Header("Quick Bet Buttons")]
        [SerializeField] private Button halfPotButton;
        [SerializeField] private Button potButton;
        [SerializeField] private Button twoPotButton;
        
        [Header("Player Info")]
        [SerializeField] private TextMeshProUGUI chipCountText;
        [SerializeField] private TextMeshProUGUI currentBetText;
        [SerializeField] private TextMeshProUGUI toCallText;
        
        [Header("Timer")]
        [SerializeField] private Image timerFill;
        [SerializeField] private TextMeshProUGUI timerText;
        
        private GameManager gameManager;
        private uint currentChips = 0;
        private uint currentBet = 0;
        private uint toCall = 0;
        private uint minBet = 0;
        private uint maxBet = 0;
        private uint potSize = 0;
        
        private bool isMyTurn = false;
        private float turnTimer = 30f;
        private float timeRemaining = 30f;
        
        private void Start()
        {
            gameManager = GameManager.Instance;
            SetupButtonListeners();
            SetupSliderListeners();
            DisableActions();
        }
        
        private void SetupButtonListeners()
        {
            foldButton.onClick.AddListener(OnFoldClicked);
            checkButton.onClick.AddListener(OnCheckClicked);
            callButton.onClick.AddListener(OnCallClicked);
            betButton.onClick.AddListener(OnBetClicked);
            raiseButton.onClick.AddListener(OnRaiseClicked);
            allInButton.onClick.AddListener(OnAllInClicked);
            
            halfPotButton.onClick.AddListener(() => SetBetAmount(potSize / 2));
            potButton.onClick.AddListener(() => SetBetAmount(potSize));
            twoPotButton.onClick.AddListener(() => SetBetAmount(potSize * 2));
        }
        
        private void SetupSliderListeners()
        {
            betSlider.onValueChanged.AddListener(OnSliderValueChanged);
            betInput.onEndEdit.AddListener(OnBetInputChanged);
        }
        
        private void Update()
        {
            if (isMyTurn)
            {
                UpdateTimer();
            }
        }
        
        private void UpdateTimer()
        {
            timeRemaining -= Time.deltaTime;
            
            if (timeRemaining <= 0)
            {
                timeRemaining = 0;
                OnTimeOut();
            }
            
            timerFill.fillAmount = timeRemaining / turnTimer;
            timerText.text = Mathf.CeilToInt(timeRemaining).ToString();
            
            // Change color as time runs out
            if (timeRemaining < 10f)
            {
                timerFill.color = Color.Lerp(Color.red, Color.yellow, timeRemaining / 10f);
            }
            else
            {
                timerFill.color = Color.green;
            }
        }
        
        public void SetPlayerTurn(bool myTurn, uint chips, uint bet, uint callAmount, uint minRaise, uint maxRaise, uint pot)
        {
            isMyTurn = myTurn;
            currentChips = chips;
            currentBet = bet;
            toCall = callAmount;
            minBet = minRaise;
            maxBet = Math.Min(maxRaise, chips);
            potSize = pot;
            
            if (myTurn)
            {
                EnableActions();
                timeRemaining = turnTimer;
            }
            else
            {
                DisableActions();
            }
            
            UpdateUI();
        }
        
        private void UpdateUI()
        {
            // Update displays
            chipCountText.text = $"Chips: {currentChips}";
            currentBetText.text = $"Current Bet: {currentBet}";
            toCallText.text = $"To Call: {toCall}";
            potSizeText.text = $"Pot: {potSize}";
            
            // Update slider
            betSlider.minValue = minBet;
            betSlider.maxValue = maxBet;
            betSlider.value = minBet;
            
            minBetText.text = minBet.ToString();
            maxBetText.text = maxBet.ToString();
            betInput.text = minBet.ToString();
            
            // Update button states
            UpdateButtonStates();
        }
        
        private void UpdateButtonStates()
        {
            // Fold is always available
            foldButton.interactable = true;
            
            // Check is only available if no bet to call
            checkButton.gameObject.SetActive(toCall == 0);
            checkButton.interactable = toCall == 0;
            
            // Call is available if there's a bet to call
            callButton.gameObject.SetActive(toCall > 0);
            callButton.interactable = toCall > 0 && currentChips >= toCall;
            
            // Update call button text
            if (toCall > 0)
            {
                var callText = callButton.GetComponentInChildren<TextMeshProUGUI>();
                callText.text = $"Call {toCall}";
            }
            
            // Bet/Raise based on current betting
            bool canBet = toCall == 0;
            betButton.gameObject.SetActive(canBet);
            raiseButton.gameObject.SetActive(!canBet);
            
            betButton.interactable = canBet && currentChips >= minBet;
            raiseButton.interactable = !canBet && currentChips >= (toCall + minBet);
            
            // All-in is always available if have chips
            allInButton.interactable = currentChips > 0;
            
            // Bet controls
            bool canAdjustBet = currentChips >= minBet;
            betSlider.interactable = canAdjustBet;
            betInput.interactable = canAdjustBet;
            halfPotButton.interactable = canAdjustBet && currentChips >= potSize / 2;
            potButton.interactable = canAdjustBet && currentChips >= potSize;
            twoPotButton.interactable = canAdjustBet && currentChips >= potSize * 2;
        }
        
        private void EnableActions()
        {
            gameObject.SetActive(true);
            UpdateButtonStates();
        }
        
        public void DisableActions()
        {
            foldButton.interactable = false;
            checkButton.interactable = false;
            callButton.interactable = false;
            betButton.interactable = false;
            raiseButton.interactable = false;
            allInButton.interactable = false;
            betSlider.interactable = false;
            betInput.interactable = false;
        }
        
        private void OnSliderValueChanged(float value)
        {
            uint betAmount = (uint)Mathf.RoundToInt(value);
            betInput.text = betAmount.ToString();
        }
        
        private void OnBetInputChanged(string input)
        {
            if (uint.TryParse(input, out uint amount))
            {
                amount = (uint)Mathf.Clamp(amount, minBet, maxBet);
                betSlider.value = amount;
                betInput.text = amount.ToString();
            }
        }
        
        private void SetBetAmount(uint amount)
        {
            amount = (uint)Mathf.Clamp(amount, minBet, maxBet);
            betSlider.value = amount;
            betInput.text = amount.ToString();
        }
        
        private async void OnFoldClicked()
        {
            DisableActions();
            await gameManager.Fold();
        }
        
        private async void OnCheckClicked()
        {
            DisableActions();
            await gameManager.Check();
        }
        
        private async void OnCallClicked()
        {
            DisableActions();
            await gameManager.Call();
        }
        
        private async void OnBetClicked()
        {
            uint amount = (uint)betSlider.value;
            DisableActions();
            await gameManager.Bet(amount);
        }
        
        private async void OnRaiseClicked()
        {
            uint amount = (uint)betSlider.value;
            DisableActions();
            await gameManager.Raise(amount);
        }
        
        private async void OnAllInClicked()
        {
            DisableActions();
            await gameManager.AllIn();
        }
        
        private void OnTimeOut()
        {
            // Auto-fold on timeout
            if (toCall == 0)
            {
                OnCheckClicked();
            }
            else
            {
                OnFoldClicked();
            }
        }
        
        public void Reset()
        {
            DisableActions();
            timeRemaining = turnTimer;
            timerFill.fillAmount = 1f;
            timerFill.color = Color.green;
            gameObject.SetActive(false);
        }
        
        public void ShowActionFeedback(string action, uint amount = 0)
        {
            // Show feedback for player action
            string message = action;
            if (amount > 0)
            {
                message += $" ${amount}";
            }
            
            // Create floating text or notification
            Debug.Log($"Player action: {message}");
        }
    }
}