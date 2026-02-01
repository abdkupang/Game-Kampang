using UnityEngine;

namespace Enemy
{
    [RequireComponent(typeof(Collider2D))]
    public class AggroRange : MonoBehaviour
    {
        private Collider2D aggroCollider;
        private bool isPlayerInAggroRange;

        private void Awake()
        {
            aggroCollider = GetComponent<Collider2D>();

            // Pastikan collider digunakan sebagai trigger
            if (!aggroCollider.isTrigger)
            {
                aggroCollider.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                isPlayerInAggroRange = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                isPlayerInAggroRange = false;
            }
        }

        public bool IsPlayerInAggroRange()
        {
            return isPlayerInAggroRange;
        }
    }
}
