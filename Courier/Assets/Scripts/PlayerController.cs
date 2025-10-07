using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private CameraController _cameraController;
    [SerializeField] private CharacterTypeController _characterTypeController;
    [SerializeField] private Transform cameraLook;
    
    public Transform CameraLook => cameraLook;
    
    private InputHandler _inputHandler;
    private MovementController _movementController;
    private AnimationController _animationController;
    private StaminaSystem _staminaSystem;
    private StateSyncSystem _stateSyncSystem;
    private StateController _stateController;

    private void Awake()
    {
        _inputHandler = new InputHandler();
        _movementController = new MovementController();
        _animationController = new AnimationController();
        _staminaSystem = new StaminaSystem();
        _stateController = new StateController();
        _stateSyncSystem = new StateSyncSystem();
    }


    private void Start()
    {
        _movementController.Initialize(transform, Camera.main.transform);
        _animationController.Initialize(_animator); 
        _staminaSystem.Initialize();
        _inputHandler.Initialize();
        _stateController.Initialize(this);
        _stateController.ChangeState<IdleState>();
        
        _inputHandler.OnPhoneToggle += _stateController.OnPhoneToggle;
    }

    private void Update()
    {
        _stateController.Update();
        _stateSyncSystem.SendIfChanged(this);
        _animationController.Update();
    }

    private void OnDestroy()
    {
        _inputHandler.OnPhoneToggle -= _stateController.OnPhoneToggle;
    }
    
    public void SetTrasformFormCameraController(GameObject followObject)
    {
        _cameraController.followTransform = followObject;
    }

    public void SetCharacterType(int typeCharacter)
    {
        _characterTypeController.SetCharacterType(typeCharacter);
    }


    // Методы для доступа к системам
    public InputHandler GetInputHandler() => _inputHandler;
    public StaminaSystem GetStaminaSystem() => _staminaSystem;
    public AnimationController GetAnimationController() => _animationController;
    public StateController GetStateController() => _stateController;
    public MovementController GetMovementController() => _movementController;
    public StateSyncSystem GetStateSyncSystem() => _stateSyncSystem;
}

public class InputHandler 
{
    public event Action<bool> OnPhoneToggle;
    private InputSystem_Actions _controls;
    private Vector2 _moveInput;
    private bool _sprintPressed;
    
    public void Initialize()
    {
        _controls = InputManager.Instance?.Controls;
        if (_controls != null)
        {
            _controls.Player.Move.performed += ctx => _moveInput = ctx.ReadValue<Vector2>();
            _controls.Player.Move.canceled += ctx => _moveInput = Vector2.zero;
            _controls.Player.Sprint.performed += ctx => _sprintPressed = true;
            _controls.Player.Sprint.canceled += ctx => _sprintPressed = false;
            _controls.Enable();
        }
        InputManager.Instance.OnOpenPhone += PhoneToggle;
    }

    public Vector2 GetMoveInput() => _moveInput;
    public bool IsSprintPressed() => _sprintPressed;

    private void PhoneToggle(bool isOpen)
    {
        OnPhoneToggle?.Invoke(isOpen);
    }
}

public class MovementController 
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float sprintSpeedMultiplier = 2f;
    public float rotationLerp = 25f;

    private Transform _transform;
    private Transform _camera;

    public void Initialize(Transform transformPlayer, Transform cameraTransform)
    {
        _transform = transformPlayer;
        _camera = cameraTransform;
    }

    public void Move(Vector2 input, bool isSprinting)
    {
        if (input.magnitude < 0.1f) return;
       
        Vector3 forward = _camera.transform.forward;
        Vector3 right = _camera.transform.right;
        forward.y = 0;
        right.y = 0;
        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = forward * input.y + right * input.x;
        moveDirection.Normalize();

        float speed = moveSpeed * (isSprinting ? sprintSpeedMultiplier : 1f);
        Vector3 move = moveDirection * speed * Time.deltaTime;

        _transform.Translate(move, Space.World);

        if (moveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            _transform.rotation = Quaternion.Slerp(_transform.rotation, targetRotation, rotationLerp * Time.deltaTime);
        }
    }
}

