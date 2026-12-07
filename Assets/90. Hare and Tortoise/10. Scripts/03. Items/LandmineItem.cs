using UnityEngine;

namespace HareAndTortoise
{
    public class LandmineItem : ExplosiveItem
    {
        private void OnTriggerEnter(Collider other)
        {
            if (CanExplode == false) return;
            HareController hare = other.GetComponent<HareController>();
            if (hare == null) return;
            
            Explode(hare);
        }
    }
}