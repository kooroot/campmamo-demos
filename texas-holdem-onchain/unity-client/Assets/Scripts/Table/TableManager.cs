using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TexasHoldem
{
    public class TableManager : MonoBehaviour
    {
        [Header("Table Configuration")]
        [SerializeField] private Transform tableCenter;
        [SerializeField] private float tableRadius = 3f;
        [SerializeField] private GameObject seatPrefab;
        [SerializeField] private GameObject dealerButtonPrefab;
        
        [Header("Card Positions")]
        [SerializeField] private Transform communityCardArea;
        [SerializeField] private Transform potDisplay;
        [SerializeField] private float cardSpacing = 0.8f;
        
        [Header("Current State")]
        [SerializeField] private List<SeatController> seats;
        [SerializeField] private List<CardController> communityCards;
        [SerializeField] private GameObject dealerButton;
        
        private int maxSeats = 6;
        private int dealerPosition = 0;
        private uint currentPot = 0;
        
        private void Start()
        {
            InitializeTable();
        }
        
        private void InitializeTable()
        {
            // Create seats around the table
            seats = new List<SeatController>();
            
            for (int i = 0; i < maxSeats; i++)
            {
                float angle = (360f / maxSeats) * i - 90f; // Start from top
                float radians = angle * Mathf.Deg2Rad;
                
                Vector3 position = new Vector3(
                    Mathf.Cos(radians) * tableRadius,
                    0,
                    Mathf.Sin(radians) * tableRadius
                );
                
                GameObject seatObj = Instantiate(seatPrefab, position, Quaternion.identity, transform);
                seatObj.name = $"Seat_{i}";
                
                SeatController seat = seatObj.GetComponent<SeatController>();
                seat.Initialize(i);
                seats.Add(seat);
                
                // Make seat face the center
                seatObj.transform.LookAt(tableCenter);
                seatObj.transform.Rotate(0, 180, 0);
            }
            
            // Create dealer button
            if (dealerButtonPrefab != null)
            {
                dealerButton = Instantiate(dealerButtonPrefab, transform);
                dealerButton.SetActive(false);
            }
            
            // Initialize community cards area
            communityCards = new List<CardController>();
        }
        
        public void SetupTable(int maxPlayers)
        {
            // Adjust table for different player counts
            maxSeats = Mathf.Clamp(maxPlayers, 2, 9);
            
            // Disable extra seats
            for (int i = 0; i < seats.Count; i++)
            {
                seats[i].gameObject.SetActive(i < maxSeats);
            }
        }
        
        public void AddPlayer(string playerAddress, int seatIndex, uint chips)
        {
            if (seatIndex >= 0 && seatIndex < seats.Count)
            {
                seats[seatIndex].SetPlayer(playerAddress, chips);
            }
        }
        
        public void RemovePlayer(int seatIndex)
        {
            if (seatIndex >= 0 && seatIndex < seats.Count)
            {
                seats[seatIndex].ClearPlayer();
            }
        }
        
        public void SetDealerButton(int seatIndex)
        {
            dealerPosition = seatIndex;
            
            if (dealerButton != null && seatIndex >= 0 && seatIndex < seats.Count)
            {
                dealerButton.SetActive(true);
                
                // Position dealer button near the dealer's seat
                Vector3 dealerPos = seats[seatIndex].transform.position;
                dealerButton.transform.position = dealerPos + Vector3.up * 0.5f;
            }
        }
        
        public void DealHoleCards(int seatIndex, Card card1, Card card2, bool showCards = false)
        {
            if (seatIndex >= 0 && seatIndex < seats.Count)
            {
                seats[seatIndex].DealHoleCards(card1, card2, showCards);
            }
        }
        
        public void RevealFlop(Card card1, Card card2, Card card3)
        {
            StartCoroutine(RevealFlopAnimation(card1, card2, card3));
        }
        
        private IEnumerator RevealFlopAnimation(Card card1, Card card2, Card card3)
        {
            yield return new WaitForSeconds(0.5f);
            
            // Create and reveal flop cards
            CreateCommunityCard(card1, 0);
            yield return new WaitForSeconds(0.3f);
            
            CreateCommunityCard(card2, 1);
            yield return new WaitForSeconds(0.3f);
            
            CreateCommunityCard(card3, 2);
        }
        
        public void RevealTurn(Card card)
        {
            StartCoroutine(RevealCardAnimation(card, 3));
        }
        
        public void RevealRiver(Card card)
        {
            StartCoroutine(RevealCardAnimation(card, 4));
        }
        
        private IEnumerator RevealCardAnimation(Card card, int position)
        {
            yield return new WaitForSeconds(0.5f);
            CreateCommunityCard(card, position);
        }
        
        private void CreateCommunityCard(Card card, int position)
        {
            Vector3 cardPosition = communityCardArea.position + Vector3.right * (position * cardSpacing);
            
            GameObject cardObj = CardFactory.CreateCard(card);
            cardObj.transform.position = cardPosition;
            cardObj.transform.rotation = Quaternion.Euler(-90, 0, 0);
            
            CardController controller = cardObj.GetComponent<CardController>();
            controller.RevealCard();
            
            communityCards.Add(controller);
        }
        
        public void UpdatePot(uint amount)
        {
            currentPot = amount;
            
            if (potDisplay != null)
            {
                var potText = potDisplay.GetComponentInChildren<TMPro.TextMeshPro>();
                if (potText != null)
                {
                    potText.text = $"Pot: ${amount}";
                }
            }
        }
        
        public void CollectBets()
        {
            StartCoroutine(CollectBetsAnimation());
        }
        
        private IEnumerator CollectBetsAnimation()
        {
            List<ChipController> allChips = new List<ChipController>();
            
            // Collect chips from all seats
            foreach (var seat in seats)
            {
                var chips = seat.CollectBet();
                if (chips != null)
                {
                    allChips.AddRange(chips);
                }
            }
            
            // Animate chips moving to pot
            float duration = 0.5f;
            float elapsed = 0;
            
            List<Vector3> startPositions = new List<Vector3>();
            foreach (var chip in allChips)
            {
                startPositions.Add(chip.transform.position);
            }
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                for (int i = 0; i < allChips.Count; i++)
                {
                    if (allChips[i] != null)
                    {
                        allChips[i].transform.position = Vector3.Lerp(
                            startPositions[i],
                            potDisplay.position,
                            t
                        );
                    }
                }
                
                yield return null;
            }
            
            // Destroy chip objects and update pot display
            foreach (var chip in allChips)
            {
                if (chip != null)
                {
                    Destroy(chip.gameObject);
                }
            }
        }
        
        public void AwardPotToWinner(int seatIndex)
        {
            if (seatIndex >= 0 && seatIndex < seats.Count)
            {
                StartCoroutine(AwardPotAnimation(seatIndex));
            }
        }
        
        private IEnumerator AwardPotAnimation(int seatIndex)
        {
            // Create visual chips at pot location
            List<GameObject> potChips = ChipFactory.CreateChipStack(currentPot, potDisplay.position);
            
            yield return new WaitForSeconds(0.5f);
            
            // Animate chips moving to winner
            Vector3 targetPos = seats[seatIndex].transform.position;
            float duration = 1f;
            float elapsed = 0;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                foreach (var chip in potChips)
                {
                    if (chip != null)
                    {
                        chip.transform.position = Vector3.Lerp(
                            potDisplay.position,
                            targetPos,
                            t
                        );
                    }
                }
                
                yield return null;
            }
            
            // Clean up
            foreach (var chip in potChips)
            {
                Destroy(chip);
            }
            
            // Update winner's chip count
            seats[seatIndex].AddChips(currentPot);
            currentPot = 0;
            UpdatePot(0);
        }
        
        public void ClearTable()
        {
            // Clear community cards
            foreach (var card in communityCards)
            {
                if (card != null)
                {
                    Destroy(card.gameObject);
                }
            }
            communityCards.Clear();
            
            // Clear all seats
            foreach (var seat in seats)
            {
                seat.ClearHand();
            }
            
            // Hide dealer button
            if (dealerButton != null)
            {
                dealerButton.SetActive(false);
            }
            
            // Reset pot
            currentPot = 0;
            UpdatePot(0);
        }
        
        public void HighlightActionSeat(int seatIndex)
        {
            // Clear all highlights
            foreach (var seat in seats)
            {
                seat.SetHighlight(false);
            }
            
            // Highlight current action seat
            if (seatIndex >= 0 && seatIndex < seats.Count)
            {
                seats[seatIndex].SetHighlight(true);
            }
        }
        
        public SeatController GetSeat(int index)
        {
            if (index >= 0 && index < seats.Count)
            {
                return seats[index];
            }
            return null;
        }
        
        public int GetSeatCount()
        {
            return seats.Count;
        }
    }
}