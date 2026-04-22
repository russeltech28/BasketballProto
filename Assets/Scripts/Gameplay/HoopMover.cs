using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class HoopMover : MonoBehaviour
    {
        [SerializeField] private Transform movingRoot;
        [SerializeField] private float amplitude = 1.35f;
        [SerializeField] private float speed = 1.55f;
        [SerializeField] private float returnSharpness = 4f;

        private Vector3 startLocalPosition;

        public bool IsHeatActive { get; private set; }

        private void Awake()
        {
            if (movingRoot == null)
            {
                movingRoot = transform;
            }

            startLocalPosition = movingRoot.localPosition;
        }

        public void SetHeatActive(bool isActive)
        {
            IsHeatActive = isActive;
        }

        private void Update()
        {
            if (IsHeatActive)
            {
                movingRoot.localPosition = startLocalPosition + (Vector3.right * Mathf.Sin(Time.time * speed) * amplitude);
                return;
            }

            var blend = 1f - Mathf.Exp(-returnSharpness * Time.deltaTime);
            movingRoot.localPosition = Vector3.Lerp(movingRoot.localPosition, startLocalPosition, blend);
        }
    }
}
