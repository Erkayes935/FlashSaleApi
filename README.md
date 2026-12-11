# Flash Sale & Order Fulfillment API (.NET 10)

A high-concurrency backend REST API built with **C# (.NET 10)**, **ASP.NET Core Web API**, **Entity Framework Core**, and **PostgreSQL**. Designed to handle high-demand flash sale events with **Optimistic Concurrency Control (`xmin`)**, **Midtrans Payment Gateway (Sandbox)** integration with **SHA-512 webhook signature verification**, **IMemoryCache**, an automated **BackgroundService** worker for expired orders, and an interactive **Storefront & Admin Demo UI**.

---

## Architecture

Organized using **Clean / Layered Architecture**:

```text
FlashSaleApi.sln
├── src/
│   ├── FlashSale.Domain/         # Core entities, enums, and domain exceptions
│   ├── FlashSale.Application/    # DTOs, repository/service interfaces, business logic & webhook orchestration
│   ├── FlashSale.Infrastructure/ # EF Core AppDbContext (PostgreSQL xmin), repositories, JWT, Midtrans client & BackgroundService
│   └── FlashSale.API/            # REST controllers, global exception middleware, Swagger OpenAPI & static UI (wwwroot)
└── tests/
    └── FlashSale.Tests/          # xUnit + Moq unit tests for checkout concurrency, SHA-512 verification & stock restoration
```

---

## Key Technical Features

- **Anti-Overselling Concurrency Control**: Maps PostgreSQL system column `xmin` as an EF Core concurrency token (`IsRowVersion()`) alongside a database-level `CHECK ("AvailableStock" >= 0)` constraint, translating race conditions into clean `HTTP 409 Conflict` responses.
- **Midtrans Snap Sandbox & SHA-512 Webhook Security**: Creates Snap payment transactions on checkout (with configurable timeout fallback for local Sandbox resilience) and verifies incoming notifications via constant-time `SHA512(order_id + status_code + gross_amount + ServerKey)` validation and idempotency checks.
- **Automated Order Expiration Worker**: `ExpiredOrderWorker` (`BackgroundService`) periodically scans unpaid orders past their 15-minute expiration window, marks them as `Expired`, restores reserved stock, and invalidates the catalog cache.
- **Role-Based Access Control (RBAC) & Caching**: JWT Bearer authentication separating `Admin` and `Customer` endpoints, paired with `IMemoryCache` and automatic cache invalidation on stock changes.
- **Interactive Storefront & Admin UI**: Built-in single-page demo (`wwwroot/index.html`) supporting registration/login, live flash sale catalog, one-click checkout, event creation, and in-browser SHA-512 webhook payment simulation.

---

## API Endpoints

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Public | Register a new `Customer` or `Admin` account |
| `POST` | `/api/auth/login` | Public | Authenticate and receive a JWT Bearer token |
| `POST` | `/api/flash-sales` | `Admin` | Create a new flash sale event with product stock quotas |
| `GET` | `/api/flash-sales/active` | Public | List active flash sale events (cached via `IMemoryCache`) |
| `GET` | `/api/flash-sales/{id}` | Public | Get details and real-time stock of a specific event |
| `PATCH` | `/api/flash-sales/{id}/status` | `Admin` | Toggle event active status and invalidate cache |
| `POST` | `/api/orders/checkout` | `Customer` | Reserve stock with `xmin` concurrency check & generate Midtrans Snap URL |
| `GET` | `/api/orders/my-orders` | `Customer` | List authenticated customer's order history and payment status |
| `GET` | `/api/orders/{orderNumber}` | `Customer`, `Admin` | Retrieve order details by order number (`FS-YYYYMMDD-XXXXXX`) |
| `PATCH` | `/api/orders/{orderNumber}/fulfill` | `Admin` | Mark a `Paid` order as `Fulfilled` |
| `POST` | `/api/webhooks/midtrans` | Public (SHA-512) | Receive Midtrans payment notifications, verify SHA-512 signature & update order/stock |

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://microsoft.com)
- PostgreSQL 15+
- Midtrans Sandbox Account (`ServerKey` & `ClientKey`)

### Setup & Run

1. **Configure `src/FlashSale.API/appsettings.json`**:
   Update the PostgreSQL `DefaultConnection` string and your Midtrans Sandbox keys (keep `EnableFallbackOnTimeout: true` if Midtrans Sandbox is slow/unreachable during local testing).

2. **Apply EF Core Migrations**:
   ```bash
   dotnet ef database update --project src/FlashSale.Infrastructure --startup-project src/FlashSale.API
   ```

3. **Run Unit Tests**:
   ```bash
   dotnet test
   ```

4. **Start the API & Demo UI**:
   ```bash
   dotnet run --project src/FlashSale.API
   ```
   - **Storefront & Admin Demo UI**: `http://localhost:5216/`
   - **Swagger OpenAPI UI**: `http://localhost:5216/swagger`
