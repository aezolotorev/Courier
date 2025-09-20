using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using System.Threading.Channels;

using UnityEngine;


public class NetworkManager : MonoBehaviour
{
    public Action<string> newPlayerConnected;
    public Action<string> playerDisconnected;
    

    public static NetworkManager Instance;

    public string TCPServerIP = "127.0.0.1";
    public int TcpPort = 7777;
    public string UPDServerIP = "127.0.0.1";
    public int UdpPort = 7778;

    private TcpMessageHandler _tcpMessageHandler;
    private UdpMessageHandler _udpMessageHandler;
    private TcpClient _tcpClient;
    private NetworkStream _tcpStream;
    private UdpClient _udpClient;
    private IPEndPoint _udpServerEP;
    private CancellationTokenSource _cancellationTokenSource;

    public string PlayerId { get; private set; } = "";
    public string Username = "Courier";

    private readonly Dictionary<string, RemotePlayer> _remotePlayers = new();
    public Dictionary<string, RemotePlayer> RemotePlayers => _remotePlayers;
    private bool _isInitialized = false;
    private readonly System.Threading.Channels.Channel<(byte[], byte[])> _sendQueue = System.Threading.Channels.Channel.CreateUnbounded<(byte[], byte[])>();
    private UniTask _sendLoopTask;
    [SerializeField] private CameraManager _cameraManager;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

     private void Start()
    {
        ConnectToServer();
    }
   
    public async void ConnectToServer()
    {
        _cancellationTokenSource = new CancellationTokenSource();
        _tcpMessageHandler = new TcpMessageHandler(this);
        _udpMessageHandler = new UdpMessageHandler(this);
        
        try
        {
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(TCPServerIP, TcpPort);
            _tcpStream = _tcpClient.GetStream();
            _sendLoopTask = SendLoop(_tcpStream);
            
            string loginMessage = $"LOGIN:{Username}\n";
            byte[] loginBytes = Encoding.UTF8.GetBytes(loginMessage);
            await _tcpStream.WriteAsync(loginBytes, 0, loginBytes.Length);
            
            var lengthBytes = new byte[4];
            await _tcpStream.ReadAsync(lengthBytes, 0, 4);
            int length = BitConverter.ToInt32(lengthBytes, 0);

            var buffer = new byte[length];
            await _tcpStream.ReadAsync(buffer, 0, length);
            string json = Encoding.UTF8.GetString(buffer);
            Debug.Log($"[TCP] Получен JSON: '{json}'");
            var loginResponse = JsonConvert.DeserializeObject<LoginResponse>(json);
            
            PlayerId = loginResponse.PlayerId;
            int typeCharacter = loginResponse.TypeCharacter;

                // ✅ ДАЁМ СЕРВЕРУ ВРЕМЯ ОТПРАВИТЬ ЗАКАЗЫ
                await UniTask.Delay(100); // Пауза 100 мс

                // ✅ Читаем заказы
                //await ReadInitialOrders();

                // ✅ Запускаем фоновое прослушивание TCP
                _ = ListenTcpAsync(_cancellationTokenSource.Token);

                // ✅ Запускаем UDP
                _udpClient = new UdpClient(0);
                _udpServerEP = new IPEndPoint(IPAddress.Parse(UPDServerIP), UdpPort);
                _ = ListenUdpAsync(_cancellationTokenSource.Token);

                _isInitialized = true;
                var player = SpawnPlayer(typeCharacter);
                _cameraManager.SetTrackingTarget(player.CameraLook);
                player.SetTrasformFormCameraController(_cameraManager.StickToObject.gameObject);
        }
        catch (Exception ex)
        {
            Debug.LogError("Ошибка подключения: " + ex.Message);
        }
    }
    
