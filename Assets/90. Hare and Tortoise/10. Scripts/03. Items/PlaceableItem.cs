using UnityEngine;

namespace HareAndTortoise
{
    // 준비 단계에 사용하는 아이템
    public class PlaceableItem : MonoBehaviour
    {
        [SerializeField] private ItemType type;
        [SerializeField] private Material highlightMaterial;
        
        private Renderer[] renderers;
        private Material[] originalMaterials;

        public ItemType Type => type;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            originalMaterials = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                originalMaterials[i] = renderers[i].sharedMaterial;
        }

        public void SetHighlight(bool isOn)
        {
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterial = isOn ? highlightMaterial : originalMaterials[i];
        }
    }
}