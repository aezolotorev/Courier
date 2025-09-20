using System.Collections.Generic;
using UnityEngine;

public class StateChangeNotifier : StateMachineBehaviour
{
    private static readonly Dictionary<int, string> StateMap = new Dictionary<int, string>
    {
        { Animator.StringToHash("StartPhone"), "StartPhone" },
        { Animator.StringToHash("UsePhone"), "UsePhone" },
        { Animator.StringToHash("EndPhone"), "EndPhone" },
    };
    
    public static event System.Action<Animator, string> OnStateEntered;
    
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        int stateHash = stateInfo.shortNameHash;
        Debug.Log("OnStateEneter: " + stateHash);
        if (StateMap.TryGetValue(stateHash, out string stateName))
        {
            OnStateEntered?.Invoke(animator, stateName);
        }
    }
}