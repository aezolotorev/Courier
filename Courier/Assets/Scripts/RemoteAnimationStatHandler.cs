using Newtonsoft.Json;
using UnityEngine;

public class RemoteStateHandler : ITcpMessageHandler
{
    private NetworkManager _networkManager;
    
    public RemoteStateHandler(NetworkManager networkManager)
    {
        _networkManager = networkManager;
    }
    public bool CanHandle(string json) => json.Contains("\"MessageType\":\"PlayerStateUpdate\"");
    public void Handle(string json)
    {
        var update = JsonConvert.DeserializeObject<PlayerStateUpdate>(json);
        HandleAnimationState(update);
    }
    private void HandleAnimationState(PlayerStateUpdate update)
    {   
        if (_networkManager.RemotePlayers.ContainsKey(update.PlayerId))
        {
            _networkManager.RemotePlayers[update.PlayerId].UpdateState((PlayerStateType)update.PlayerState);
        }
    }
}