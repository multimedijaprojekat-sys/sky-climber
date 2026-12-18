using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SkyClimber
{
    /// <summary>
    /// Kretanje igrača: A = levo, D = desno, SPACE = skok.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Kretanje")]
        public float moveSpeed = 7f;
        public float groundAcceleration = 70f;
        public float airAcceleration = 40f;

        [Header("Skok")]
        public float jumpVelocity = 14f;
        [Tooltip("Koliko dugo posle silaska sa ivice još može da se skoči.")]
        public float coyoteTime = 0.1f;
        [Tooltip("Ako se SPACE pritisne malo pre doskoka, skok se ipak izvrši.")]
        public float jumpBufferTime = 0.12f;
        [Tooltip("Pušten SPACE u letu skraćuje skok. 1 = isključeno (uvek pun skok), npr. 0.5 = kratak pritisak daje niži skok.")]
        public float jumpCutMultiplier = 1f;
        public float maxFallSpeed = 20f;

        [Header("Vizuelno")]
        public Transform eyes;

        public enum JumpSoundStyle { Arkadni, Realisticni }

        [Header("Zvuk")]
        [Tooltip("Ugrađeni zvuk skoka: Arkadni (8-bit \"blup + rrri-bit\", kao iz igrice) ili Realisticni (lepljivo \"thwip\" + kreket).")]
        public JumpSoundStyle soundStyle = JumpSoundStyle.Arkadni;
        [Tooltip("Sopstveni zvuk skoka (.wav/.mp3). Ako je prazno, koriste se kreketi iz Resources/Audio (frog_jump_0, 1, 2), a ako ni njih nema, ugrađeni zvuk.")]
        public AudioClip jumpSound;
        [Range(0f, 1f)] public float jumpVolume = 0.5f;

        public bool ControlsEnabled { get; set; } = true;
        public bool IsGrounded { get; private set; }

        Rigidbody2D rb;
        BoxCollider2D col;
        ContactFilter2D groundFilter;
        readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();

        float moveInput;
        float selfVelX;
        float lastGroundedTime = -10f;
        float lastJumpPressedTime = -10f;
        bool jumpReleased;
        MovingPlatform currentPlatform;
        AudioSource audioSource;
        AudioClip[] jumpClips; // jedan se nasumično bira pri svakom skoku

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<BoxCollider2D>();
            groundFilter = new ContactFilter2D { useTriggers = false };

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D zvuk
            if (jumpSound != null) jumpClips = new[] { jumpSound };
            else jumpClips = LoadJumpClips();
            if (jumpClips.Length == 0)
                jumpClips = new[] { soundStyle == JumpSoundStyle.Arkadni
                    ? FrogSoundSynth.CreateArcadeFrogJump()
                    : FrogSoundSynth.CreateFrogJump() };
        }

        // Kreketi iz Resources/Audio: frog_jump_0, frog_jump_1, ...
        static AudioClip[] LoadJumpClips()
        {
            var list = new List<AudioClip>();
            for (int i = 0; ; i++)
            {
                var c = Resources.Load<AudioClip>("Audio/frog_jump_" + i);
                if (c == null) break;
                list.Add(c);
            }
            return list.ToArray();
        }

        void PlayJumpSound()
        {
            if (jumpClips == null || jumpClips.Length == 0 || audioSource == null) return;
            audioSource.pitch = Random.Range(0.95f, 1.05f); // svaki skok malo drugačiji
            audioSource.PlayOneShot(jumpClips[Random.Range(0, jumpClips.Length)], jumpVolume);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (!ControlsEnabled || kb == null || GameMenu.IsOpen) // meni otvoren = tasteri ne pomeraju žabu
            {
                moveInput = 0f;
                return;
            }

            float x = 0f;
            if (kb.aKey.isPressed) x -= 1f;   // A -> levo
            if (kb.dKey.isPressed) x += 1f;   // D -> desno
            moveInput = x;

            if (kb.spaceKey.wasPressedThisFrame) lastJumpPressedTime = Time.time;  // SPACE -> skok
            if (kb.spaceKey.wasReleasedThisFrame) jumpReleased = true;

            if (eyes != null && x != 0f)
                eyes.localPosition = new Vector3(0.12f * Mathf.Sign(x), eyes.localPosition.y, 0f);
        }

        void FixedUpdate()
        {
            CheckGround();

            float dt = Time.fixedDeltaTime;
            Vector2 vel = rb.linearVelocity;
            Vector2 platformVel = (IsGrounded && currentPlatform != null) ? currentPlatform.Velocity : Vector2.zero;

            // Horizontalno kretanje (sopstvena brzina + brzina platforme na kojoj stoji)
            float accel = IsGrounded ? groundAcceleration : airAcceleration;
            selfVelX = Mathf.MoveTowards(selfVelX, moveInput * moveSpeed, accel * dt);
            vel.x = selfVelX + platformVel.x;

            // Skok (sa "coyote time" i baferom)
            bool jumped = false;
            if (Time.time - lastJumpPressedTime <= jumpBufferTime && Time.time - lastGroundedTime <= coyoteTime)
            {
                vel.y = jumpVelocity + Mathf.Max(0f, platformVel.y);
                lastJumpPressedTime = -10f;
                lastGroundedTime = -10f;
                IsGrounded = false;
                jumped = true;
                PlayJumpSound();
            }

            if (jumpReleased && !jumped && vel.y > 0f)
                vel.y *= jumpCutMultiplier;
            jumpReleased = false;

            // Prati platformu koja se spušta, da lik ne "poskakuje"
            if (IsGrounded && !jumped && platformVel.y < 0f)
                vel.y = platformVel.y;

            vel.y = Mathf.Max(vel.y, -maxFallSpeed);
            rb.linearVelocity = vel;
        }

        void CheckGround()
        {
            IsGrounded = false;
            currentPlatform = null;

            int n = col.Cast(Vector2.down, groundFilter, hits, 0.06f, true);
            for (int i = 0; i < n; i++)
            {
                var hit = hits[i];
                if (hit.normal.y < 0.7f) continue;

                var platform = hit.collider.GetComponentInParent<MovingPlatform>();
                float platformUp = platform != null ? Mathf.Max(0f, platform.Velocity.y) : 0f;
                if (rb.linearVelocity.y > platformUp + 0.5f) continue; // još se penje kroz skok

                IsGrounded = true;
                currentPlatform = platform;
                lastGroundedTime = Time.time;

                var falling = hit.collider.GetComponent<FallingPlatform>();
                if (falling != null) falling.Trigger();
                break;
            }
        }

        public void Respawn(Vector3 position)
        {
            transform.position = position;
            rb.position = position;
            rb.linearVelocity = Vector2.zero;
            selfVelX = 0f;
            moveInput = 0f;
            lastJumpPressedTime = -10f;
        }
    }
}
