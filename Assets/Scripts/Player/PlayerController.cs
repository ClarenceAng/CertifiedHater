using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CertifiedHater
{
    public enum PlayerState { FreeRoam, Seated, OnComputer, Transition }

    /// <summary>
    /// First-person controller with three states:
    ///  FreeRoam   - WASD / mouse / sprint around the bedroom.
    ///  Seated     - sitting at the desk, can look around and reach desk items. Space stands up.
    ///  OnComputer - camera zoomed onto the monitor, computer UI active. Escape leaves the PC.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("References")]
        [SerializeField] Transform cameraRoot;
        [SerializeField] Camera playerCamera;

        [Header("Movement")]
        [SerializeField] float walkSpeed = 2.3f;
        [SerializeField] float sprintSpeed = 3.8f;
        [SerializeField] float acceleration = 14f;
        [SerializeField] float gravity = -18f;

        [Header("Look")]
        [SerializeField] float baseSensitivity = 0.09f;
        [SerializeField] float pitchLimit = 85f;

        [Header("Heights")]
        [SerializeField] float standingEyeHeight = 1.4f;
        [SerializeField] float seatedEyeHeight = 1.12f;

        [Header("Desk")]
        [SerializeField] Transform seatAnchor;
        [SerializeField] Transform standAnchor;
        [SerializeField] Transform computerViewAnchor;
        [SerializeField] float seatedYawLimit = 115f;
        [SerializeField] float transitionTime = 0.45f;

        [Header("Feel")]
        [SerializeField] float bobAmplitude = 0.035f;
        [SerializeField] float bobFrequency = 9f;
        [SerializeField] float stepDistance = 0.85f;

        CharacterController controller;
        Vector3 horizontalVelocity;
        float verticalVelocity;
        float yaw;
        float pitch;
        float seatYaw;
        float bobTimer;
        float stepAccumulator;
        float currentEyeHeight;
        float shakeTime;
        float shakeDuration;
        float shakeStrength;
        Vector3 shakeOffset;

        public PlayerState State { get; private set; } = PlayerState.FreeRoam;
        public bool IsOnComputer => State == PlayerState.OnComputer;
        public bool IsSeated => State == PlayerState.Seated;
        public bool IsFreeRoam => State == PlayerState.FreeRoam;
        public Camera Camera => playerCamera;
        public Transform SeatAnchor => seatAnchor;

        public event Action<PlayerState> OnStateChanged;

        void Awake()
        {
            Instance = this;
            controller = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            currentEyeHeight = standingEyeHeight;
            ApplyLook();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        static bool GameplayActive => GameManager.Instance == null || GameManager.Instance.IsPlaying;

        /// <summary>Rattle the camera for a moment (e.g. when Mom yells). Works in every player state.</summary>
        public void Shake(float duration, float strength)
        {
            shakeDuration = Mathf.Max(0.01f, duration);
            shakeTime = shakeDuration;
            shakeStrength = strength;
        }

        void Update()
        {
            // Undo last frame's shake offset before anything reads or moves the camera.
            if (shakeOffset != Vector3.zero && playerCamera != null)
            {
                playerCamera.transform.localPosition -= shakeOffset;
                shakeOffset = Vector3.zero;
            }
            if (!GameplayActive) return;
            var kb = Keyboard.current;

            switch (State)
            {
                case PlayerState.FreeRoam:
                    Look(false);
                    Move();
                    break;
                case PlayerState.Seated:
                    Look(true);
                    if (kb != null && kb.spaceKey.wasPressedThisFrame) StandUp();
                    break;
            }
            // OnComputer: Escape leaves the PC (handled by GameManager so it never also opens the pause menu).
        }

        void Look(bool clampToSeat)
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 delta = mouse.delta.ReadValue() * baseSensitivity * GameSettings.MouseSensitivity;
            yaw += delta.x;
            pitch += GameSettings.InvertY ? delta.y : -delta.y;
            pitch = Mathf.Clamp(pitch, -pitchLimit, pitchLimit);
            if (clampToSeat)
                yaw = seatYaw + Mathf.Clamp(Mathf.DeltaAngle(seatYaw, yaw), -seatedYawLimit, seatedYawLimit);
            ApplyLook();
        }

        void ApplyLook()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraRoot != null) cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move()
        {
            var kb = Keyboard.current;
            Vector2 input = Vector2.zero;
            bool sprint = false;
            if (kb != null)
            {
                if (kb.wKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed) input.y -= 1f;
                if (kb.dKey.isPressed) input.x += 1f;
                if (kb.aKey.isPressed) input.x -= 1f;
                sprint = kb.leftShiftKey.isPressed;
            }
            if (input.sqrMagnitude > 1f) input.Normalize();

            float speed = sprint ? sprintSpeed : walkSpeed;
            Vector3 target = (transform.right * input.x + transform.forward * input.y) * speed;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, target, acceleration * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);

            // Head bob + footsteps
            float planarSpeed = new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude;
            float bob = 0f;
            if (controller.isGrounded && planarSpeed > 0.4f)
            {
                bobTimer += Time.deltaTime * bobFrequency * (planarSpeed / walkSpeed);
                bob = Mathf.Sin(bobTimer) * bobAmplitude;
                stepAccumulator += planarSpeed * Time.deltaTime;
                if (stepAccumulator >= stepDistance)
                {
                    stepAccumulator = 0f;
                    AudioManager.PlayAt(SfxId.Footstep, transform.position, 0.6f);
                }
            }
            else
            {
                bobTimer = 0f;
            }
            currentEyeHeight = standingEyeHeight;
            if (cameraRoot != null)
            {
                var lp = cameraRoot.localPosition;
                lp.y = Mathf.Lerp(lp.y, standingEyeHeight + bob, 1f - Mathf.Exp(-20f * Time.deltaTime));
                cameraRoot.localPosition = lp;
            }
        }

        void SetState(PlayerState s)
        {
            State = s;
            OnStateChanged?.Invoke(s);
        }

        // ---------------- Desk / computer transitions ----------------

        public bool CanSit => State == PlayerState.FreeRoam && seatAnchor != null;

        public void SitDown(bool thenUseComputer)
        {
            if (!CanSit) return;
            StartCoroutine(SitRoutine(thenUseComputer));
        }

        IEnumerator SitRoutine(bool thenUseComputer)
        {
            SetState(PlayerState.Transition);
            controller.enabled = false;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            AudioManager.PlayAt(SfxId.ChairSit, seatAnchor.position);

            Vector3 startPos = transform.position;
            Vector3 endPos = seatAnchor.position - Vector3.up * seatedEyeHeight;
            float startYaw = yaw, endYaw = seatAnchor.eulerAngles.y;
            float startPitch = pitch, endPitch = 12f;
            float startEye = cameraRoot.localPosition.y;

            for (float t = 0f; t < 1f; t += Time.deltaTime / transitionTime)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(startPos, endPos, s);
                yaw = Mathf.LerpAngle(startYaw, endYaw, s);
                pitch = Mathf.Lerp(startPitch, endPitch, s);
                SetEye(Mathf.Lerp(startEye, seatedEyeHeight, s));
                ApplyLook();
                yield return null;
            }
            transform.position = endPos;
            yaw = endYaw;
            pitch = endPitch;
            seatYaw = endYaw;
            SetEye(seatedEyeHeight);
            ApplyLook();
            SetState(PlayerState.Seated);

            if (thenUseComputer) yield return EnterComputerRoutine();
        }

        public void StandUp()
        {
            if (State != PlayerState.Seated) return;
            StartCoroutine(StandRoutine());
        }

        IEnumerator StandRoutine()
        {
            SetState(PlayerState.Transition);
            AudioManager.PlayAt(SfxId.ChairStand, transform.position);
            Vector3 startPos = transform.position;
            Vector3 endPos = standAnchor != null ? standAnchor.position : transform.position - transform.forward * 0.7f;
            float startEye = cameraRoot.localPosition.y;
            for (float t = 0f; t < 1f; t += Time.deltaTime / transitionTime)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(startPos, endPos, s);
                SetEye(Mathf.Lerp(startEye, standingEyeHeight, s));
                yield return null;
            }
            transform.position = endPos;
            SetEye(standingEyeHeight);
            controller.enabled = true;
            SetState(PlayerState.FreeRoam);
        }

        public void EnterComputer()
        {
            if (State == PlayerState.FreeRoam) { SitDown(true); return; }
            if (State != PlayerState.Seated) return;
            StartCoroutine(EnterComputerRoutine());
        }

        IEnumerator EnterComputerRoutine()
        {
            SetState(PlayerState.Transition);
            Transform cam = playerCamera.transform;
            Vector3 startPos = cam.position;
            Quaternion startRot = cam.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / transitionTime)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                cam.position = Vector3.Lerp(startPos, computerViewAnchor.position, s);
                cam.rotation = Quaternion.Slerp(startRot, computerViewAnchor.rotation, s);
                yield return null;
            }
            cam.position = computerViewAnchor.position;
            cam.rotation = computerViewAnchor.rotation;
            SetState(PlayerState.OnComputer);
            if (ComputerManager.Instance != null) ComputerManager.Instance.Open();
        }

        public void ExitComputer()
        {
            if (State != PlayerState.OnComputer) return;
            StartCoroutine(ExitComputerRoutine());
        }

        IEnumerator ExitComputerRoutine()
        {
            SetState(PlayerState.Transition);
            if (ComputerManager.Instance != null) ComputerManager.Instance.Close();
            Transform cam = playerCamera.transform;
            Vector3 startPos = cam.localPosition;
            Quaternion startRot = cam.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / transitionTime)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                cam.localPosition = Vector3.Lerp(startPos, Vector3.zero, s);
                cam.localRotation = Quaternion.Slerp(startRot, Quaternion.identity, s);
                yield return null;
            }
            cam.localPosition = Vector3.zero;
            cam.localRotation = Quaternion.identity;
            SetState(PlayerState.Seated);
        }

        void LateUpdate()
        {
            if (shakeTime <= 0f || playerCamera == null || !GameplayActive) return;
            shakeTime -= Time.deltaTime;
            float k = Mathf.Clamp01(shakeTime / shakeDuration) * shakeStrength;
            shakeOffset = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), 0f) * k;
            playerCamera.transform.localPosition += shakeOffset;
        }

        void SetEye(float height)
        {
            currentEyeHeight = height;
            var lp = cameraRoot.localPosition;
            lp.y = height;
            cameraRoot.localPosition = lp;
        }
    }
}
