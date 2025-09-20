using System;
using UnityEngine;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }
    public InputSystem_Actions Controls { get; private set; }

    public event Action<bool> OnOpenPhone;
    
    private bool _isOpenPhone = false;
    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        Controls = new InputSystem_Actions();
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        Controls.Player.OpenPhone.performed += ctx => OpenPhone();
    }

    private void OpenPhone()
    {
        _isOpenPhone = !_isOpenPhone!;
        OnOpenPhone?.Invoke(_isOpenPhone);
        Debug.Log("OpenPhone: " + _isOpenPhone);
    }

    private void OnEnable() => Controls?.Enable();
    private void OnDisable() => Controls?.Disable();
    private void OnDestroy() => Controls?.Dispose();
}