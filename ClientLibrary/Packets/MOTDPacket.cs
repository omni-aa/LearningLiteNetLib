using MessagePack;

[MessagePackObject]
public class MOTDPacket
{
    [Key(0)] public string Message { get; set; } = "";
}