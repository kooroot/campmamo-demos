using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace TexasHoldem
{
    public class PlayerManager : MonoBehaviour
    {
        [Header("Player Info")]
        [SerializeField] private string playerAddress;
        [SerializeField] private string playerName;
        [SerializeField] private uint chips;
        [SerializeField] private int seatIndex;
        [SerializeField] private bool isLocalPlayer;
        
        [Header("Current Hand")]
        [SerializeField] private Card holeCard1;
        [SerializeField] private Card holeCard2;
        [SerializeField] private string cardCommitment;
        [SerializeField] private string cardNonce;
        [SerializeField] private uint currentBet;
        [SerializeField] private bool hasFolded;
        [SerializeField] private bool isAllIn;
        
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI chipsText;
        [SerializeField] private TextMeshProUGUI betText;
        [SerializeField] private GameObject foldedOverlay;
        [SerializeField] private GameObject allInIndicator;
        [SerializeField] private GameObject dealerButton;
        
        [Header("Card Positions")]
        [SerializeField] private Transform holeCardPosition1;
        [SerializeField] private Transform holeCardPosition2;
        
        private CardController card1Controller;
        private CardController card2Controller;
        private List<ChipController> betChips;
        private SeatController seat;
        
        public string PlayerAddress => playerAddress;
        public uint Chips => chips;
        public int SeatIndex => seatIndex;
        public bool HasFolded => hasFolded;
        public bool IsAllIn => isAllIn;
        public bool IsLocalPlayer => isLocalPlayer;
        
        private void Awake()
        {
            seat = GetComponent<SeatController>();
            betChips = new List<ChipController>();
        }
        
        public void Initialize(string address, string name, uint initialChips, int seat, bool isLocal = false)
        {
            playerAddress = address;
            playerName = name;
            chips = initialChips;
            seatIndex = seat;
            isLocalPlayer = isLocal;
            
            UpdateUI();
        }
        
        private void UpdateUI()
        {
            if (nameText != null)
            {
                nameText.text = string.IsNullOrEmpty(playerName) ? 
                    $"Player {seatIndex + 1}" : playerName;
            }
            
            if (chipsText != null)
            {
                chipsText.text = $"${chips}";
            }
            
            if (betText != null)
            {
                betText.text = currentBet > 0 ? $"${currentBet}" : "";
                betText.gameObject.SetActive(currentBet > 0);
            }
            
            if (foldedOverlay != null)
            {
                foldedOverlay.SetActive(hasFolded);
            }
            
            if (allInIndicator != null)
            {
                allInIndicator.SetActive(isAllIn);
            }
        }
        
        public void DealHoleCards(Card card1, Card card2, bool showCards = false)
        {
            holeCard1 = card1;
            holeCard2 = card2;
            
            // Create card objects
            if (holeCardPosition1 != null && holeCardPosition2 != null)
            {
                // Create first card
                GameObject card1Obj = CardFactory.CreateCard(card1);
                card1Obj.transform.position = holeCardPosition1.position;
                card1Obj.transform.rotation = holeCardPosition1.rotation;
                card1Controller = card1Obj.GetComponent<CardController>();
                card1Controller.SetHoleCard(true);
                
                // Create second card
                GameObject card2Obj = CardFactory.CreateCard(card2);
                card2Obj.transform.position = holeCardPosition2.position;
                card2Obj.transform.rotation = holeCardPosition2.rotation;
                card2Controller = card2Obj.GetComponent<CardController>();
                card2Controller.SetHoleCard(true);
                
                // Reveal cards if this is local player or showdown
                if (showCards || isLocalPlayer)
                {
                    card1Controller.RevealCard();
                    card2Controller.RevealCard();
                }
            }
            
            // Generate commitment for blockchain
            if (isLocalPlayer)
            {
                GenerateCardCommitment();
            }
        }
        
        private void GenerateCardCommitment()
        {
            // Generate random nonce
            cardNonce = GenerateNonce();
            
            // Create commitment hash
            cardCommitment = CreateCommitmentHash(holeCard1, holeCard2, cardNonce);
            
            // Send commitment to blockchain
            if (isLocalPlayer)
            {
                GameManager.Instance.CommitHoleCards(cardCommitment);
            }
        }
        
        private string GenerateNonce()
        {
            // Generate random 32-byte nonce
            byte[] nonceBytes = new byte[32];
            for (int i = 0; i < 32; i++)
            {
                nonceBytes[i] = (byte)Random.Range(0, 256);
            }
            return System.BitConverter.ToString(nonceBytes).Replace("-", "");
        }
        
        private string CreateCommitmentHash(Card card1, Card card2, string nonce)
        {
            // Simplified hash for demo - in production use proper cryptographic hash
            string cardData = $"{card1.suit}{card1.rank}{card2.suit}{card2.rank}{nonce}";
            return cardData.GetHashCode().ToString("X");
        }
        
        public void RevealHoleCards()
        {
            if (card1Controller != null && card2Controller != null)
            {
                card1Controller.RevealCard();
                card2Controller.RevealCard();
                
                // Send reveal to blockchain if local player
                if (isLocalPlayer && !string.IsNullOrEmpty(cardNonce))
                {
                    GameManager.Instance.RevealHoleCards(holeCard1, holeCard2, cardNonce);
                }
            }
        }
        
        public void SetBet(uint amount)
        {
            currentBet = amount;
            UpdateUI();
            
            // Create visual chips for bet
            if (amount > 0 && seat != null)
            {
                ClearBetChips();
                Vector3 betPosition = transform.position + Vector3.forward * 1f;
                var chips = ChipFactory.CreateChipStack(amount, betPosition);
                
                foreach (var chip in chips)
                {
                    betChips.Add(chip.GetComponent<ChipController>());
                }
            }
        }
        
        public void AddToBet(uint amount)
        {
            SetBet(currentBet + amount);
            chips -= amount;
            UpdateUI();
        }
        
        public List<ChipController> CollectBet()
        {
            var collected = new List<ChipController>(betChips);
            betChips.Clear();
            currentBet = 0;
            UpdateUI();
            return collected;
        }
        
        private void ClearBetChips()
        {
            foreach (var chip in betChips)
            {
                if (chip != null)
                {
                    Destroy(chip.gameObject);
                }
            }
            betChips.Clear();
        }
        
        public void SetFolded(bool folded)
        {
            hasFolded = folded;
            UpdateUI();
            
            // Discard hole cards with animation
            if (folded && card1Controller != null && card2Controller != null)
            {
                card1Controller.AnimateDiscard();
                card2Controller.AnimateDiscard();
                card1Controller = null;
                card2Controller = null;
            }
        }
        
        public void SetAllIn(bool allIn)
        {
            isAllIn = allIn;
            UpdateUI();
        }
        
        public void SetChips(uint amount)
        {
            chips = amount;
            UpdateUI();
        }
        
        public void AddChips(uint amount)
        {
            chips += amount;
            UpdateUI();
            
            // Play win animation
            StartCoroutine(WinAnimation());
        }
        
        private IEnumerator WinAnimation()
        {
            // Flash chips text
            for (int i = 0; i < 3; i++)
            {
                chipsText.color = Color.yellow;
                yield return new WaitForSeconds(0.2f);
                chipsText.color = Color.white;
                yield return new WaitForSeconds(0.2f);
            }
        }
        
        public void SetSeat(int index)
        {
            seatIndex = index;
        }
        
        public void SetDealer(bool isDealer)
        {
            if (dealerButton != null)
            {
                dealerButton.SetActive(isDealer);
            }
        }
        
        public void ClearHand()
        {
            // Clear hole cards
            if (card1Controller != null)
            {
                Destroy(card1Controller.gameObject);
                card1Controller = null;
            }
            
            if (card2Controller != null)
            {
                Destroy(card2Controller.gameObject);
                card2Controller = null;
            }
            
            // Clear bet
            ClearBetChips();
            currentBet = 0;
            
            // Reset flags
            hasFolded = false;
            isAllIn = false;
            cardCommitment = "";
            cardNonce = "";
            
            UpdateUI();
        }
        
        public void ShowAction(string action, uint amount = 0)
        {
            // Create floating action text
            GameObject actionText = new GameObject("ActionText");
            actionText.transform.position = transform.position + Vector3.up * 2f;
            
            TextMeshPro tmp = actionText.AddComponent<TextMeshPro>();
            tmp.text = action;
            if (amount > 0)
            {
                tmp.text += $" ${amount}";
            }
            
            tmp.fontSize = 4;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = GetActionColor(action);
            
            // Animate and destroy
            StartCoroutine(AnimateActionText(actionText));
        }
        
        private Color GetActionColor(string action)
        {
            return action.ToLower() switch
            {
                "fold" => Color.red,
                "check" => Color.white,
                "call" => Color.yellow,
                "bet" or "raise" => Color.green,
                "all in" => Color.magenta,
                _ => Color.white
            };
        }
        
        private IEnumerator AnimateActionText(GameObject actionText)
        {
            float duration = 2f;
            float elapsed = 0;
            Vector3 startPos = actionText.transform.position;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // Move up and fade out
                actionText.transform.position = startPos + Vector3.up * t * 2f;
                
                var tmp = actionText.GetComponent<TextMeshPro>();
                Color color = tmp.color;
                color.a = 1f - t;
                tmp.color = color;
                
                yield return null;
            }
            
            Destroy(actionText);
        }
    }
}