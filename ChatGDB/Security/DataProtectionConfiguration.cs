using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;

namespace ChatGDB.Security;

public static class DataProtectionConfiguration
{
    public static IServiceCollection AddChatGdbDataProtection(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var protection = services.AddDataProtection().SetApplicationName("ChatGDB.DatabaseService");
        var keyRingPath = configuration["DataProtection:KeyRingPath"];
        var certificatePath = configuration["DataProtection:CertificatePath"];
        var certificatePassword = configuration["DataProtection:CertificatePassword"];

        if (environment.IsDevelopment() && OperatingSystem.IsWindows()
            && keyRingPath is null && certificatePath is null && certificatePassword is null)
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData))
                throw new InvalidOperationException("A Windows user profile is required for development key storage.");

            protection.PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(localAppData, "ChatGDB", "DataProtectionKeys")))
                .ProtectKeysWithDpapi();
            return services;
        }

        if (string.IsNullOrWhiteSpace(keyRingPath) || !Path.IsPathFullyQualified(keyRingPath))
            throw new InvalidOperationException("DataProtection:KeyRingPath must be an absolute path to persistent key storage.");
        if (string.IsNullOrWhiteSpace(certificatePath) || !Path.IsPathFullyQualified(certificatePath))
            throw new InvalidOperationException("DataProtection:CertificatePath must be an absolute path to a PFX certificate.");
        if (string.IsNullOrWhiteSpace(certificatePassword))
            throw new InvalidOperationException("DataProtection:CertificatePassword must be configured securely.");

        var certificate = X509CertificateLoader.LoadPkcs12FromFile(
            certificatePath, certificatePassword, X509KeyStorageFlags.EphemeralKeySet);
        if (!certificate.HasPrivateKey)
            throw new InvalidOperationException("The Data Protection certificate must include a private key.");

        protection.PersistKeysToFileSystem(new DirectoryInfo(keyRingPath))
            .ProtectKeysWithCertificate(certificate);
        return services;
    }
}