public class AnimationController
{
    private Animator _animator;
    private float _currentMoveSpeed = 0f;
    private float _targetMoveSpeed = 0f;
    private float _speedLerpRate = 10f;


    public void Initialize(Animator animator)
    {
        _animator = animator;
    }

    public void SetTargetMoveSpeed(float speed)
    {
        _targetMoveSpeed = speed;
    }

    public void Update()
    {
        _currentMoveSpeed = Mathf.Lerp(_currentMoveSpeed, _targetMoveSpeed, Time.deltaTime * _speedLerpRate);
        _animator.SetFloat("Speed", _currentMoveSpeed);
    }

    public void SetLookingPhone(bool value) => _animator.SetBool("IsLookingPhone", value);
}

public class StaminaSystem 
{
    public float maxStamina = 100f;
    public float sprintStaminaDrainRate = 20f;
    public float staminaRegenRate = 15f;

    private float _currentStamina;

     
    public void Initialize() => _currentStamina = maxStamina;

    public void UpdateStamina(bool isSprintingPressed, bool isMoving)
    {
        if (isSprintingPressed && _currentStamina > 0 && isMoving)
        {
            _currentStamina -= sprintStaminaDrainRate * Time.deltaTime;
            _currentStamina = Mathf.Max(0, _currentStamina);
        }
        else if (_currentStamina < maxStamina && !isMoving)
        {
            _currentStamina += staminaRegenRate * Time.deltaTime;
        }
    }

    public bool ShouldSprint(bool isSprintingPressed, bool isMoving) => isSprintingPressed && isMoving && _currentStamina > 0;

    public float GetStamina() => _currentStamina;
}
public class StateSyncSystem
{
    private float sendInterval = 0.05f;

    private float _lastSendTime;
    private Vector3 _lastSentPosition;

    public void SendIfChanged(PlayerController controller)
    {
        Debug.Log("SendIfChanged call");
        if (Time.time - _lastSendTime < sendInterval) return;
        Debug.Log("SendIfChanged time");
        var pos = controller.transform.position;
        if ((pos - _lastSentPosition).sqrMagnitude > 0.01f)
        {
            Debug.Log("SendIfChanged pos change");
            var playerPositionUpdate = new PlayerPositionUpdate()
            {
                PlayerId = NetworkManager.Instance.PlayerId,
                X = pos.x,
                Y = pos.y,
                Z = pos.z,
                Yaw = controller.transform.eulerAngles.y,
            };
            NetworkManager.Instance?.SendMovementUpdate(playerPositionUpdate);
            _lastSentPosition = pos;
            _lastSendTime = Time.time;
        }
    }
    
    public void SendStateUpdate(PlayerStateType state)
    {
        var stateUpdate = new PlayerStateUpdate
        {
            MessageType = "PlayerStateUpdate",
            PlayerId = NetworkManager.Instance.PlayerId,
            PlayerState = (int)state,
        };

        NetworkManager.Instance?.SendStateUpdate(stateUpdate);
    }
}

public class StateController
{
    private Dictionary<Type, IPlayerState> _states = new Dictionary<Type, IPlayerState>();
    private IPlayerState _currentState;

    public void Initialize(PlayerController controller)
    {
        _states[typeof(IdleState)] = new IdleState(controller);
        _states[typeof(MoveState)] = new MoveState(controller);
        _states[typeof(SprintState)] = new SprintState(controller);
        _states[typeof(PhoneState)] = new PhoneState(controller);
        
        _currentState = _states[typeof(IdleState)];
        _currentState.Enter();
    }

    public void ChangeState<T>() where T : IPlayerState
    {
        var newState = (T)_states[typeof(T)];
        _currentState?.Exit();
        _currentState = newState;
        _currentState.Enter();
    }
    
    public void OnPhoneToggle(bool isPhoneOpen)
    {
        _currentState?.OnPhoneToggle(isPhoneOpen);
    }
    
    public void Update()
    {
        _currentState?.Update();
    }
}

public interface IPlayerState
{
    void Enter();
    void Exit();
    void Update();
    void OnPhoneToggle(bool isPhoneOpen);
}

public class IdleState : IPlayerState
{
    private PlayerController _controller;

