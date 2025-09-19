using Newtonsoft.Json;
using UnityEngine;

public class ExitPlayerMessageHandler : ITcpMessageHandler
{
    private NetworkManager _networkManager;

    public ExitPlayerMessageHandler(NetworkManager networkManager)
    {
        _networkManager = networkManager;
    }

    public bool CanHandle(string json) => json.Contains("\"TypeCommand\":\"EXIT\""); 

    public void Handle(string json)
    {
        var command = JsonConvert.DeserializeObject<CommandUpdate>(json);
        HandleExitPlayer(command);
    }
    private void HandleExitPlayer(CommandUpdate command)
    {
        if (_networkManager.RemotePlayers.ContainsKey(command.Payload))
        {
            Object.Destroy(_networkManager.RemotePlayers[command.Payload].gameObject);
        }
        
        _networkManager.RemotePlayers.Remove(command.Payload);
    }
}