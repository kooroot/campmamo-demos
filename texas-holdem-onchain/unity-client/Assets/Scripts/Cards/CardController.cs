using System.Collections;
using UnityEngine;

namespace TexasHoldem
{
    public class CardController : MonoBehaviour
    {
        [Header("Card Components")]
        [SerializeField] private MeshRenderer frontRenderer;
        [SerializeField] private MeshRenderer backRenderer;
        [SerializeField] private TextMesh rankText;
        [SerializeField] private MeshRenderer suitRenderer;
        
        [Header("Card Data")]
        [SerializeField] private Card cardData;
        [SerializeField] private bool isRevealed = false;
        [SerializeField] private bool isHoleCard = false;
        
        [Header("Animation")]
        [SerializeField] private float flipDuration = 0.5f;
        [SerializeField] private AnimationCurve flipCurve;
        
        private Quaternion faceDownRotation = Quaternion.Euler(-90, 0, 0);
        private Quaternion faceUpRotation = Quaternion.Euler(90, 0, 0);
        
        public Card CardData => cardData;
        public bool IsRevealed => isRevealed;
        
        private void Start()
        {
            if (!isRevealed)
            {
                ShowBack();
            }
        }
        
        public void Initialize(Card card, bool revealed = false)
        {
            cardData = card;
            isRevealed = revealed;
            
            SetupCardVisuals();
            
            if (revealed)
            {
                ShowFront();
            }
            else
            {
                ShowBack();
            }
        }
        
        private void SetupCardVisuals()
        {
            // Set rank text
            if (rankText != null)
            {
                rankText.text = GetRankString(cardData.rank);
                rankText.color = GetSuitColor(cardData.suit);
            }
            
            // Set suit sprite
            if (suitRenderer != null)
            {
                Material suitMat = GetSuitMaterial(cardData.suit);
                if (suitMat != null)
                {
                    suitRenderer.material = suitMat;
                }
            }
        }
        
        private string GetRankString(int rank)
        {
            switch (rank)
            {
                case 11: return "J";
                case 12: return "Q";
                case 13: return "K";
                case 14: return "A";
                default: return rank.ToString();
            }
        }
        
        private Color GetSuitColor(Suit suit)
        {
            switch (suit)
            {
                case Suit.Hearts:
                case Suit.Diamonds:
                    return Color.red;
                case Suit.Spades:
                case Suit.Clubs:
                    return Color.black;
                default:
                    return Color.black;
            }
        }
        
        private Material GetSuitMaterial(Suit suit)
        {
            // Load suit materials from Resources
            string materialPath = $"Materials/Suits/{suit}";
            return Resources.Load<Material>(materialPath);
        }
        
        public void RevealCard(bool animate = true)
        {
            if (isRevealed) return;
            
            isRevealed = true;
            
            if (animate)
            {
                StartCoroutine(FlipAnimation(true));
            }
            else
            {
                ShowFront();
            }
        }
        
        public void HideCard(bool animate = true)
        {
            if (!isRevealed) return;
            
            isRevealed = false;
            
            if (animate)
            {
                StartCoroutine(FlipAnimation(false));
            }
            else
            {
                ShowBack();
            }
        }
        
        private IEnumerator FlipAnimation(bool reveal)
        {
            float elapsed = 0;
            Quaternion startRotation = transform.rotation;
            Quaternion midRotation = Quaternion.Euler(0, 90, 0);
            Quaternion endRotation = reveal ? faceUpRotation : faceDownRotation;
            
            // First half - rotate to edge
            while (elapsed < flipDuration / 2)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (flipDuration / 2);
                float curveValue = flipCurve.Evaluate(t);
                
                transform.rotation = Quaternion.Lerp(startRotation, midRotation, curveValue);
                yield return null;
            }
            
            // Switch visibility at middle of flip
            if (reveal)
            {
                ShowFront();
            }
            else
            {
                ShowBack();
            }
            
            // Second half - complete rotation
            elapsed = 0;
            while (elapsed < flipDuration / 2)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (flipDuration / 2);
                float curveValue = flipCurve.Evaluate(t);
                
                transform.rotation = Quaternion.Lerp(midRotation, endRotation, curveValue);
                yield return null;
            }
            
            transform.rotation = endRotation;
        }
        
        private void ShowFront()
        {
            if (frontRenderer != null) frontRenderer.enabled = true;
            if (backRenderer != null) backRenderer.enabled = false;
            if (rankText != null) rankText.gameObject.SetActive(true);
            if (suitRenderer != null) suitRenderer.enabled = true;
        }
        
        private void ShowBack()
        {
            if (frontRenderer != null) frontRenderer.enabled = false;
            if (backRenderer != null) backRenderer.enabled = true;
            if (rankText != null) rankText.gameObject.SetActive(false);
            if (suitRenderer != null) suitRenderer.enabled = false;
        }
        
        public void SetHoleCard(bool isHole)
        {
            isHoleCard = isHole;
        }
        
        public void Highlight(bool enable)
        {
            // Add highlight effect
            var outline = GetComponent<Outline>();
            if (outline == null && enable)
            {
                outline = gameObject.AddComponent<Outline>();
                outline.OutlineColor = Color.yellow;
                outline.OutlineWidth = 3f;
            }
            else if (outline != null && !enable)
            {
                Destroy(outline);
            }
        }
        
        public void AnimateDiscard()
        {
            StartCoroutine(DiscardAnimation());
        }
        
        private IEnumerator DiscardAnimation()
        {
            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + Vector3.down * 5f;
            Quaternion startRot = transform.rotation;
            Quaternion endRot = Quaternion.Euler(
                Random.Range(-180, 180),
                Random.Range(-180, 180),
                Random.Range(-180, 180)
            );
            
            float duration = 0.5f;
            float elapsed = 0;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                transform.position = Vector3.Lerp(startPos, endPos, t);
                transform.rotation = Quaternion.Lerp(startRot, endRot, t);
                
                // Fade out
                float alpha = 1f - t;
                SetAlpha(alpha);
                
                yield return null;
            }
            
            Destroy(gameObject);
        }
        
        private void SetAlpha(float alpha)
        {
            if (frontRenderer != null)
            {
                Color color = frontRenderer.material.color;
                color.a = alpha;
                frontRenderer.material.color = color;
            }
            
            if (backRenderer != null)
            {
                Color color = backRenderer.material.color;
                color.a = alpha;
                backRenderer.material.color = color;
            }
        }
    }
    
    [System.Serializable]
    public struct Card
    {
        public Suit suit;
        public int rank; // 2-14 (A = 14)
        
        public Card(Suit s, int r)
        {
            suit = s;
            rank = r;
        }
        
        public override string ToString()
        {
            string rankStr = rank switch
            {
                11 => "J",
                12 => "Q",
                13 => "K",
                14 => "A",
                _ => rank.ToString()
            };
            
            return $"{rankStr}{GetSuitSymbol()}";
        }
        
        private string GetSuitSymbol()
        {
            return suit switch
            {
                Suit.Spades => "♠",
                Suit.Hearts => "♥",
                Suit.Diamonds => "♦",
                Suit.Clubs => "♣",
                _ => ""
            };
        }
    }
    
    public enum Suit
    {
        Spades = 0,
        Hearts = 1,
        Diamonds = 2,
        Clubs = 3
    }
}