    private async UniTask<string> ReadLineAsync(NetworkStream stream, CancellationToken token = default)
    {
        using (var ms = new MemoryStream())
        {
            byte[] buffer = new byte[1];
            while (await stream.ReadAsync(buffer, 0, 1, token) > 0)
            {
                if (buffer[0] == '\n')
                    break;
                if (buffer[0] != '\r') // игнорируем \r
                    ms.Write(buffer, 0, 1);
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }
    }
    
    // ======================
    // TCP Listener (фоновый)
    // ======================

    private async UniTask ListenTcpAsync(CancellationToken token)
    {
        while (_tcpClient?.Connected == true && !token.IsCancellationRequested)
        {
            try
            {
                var lengthBytes = new byte[4];
                int totalRead = 0;
                while (totalRead < 4 && !token.IsCancellationRequested)
                {
                    int read = await _tcpStream.ReadAsync(lengthBytes, totalRead, 4 - totalRead, token);
                    if (read == 0) break;
                    totalRead += read;
                }
                if (totalRead != 4) break;

                int length = BitConverter.ToInt32(lengthBytes, 0);

                if (length <= 0 || length > 1_000_000)
                {
                    Debug.LogError($"[TCP] Некорректная длина в фоновом чтении: {length}");
                    break;
                }

                var buffer = new byte[length];
                totalRead = 0;
                while (totalRead < length && !token.IsCancellationRequested)
                {
                    int read = await _tcpStream.ReadAsync(buffer, totalRead, length - totalRead, token);
                    if (read == 0) break;
                    totalRead += read;
                }
                if (totalRead != length) break;

                string json = Encoding.UTF8.GetString(buffer);
                Debug.Log($"[TCP] 🔍 ПОЛНЫЙ СЫРОЙ JSON: '{json}'");
                Debug.Log($"[TCP] 🔢 Длина: {json.Length}, Первый символ: ' {json[0]}'");
                if (!_isInitialized)
                {
                    Debug.LogWarning("[TCP] Получены данные до инициализации, игнорируем: " + json);
                    continue;
                }

                _tcpMessageHandler.HandleMessage(json);
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[TCP] Прием данных отменен.");
                break;
            }
            catch (Exception ex)
            {
                Debug.LogError("TCP ошибка: " + ex.Message);
                break;
            }
        }
    }

   
    private async UniTask ListenUdpAsync(CancellationToken token)
    {
        while (_udpClient != null && !token.IsCancellationRequested)
        {
            try
            {
                UdpReceiveResult result = await _udpClient.ReceiveAsync();
                string json = Encoding.UTF8.GetString(result.Buffer);

                _udpMessageHandler.HandleMessage(json);
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[UDP] Прием данных отменен.");
                break;
            }
            catch (Exception ex)
            {
                Debug.LogError("UDP ошибка: " + ex.Message);
            }
        }
    }

    // ======================
    // Отправка данных
    // ======================

    public async void SendMovementUpdate(PlayerPositionUpdate positionUpdate)
    {
        if (string.IsNullOrEmpty(PlayerId) || _udpClient == null || _udpServerEP == null) return;
       
        ConvertDataToBytes(positionUpdate,out var data, out var lengthBytes);
        
        await _udpClient.SendAsync(data, data.Length, _udpServerEP);
    }


    private PlayerController SpawnPlayer(int typeCharacter)
    {
        var playerPrefab = Resources.Load<PlayerController>("Player");

        var player = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);

        player.SetCharacterType(typeCharacter);

        return player;
    }

    // ======================
    // Команды игроков
    // ======================

    public async void TakeOrder(string orderId)
    {
        if (_tcpStream == null || !_tcpClient.Connected) return;
        
        var command = new CommandUpdate
        {
            TypeCommand = "TAKE_ORDER",
            Payload = orderId
        };

        await SendDataByTCPStream(command, _tcpStream);

        Debug.Log($"[TCP] Отправлена команда TAKE_ORDER для заказа {orderId}");
    }

