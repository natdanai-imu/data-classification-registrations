namespace api.Config;

public class SmtpConfig
{
    public const string SectionName = "Auth:Smtp";

    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "";
    public bool UseSsl { get; set; } = true;
}
