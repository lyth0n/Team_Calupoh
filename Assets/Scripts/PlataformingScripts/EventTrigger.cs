using UnityEngine;
using UnityEngine.Events;

namespace Game.Events
{
    [RequireComponent(typeof(Collider2D))]
    public class InspectorEventTrigger2D : MonoBehaviour
    {
        [Header("2D Trigger Filter")]
        [Tooltip("Optional: Only react to Rigidbody2D objects with this tag. Leave empty to allow any Rigidbody2D.")]
        [SerializeField] private string requiredTag = "Player";

        [Tooltip("If enabled, the trigger fires only once.")]
        [SerializeField] private bool triggerOnce = false;

        [Header("Inspector Events")]
        [Tooltip("Link GameObject methods or component functions here in the Inspector.")]
        [SerializeField] private UnityEvent onTriggered = new UnityEvent();

        private bool hasTriggered;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (triggerOnce && hasTriggered)
            {
                return;
            }

            // Ensures the entering collider is associated with a Rigidbody2D (on itself or a parent).
            if (other.attachedRigidbody == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag))
            {
                return;
            }

            hasTriggered = true;
            onTriggered?.Invoke();
        }

        /// <summary>
        /// Allows resetting a one-shot trigger from another script, UI button, or UnityEvent.
        /// </summary>
        public void ResetTrigger()
        {
            hasTriggered = false;
        }

        /// <summary>
        /// Manually invokes all linked Inspector functions.
        /// </summary>
        public void Trigger()
        {
            onTriggered?.Invoke();
        }
    }
}