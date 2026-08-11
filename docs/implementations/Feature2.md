# Feature 2 — Product Search, Filtering, and Sorting

`ESoft.Search` owns the search read model. `ESoft.Products` remains the authoritative catalog owner; Search consumes versioned catalog events and never writes to the Products store.

## Local development

Start OpenSearch:

```powershell
docker compose -f docker-compose.search.yml up -d
```

The local endpoint is `http://localhost:9200`. Search reads `OpenSearch:BaseUrl` and `OpenSearch:IndexName` from configuration.

Start Products with `CatalogSeed__Enabled=true` after applying its database migrations. In Development, the idempotent catalog seed first writes the sample Products to `ESoft_Products`, then probes OpenSearch. When OpenSearch is reachable, it indexes the published seed Products into `products-v2`; an unavailable OpenSearch instance is logged and does not prevent Products from starting. This is a local bootstrap convenience only—at runtime the Search service owns its projection and receives versioned catalog events.

For the local React application (`http://127.0.0.1:5173`), Search API enables the `LocalWeb` CORS policy in Development for both `127.0.0.1:5173` and `localhost:5173`. This policy is not enabled outside Development.

## Public API

`GET /api/v2/search/products` supports keyword, category, brand, price range, rating, availability, attributes, sort and bounded pagination. The Web product page keeps these choices in its URL and calls this API directly.

## Projection and rebuild

Products events update the index idempotently by aggregate version. Unpublish/archive writes a versioned tombstone so older events cannot restore a removed document.

For a full rebuild, an authorized caller invokes:

```text
POST /api/v1/admin/search/rebuild
```

Search reads the paginated Products contract at `GET /api/v1/internal/catalog/search-rebuild`, then obtains each public product detail through Products V2. The internal endpoint requires the `CatalogIndex` policy and returns the product version and publish timestamp.

## Verification

```powershell
dotnet build ESoft.Products\ESoft.Products.API\ESoft.Products.API.csproj --no-restore
dotnet build ESoft.Search\ESoft.Search.API\ESoft.Search.API.csproj --no-restore
dotnet test tests\ESoft.Feature2.Tests\ESoft.Feature2.Tests.csproj --no-restore
```

Run the OpenSearch happy-path test with Docker running. The rest of the Feature 2 suite does not require Docker.

To verify the local end-to-end path manually, start Products on `http://localhost:5101`, Search on `http://localhost:5100` with `Services__Products=http://localhost:5101`, and the Web project on port `5173`. The page at `/products` should return the six seeded Products from OpenSearch.
