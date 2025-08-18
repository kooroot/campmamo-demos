using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace TexasHoldem
{
    public class SeatController : MonoBehaviour
    {
        [Header("Seat Configuration")]
        [SerializeField] private int seatIndex;
        [SerializeField] private bool isOccupied = false;
        
        [Header("Player Info")]
        [SerializeField] private string playerAddress;
        [SerializeField] private uint playerChips;
        [SerializeField] private PlayerManager currentPlayer;
        
        [Header("UI Elements")]
        [SerializeField] private GameObject playerInfoPanel;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI chipsText;
        [SerializeField] private GameObject emptyIndicator;
        [SerializeField] private GameObject highlightRing;
        
        [Header("Card Positions")]
        [SerializeField] private Transform holeCardPos1;
        [SerializeField] private Transform holeCardPos2;
        [SerializeField] private Transform betChipsPosition;
        
        [Header("Visual Effects")]
        [SerializeField] private Material defaultMaterial;
        [SerializeField] private Material highlightMaterial;
        [SerializeField] private MeshRenderer seatRenderer;
        
        private List<CardController> holeCards;
        private List<ChipController> betChips;
        
        public int SeatIndex => seatIndex;
        public bool IsOccupied => isOccupied;
        public string PlayerAddress => playerAddress;
        public PlayerManager CurrentPlayer => currentPlayer;
        
        private void Awake()
        {
            holeCards = new List<CardController>();
            betChips = new List<ChipController>();
            
            if (highlightRing != null)
                highlightRing.SetActive(false);
        }
        
        public void Initialize(int index)
        {
            seatIndex = index;
            UpdateDisplay();
        }
        
        public void SetPlayer(string address, uint chips)
        {
            playerAddress = address;
            playerChips = chips;
            isOccupied = true;
            
            // Create player manager if needed
            if (currentPlayer == null)
            {
                GameObject playerObj = new GameObject($"Player_{seatIndex}");
                playerObj.transform.parent = transform;
                playerObj.transform.localPosition = Vector3.zero;
                currentPlayer = playerObj.AddComponent<PlayerManager>();
            }
            
            // Initialize player
            string playerName = $"Player {seatIndex + 1}";
            bool isLocal = CheckIfLocalPlayer(address);
            currentPlayer.Initialize(address, playerName, chips, seatIndex, isLocal);
            
            UpdateDisplay();
        }
        
        private bool CheckIfLocalPlayer(string address)
        {
            // Check if this is the local player's address
            // This would typically come from the GameManager
            return GameManager.Instance != null && 
                   GameManager.Instance.LocalPlayerAddress == address;
        }
        
        public void ClearPlayer()
        {
            if (currentPlayer != null)
            {
                currentPlayer.ClearHand();
                Destroy(currentPlayer.gameObject);
                currentPlayer = null;
            }
            
            playerAddress = "";
            playerChips = 0;
            isOccupied = false;
            
            ClearHoleCards();
            ClearBetChips();
            UpdateDisplay();
        }
        
        private void UpdateDisplay()
        {
            if (playerInfoPanel != null)
            {
                playerInfoPanel.SetActive(isOccupied);
            }
            
            if (emptyIndicator != null)
            {
                emptyIndicator.SetActive(!isOccupied);
            }
            
            if (isOccupied)
            {
                if (nameText != null)
                {
                    nameText.text = string.IsNullOrEmpty(playerAddress) ? 
                        $"Seat {seatIndex + 1}" : 
                        $"Player {seatIndex + 1}";
                }
                
                if (chipsText != null)
                {
                    chipsText.text = $"${playerChips}";
                }
            }
        }
        
        public void DealHoleCards(Card card1, Card card2, bool showCards = false)
        {
            ClearHoleCards();
            
            if (currentPlayer != null)
            {
                currentPlayer.DealHoleCards(card1, card2, showCards);
            }
            
            // Create visual cards at seat positions
            if (holeCardPos1 != null && holeCardPos2 != null)
            {
                GameObject card1Obj = CardFactory.CreateCard(card1);
                card1Obj.transform.position = holeCardPos1.position;
                card1Obj.transform.rotation = holeCardPos1.rotation;
                
                GameObject card2Obj = CardFactory.CreateCard(card2);
                card2Obj.transform.position = holeCardPos2.position;
                card2Obj.transform.rotation = holeCardPos2.rotation;
                
                var controller1 = card1Obj.GetComponent<CardController>();
                var controller2 = card2Obj.GetComponent<CardController>();
                
                holeCards.Add(controller1);
                holeCards.Add(controller2);
                
                // Reveal if needed
                if (showCards || (currentPlayer != null && currentPlayer.IsLocalPlayer))
                {
                    controller1.RevealCard();
                    controller2.RevealCard();
                }
            }
        }
        
        public void RevealHoleCards()
        {
            foreach (var card in holeCards)
            {
                if (card != null)
                {
                    card.RevealCard();
                }
            }
            
            if (currentPlayer != null)
            {
                currentPlayer.RevealHoleCards();
            }
        }
        
        public void SetBet(uint amount)
        {
            if (currentPlayer != null)
            {
                currentPlayer.SetBet(amount);
            }
            
            // Update visual chips
            CreateBetChips(amount);
        }
        
        private void CreateBetChips(uint amount)
        {
            ClearBetChips();
            
            if (amount > 0 && betChipsPosition != null)
            {
                var chips = ChipFactory.CreateChipStack(amount, betChipsPosition.position);
                foreach (var chip in chips)
                {
                    betChips.Add(chip.GetComponent<ChipController>());
                }
            }
        }
        
        public List<ChipController> CollectBet()
        {
            var collected = new List<ChipController>(betChips);
            betChips.Clear();
            
            if (currentPlayer != null)
            {
                currentPlayer.SetBet(0);
            }
            
            return collected;
        }
        
        public void AddChips(uint amount)
        {
            playerChips += amount;
            
            if (currentPlayer != null)
            {
                currentPlayer.AddChips(amount);
            }
            
            UpdateDisplay();
            
            // Play win animation
            StartCoroutine(WinAnimation());
        }
        
        private IEnumerator WinAnimation()
        {
            // Highlight the seat
            SetHighlight(true);
            
            // Flash chips text
            for (int i = 0; i < 3; i++)
            {
                if (chipsText != null)
                {
                    chipsText.color = Color.yellow;
                    yield return new WaitForSeconds(0.2f);
                    chipsText.color = Color.white;
                    yield return new WaitForSeconds(0.2f);
                }
            }
            
            SetHighlight(false);
        }
        
        public void SetHighlight(bool enabled)
        {
            if (highlightRing != null)
            {
                highlightRing.SetActive(enabled);
            }
            
            if (seatRenderer != null)
            {
                seatRenderer.material = enabled ? highlightMaterial : defaultMaterial;
            }
        }
        
        public void ShowAction(string action, uint amount = 0)
        {
            if (currentPlayer != null)
            {
                currentPlayer.ShowAction(action, amount);
            }
        }
        
        public void SetFolded(bool folded)
        {
            if (currentPlayer != null)
            {
                currentPlayer.SetFolded(folded);
            }
            
            if (folded)
            {
                ClearHoleCards();
            }
        }
        
        public void SetAllIn(bool allIn)
        {
            if (currentPlayer != null)
            {
                currentPlayer.SetAllIn(allIn);
            }
        }
        
        public void ClearHand()
        {
            ClearHoleCards();
            ClearBetChips();
            
            if (currentPlayer != null)
            {
                currentPlayer.ClearHand();
            }
        }
        
        private void ClearHoleCards()
        {
            foreach (var card in holeCards)
            {
                if (card != null)
                {
                    Destroy(card.gameObject);
                }
            }
            holeCards.Clear();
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
        
        private void OnMouseEnter()
        {
            if (isOccupied && playerInfoPanel != null)
            {
                // Show expanded player info
                playerInfoPanel.transform.localScale = Vector3.one * 1.1f;
            }
        }
        
        private void OnMouseExit()
        {
            if (playerInfoPanel != null)
            {
                playerInfoPanel.transform.localScale = Vector3.one;
            }
        }
        
        private void OnMouseDown()
        {
            if (!isOccupied)
            {
                // Allow player to join this seat
                UIManager.Instance?.ShowJoinSeatDialog(seatIndex);
            }
        }
    }
}