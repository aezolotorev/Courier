public class PlayerStateUpdate
{
    public string MessageType { get; set; } = "PlayerStateUpdate";
    public string PlayerId { get; set; }
    public int PlayerState { get; set; }
}