    public async void PickupOrder(string orderId)
    {
        if (_tcpStream == null || !_tcpClient.Connected) return;

        var command = new CommandUpdate
        {
            TypeCommand = "PICKUP_ORDER",
            Payload = orderId
        };

        await SendDataByTCPStream(command, _tcpStream);

        Debug.Log($"[TCP] Отправлена команда PICKUP_ORDER для заказа {orderId}");
    }

    public async void DeliverOrder(string orderId)
    {
        if (_tcpStream == null || !_tcpClient.Connected) return;

        var command = new CommandUpdate
        {
            TypeCommand = "DELIVER_ORDER",
            Payload = orderId
        };

        await SendDataByTCPStream(command, _tcpStream);

        Debug.Log($"[TCP] Отправлена команда DELIVER_ORDER для заказа {orderId}");
    }
    
    public async void SendAnimationState(string animState)
    {
        if (string.IsNullOrEmpty(PlayerId) || _tcpStream == null) return;

        var update = new AnimationStateUpdate
        {
            PlayerId = PlayerId,
            AnimationState = animState
        };
        
        await SendDataByTCPStream(update, _tcpStream);
    }
    
    private void ConvertDataToBytes(object value, out byte[] data, out byte[] lengthBytes)
    {
        var json = JsonConvert.SerializeObject(value);
        data = Encoding.UTF8.GetBytes(json);
        lengthBytes = BitConverter.GetBytes(data.Length);
    }


    private async UniTask SendLoop(NetworkStream stream)
    {
        await foreach (var (data, lengthBytes) in _sendQueue.Reader.ReadAllAsync())
        {
            try
            {
                await stream.WriteAsync(lengthBytes, 0, lengthBytes.Length);
                await stream.WriteAsync(data, 0, data.Length);
            }
            catch
            {
                Console.WriteLine("[TCP] Ошибка отправки данных");
                break; // или продолжить, в зависимости от логики
            }
        }
    }


    private async UniTask SendByTCPStream(byte[] data, byte[] lengthBytes, NetworkStream stream)
    {
        await _sendQueue.Writer.WriteAsync((data, lengthBytes));
    }
    

    /*private async UniTask SendByTCPStream( byte[] data,  byte[] lengthBytes, NetworkStream stream)
    {
        try
        {
            await stream.WriteAsync(lengthBytes, 0, lengthBytes.Length);
            await stream.WriteAsync(data, 0, data.Length);
        }
        catch
        {
            Console.WriteLine("[TCP] Ошибка отправки данных");
        }
    }*/
    
    private async UniTask SendDataByTCPStream(object value, NetworkStream stream)
    {
        ConvertDataToBytes(value, out var data, out var lengthBytes);
        await SendByTCPStream(data, lengthBytes, stream);
    }
    
    public async void DisconnectFromServer()
    {
        Debug.Log("[TCP] EXIT Отключение от сервера");
        if (_tcpStream == null || !_tcpClient.Connected) return;

        var command = new CommandUpdate
        {
            TypeCommand = "EXIT",
            Payload = PlayerId
        };

        await SendDataByTCPStream(command, _tcpStream);
        
        Debug.Log("[TCP] EXIT сообщение отправлено");
        await UniTask.Delay(500);
        if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
        {
            _cancellationTokenSource.Cancel();
        }
        
        Debug.Log("[TCP] Отправлена команда EXIT");
        _tcpClient?.Close();
        _udpClient?.Close();
        PlayerId = "";
    }

    private void OnApplicationQuit()
    {
        if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
        {
            _cancellationTokenSource.Cancel();
        }
        
        Debug.Log("[TCP] Отправлена команда EXIT");
        _tcpClient?.Close();
        _udpClient?.Close();
    }
        
    private void OnDestroy()
    {
        if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
        {
            _cancellationTokenSource.Cancel();
        }
        
        Debug.Log("[TCP] Отправлена команда EXIT");
        _tcpClient?.Close();
        _udpClient?.Close();
    }
}