namespace EMS.WebApp.Models
{
    public class TestEncryptionViewModel
    {
        public string? ConnectionString { get; set; }
        public string? Encrypted { get; set; }
        public string? Decrypted { get; set; }
        public bool? TestPassed { get; set; }
        public string? ErrorMessage { get; set; }
        public bool HasResult => !string.IsNullOrEmpty(Encrypted) || !string.IsNullOrEmpty(ErrorMessage);
    }
}

