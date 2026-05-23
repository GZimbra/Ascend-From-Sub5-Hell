using System.Collections;
using Sub5Hell.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Sub5Hell.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private float baseSpeed = 3f;
        [SerializeField] private float inputDeadZone = 0.1f;
        [SerializeField] private Transform aimIndicator;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private AudioClip footstepA;
        [SerializeField] private AudioClip footstepB;
        [SerializeField] private AudioSource footstepSource;
        [SerializeField] private float footstepInterval = 0.35f;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private float animationFramesPerSecond = 14f;
        [SerializeField] private float directionSwitchBias = 0.12f;

        private enum FacingDirection
        {
            Down,
            Up,
            Left,
            Right
        }

        private Rigidbody2D rb;
        private Vector2 input;
        private Vector2 lastDirection = Vector2.down;
        private FacingDirection facingDirection = FacingDirection.Down;
        private Sprite[] downFrames = System.Array.Empty<Sprite>();
        private Sprite[] upFrames = System.Array.Empty<Sprite>();
        private Sprite[] leftFrames = System.Array.Empty<Sprite>();
        private Sprite[] rightFrames = System.Array.Empty<Sprite>();
        private float speedMultiplier = 1f;
        private float footstepTimer;
        private float animationTimer;
        private int animationFrame;
        private bool useFirstFootstep = true;
        private Coroutine speedRoutine;
#if ENABLE_INPUT_SYSTEM
        private InputAction moveAction;
        private bool enabledMoveAction;
        private Vector2 callbackInput;
#endif

        public float CurrentSpeed => baseSpeed * speedMultiplier;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.linearDamping = 0f;
            ConfigureEntityLayer();

            gameplayCamera ??= Camera.main;
            footstepSource ??= GetComponent<AudioSource>();
            bodyRenderer ??= GetComponent<SpriteRenderer>();
            LoadAnimationFrames();
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            moveAction = InputSystem.actions?.FindAction("Player/Move", false)
                ?? InputSystem.actions?.FindAction("Move", false);

            if (moveAction != null && !moveAction.enabled)
            {
                moveAction.Enable();
                enabledMoveAction = true;
            }
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            if (moveAction != null && enabledMoveAction)
            {
                moveAction.Disable();
            }

            enabledMoveAction = false;
            callbackInput = Vector2.zero;
#endif
        }

        private void Update()
        {
            input = ReadMovementInput();
            bool isMoving = input.sqrMagnitude >= inputDeadZone * inputDeadZone && CanMove();

            if (isMoving)
            {
                input = input.normalized;
                lastDirection = SnapToEightDirections(input);
            }
            else
            {
                input = Vector2.zero;
            }

            UpdateSpriteAnimation(isMoving);
            UpdateAimIndicator();
            UpdateFootsteps(isMoving);
        }

        private void FixedUpdate()
        {
            if (!CanMove() || input.sqrMagnitude <= 0.001f)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 velocity = input * CurrentSpeed;
            rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
            rb.linearVelocity = velocity;
        }

#if ENABLE_INPUT_SYSTEM
        public void OnMove(InputValue value)
        {
            callbackInput = value.Get<Vector2>();
        }
#endif

        public void ApplySpeedMultiplier(float multiplier, float duration)
        {
            if (speedRoutine != null)
            {
                StopCoroutine(speedRoutine);
            }

            speedRoutine = StartCoroutine(SpeedRoutine(multiplier, duration));
        }

        public Vector2 GetAimDirection()
        {
            Vector3 mouseWorld = GetMouseWorldPosition();
            Vector2 direction = mouseWorld - transform.position;
            return direction.sqrMagnitude < 0.001f ? Vector2.right : direction.normalized;
        }

        private bool CanMove()
        {
            GameState state = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.PLAYING;
            if (state == GameState.PLAYING || state == GameState.BOSS_FIGHT)
            {
                return true;
            }

            return SceneManager.GetActiveScene().name == "GameScene" && state == GameState.TITLE;
        }

        private Vector2 ReadMovementInput()
        {
            Vector2 move = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            if (callbackInput.sqrMagnitude > 0.001f)
            {
                move = callbackInput;
            }

            if (moveAction != null)
            {
                Vector2 actionMove = moveAction.ReadValue<Vector2>();
                if (actionMove.sqrMagnitude > move.sqrMagnitude)
                {
                    move = actionMove;
                }
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                Vector2 keyboardMove = Vector2.zero;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    keyboardMove.x -= 1f;
                }

                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    keyboardMove.x += 1f;
                }

                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    keyboardMove.y -= 1f;
                }

                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    keyboardMove.y += 1f;
                }

                if (keyboardMove.sqrMagnitude > 0.001f)
                {
                    move = keyboardMove;
                }
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                Vector2 gamepadMove = gamepad.leftStick.ReadValue();
                Vector2 dpadMove = gamepad.dpad.ReadValue();
                if (dpadMove.sqrMagnitude > gamepadMove.sqrMagnitude)
                {
                    gamepadMove = dpadMove;
                }

                if (gamepadMove.sqrMagnitude > move.sqrMagnitude)
                {
                    move = gamepadMove;
                }
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (move.sqrMagnitude <= 0.001f)
            {
                move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            }
