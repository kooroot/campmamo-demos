using System.Collections.Generic;
using UnityEngine;

namespace TexasHoldem
{
    public static class ChipFactory
    {
        private static GameObject chipPrefab;
        private static Dictionary<ChipController.ChipValue, int> chipDistribution;
        
        static ChipFactory()
        {
            LoadResources();
            InitializeChipDistribution();
        }
        
        private static void LoadResources()
        {
            // Load chip prefab
            chipPrefab = Resources.Load<GameObject>("Prefabs/Chip");
            if (chipPrefab == null)
            {
                // Create basic chip if prefab doesn't exist
                chipPrefab = CreateBasicChipPrefab();
            }
        }
        
        private static GameObject CreateBasicChipPrefab()
        {
            GameObject chip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            chip.name = "Chip";
            
            // Scale to chip proportions
            chip.transform.localScale = new Vector3(0.2f, 0.02f, 0.2f);
            
            // Add chip controller
            chip.AddComponent<ChipController>();
            
            // Add value text
            GameObject textObj = new GameObject("ValueText");
            textObj.transform.parent = chip.transform;
            textObj.transform.localPosition = new Vector3(0, 0.011f, 0);
            textObj.transform.localRotation = Quaternion.Euler(90, 0, 0);
            
            TextMesh text = textObj.AddComponent<TextMesh>();
            text.fontSize = 12;
            text.alignment = TextAlignment.Center;
            text.anchor = TextAnchor.MiddleCenter;
            text.characterSize = 0.01f;
            
            return chip;
        }
        
        private static void InitializeChipDistribution()
        {
            // Standard chip distribution for optimal stacking
            chipDistribution = new Dictionary<ChipController.ChipValue, int>
            {
                { ChipController.ChipValue.TenThousand, 10000 },
                { ChipController.ChipValue.FiveThousand, 5000 },
                { ChipController.ChipValue.OneThousand, 1000 },
                { ChipController.ChipValue.FiveHundred, 500 },
                { ChipController.ChipValue.OneHundred, 100 },
                { ChipController.ChipValue.Fifty, 50 },
                { ChipController.ChipValue.TwentyFive, 25 },
                { ChipController.ChipValue.Ten, 10 },
                { ChipController.ChipValue.Five, 5 },
                { ChipController.ChipValue.One, 1 }
            };
        }
        
        public static GameObject CreateChip(ChipController.ChipValue value)
        {
            GameObject chipObj = Object.Instantiate(chipPrefab);
            chipObj.name = $"Chip_{value}";
            
            ChipController controller = chipObj.GetComponent<ChipController>();
            if (controller == null)
            {
                controller = chipObj.AddComponent<ChipController>();
            }
            
            controller.Initialize(value);
            
            return chipObj;
        }
        
        public static List<GameObject> CreateChipStack(uint amount, Vector3 position)
        {
            List<GameObject> chips = new List<GameObject>();
            Dictionary<ChipController.ChipValue, int> breakdown = CalculateChipBreakdown(amount);
            
            float stackHeight = 0;
            float chipHeight = 0.025f; // Height of each chip
            
            foreach (var kvp in breakdown)
            {
                for (int i = 0; i < kvp.Value; i++)
                {
                    GameObject chip = CreateChip(kvp.Key);
                    
                    // Position chip in stack
                    Vector3 chipPos = position + Vector3.up * stackHeight;
                    chip.transform.position = chipPos;
                    
                    // Add slight random rotation for visual variety
                    chip.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                    
                    chips.Add(chip);
                    stackHeight += chipHeight;
                    
                    // Start new stack if too tall
                    if (stackHeight > chipHeight * 10)
                    {
                        stackHeight = 0;
                        position += Vector3.right * 0.25f;
                    }
                }
            }
            
            return chips;
        }
        
        public static Dictionary<ChipController.ChipValue, int> CalculateChipBreakdown(uint amount)
        {
            var breakdown = new Dictionary<ChipController.ChipValue, int>();
            uint remaining = amount;
            
            // Sort chip values in descending order
            var sortedValues = new List<ChipController.ChipValue>
            {
                ChipController.ChipValue.TenThousand,
                ChipController.ChipValue.FiveThousand,
                ChipController.ChipValue.OneThousand,
                ChipController.ChipValue.FiveHundred,
                ChipController.ChipValue.OneHundred,
                ChipController.ChipValue.Fifty,
                ChipController.ChipValue.TwentyFive,
                ChipController.ChipValue.Ten,
                ChipController.ChipValue.Five,
                ChipController.ChipValue.One
            };
            
            foreach (var chipValue in sortedValues)
            {
                int value = (int)chipValue;
                if (remaining >= value)
                {
                    int count = (int)(remaining / value);
                    breakdown[chipValue] = count;
                    remaining -= (uint)(count * value);
                }
            }
            
            return breakdown;
        }
        
        public static List<GameObject> CreateChipAnimation(uint amount, Vector3 startPos, Vector3 endPos, float duration = 1f)
        {
            var chips = CreateChipStack(amount, startPos);
            
            // Animate each chip to the end position
            foreach (var chip in chips)
            {
                var controller = chip.GetComponent<ChipController>();
                if (controller != null)
                {
                    controller.MoveTo(endPos, duration);
                }
            }
            
            return chips;
        }
        
        public static void AnimateChipCollection(List<GameObject> chips, Vector3 targetPos, float duration = 1f)
        {
            if (chips == null) return;
            
            foreach (var chip in chips)
            {
                if (chip != null)
                {
                    var controller = chip.GetComponent<ChipController>();
                    if (controller != null)
                    {
                        controller.MoveTo(targetPos, duration);
                    }
                }
            }
        }
        
        public static uint GetChipStackValue(List<GameObject> chips)
        {
            uint total = 0;
            
            foreach (var chip in chips)
            {
                if (chip != null)
                {
                    var controller = chip.GetComponent<ChipController>();
                    if (controller != null)
                    {
                        total += (uint)controller.Value;
                    }
                }
            }
            
            return total;
        }
        
        public static string FormatChipAmount(uint amount)
        {
            if (amount >= 1000000)
            {
                return $"${amount / 1000000f:F1}M";
            }
            else if (amount >= 1000)
            {
                return $"${amount / 1000f:F1}K";
            }
            else
            {
                return $"${amount}";
            }
        }
    }
}