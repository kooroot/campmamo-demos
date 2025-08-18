using UnityEngine;
using System.Collections.Generic;

namespace TexasHoldem
{
    public static class CardFactory
    {
        private static GameObject cardPrefab;
        private static Dictionary<string, Sprite> cardSprites;
        private static Material cardBackMaterial;
        private static Dictionary<Suit, Material> suitMaterials;
        
        static CardFactory()
        {
            LoadResources();
        }
        
        private static void LoadResources()
        {
            // Load card prefab
            cardPrefab = Resources.Load<GameObject>("Prefabs/Card");
            if (cardPrefab == null)
            {
                // Create basic card if prefab doesn't exist
                cardPrefab = CreateBasicCardPrefab();
            }
            
            // Load card back material
            cardBackMaterial = Resources.Load<Material>("Materials/CardBack");
            
            // Load suit materials
            suitMaterials = new Dictionary<Suit, Material>
            {
                { Suit.Spades, Resources.Load<Material>("Materials/Suits/Spades") },
                { Suit.Hearts, Resources.Load<Material>("Materials/Suits/Hearts") },
                { Suit.Diamonds, Resources.Load<Material>("Materials/Suits/Diamonds") },
                { Suit.Clubs, Resources.Load<Material>("Materials/Suits/Clubs") }
            };
            
            // Load card sprites if using 2D cards
            LoadCardSprites();
        }
        
        private static GameObject CreateBasicCardPrefab()
        {
            GameObject card = GameObject.CreatePrimitive(PrimitiveType.Quad);
            card.name = "Card";
            
            // Scale to card proportions (2.5:3.5 ratio)
            card.transform.localScale = new Vector3(0.7f, 1f, 0.01f);
            
            // Add card controller
            card.AddComponent<CardController>();
            
            // Create front and back renderers
            GameObject front = GameObject.CreatePrimitive(PrimitiveType.Quad);
            front.name = "Front";
            front.transform.parent = card.transform;
            front.transform.localPosition = new Vector3(0, 0, -0.01f);
            front.transform.localScale = Vector3.one;
            
            GameObject back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            back.name = "Back";
            back.transform.parent = card.transform;
            back.transform.localPosition = new Vector3(0, 0, 0.01f);
            back.transform.localScale = Vector3.one;
            back.transform.localRotation = Quaternion.Euler(0, 180, 0);
            
            // Add rank text
            GameObject rankObj = new GameObject("RankText");
            rankObj.transform.parent = front.transform;
            rankObj.transform.localPosition = new Vector3(-0.3f, 0.3f, -0.01f);
            TextMesh rankText = rankObj.AddComponent<TextMesh>();
            rankText.fontSize = 24;
            rankText.alignment = TextAlignment.Center;
            rankText.anchor = TextAnchor.MiddleCenter;
            
            // Add suit display
            GameObject suitObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            suitObj.name = "SuitDisplay";
            suitObj.transform.parent = front.transform;
            suitObj.transform.localPosition = new Vector3(0, 0, -0.01f);
            suitObj.transform.localScale = new Vector3(0.3f, 0.3f, 1f);
            
            return card;
        }
        
        private static void LoadCardSprites()
        {
            cardSprites = new Dictionary<string, Sprite>();
            
            // Load all card sprites from Resources/Sprites/Cards/
            Sprite[] sprites = Resources.LoadAll<Sprite>("Sprites/Cards");
            foreach (var sprite in sprites)
            {
                cardSprites[sprite.name] = sprite;
            }
        }
        
        public static GameObject CreateCard(Card card)
        {
            GameObject cardObj = Object.Instantiate(cardPrefab);
            cardObj.name = $"Card_{card}";
            
            CardController controller = cardObj.GetComponent<CardController>();
            if (controller == null)
            {
                controller = cardObj.AddComponent<CardController>();
            }
            
            controller.Initialize(card, false);
            
            return cardObj;
        }
        
        public static GameObject CreateCard(Suit suit, int rank)
        {
            return CreateCard(new Card(suit, rank));
        }
        
        public static List<GameObject> CreateDeck()
        {
            List<GameObject> deck = new List<GameObject>();
            
            foreach (Suit suit in System.Enum.GetValues(typeof(Suit)))
            {
                for (int rank = 2; rank <= 14; rank++)
                {
                    deck.Add(CreateCard(suit, rank));
                }
            }
            
            return deck;
        }
        
        public static Sprite GetCardSprite(Card card)
        {
            string spriteName = GetCardSpriteName(card);
            
            if (cardSprites != null && cardSprites.ContainsKey(spriteName))
            {
                return cardSprites[spriteName];
            }
            
            return null;
        }
        
        private static string GetCardSpriteName(Card card)
        {
            string rankStr = card.rank switch
            {
                11 => "J",
                12 => "Q",
                13 => "K",
                14 => "A",
                _ => card.rank.ToString()
            };
            
            string suitStr = card.suit switch
            {
                Suit.Spades => "S",
                Suit.Hearts => "H",
                Suit.Diamonds => "D",
                Suit.Clubs => "C",
                _ => ""
            };
            
            return $"{rankStr}{suitStr}";
        }
        
        public static Material GetSuitMaterial(Suit suit)
        {
            if (suitMaterials != null && suitMaterials.ContainsKey(suit))
            {
                return suitMaterials[suit];
            }
            
            // Return default material if specific suit material not found
            return new Material(Shader.Find("Standard"));
        }
        
        public static Material GetCardBackMaterial()
        {
            if (cardBackMaterial != null)
            {
                return cardBackMaterial;
            }
            
            // Create a basic card back material
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = Color.blue;
            return mat;
        }
        
        public static Color GetSuitColor(Suit suit)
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
        
        public static string GetSuitSymbol(Suit suit)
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
        
        public static string GetRankString(int rank)
        {
            return rank switch
            {
                11 => "J",
                12 => "Q", 
                13 => "K",
                14 => "A",
                _ => rank.ToString()
            };
        }
    }
}