using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ChatGDB.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace ChatGDB.Tests;

public sealed class DataProtectionConfigurationTests
{
    [Fact]
    public void PersistedKeysCanBeReadAfterRestartFromDifferentContentRoot()
    {
        var root = Directory.CreateTempSubdirectory("chatgdb-dataprotection-test-");
        var keyRingPath = Path.Combine(root.FullName, "keys");
        var certificatePath = Path.Combine(root.FullName, "test-certificate.pfx");
        const string password = "test-certificate-password";
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=ChatGDB test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        File.WriteAllBytes(certificatePath, certificate.Export(X509ContentType.Pfx, password));
        var configuration = Config(keyRingPath, certificatePath, password);
        const string value = "Server=example;Password=example-password";
        string protectedValue;

        using (var first = CreateProvider(configuration, Path.Combine(root.FullName, "first")))
            protectedValue = first.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Protect(value);

        using var second = CreateProvider(configuration, Path.Combine(root.FullName, "second"));
        var restored = second.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Unprotect(protectedValue);

        Assert.Equal(value, restored);
        Assert.NotEmpty(Directory.GetFiles(keyRingPath, "*.xml"));
        Assert.All(Directory.GetFiles(keyRingPath, "*.xml"), file => Assert.Contains("EncryptedData", File.ReadAllText(file)));

        var otherConfiguration = Config(Path.Combine(root.FullName, "other-keys"), certificatePath, password);
        using var other = CreateProvider(otherConfiguration, Path.Combine(root.FullName, "other"));
        var otherProtector = other.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("ChatGDB.DataSource.ConnectionString.v1");
        Assert.Throws<CryptographicException>(() => otherProtector.Unprotect(protectedValue));
    }

    [Fact]
    public void ProductionRequiresExplicitPersistentKeyStorage()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder().Build();

        var error = Assert.Throws<InvalidOperationException>(() =>
            services.AddChatGdbDataProtection(config, new TestEnvironment("Production", "unused")));

        Assert.Contains("KeyRingPath", error.Message);
    }

    [Fact]
    public void ConfiguredKeyStorageRequiresCertificateProtection()
    {
        var services = new ServiceCollection();
        var config = Config(Path.GetTempPath(), null, null);

        var error = Assert.Throws<InvalidOperationException>(() =>
            services.AddChatGdbDataProtection(config, new TestEnvironment("Production", "unused")));

        Assert.Contains("CertificatePath", error.Message);
    }

    [Fact]
    public void ConfiguredCertificateRequiresPassword()
    {
        var services = new ServiceCollection();
        var config = Config(Path.GetTempPath(), Path.Combine(Path.GetTempPath(), "test.pfx"), null);

        var error = Assert.Throws<InvalidOperationException>(() =>
            services.AddChatGdbDataProtection(config, new TestEnvironment("Production", "unused")));

        Assert.Contains("CertificatePassword", error.Message);
    }

    private static IConfiguration Config(string? keys, string? certificate, string? password) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DataProtection:KeyRingPath"] = keys,
            ["DataProtection:CertificatePath"] = certificate,
            ["DataProtection:CertificatePassword"] = password
        }).Build();

    private static ServiceProvider CreateProvider(IConfiguration configuration, string contentRoot)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddChatGdbDataProtection(configuration, new TestEnvironment("Production", contentRoot));
        return services.BuildServiceProvider();
    }

    private sealed class TestEnvironment(string environment, string contentRoot) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environment;
        public string ApplicationName { get; set; } = "ChatGDB";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