    public IdleState(PlayerController controller) => _controller = controller;

    public void Enter()
    {
        _controller.GetAnimationController().SetTargetMoveSpeed(0f);
        _controller.GetStateSyncSystem().SendStateUpdate(PlayerStateType.Idle);
    }

    public void Update()
    {
        var input = _controller.GetInputHandler().GetMoveInput();

        if (input.magnitude > 0.1f)
        {
            _controller.GetStateController().ChangeState<MoveState>();
        }
    }

    public void Exit() { }

    public void OnPhoneToggle(bool isPhoneOpen)
    {
        if (isPhoneOpen)
            _controller.GetStateController().ChangeState<PhoneState>();
    }
}

public class MoveState : IPlayerState
{
    private PlayerController _controller;

    public MoveState(PlayerController controller) => _controller = controller;

    public void Enter()
    {
        _controller.GetAnimationController().SetTargetMoveSpeed(1f); 
        _controller.GetStateSyncSystem().SendStateUpdate(PlayerStateType.Move);
    }

    public void Update()
    {
        var inputHandler = _controller.GetInputHandler();
        var movementController = _controller.GetMovementController();

        var moveInput = inputHandler.GetMoveInput();
        bool isSprintPressed = inputHandler.IsSprintPressed();
        bool isSprinting = _controller.GetStaminaSystem().ShouldSprint(isSprintPressed, moveInput.magnitude > 0.1f);

        movementController.Move(moveInput, isSprinting);
        
        if (isSprinting)
        {
            _controller.GetStateController().ChangeState<SprintState>();
        }
    }

    public void Exit() { }

    public void OnPhoneToggle(bool isPhoneOpen)
    {
        if (isPhoneOpen)
            _controller.GetStateController().ChangeState<PhoneState>();
    }
}


public class SprintState : IPlayerState
{
    private PlayerController _controller;

    public SprintState(PlayerController controller) => _controller = controller;

    public void Enter()
    {
        _controller.GetAnimationController().SetTargetMoveSpeed(2f); 
        _controller.GetStateSyncSystem().SendStateUpdate(PlayerStateType.Sprint);
    }

    public void Update()
    {
        var inputHandler = _controller.GetInputHandler();
        var movementController = _controller.GetMovementController();

        var moveInput = inputHandler.GetMoveInput();
        bool isSprintPressed = inputHandler.IsSprintPressed();
        
        _controller.GetStaminaSystem().UpdateStamina(isSprintPressed, moveInput.magnitude > 0.1f);

        bool isSprinting = _controller.GetStaminaSystem().ShouldSprint(isSprintPressed, moveInput.magnitude > 0.1f);

        movementController.Move(moveInput, isSprinting);
        
        if (!isSprinting)
        {
            _controller.GetStateController().ChangeState<MoveState>();
        }
    }

    public void Exit() { }

    public void OnPhoneToggle(bool isPhoneOpen)
    {
        if (!isPhoneOpen)
            _controller.GetStateController().ChangeState<PhoneState>();
    }
}

public class PhoneState : IPlayerState
{
    private PlayerController _controller;

    public PhoneState(PlayerController controller) => _controller = controller;

    public void Enter()
    {
        _controller.GetAnimationController().SetLookingPhone(true);
        _controller.GetAnimationController().SetTargetMoveSpeed(0f); 
        //_controller.DisableCamera(); // _controller.GetCameraController().enabled = false;
        _controller.GetStateSyncSystem().SendStateUpdate(PlayerStateType.Phone);
    }

    public void Exit()
    {
        _controller.GetAnimationController().SetLookingPhone(false);
        //_controller.EnableCamera();
    }

    public void Update()
    {
        
    }

    public void OnPhoneToggle(bool isPhoneOpen)
    {
        if (!isPhoneOpen)
        {
            _controller.GetStateController().ChangeState<IdleState>();
        }
    }
    
}

