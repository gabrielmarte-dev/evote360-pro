namespace Domain.Settings;

public class EmailSettings
{
    public required string Server { get; set; }
    public int Port { get; set; }
    public required string SenderEmail { get; set; }
    public required string SenderName { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
}