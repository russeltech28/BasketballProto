using System;
using BasketballGameExam.Core;
using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class Basketball : MonoBehaviour
    {
        [SerializeField] private Rigidbody rigidbodyReference;
        [SerializeField] private float heldFollowSharpness = 24f;
        [SerializeField] private float heldRotationSharpness = 18f;
        [SerializeField] private float minimumImpactImpulse = 0.45f;

        private int defaultLayer;
        private bool hasBeenThrown;

        public event Action<float> Thrown;
        public event Action<ImpactSurfaceType, float> Impacted;
        public event Action<ShotResult> Scored;
        public event Action PickedUp;
        public event Action Respawned;

        public ShotTelemetry Telemetry { get; } = new ShotTelemetry();

        public bool IsHeld { get; private set; }
        public bool HasScoredCurrentShot { get; private set; }
        public float LaunchTime { get; private set; }
        public Rigidbody Body => rigidbodyReference;
        public Vector3 PreviousPhysicsPosition { get; private set; }
        public bool HasActiveShot => hasBeenThrown && !IsHeld;
        public bool HasBeenThrown => hasBeenThrown;
        public float TimeSinceLaunch => hasBeenThrown ? Time.time - LaunchTime : 0f;
        public bool IsSleeping => rigidbodyReference.IsSleeping();

        private void Awake()
        {
            if (rigidbodyReference == null)
            {
                rigidbodyReference = GetComponent<Rigidbody>();
            }

            rigidbodyReference.maxAngularVelocity = 100f;
            defaultLayer = gameObject.layer;
            PreviousPhysicsPosition = transform.position;
            Telemetry.Clear();
        }

        public void Pickup()
        {
            IsHeld = true;
            hasBeenThrown = false;
            HasScoredCurrentShot = false;
            gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            rigidbodyReference.isKinematic = true;
            rigidbodyReference.linearVelocity = Vector3.zero;
            rigidbodyReference.angularVelocity = Vector3.zero;
            PreviousPhysicsPosition = transform.position;

            PickedUp?.Invoke();
        }

        public void UpdateHeldPose(Vector3 targetPosition, Quaternion targetRotation, float deltaTime)
        {
            if (!IsHeld)
            {
                return;
            }

            var positionLerp = 1f - Mathf.Exp(-heldFollowSharpness * deltaTime);
            var rotationLerp = 1f - Mathf.Exp(-heldRotationSharpness * deltaTime);

            transform.position = Vector3.Lerp(transform.position, targetPosition, positionLerp);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationLerp);
        }

        public void Throw(Vector3 velocity, Vector3 angularVelocity, bool launchedFromTrickZone, float releaseStrength01)
        {
            IsHeld = false;
            hasBeenThrown = true;
            HasScoredCurrentShot = false;
            LaunchTime = Time.time;
            Telemetry.BeginNewShot(launchedFromTrickZone);

            gameObject.layer = defaultLayer;
            rigidbodyReference.isKinematic = false;
            rigidbodyReference.linearVelocity = velocity;
            rigidbodyReference.angularVelocity = angularVelocity;
            rigidbodyReference.WakeUp();
            PreviousPhysicsPosition = transform.position;

            Thrown?.Invoke(Mathf.Clamp01(releaseStrength01));
        }

        public void MarkScored(ShotResult result)
        {
            if (HasScoredCurrentShot)
            {
                return;
            }

            HasScoredCurrentShot = true;
            Scored?.Invoke(result);
        }

        public void ResetToSpawn(Transform spawnPoint)
        {
            IsHeld = false;
            hasBeenThrown = false;
            HasScoredCurrentShot = false;
            Telemetry.Clear();

            gameObject.layer = defaultLayer;
            transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

            rigidbodyReference.isKinematic = false;
            rigidbodyReference.linearVelocity = Vector3.zero;
            rigidbodyReference.angularVelocity = Vector3.zero;
            rigidbodyReference.Sleep();
            PreviousPhysicsPosition = transform.position;

            Respawned?.Invoke();
        }

        private void FixedUpdate()
        {
            PreviousPhysicsPosition = transform.position;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsHeld || !hasBeenThrown)
            {
                return;
            }

            var surface = collision.collider.GetComponentInParent<ImpactSurface>();
            var surfaceType = surface != null ? surface.SurfaceType : ImpactSurfaceType.Unknown;
            var feedbackMultiplier = surface != null ? surface.FeedbackMultiplier : 1f;
            Telemetry.RecordSurface(surfaceType);

            var impactStrength = collision.impulse.magnitude / Mathf.Max(0.1f, rigidbodyReference.mass);
            if (impactStrength < minimumImpactImpulse)
            {
                return;
            }

            Impacted?.Invoke(surfaceType, impactStrength * feedbackMultiplier);
        }
    }
}