#endif

            return move.sqrMagnitude > 1f ? move.normalized : move;
        }

        private static Vector2 SnapToEightDirections(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.001f)
            {
                return Vector2.down;
            }

            float angle = Mathf.Atan2(direction.y, direction.x);
            float snappedAngle = Mathf.Round(angle / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
            return new Vector2(Mathf.Cos(snappedAngle), Mathf.Sin(snappedAngle)).normalized;
        }

        private void UpdateSpriteAnimation(bool isMoving)
        {
            if (bodyRenderer == null)
            {
                return;
            }

            FacingDirection nextDirection = DirectionFromVector(isMoving ? input : lastDirection);
            if (nextDirection != facingDirection)
            {
                facingDirection = nextDirection;
                animationTimer = 0f;
                animationFrame = 0;
            }

            Sprite[] frames = GetFrames(facingDirection);
            if (frames.Length == 0)
            {
                return;
            }

            if (isMoving)
            {
                animationTimer += Time.deltaTime * Mathf.Max(1f, animationFramesPerSecond);
                animationFrame = Mathf.FloorToInt(animationTimer) % frames.Length;
            }
            else
            {
                animationTimer = 0f;
                animationFrame = 0;
            }

            bodyRenderer.sprite = frames[Mathf.Clamp(animationFrame, 0, frames.Length - 1)];
        }

        private FacingDirection DirectionFromVector(Vector2 direction)
        {
            if (direction.y > Mathf.Abs(direction.x) + directionSwitchBias)
            {
                return FacingDirection.Up;
            }

            if (direction.y < -Mathf.Abs(direction.x) - directionSwitchBias)
            {
                return FacingDirection.Down;
            }

            if (direction.x < -directionSwitchBias)
            {
                return FacingDirection.Left;
            }

            if (direction.x > directionSwitchBias)
            {
                return FacingDirection.Right;
            }

            return facingDirection;
        }

        private Sprite[] GetFrames(FacingDirection direction)
        {
            return direction switch
            {
                FacingDirection.Up => upFrames,
                FacingDirection.Left => leftFrames,
                FacingDirection.Right => rightFrames,
                _ => downFrames
            };
        }

        private void LoadAnimationFrames()
        {
            downFrames = LoadDirectionFrames("down");
            upFrames = LoadDirectionFrames("up");
            leftFrames = LoadDirectionFrames("left");
            rightFrames = LoadDirectionFrames("right");

            if (bodyRenderer != null && downFrames.Length > 0)
            {
                bodyRenderer.sprite = downFrames[0];
            }
        }

        private static Sprite[] LoadDirectionFrames(string direction)
        {
            const int expectedFrames = 7;
            Sprite[] frames = new Sprite[expectedFrames];
            int loaded = 0;
            for (int i = 0; i < expectedFrames; i++)
            {
                Sprite frame = Resources.Load<Sprite>($"Sprites/PlayerAnimation/player_{direction}_{i}");
                if (frame == null)
                {
                    continue;
                }

                frames[loaded++] = frame;
            }

            if (loaded == expectedFrames)
            {
                return frames;
            }

            Sprite[] compactFrames = new Sprite[loaded];
            for (int i = 0; i < loaded; i++)
            {
                compactFrames[i] = frames[i];
            }

            return compactFrames;
        }

        private void UpdateAimIndicator()
        {
            if (aimIndicator == null)
            {
                return;
            }

            Vector2 direction = GetAimDirection();
            aimIndicator.position = transform.position + (Vector3)(direction * 0.75f);
            aimIndicator.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private Vector3 GetMouseWorldPosition()
        {
            gameplayCamera ??= Camera.main;
#if ENABLE_INPUT_SYSTEM
            Vector3 mouse = Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero;
#elif ENABLE_LEGACY_INPUT_MANAGER
            Vector3 mouse = Input.mousePosition;
#else
            Vector3 mouse = Vector3.zero;
#endif
            mouse.z = Mathf.Abs(gameplayCamera != null ? gameplayCamera.transform.position.z : -10f);
            return gameplayCamera != null ? gameplayCamera.ScreenToWorldPoint(mouse) : transform.position + Vector3.right;
        }

        private void UpdateFootsteps(bool isMoving)
        {
            if (!isMoving || footstepSource == null)
            {
                footstepTimer = 0f;
                return;
            }

            footstepTimer -= Time.deltaTime;
            if (footstepTimer > 0f)
            {
                return;
            }

            AudioClip clip = useFirstFootstep ? footstepA : footstepB;
            useFirstFootstep = !useFirstFootstep;
            footstepTimer = footstepInterval;
            if (clip != null)
            {
                footstepSource.PlayOneShot(clip);
            }
        }

        private IEnumerator SpeedRoutine(float multiplier, float duration)
        {
            speedMultiplier = Mathf.Max(0.05f, multiplier);
            yield return new WaitForSeconds(duration);
            speedMultiplier = 1f;
            speedRoutine = null;
        }

        private void ConfigureEntityLayer()
        {
            int entityLayer = LayerMask.NameToLayer("Entity");
            if (entityLayer < 0)
            {
                return;
            }

            gameObject.layer = entityLayer;
            Physics2D.IgnoreLayerCollision(entityLayer, entityLayer, true);
        }
    }
}
