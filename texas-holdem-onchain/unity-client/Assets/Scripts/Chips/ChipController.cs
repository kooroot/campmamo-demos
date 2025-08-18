using System.Collections;
using UnityEngine;

namespace TexasHoldem
{
    public class ChipController : MonoBehaviour
    {
        [Header("Chip Configuration")]
        [SerializeField] private ChipValue chipValue;
        [SerializeField] private MeshRenderer chipRenderer;
        [SerializeField] private TextMesh valueText;
        
        [Header("Visual Settings")]
        [SerializeField] private Material chipMaterial;
        [SerializeField] private Color chipColor;
        
        [Header("Animation")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private AnimationCurve moveCurve;
        
        public ChipValue Value => chipValue;
        
        public enum ChipValue
        {
            One = 1,
            Five = 5,
            Ten = 10,
            TwentyFive = 25,
            Fifty = 50,
            OneHundred = 100,
            FiveHundred = 500,
            OneThousand = 1000,
            FiveThousand = 5000,
            TenThousand = 10000
        }
        
        private void Start()
        {
            SetupVisuals();
        }
        
        public void Initialize(ChipValue value)
        {
            chipValue = value;
            SetupVisuals();
        }
        
        private void SetupVisuals()
        {
            // Set chip color based on value
            chipColor = GetChipColor(chipValue);
            
            if (chipRenderer != null)
            {
                if (chipMaterial == null)
                {
                    chipMaterial = new Material(Shader.Find("Standard"));
                }
                chipMaterial.color = chipColor;
                chipRenderer.material = chipMaterial;
            }
            
            // Set value text
            if (valueText != null)
            {
                valueText.text = FormatChipValue(chipValue);
                valueText.color = GetTextColor(chipColor);
            }
        }
        
        private Color GetChipColor(ChipValue value)
        {
            switch (value)
            {
                case ChipValue.One:
                    return Color.white;
                case ChipValue.Five:
                    return Color.red;
                case ChipValue.Ten:
                    return Color.blue;
                case ChipValue.TwentyFive:
                    return Color.green;
                case ChipValue.Fifty:
                    return new Color(1f, 0.5f, 0f); // Orange
                case ChipValue.OneHundred:
                    return Color.black;
                case ChipValue.FiveHundred:
                    return new Color(0.5f, 0f, 0.5f); // Purple
                case ChipValue.OneThousand:
                    return Color.yellow;
                case ChipValue.FiveThousand:
                    return Color.cyan;
                case ChipValue.TenThousand:
                    return Color.magenta;
                default:
                    return Color.gray;
            }
        }
        
        private Color GetTextColor(Color chipColor)
        {
            // Calculate luminance to determine if text should be light or dark
            float luminance = 0.299f * chipColor.r + 0.587f * chipColor.g + 0.114f * chipColor.b;
            return luminance > 0.5f ? Color.black : Color.white;
        }
        
        private string FormatChipValue(ChipValue value)
        {
            int val = (int)value;
            if (val >= 1000)
            {
                return $"{val / 1000}K";
            }
            return val.ToString();
        }
        
        public void MoveTo(Vector3 targetPosition, float duration = 1f)
        {
            StartCoroutine(MoveAnimation(targetPosition, duration));
        }
        
        private IEnumerator MoveAnimation(Vector3 targetPosition, float duration)
        {
            Vector3 startPosition = transform.position;
            float elapsed = 0;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float curveValue = moveCurve != null ? moveCurve.Evaluate(t) : t;
                
                transform.position = Vector3.Lerp(startPosition, targetPosition, curveValue);
                
                // Add slight rotation for visual interest
                transform.Rotate(Vector3.up, 180f * Time.deltaTime);
                
                yield return null;
            }
            
            transform.position = targetPosition;
        }
        
        public void StackOn(ChipController otherChip, float offset = 0.05f)
        {
            if (otherChip != null)
            {
                Vector3 stackPosition = otherChip.transform.position + Vector3.up * offset;
                transform.position = stackPosition;
            }
        }
        
        public void Highlight(bool enable)
        {
            if (chipRenderer != null)
            {
                if (enable)
                {
                    // Add emission for highlight effect
                    chipRenderer.material.EnableKeyword("_EMISSION");
                    chipRenderer.material.SetColor("_EmissionColor", chipColor * 0.5f);
                }
                else
                {
                    chipRenderer.material.DisableKeyword("_EMISSION");
                }
            }
        }
        
        public void AnimateCollection()
        {
            StartCoroutine(CollectionAnimation());
        }
        
        private IEnumerator CollectionAnimation()
        {
            // Scale up slightly
            Vector3 originalScale = transform.localScale;
            transform.localScale = originalScale * 1.2f;
            
            yield return new WaitForSeconds(0.2f);
            
            // Scale back down
            transform.localScale = originalScale;
        }
        
        public void SetTransparency(float alpha)
        {
            if (chipRenderer != null && chipRenderer.material != null)
            {
                Color color = chipRenderer.material.color;
                color.a = alpha;
                chipRenderer.material.color = color;
            }
        }
        
        private void OnMouseEnter()
        {
            Highlight(true);
        }
        
        private void OnMouseExit()
        {
            Highlight(false);
        }
    }
}