using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController), typeof(PlayerHealth))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private GameConfig config;
    private CharacterController characterController;
    private PlayerHealth health;
    private Vector3 velocity;
    private Vector3 lastMoveDirection = Vector3.forward;
    private bool dodging;
    private float nextDodgeTime;

    public void Initialize(GameConfig gameConfig) => config = gameConfig;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        health = GetComponent<PlayerHealth>();
    }

    private void Update()
    {
        if (!GameState.IsPlaying || GameState.IsFinished || !health.IsAlive) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        Vector2 input = Vector2.zero;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
        Vector3 direction = new Vector3(input.x, 0f, input.y).normalized;
        if (direction.sqrMagnitude > 0.01f) lastMoveDirection = direction;
        if (keyboard.qKey.wasPressedThisFrame && Time.time >= nextDodgeTime && !dodging)
            StartCoroutine(Dodge());

        Vector3 target = dodging ? lastMoveDirection * config.DodgeSpeed : direction * config.MoveSpeed;
        velocity = Vector3.Lerp(velocity, target, 1f - Mathf.Exp(-config.MovementSharpness * Time.deltaTime));
        characterController.Move(velocity * Time.deltaTime);
        if (velocity.sqrMagnitude > 0.05f) transform.forward = velocity.normalized;
    }

    private IEnumerator Dodge()
    {
        dodging = true;
        nextDodgeTime = Time.time + config.DodgeCooldown;
        health.SetInvulnerable(true);
        yield return new WaitForSeconds(config.DodgeDuration);
        health.SetInvulnerable(false);
        dodging = false;
    }
}