public enum PlayerStateType
{
    Idle = 0,
    Move = 1,
    Sprint = 2,
    Phone =3
}
    
    
    
    
    /*[Header("=== References ===")]
     private Camera _mainCamera;
    [SerializeField] private CameraController _cameraController;
    [SerializeField] private CharacterTypeController _characterTypeController;
    [SerializeField] private CharacterAnimationCointroller _characterAnimationController;
    [SerializeField] private Transform cameraLook;
    public Transform CameraLook => cameraLook;
    [Header("=== Movement ===")]
    public float moveSpeed = 5f;
    public float sprintSpeedMultiplier = 2f;
    public float rotationLerp = 25f; // плавность поворота в направлении движения

    [Header("=== Stamina ===")]
    public float maxStamina = 100f;
    public float sprintStaminaDrainRate = 20f; // в секунду
    public float staminaRegenRate = 15f;       // в секунду

    [Header("=== Networking ===")]
    public float sendInterval = 0.05f; // 20 раз в секунду

    // Input
    private InputSystem_Actions _controls;
    private Vector2 _moveInput;
    private bool _isCanMove = true;
    // State
    private float _currentStamina;
    private bool _isSprinting;
    private string _lastAnimState = "Idle";

    // Networking
    private Vector3 _lastSentPosition = Vector3.zero;
    private Vector2 _lastMoveVector = Vector2.zero;
    private float _lastYaw = 0f;
    private float _lastSendTime = 0f;

    // Cached
    private Transform _playerTransform;
    
    private void Start()
    {
        _playerTransform = transform;
        
        if (_mainCamera == null)
        {
            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                Debug.LogError("[PlayerController] Основная камера не найдена!");
            }
        }
        
        
        
        _currentStamina = maxStamina;
        InitSubscribs();
    }

    private void InitSubscribs()
    {
        _controls = InputManager.Instance?.Controls;
        if (_controls != null)
        {
            _controls.Player.Move.performed += ctx => _moveInput = ctx.ReadValue<Vector2>();
            _controls.Player.Move.canceled += ctx => _moveInput = Vector2.zero;
           
            _controls.Player.Sprint.performed += ctx => { }; // только IsPressed
            _controls.Player.Sprint.canceled += ctx => { };

            _controls.Player.Interact.performed += ctx => TryTakeOrder();
            _controls.Player.DeliverOrder.performed += ctx => TryDeliverOrder();
            _controls.Player.PickUpOrder.performed += ctx => TryPickupOrder();

            _controls.Enable();
        }
        InputManager.Instance.OnOpenPhone += OnOpenPhone;
    }
    
    private void DeInitSubscribs()
    {
        if (_controls != null)
        {
            _controls.Player.Move.performed -= ctx => _moveInput = ctx.ReadValue<Vector2>();
            _controls.Player.Move.canceled -= ctx => _moveInput = Vector2.zero;

            _controls.Player.Sprint.performed -= ctx => { }; // только IsPressed
            _controls.Player.Sprint.canceled -= ctx => { };
            
            _controls.Player.Interact.performed -= ctx => TryTakeOrder();
            _controls.Player.DeliverOrder.performed -= ctx => TryDeliverOrder();
            _controls.Player.PickUpOrder.performed -= ctx => TryPickupOrder();
        }
        InputManager.Instance.OnOpenPhone -= OnOpenPhone;
    }

    private void OnEnable()
    {
        _controls?.Enable();
    }

    private void OnDisable()
    {
        DeInitSubscribs();
    }

    private void OnOpenPhone(bool isOpen)
    {
        _isCanMove = !isOpen;
        
        if (isOpen)
        {
            _characterAnimationController.StartLookPhone();
            _moveInput = Vector2.zero;
        }
        else 
            _characterAnimationController.StopLookPhone();
        
        _cameraController.enabled = !isOpen;
    }

    public void SetTrasformFormCameraController(GameObject followObject)
    {
        _cameraController.followTransform = followObject;
    }

    public void SetCharacterType(int typeCharacter)
    {
        _characterTypeController.SetCharacterType(typeCharacter);
    }

    private void Update()
    {
        HandleStamina();
        HandleMovement();
        HandleAnimationState();
        UpdateLocalAnimation();
        SendNetworkUpdates();
    }

    private void HandleStamina()
    {
        // Спринт активен, если зажат Sprint, есть движение и стамина > 0
        _isSprinting = _controls.Player.Sprint.IsPressed() && _moveInput.magnitude > 0.1f && _currentStamina > 0;

        if (_isSprinting)
        {
            _currentStamina -= sprintStaminaDrainRate * Time.deltaTime;
            _currentStamina = Mathf.Max(0, _currentStamina);
        }
        else if (_currentStamina < maxStamina && _moveInput.magnitude < 0.1f) // ← только если стоит
        {
            _currentStamina += staminaRegenRate * Time.deltaTime;
        }
    }

    private void HandleMovement()
    {
        if (_mainCamera == null||!_isCanMove) return;
       
        Vector3 forward = _mainCamera.transform.forward;
        Vector3 right = _mainCamera.transform.right;

        forward.y = 0;
        right.y = 0;

        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = forward * _moveInput.y + right * _moveInput.x;
        moveDirection.Normalize();
       
        float speedMultiplier = _isSprinting ? sprintSpeedMultiplier : 1f;
        Vector3 move = moveDirection * moveSpeed * speedMultiplier * Time.deltaTime;
       
        transform.Translate(move, Space.World);
        
        if (moveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationLerp * Time.deltaTime);
        }
    }
    
    private float _currentSpeed = 0f;
    private float _speedVelocity = 0f; // для SmoothDamp

    private void UpdateLocalAnimation()
    {
        float targetSpeed = 0f;
        
        if (!_isCanMove)
        {
            _characterAnimationController.SetMovementSpeed(targetSpeed);
            return;
        }
        
        if (_moveInput.magnitude > 0.1f)
        {
            targetSpeed = _isSprinting ? 2f : 1f;            
        }
        
        _currentSpeed = Mathf.SmoothDamp(_currentSpeed, targetSpeed, ref _speedVelocity, 0.1f);

        _characterAnimationController.SetMovementSpeed(_currentSpeed);
    }
   

    private void HandleAnimationState()
    {
        if(!_isCanMove) return;
        
        float speed = _moveInput.magnitude;
        string animState;

        if (speed < 0.1f)
        {
            animState = "Idle";
        }
        else if (_isSprinting)
        {
            animState = "Sprint";
        }
        else
        {
            animState = "Run";
        }

        if (animState != _lastAnimState)
        {
            _lastAnimState = animState;
            NetworkManager.Instance?.SendAnimationState(animState);
        }
    }

    private void SendNetworkUpdates()
    {
        if (Time.time - _lastSendTime < sendInterval) return;

        Vector3 pos = _playerTransform.position;
        float yaw = _playerTransform.eulerAngles.y;

        // ✅ Отправляем направление движения (нормализованное)
        float moveX = _moveInput.x;
        float moveZ = _moveInput.y;
        Vector2 moveVector = new Vector2(moveX, moveZ);

        // ✅ Отправляем только при изменении
        if ((pos - _lastSentPosition).sqrMagnitude > 0.01f || 
            moveVector != _lastMoveVector || 
            Mathf.Abs(yaw - _lastYaw) > 0.1f)
        {
            _lastSentPosition = pos;
            _lastMoveVector = moveVector;
            _lastYaw = yaw;
            _lastSendTime = Time.time;

            var movementUpdate = new PlayerPositionUpdate
            {
                MessageType = "PlayerUpdate",
                PlayerId = NetworkManager.Instance.PlayerId,
                X = pos.x,
                Y = pos.y,
                Z = pos.z,
                MoveX = moveX,   // -1..1 (влево/вправо относительно камеры)
                MoveZ = moveZ,   // -1..1 (назад/вперёд относительно камеры)
                Yaw = yaw        // абсолютный поворот игрока
            };

            NetworkManager.Instance?.SendMovementUpdate(movementUpdate);
        }
    }

    // ======================
    // Команды (заглушки — реализуй по своему)
    // ======================

    private void TryTakeOrder()
    {
        // Логика взятия заказа
        Debug.Log("TryTakeOrder");
    }

    private void TryPickupOrder()
    {
        // Логика подбора заказа
        Debug.Log("TryPickupOrder");
    }

    private void TryDeliverOrder()
    {
        // Логика доставки заказа
        Debug.Log("TryDeliverOrder");
    }*/
