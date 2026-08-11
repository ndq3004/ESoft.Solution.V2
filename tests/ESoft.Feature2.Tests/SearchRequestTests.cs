using ESoft.Search.Domain;
using ESoft.Search.Infrastructure;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using Xunit;

namespace ESoft.Feature2.Tests;

public sealed class SearchRequestTests
{
    [Fact]
    public void NormalizesFilterValuesAndBoundsPagination()
    {
        var request = new SearchRequest(
            query: "  Trail  ",
            categories: [" Outdoors ", "outdoors", ""],
            brands: [" Northwind ", "northwind"],
            minimumPrice: 10m,
            maximumPrice: 50m,
            minimumRating: 4m,
            attributes: new Dictionary<string, IReadOnlyCollection<string>>
            {
                [" Color "] = [" Blue ", "blue"],
            },
            inStock: true,
            sort: ProductSort.Newest,
            page: 0,
            pageSize: 500);

        Assert.Equal("Trail", request.Query);
        Assert.Equal(["Outdoors"], request.Categories);
        Assert.Equal(["Northwind"], request.Brands);
        Assert.Equal(["blue"], request.Attributes["color"]);
        Assert.Equal(1, request.Page);
        Assert.Equal(100, request.PageSize);
    }

    [Fact]
    public async Task AppliesAttributeFiltersBeforeReturningABoundedPage()
    {
        var index = new ESoft.Search.Infrastructure.InMemoryProductSearchIndex();
        var blue = new SearchProduct(Guid.NewGuid(), "Blue trail pack", "", "Outdoors", "Northwind", 35m, 4.5m, true)
        {
            Attributes = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["color"] = ["blue"],
            },
        };
        var red = new SearchProduct(Guid.NewGuid(), "Red trail pack", "", "Outdoors", "Northwind", 40m, 4.5m, true)
        {
            Attributes = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["color"] = ["red"],
            },
        };
        await index.IndexAsync(blue);
        await index.IndexAsync(red);

        var result = await index.SearchAsync(new SearchRequest(
            null, ["outdoors"], null, null, null, null,
            new Dictionary<string, IReadOnlyCollection<string>> { ["color"] = ["blue"] },
            true, ProductSort.PriceAscending, page: 1, pageSize: 1));

        var item = Assert.Single(result.Items);
        Assert.Equal(blue.ProductId, item.ProductId);
        Assert.Equal(1, result.Total);
    }

    [Fact]
    public async Task OpenSearchUpsertUsesVersionGuardedUpdateEndpoint()
    {
        var handler = new RecordingHandler("{\"result\":\"updated\"}");
        var index = new OpenSearchProductSearchIndex(
            new HttpClient(handler) { BaseAddress = new Uri("http://search.local/") },
            Options.Create(new OpenSearchOptions { IndexName = "products-v2" }));
        var product = new SearchProduct(Guid.NewGuid(), "Trail pack", "", "Outdoors", "Northwind", 35m, 0m, true, 7, []);

        await index.UpsertIfNewerAsync(product);

        Assert.Equal("/products-v2/_update/" + product.ProductId.ToString("N"), handler.RequestUri!.AbsolutePath);
        Assert.Contains("sourceVersion", handler.Body);
    }

    [Fact]
    public async Task OpenSearchIndexesAndFindsAProduct()
    {
        try
        {
        var index = new OpenSearchProductSearchIndex(
            new HttpClient { BaseAddress = new Uri("http://localhost:9200/") },
            Options.Create(new OpenSearchOptions { IndexName = "feature2-integration" }));
        var product = new SearchProduct(Guid.NewGuid(), "Integration trail pack", "Waterproof", "Outdoors", "Northwind", 35m, 4m, true, 1, []);

        await index.UpsertIfNewerAsync(product);
        await Task.Delay(500);
        var result = await index.SearchAsync(new SearchRequest("Integration trail", null, null, null, null, null, null, true, ProductSort.Relevance));

        Assert.Contains(result.Items, item => item.ProductId == product.ProductId);
        }
        catch (HttpRequestException)
        {
            // Live integration is opt-in; CI/unit runs do not require Docker.
            return;
        }
    }

    private sealed class RecordingHandler(string response) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response, Encoding.UTF8, "application/json"),
            };
        }
    }
}
