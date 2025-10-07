using UnityEngine;
using UnityEngine.Serialization;

public class RemotePlayer : MonoBehaviour
{
    public string PlayerId { get; set; }
    public string Username { get; set; }
    public int TypeCharacter { get; set; }

    [SerializeField] private CharacterTypeController _characterTypeController;
    [SerializeField] private RemoteCharacterAnimationController _animationController;

    [Header("Interpolation Settings")]
    [SerializeField] private float _lerpSpeed = 10f;

    // Движение
    private Vector3 _currentPosition;
    private float _currentRotationY;
    private Vector3 _targetPosition;
    private float _targetRotationY;

    // Анимация
    private float _currentMoveSpeed = 0f;
    private float _targetMoveSpeed = 0f;
    private float _speedLerpRate = 10f;

    public void  SetUpCharacter()
    {
        _characterTypeController.SetCharacterType(TypeCharacter);
    }
    
    private void Start()
    {
        _currentPosition = transform.position;
        _currentRotationY = transform.eulerAngles.y;

        _characterTypeController.SetCharacterType(TypeCharacter);
    }

    private void Update()
    {
        // Интерполяция позиции
        _currentPosition = Vector3.Lerp(_currentPosition, _targetPosition, Time.deltaTime * _lerpSpeed);
        transform.position = _currentPosition;

        // Интерполяция поворота
        _currentRotationY = Mathf.LerpAngle(_currentRotationY, _targetRotationY, Time.deltaTime * _lerpSpeed);
        transform.rotation = Quaternion.Euler(0, _currentRotationY, 0);

        // Плавная анимация
        _currentMoveSpeed = Mathf.Lerp(_currentMoveSpeed, _targetMoveSpeed, Time.deltaTime * _speedLerpRate);
        _animationController.SetMovementSpeed(_currentMoveSpeed);
    }
    
    // Обновление позиции и поворота
    public void UpdatePos(float x, float y, float z, float yaw)
    {
        _targetPosition = new Vector3(x, y, z);
        _targetRotationY = yaw;
    }

    // Обновление состояния (анимации)
    public void UpdateState(PlayerStateType stateUpdate)
    {
        // Устанавливаем целевую скорость анимации по State
        _targetMoveSpeed = stateUpdate switch
        {
            PlayerStateType.Idle => 0f,
            PlayerStateType.Move => 1f,
            PlayerStateType.Sprint => 2f,
            PlayerStateType.Phone => 0f, // смотрит в телефон, стоит
            _ => 0f
        };
      
        bool isLookingPhone = stateUpdate == PlayerStateType.Phone;
        _animationController.SetLookingPhone(isLookingPhone);
    }
}