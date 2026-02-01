using Enums;
using UnityEngine;

namespace Character
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CharacterMovement : MonoBehaviour
    {
        private Rigidbody2D rb;
        private CharacterAnimationController characterGfx;

        // =====================================================
        // GLOBAL SFX TRACKING
        // =====================================================

        private static int activeSfxCount = 0;

        // =====================================================
        // SOUND EFFECT (SFX)
        // =====================================================

        [Header("Movement SFX")]
        [SerializeField] private AudioClip walkSFX;
        [SerializeField] private AudioClip swimSFX;
        [SerializeField, Range(0f, 1f)] private float walkVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float swimVolume = 1f;
        [SerializeField, Range(0f, 0.25f)] private float movementSfxThresholdSqr = 0.0001f;

        private AudioSource sfxSource;
        private bool isSwimmingActive = false;
        private bool sfxRegistered = false;

        // =====================================================
        // MOVEMENT STATE (INI KUNCI)
        // =====================================================

        private Vector2 desiredVelocity;

        // =====================================================
        // UNITY LIFECYCLE
        // =====================================================

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            characterGfx = GetComponentInChildren<CharacterAnimationController>();

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.simulated = true;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            SetupSFX();
        }

        private void FixedUpdate()
        {
            rb.velocity = desiredVelocity;
        }

        private void OnDisable()
        {
            UnregisterSFX();
        }

        // =====================================================
        // BACKWARD COMPATIBILITY
        // =====================================================

        public void SetRigidBody2D(Rigidbody2D newRb)
        {
            if (newRb != null)
                rb = newRb;
        }

        public void SetCharacterAnimationController(CharacterAnimationController controller)
        {
            if (controller != null)
                characterGfx = controller;
        }

        // =====================================================
        // AUDIO SETUP
        // =====================================================

        private void SetupSFX()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = true;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.ignoreListenerPause = true;
        }

        // =====================================================
        // CHARACTER MOVEMENT (INPUT → STATE SAJA)
        // =====================================================

        public void SetCharacterVelocity(Vector2 velocity)
        {
            desiredVelocity = velocity;
            HandleMovementSFX(velocity);
        }

        public void SetCharacterDirection(Direction direction)
        {
            if (characterGfx != null)
                characterGfx.ChangeDirection(direction);
        }

        public void SetIsCharacterSwimming(bool isSwimming)
        {
            isSwimmingActive = isSwimming;

            if (characterGfx != null)
                characterGfx.CharacterSwim(isSwimming);
        }

        // =====================================================
        // POSITION & DIRECTION
        // =====================================================

        public Vector2 GETCurrentPosition()
        {
            return rb.position;
        }

        public Direction GETDirectionFromVector(Vector2 distance)
        {
            if (Mathf.Abs(distance.x) > Mathf.Abs(distance.y))
            {
                if (distance.x > 0.01f) return Direction.Right;
                if (distance.x < -0.01f) return Direction.Left;
                return Direction.Idle;
            }

            if (distance.y > 0.01f) return Direction.Up;
            if (distance.y < -0.01f) return Direction.Down;
            return Direction.Idle;
        }

        // =====================================================
        // SFX CONTROL
        // =====================================================

        private void HandleMovementSFX(Vector2 velocity)
        {
            if (isSwimmingActive)
            {
                if (velocity.sqrMagnitude > movementSfxThresholdSqr && swimSFX != null)
                    PlayLoopingSFX(swimSFX, swimVolume);
                else
                    StopSFX();
            }
            else
            {
                if (velocity.sqrMagnitude > movementSfxThresholdSqr && walkSFX != null)
                    PlayLoopingSFX(walkSFX, walkVolume);
                else
                    StopSFX();
            }
        }

        private void PlayLoopingSFX(AudioClip clip, float volume)
        {
            if (clip == null)
                return;

            if (sfxSource.clip == clip && sfxSource.isPlaying)
                return;

            sfxSource.clip = clip;
            sfxSource.volume = volume;
            sfxSource.Play();

            RegisterSFX();
        }

        private void StopSFX()
        {
            if (!sfxSource.isPlaying)
                return;

            sfxSource.Stop();
            sfxSource.clip = null;

            UnregisterSFX();
        }

        private void RegisterSFX()
        {
            if (sfxRegistered)
                return;

            activeSfxCount++;
            sfxRegistered = true;
        }

        private void UnregisterSFX()
        {
            if (!sfxRegistered)
                return;

            activeSfxCount = Mathf.Max(0, activeSfxCount - 1);
            sfxRegistered = false;
        }
    }
}
