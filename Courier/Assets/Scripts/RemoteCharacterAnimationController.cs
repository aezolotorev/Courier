using UnityEngine;

public class RemoteCharacterAnimationController : MonoBehaviour
{
    private static readonly int Speed = Animator.StringToHash("Speed");
    [SerializeField] private Animator _animator;
    private string _currentAnimState = "";
    
    public void SetAnimationState(string animState)
    {
        if (animState != _currentAnimState)
        {
            _currentAnimState = animState;
            _animator.CrossFadeInFixedTime(animState, 0.25f);
        }
    }
    
    public void SetMovementSpeed(float speed)
    {
        _animator.SetFloat(Speed, speed);
    }
    
    
  
    public void TriggerAnimation(string triggerName)
    {
        _animator.SetTrigger(triggerName);
    }
}