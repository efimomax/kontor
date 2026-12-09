using Microsoft.Extensions.DependencyInjection;

namespace Kontor.Lexware.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void Resolves_client_and_factory()
    {
        var services = new ServiceCollection();
        services.AddLexwareClient(o => o.ApiKey = "di-key");
        using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<ILexwareClient>();
        var factory = provider.GetRequiredService<ILexwareClientFactory>();

        Assert.NotNull(client.Invoices);
        Assert.NotNull(factory.Create("tenant-key").Contacts);
    }

    [Fact]
    public void Missing_api_key_fails_fast()
    {
        var services = new ServiceCollection();
        services.AddLexwareClient(_ => { });
        using var provider = services.BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<ILexwareClient>());
    }

    [Fact]
    public void Factory_only_registration_works_without_default_key()
    {
        var services = new ServiceCollection();
        services.AddLexwareClientFactory(o => o.MaxRetries = 1);
        using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<ILexwareClientFactory>().Create("tenant-a");

        Assert.NotNull(client.VoucherList);
    }
}
