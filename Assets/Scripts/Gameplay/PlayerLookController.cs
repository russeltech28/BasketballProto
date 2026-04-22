using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class PlayerLookController : MonoBehaviour
    {
        [SerializeField] private Transform yawRoot;
        [SerializeField] private Transform pitchRoot;
        [SerializeField] private float mouseSensitivity = 2.1f;
        [SerializeField] private float minimumPitch = -68f;
        [SerializeField] private float maximumPitch = 78f;

        private float pitch;

        public Transform ViewTransform => pitchRoot;

        private void Awake()
        {
            LockCursor(true);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                LockCursor(true);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                LockCursor(false);
            }

            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E))
            {
                LockCursor(true);
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            var mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity * 10f * Time.deltaTime;
            var mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity * 10f * Time.deltaTime;

            yawRoot.Rotate(Vector3.up, mouseX, Space.World);
            pitch = Mathf.Clamp(pitch - mouseY, minimumPitch, maximumPitch);
            pitchRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private static void LockCursor(bool shouldLock)
        {
            Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !shouldLock;
        }
    }
}
