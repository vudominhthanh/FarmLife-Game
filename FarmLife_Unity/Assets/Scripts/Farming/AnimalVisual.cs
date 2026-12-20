using System;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FarmLife.Farming
{
    public class AnimalVisual : MonoBehaviour
    {
        private enum State { Idle, Wander, GoEat, Eat }

        public AnimalResponse Data { get; private set; }
        public event Action<AnimalVisual> Clicked;

        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private Transform visualRoot;
        private Bounds area;
        private float moveSpeed;
        private float hopHeight;
        private float phase;
        private Vector2 lastDirection = Vector2.down;

        private State state = State.Idle;
        private Vector3 target;
        private Vector3 eatSlot;
        private float stateTimer;

        public bool ProductReady
        {
            get
            {
                if (Data == null || string.IsNullOrEmpty(Data.LastProductAt)) return false;
                return DateTimeOffset.TryParse(Data.LastProductAt, out var readyAt)
                       && DateTimeOffset.UtcNow >= readyAt;
            }
        }

        public void Init(AnimalResponse data, Bounds moveArea, Vector3 startPos,
            RuntimeAnimatorController animatorController,
            float speed, float scale, float hop)
        {
            Data = data;
            area = moveArea;
            moveSpeed = speed;
            hopHeight = hop;
            phase = Random.Range(0f, Mathf.PI * 2f);
            transform.position = startPos;

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(transform, false);
            visualGo.transform.localScale = Vector3.one * scale;
            visualRoot = visualGo.transform;
            spriteRenderer = visualGo.AddComponent<SpriteRenderer>();
            animator = visualGo.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            EnterIdle();
        }

        public void SetData(AnimalResponse data) => Data = data;

        public void GoEat(Vector3 slot)
        {
            eatSlot = slot;
            state = State.GoEat;
        }

        private void Update()
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

            stateTimer -= Time.deltaTime;
            switch (state)
            {
                case State.Idle:
                    SetAnimator(false, false);
                    SetHop(0f);
                    if (stateTimer <= 0f) PickNext();
                    break;
                case State.Wander:
                    SetAnimator(true, false);
                    MoveToward(target);
                    SetHop(Mathf.Abs(Mathf.Sin(Time.time * 10f + phase)) * hopHeight);
                    if (Vector3.Distance(transform.position, target) < 0.08f || stateTimer <= 0f)
                        EnterIdle();
                    break;
                case State.GoEat:
                    SetAnimator(true, false);
                    MoveToward(eatSlot);
                    SetHop(Mathf.Abs(Mathf.Sin(Time.time * 10f + phase)) * hopHeight);
                    if (Vector3.Distance(transform.position, eatSlot) < 0.08f)
                    {
                        state = State.Eat;
                        stateTimer = Random.Range(4f, 7f);
                    }
                    break;
                case State.Eat:
                    SetAnimator(false, true);
                    SetHop(Mathf.Abs(Mathf.Sin(Time.time * 6f + phase)) * 0.04f);
                    if (stateTimer <= 0f) EnterIdle();
                    break;
            }

            if (spriteRenderer != null)
                spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) + 10;
        }

        private void PickNext()
        {
            if (Random.value < 0.65f)
            {
                target = RandomPointInArea();
                state = State.Wander;
                stateTimer = Random.Range(3f, 6f);
            }
            else
            {
                EnterIdle();
            }
        }

        private void EnterIdle()
        {
            state = State.Idle;
            stateTimer = Random.Range(1.5f, 4f);
        }

        private void MoveToward(Vector3 destination)
        {
            Vector3 pos = transform.position;
            Vector3 next = Vector3.MoveTowards(pos, destination, moveSpeed * Time.deltaTime);
            next.z = pos.z;
            Vector2 dir = new Vector2(next.x - pos.x, next.y - pos.y);
            if (dir.sqrMagnitude > 0.000001f) lastDirection = dir.normalized;
            transform.position = next;
        }

        private Vector3 RandomPointInArea()
        {
            float margin = 0.3f;
            return new Vector3(
                Random.Range(area.min.x + margin, area.max.x - margin),
                Random.Range(area.min.y + margin, area.max.y - margin),
                transform.position.z);
        }

        private void SetAnimator(bool moving, bool eating)
        {
            if (animator == null) return;
            animator.SetBool("isMoving", moving);
            animator.SetBool("isEating", eating);
            animator.SetFloat("horizontal", lastDirection.x);
            animator.SetFloat("vertical", lastDirection.y);
        }

        private void SetHop(float height)
        {
            if (visualRoot != null)
                visualRoot.localPosition = new Vector3(0f, height, 0f);
        }

        private void OnMouseDown()
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
            Clicked?.Invoke(this);
        }
    }
}