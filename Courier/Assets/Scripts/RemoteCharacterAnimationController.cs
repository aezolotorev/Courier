using UnityEngine;

public class RemoteCharacterAnimationController : MonoBehaviour
{
    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int IsLookingPhone = Animator.StringToHash("IsLookingPhone");

    [SerializeField] private Animator _animator;

    public void SetMovementSpeed(float speed)
    {
        _animator.SetFloat(Speed, speed);
    }

    public void SetLookingPhone(bool value)
    {
        _animator.SetBool(IsLookingPhone, value);
    }
}