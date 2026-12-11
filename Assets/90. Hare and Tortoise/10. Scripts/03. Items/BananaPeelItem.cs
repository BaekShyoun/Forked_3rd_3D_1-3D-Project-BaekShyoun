using UnityEngine;

namespace HareAndTortoise
{
    public class BananaPeelItem : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            HareController hare = other.GetComponent<HareController>();
            if (hare == null) return;
            if (hare.TrySlip() == false) return;
            Destroy(gameObject);
        }
    }
}