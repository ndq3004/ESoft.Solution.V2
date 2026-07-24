using System.Reflection;
using ESoft.Contracts.Orders.V1.Events;
using ESoft.Orders.Domain;

namespace ESoft.P1.Tests;

public sealed class ArchitectureAndContractTests
{
    [Fact]
    public void OrdersDomainDoesNotReferenceTransportOrPublicContracts()
    {
        var references = typeof(Order).Assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();
        Assert.DoesNotContain("MassTransit", references);
        Assert.DoesNotContain("ESoft.Contracts", references);
    }

    [Fact]
    public void IntegrationMessagesUseVersionedNamespacesAndCleanNames()
    {
        var messages = typeof(OrderSubmitted).Assembly.ExportedTypes.Where(type => type.IsClass && type.Namespace?.StartsWith("ESoft.Contracts.") == true).ToArray();
        Assert.NotEmpty(messages);
        Assert.All(messages, type => Assert.Contains(".V1", type.Namespace));
        Assert.All(messages, type => Assert.False(type.Name.EndsWith("V1", StringComparison.Ordinal)));
    }
}
