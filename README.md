# orders-client

A tiny **.NET 10 console app** that *consumes* the NuGet package `OrdersApi.Contracts`
from **GitHub Packages**. The package is published by the producer repo
[`sandeepmvn/dotnet-orders-api`](https://github.com/sandeepmvn/dotnet-orders-api).
The client defines **no DTOs of its own** - it reuses `CustomerDto`, `OrderDto`,
`CreateCustomerRequest`, `CreateOrderRequest` and `OrderStatus` from the package, then
calls the live Orders API.

## Slide mapping

| Slide | Topic | Where to see it |
|---|---|---|
| 23 | GitHub Packages in DevOps - package as the bridge between build and deploy; consistent versions | `src/OrdersClient/OrdersClient.csproj` pins `OrdersApi.Contracts` to `1.0.3` - same version on every machine and in CI |
| 24 | Integrating packages into CI/CD (ecosystem: NuGet) | `.github/workflows/ci.yml` restores, builds and runs using the package |
| 25 | Connecting a repository to a package (permissions) | Grant this repo access, see below |
| 26 | Packages for code dependencies - auth with PAT / `GITHUB_TOKEN`, install commands | `nuget.config` + the commands below |

## Slide 25 - let this repo read the package

GitHub Packages NuGet **always requires authentication**, even for public packages. The
`GITHUB_TOKEN` of this repo can always read a **public** package (ours is public because it is linked to the public `dotnet-orders-api` repo). If the package is **private or internal**, the package owner must grant access first:

1. github.com/sandeepmvn -> **Packages** -> **OrdersApi.Contracts**
2. **Package settings** -> **Manage Actions access** -> **Add repository** -> `orders-client` -> role **Read**

The package page's **Connect repository** option shows the linked repo / README.

## Slide 26 - authentication and install

**Option A - environment variables (used by `nuget.config`)**

```powershell
$env:GITHUB_USERNAME = "sandeepmvn"
$env:GITHUB_TOKEN    = "<PAT with read:packages>"   # classic PAT, scope: read:packages
dotnet restore
```

`nuget.config` keeps the source list, reads the two variables and maps `OrdersApi.*` to
GitHub Packages and everything else to nuget.org (prevents dependency confusion).
**Never commit a token.** Treat a PAT like a password.

**Option B - add the source globally on your machine**

```powershell
dotnet nuget add source https://nuget.pkg.github.com/sandeepmvn/index.json `
  --name github --username sandeepmvn --password <PAT> --store-password-in-clear-text
```

**Install command** (how the reference was added):

```powershell
dotnet add src/OrdersClient package OrdersApi.Contracts --version 1.0.3
```

**In CI** the workflow uses the built-in `GITHUB_TOKEN` (no PAT needed) with
`permissions: packages: read`.

**Upgrading** = change the version number in the `.csproj` (or let Dependabot propose it).

repo: [package-cleanup.yml](https://github.com/sandeepmvn/dotnet-orders-api/blob/main/.github/workflows/package-cleanup.yml) (Actions tab → "Package cleanup" → Run workflow, choose how many versions to keep).
repo (`sandeepmvn/dotnet-orders-api`, `.github/workflows`).

## Run locally

```powershell
# after setting the env vars from Option A
dotnet restore
dotnet build -c Release --no-restore
dotnet run --project src/OrdersClient -c Release --no-build
# or against another API:  ... -- https://my-api.example.com   (or set ORDERS_API_URL)
```

Expected output (abridged):

```
=== Orders API client ===  (https://dw200-orders-dotnet-1be2.azurewebsites.net)

--- 1. GET /health ---
Status: 200 OK

--- 2. GET /api/customers ---
  Id  Name                           Email
   1  Alice Johnson                  alice@example.com
(3 customers)

--- 3. POST /api/customers ---
Created customer #4: Demo Client 20261211023558 <demo.client.20261211023558@example.com>

--- 4. POST /api/orders ---
Created order #5: 2 x Training Laptop = 99.98 (Pending)

--- 5. GET /api/customers/4/orders ---
  Id  Product              Qty     Unit     Total  Status
   5  Training Laptop        2    49.99     99.98  Pending

Done - all calls succeeded.
```

The exit code is non-zero if any call fails.
