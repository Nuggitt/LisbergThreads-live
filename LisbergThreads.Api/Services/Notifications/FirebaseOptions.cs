namespace LisbergThreads.Api.Services.Notifications;

// Values from the Firebase service account JSON file (project_id, client_email, private_key_id, private_key).
// Stored in the private appsettings.Local.json; push notifications stay off until all are set.
public sealed class FirebaseOptions
{
    public string ProjectId { get; set; } = string.Empty;
    public string ClientEmail { get; set; } = string.Empty;
    public string PrivateKeyId { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ProjectId) && !string.IsNullOrWhiteSpace(ClientEmail)
        && !string.IsNullOrWhiteSpace(PrivateKey);
}
