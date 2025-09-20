using Newtonsoft.Json;

public class OrderMessageHandler : ITcpMessageHandler
{
    private NetworkManager _networkManager;

    public OrderMessageHandler(NetworkManager networkManager)
    {
        _networkManager = networkManager;
    }

    public bool CanHandle(string json) => json.Contains("\"Order\"");

    public void Handle(string json)
    {
        var update = JsonConvert.DeserializeObject<OrderUpdate>(json);
        UIManager.Instance.HandleOrderUpdate(update);
    }
}