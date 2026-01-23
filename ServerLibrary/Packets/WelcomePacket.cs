using MessagePack;

[MessagePackObject]
public class WelcomePacket
{
    [Key(0)] public int PlayerId { get; set; }
    [Key(1)] public string Message { get; set; } = "";
}