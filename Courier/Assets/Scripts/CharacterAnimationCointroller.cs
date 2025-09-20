using System;
using UnityEngine;
using UnityEngine.UI;

public class CharacterAnimationCointroller : MonoBehaviour
{
    private static readonly int Speed = Animator.StringToHash("Speed");
    private const string StartPhone = "StartPhone";
    private const string EndPhone = "EndPhone";
    
    [SerializeField] private Animator _animator;


    // Публичные методы — для PlayerController и других систем
    public void SetMovementSpeed(float speed)
    {
        _animator.SetFloat(Speed, speed);
    }

    public void StartLookPhone()
    {
        CrossFadeInFixedTime(StartPhone, 0.25f);
    }
    
    public void StopLookPhone()
    {
        CrossFadeInFixedTime(EndPhone, 0.25f);
    }
    
    private void CrossFadeInFixedTime(string animationName, float duration)
    {
        _animator.CrossFadeInFixedTime(animationName, duration);
    }
    
    
    public void SetBool(string name, bool value)
    {
        _animator.SetBool(name, value);
    }

    public void TriggerAction(string actionName)
    {
        _animator.SetTrigger(actionName);
    }

    // Для событий
    public void TriggerAnimation(string triggerName)
    {
        _animator.SetTrigger(triggerName);
    }
}