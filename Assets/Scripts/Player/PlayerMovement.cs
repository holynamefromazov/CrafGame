using UnityEngine;

public class PlayerMovement : MonoBehaviour, ISaveable
{
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private InputReader _inputReader;
    [Header("Settings")]
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _jumpHeight = 2f;
    [SerializeField] private float _gravity = -9.81f;
    private Vector2 _moveInput;
    private Vector3 _desiredMove;
    private float _verticalVelocity;
    private bool isGrounded => _characterController.isGrounded;

    private void Awake()
    {
        SaveManager.Instance.Register(this);
    }

    private void OnDestroy()
    {
        SaveManager.Instance.Unregister(this);
    }

    private void OnEnable()
    {
        _inputReader.OnMoveEvent += HandleMoveInput;
        _inputReader.OnJumpEvent += HandleJumpInput;
    }

    private void OnDisable()
    {
        _inputReader.OnMoveEvent -= HandleMoveInput;
        _inputReader.OnJumpEvent -= HandleJumpInput;
    }

    private void Update()
    {
        Move(Time.deltaTime);
    }

    private void LateUpdate()
    {
    }

    // Реализация интерфейса
    private void HandleMoveInput(Vector2 moveInput)
    {
        _moveInput = moveInput;
    }

    private void HandleJumpInput()
    {
        if (isGrounded)
        {
            _verticalVelocity = Mathf.Sqrt(-2f * _gravity * _jumpHeight);
        }
    }

    private void Move(float deltaTime)
    {
        _desiredMove = (transform.forward * _moveInput.y) + (transform.right * _moveInput.x);
        if (_desiredMove.magnitude > 1.01f)
        {
            _desiredMove.Normalize();
        }

        _verticalVelocity += _gravity * deltaTime;
        if (isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        _characterController.Move((_desiredMove * _moveSpeed + Vector3.up * _verticalVelocity) * deltaTime);
    }

    public void Save(SaveData data)
    {
        data.playerData.position = (Vector3Serializable)transform.position;
        data.playerData.rotation = (QuaternionSerializable)transform.rotation;
    }

    public void Load(SaveData data)
    {
        transform.position = data.playerData.position.ToVector3();
        transform.rotation = data.playerData.rotation.ToQuaternion();
    }
}
