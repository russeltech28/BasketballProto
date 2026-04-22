using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class TrickShotZone : MonoBehaviour
    {
        [SerializeField] private Renderer zoneRenderer;
        [SerializeField] private Color idleColor = new Color(0.2f, 0.95f, 0.4f, 1f);
        [SerializeField] private Color activeColor = new Color(1f, 0.8f, 0.15f, 1f);
        [SerializeField] private float pulseSpeed = 4f;

        private Material instanceMaterial;

        public bool IsPlayerInside { get; private set; }

        private void Awake()
        {
            if (zoneRenderer != null)
            {
                instanceMaterial = zoneRenderer.material;
            }
        }

        private void Update()
        {
            if (instanceMaterial == null)
            {
                return;
            }

            var pulse = 0.5f + (0.5f * Mathf.Sin(Time.time * pulseSpeed));
            var targetColor = IsPlayerInside
                ? Color.Lerp(activeColor, Color.white, pulse * 0.35f)
                : Color.Lerp(idleColor, activeColor, pulse * 0.15f);

            instanceMaterial.color = targetColor;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovementController>() != null)
            {
                IsPlayerInside = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovementController>() != null)
            {
                IsPlayerInside = false;
            }
        }
    }
}
