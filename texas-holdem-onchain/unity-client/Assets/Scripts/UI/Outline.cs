using UnityEngine;

namespace TexasHoldem
{
    // Simple outline component stub
    public class Outline : MonoBehaviour
    {
        public Color OutlineColor { get; set; } = Color.yellow;
        public float OutlineWidth { get; set; } = 3f;
        
        private void OnDrawGizmos()
        {
            // Simple visual representation in editor
            Gizmos.color = OutlineColor;
            Gizmos.DrawWireCube(transform.position, transform.localScale * 1.1f);
        }
    }
}