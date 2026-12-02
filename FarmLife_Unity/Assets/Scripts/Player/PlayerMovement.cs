using FarmLife.Core;
using FarmLife.Progression;
using UnityEngine;

namespace FarmLife.Player
{
    /// <summary>
    /// 2D Player movement controller. Preserves Movement.cs.meta GUID compatibility.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float speed = 4.5f;
        [SerializeField] private float runMultiplier = 1.5f;
        [SerializeField] private Animator animator;
        [SerializeField] private Rigidbody2D rb;

        private Vector2 direction;
        private bool isRunning;
        private PlayerProfile profile;

        public Vector2 Direction => direction;
        public bool IsMoving => direction.sqrMagnitude > 0.01f;

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        public void BindProfile(PlayerProfile p) => profile = p;

        public void SetSpeedMultiplier(float multiplier)
        {
            speed = Mathf.Clamp(4.5f * multiplier, 2f, 10f);
        }

        private void Update()
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused)
            {
                direction = Vector2.zero;
                AnimateMovement(direction);
                return;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            direction = new Vector2(horizontal, vertical).normalized;
            isRunning = Input.GetKey(KeyCode.LeftShift) && IsMoving;

            AnimateMovement(direction);
        }

        private void FixedUpdate()
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            float currentSpeed = isRunning ? speed * runMultiplier : speed;
            if (profile != null && profile.Energy.IsExhausted) currentSpeed *= 0.5f;

            rb.MovePosition(rb.position + direction * currentSpeed * Time.fixedDeltaTime);
        }

        private void AnimateMovement(Vector2 dir)
        {
            if (animator == null) return;

            if (dir.magnitude > 0.01f)
            {
                animator.SetBool("isMoving", true);
                animator.SetFloat("horizontal", dir.x);
                animator.SetFloat("vertical", dir.y);
            }
            else
            {
                animator.SetBool("isMoving", false);
            }
        }
    }
}
