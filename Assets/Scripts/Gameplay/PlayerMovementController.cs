using BasketballGameExam.Feedback;
using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovementController : MonoBehaviour
    {
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Transform moveReference;
        [SerializeField] private CameraRigEffects cameraRigEffects;
        [SerializeField] private float walkSpeed = 5.2f;
        [SerializeField] private float sprintSpeed = 6.7f;
        [SerializeField] private float acceleration = 16f;
        [SerializeField] private float gravity = -24f;

        private Vector3 currentPlanarVelocity;
        private float verticalVelocity;

        private void Awake()
        {
            if (characterController == null)
            {
                characterController = GetComponent<CharacterController>();
            }
        }

        private void Update()
        {
            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            var inputMagnitude = Mathf.Clamp01(input.magnitude);
            var speed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed;

            var desiredLocal = new Vector3(input.x, 0f, input.y);
            desiredLocal = desiredLocal.sqrMagnitude > 1f ? desiredLocal.normalized : desiredLocal;

            var desiredWorld = (moveReference.forward * desiredLocal.z) + (moveReference.right * desiredLocal.x);
            desiredWorld.y = 0f;
            desiredWorld *= speed;

            currentPlanarVelocity = Vector3.MoveTowards(currentPlanarVelocity, desiredWorld, acceleration * Time.deltaTime);

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }

            var movement = currentPlanarVelocity + Vector3.up * verticalVelocity;
            characterController.Move(movement * Time.deltaTime);

            if (cameraRigEffects != null)
            {
                cameraRigEffects.SetMoveAmount(inputMagnitude);
            }
        }
    }
}
