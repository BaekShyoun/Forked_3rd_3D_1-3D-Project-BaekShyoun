using UnityEngine;

namespace HareAndTortoise
{
    public class LandmineItem : ExplosiveItem
    {
        [SerializeField] private Material highlightMaterial;

        private Renderer meshRenderer;
        private Material originalMaterial;

        protected override void Awake()
        {
            base.Awake();
            meshRenderer = GetComponent<Renderer>();
            originalMaterial = meshRenderer.sharedMaterial;
        }

        public void SetHighlight(bool isOn)
        {
            meshRenderer.sharedMaterial = isOn ? highlightMaterial : originalMaterial;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (CanExplode == false) return;
            HareController hare = other.GetComponent<HareController>();
            if (hare == null) return;
            
            Explode(hare);
        }
    }
}