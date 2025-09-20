using System;
using UnityEngine;

public class CharacterAnimationStateSender : MonoBehaviour
{
    private void Awake()
    {
        StateChangeNotifier.OnStateEntered += SendState;
    }

    private void SendState(Animator animator,string stateName)
    {
        Debug.Log("SendState: " + stateName);
        NetworkManager.Instance?.SendAnimationState(stateName);
    }

    private void OnDestroy()
    {
        StateChangeNotifier.OnStateEntered -= SendState;
    }
}