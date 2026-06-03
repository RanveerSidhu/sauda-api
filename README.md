# Sauda API — ASP.NET Core Backend

Production-ready REST API for **Sauda Management** — a trade & inventory system handling Inward/Outward transactions, stock ledger, party and product masters, and a dynamic role-based permission system.

> Built with ASP.NET Core 8 · Entity Framework Core 8 · SQL Server · JWT Auth

---

## Features

- **JWT Authentication** — SHA-256 hashed passwords, access token + refresh token with rotation
- **Refresh Token Rotation** — old token revoked on every refresh, replay-attack safe
- **Dynamic RBAC** — permissions stored in DB per user per menu action; no hardcoded roles
- **Auto Audit Trail** — `BaseEntity` auto-stamps `CreatedByUserId`, `CreatedOn`, `ModifiedByUserId`, `ModifiedOn` on every `SaveChanges`
- **Soft Delete** — `IsActive` flag across all entities; `SoftDeleteAsync<T>` built into DbContext
- **Hard Delete with Dependency Check** — `HasDependencies<T>` inspects FK references before allowing hard delete
- **Computed Columns** — `Amount = Quantity * Rate` stored computed column on Inward & Outward
- **Stock Ledger** — product-level ledger combining approved Inward & Outward with running balance
- **Inward/Outward Approval Flow** — Pending → Approved / Rejected with status remarks
- **Global Exception Handling** — centralized `ErrorHandlingMiddleware`
- **Swagger / OpenAPI** — interactive docs with Bearer auth, available in all environments

---

## Tech Stack

| Layer         | Technology                          |
|---------------|-------------------------------------|
| Framework     | ASP.NET Core 8                      |
| Language      | C# 12                               |
| ORM           | Entity Framework Core 8             |
| Database      | Microsoft SQL Server                |
| Auth          | JWT Bearer + Refresh Token Rotation |
| Docs          | Swagger / OpenAPI (Swashbuckle 8)   |
| Password Hash | SHA-256                             |

---

## Project Structure

```
sauda-api/
├── Controllers/
│   ├── AuthController.cs             # Login, refresh, revoke
│   ├── MenuController.cs             # Dynamic menu tree per user
│   ├── MenuMasterController.cs       # Menu CRUD (admin)
│   ├── PermissionsController.cs      # Permission management
│   ├── UserPermissionsController.cs  # Assign permissions to users
│   ├── UsersController.cs            # User management
│   ├── InwardController.cs           # Inward entries + approval
│   ├── OutwardController.cs          # Outward entries + approval
│   ├── StockController.cs            # Stock ledger + balance
│   ├── InwardOutwardMapController.cs # Inward ↔ Outward linking
│   ├── PartyMasterController.cs      # Party CRUD
│   ├── PartyTypeMasterController.cs  # Party type CRUD
│   ├── ProductController.cs          # Product CRUD
│   ├── CountryMasterController.cs    # Country CRUD
│   ├── StateMasterController.cs      # State CRUD
│   ├── CityMasterController.cs       # City CRUD
│   ├── UnitMasterController.cs       # Unit CRUD
│   ├── ImageServerController.cs      # Image upload/serve
│   ├── DeleteController.cs           # Universal soft/hard delete endpoint
│   └── TimeController.cs             # Server time endpoint
├── Models/
│   ├── BaseEntity.cs                 # Audit fields inherited by all entities
│   ├── User.cs / RefreshToken.cs
│   ├── Inward.cs / Outward.cs / InwardOutwardMap.cs
│   ├── Product.cs / PartyMaster.cs / PartyTypeMaster.cs
│   ├── CountryMaster.cs / StateMaster.cs / CityMaster.cs / UnitMaster.cs
│   ├── MenuMaster.cs / Permission.cs / UserPermission.cs
│   └── ApiResponse.cs                # Unified API response wrapper
├── Data/
│   └── SaudaDbContext.cs             # EF Core context + auto audit + soft/hard delete
├── Services/
│   ├── JwtService.cs                 # Token generation + refresh token hashing
│   └── PermissionService.cs          # Permission resolution
├── Security/
│   └── DynamicPermissionPolicyProvider.cs
├── Middleware/
│   └── ErrorHandlingMiddleware.cs    # Global exception handler
├── Dtos/
│   ├── UserMenuDto.cs
│   └── UserPermissionDto.cs
├── Program.cs                        # DI, middleware, CORS, JWT config
├── appsettings.json                  # ⚠ Replace with your values (see below)
└── appsettings.example.json          # Safe template to commit
```

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (local or remote)

### 1. Clone & Configure

```bash
git clone https://github.com/RanveerSidhu/sauda-api.git
cd sauda-api
```

Copy the example settings and fill in your values:

```bash
cp appsettings.example.json appsettings.json
```

Edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "SaudaDb": "Server=YOUR_SERVER;Database=Sauda_Mgmt;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True;"
  },
  "JwtSettings": {
    "Key": "YOUR_SECRET_KEY_MIN_32_CHARS",
    "Issuer": "SaudaAPI",
    "Audience": "SaudaUsers",
    "ExpiryMinutes": 120,
    "RefreshDays": "30"
  }
}
```

### 2. Apply Migrations

```bash
dotnet ef database update
```

### 3. Run

```bash
dotnet run
```

Swagger opens at `http://localhost:<port>` (root URL).

---

## API Endpoints

### Auth

| Method | Endpoint             | Description                          | Auth     |
|--------|----------------------|--------------------------------------|----------|
| POST   | `/api/auth/login`    | Login → access token + refresh token | Public   |
| POST   | `/api/auth/refresh`  | Rotate refresh token → new tokens    | Public   |
| POST   | `/api/auth/revoke`   | Invalidate refresh token             | Bearer   |

### Masters

| Method | Endpoint                  | Description         |
|--------|---------------------------|---------------------|
| GET/POST/PUT/DELETE | `/api/countrymasters` | Country CRUD |
| GET/POST/PUT/DELETE | `/api/statemasters`   | State CRUD   |
| GET/POST/PUT/DELETE | `/api/citymasters`    | City CRUD    |
| GET/POST/PUT/DELETE | `/api/unitmasters`    | Unit CRUD    |
| GET/POST/PUT/DELETE | `/api/products`       | Product CRUD |
| GET/POST/PUT/DELETE | `/api/partytypemaster`| Party type CRUD |
| GET/POST/PUT/DELETE | `/api/partymaster`    | Party CRUD   |

### Transactions

| Method | Endpoint                        | Description                   |
|--------|---------------------------------|-------------------------------|
| GET    | `/api/inward`                   | List inward (filterable)      |
| POST   | `/api/inward`                   | Create inward entry           |
| PUT    | `/api/inward/{id}/approve`      | Approve inward                |
| PUT    | `/api/inward/{id}/reject`       | Reject inward                 |
| GET    | `/api/outward`                  | List outward (filterable)     |
| POST   | `/api/outward`                  | Create outward entry          |
| PUT    | `/api/outward/{id}/approve`     | Approve outward               |

### Stock

| Method | Endpoint                        | Description                          |
|--------|---------------------------------|--------------------------------------|
| GET    | `/api/stock/ledger/{productId}` | Full ledger + running balance        |
| GET    | `/api/stock/balance/{productId}`| Current stock balance for a product  |

### Menu & Permissions

| Method | Endpoint                    | Description                        |
|--------|-----------------------------|------------------------------------|
| GET    | `/api/menu/user-menu`       | Dynamic menu tree for logged-in user |
| GET/POST/PUT | `/api/menumaster`     | Menu CRUD (admin)                  |
| GET/POST | `/api/permissions`        | Permission list & management       |
| GET/POST | `/api/userpermissions`    | Assign permissions to users        |

---

## Authentication Flow

```
POST /api/auth/login
  → SHA-256 hash password → match DB
  → Generate JWT access token (120 min default)
  → Generate cryptographic refresh token → SHA-256 hash stored in DB
  → Return { AccessToken, RefreshToken }

POST /api/auth/refresh
  → Hash incoming refresh token → lookup in DB
  → Validate not revoked, not expired
  → Revoke old token, issue new refresh token (rotation)
  → Return new { AccessToken, RefreshToken }

POST /api/auth/revoke
  → Mark refresh token as revoked in DB
```

---

## Permission System

Permissions are stored per user per menu action in the `UserPermission` table. At login, `/api/menu/user-menu` returns only the menus and actions the user is explicitly granted, built as a tree:

```json
[
  {
    "name": "Masters",
    "code": "MASTERS",
    "children": [
      { "name": "Country", "code": "COUNTRY_MASTER", "route": "/country", "actions": ["View", "Add", "Edit"] }
    ]
  }
]
```

The React frontend flattens this and guards every route against it.

---

## Important: Secrets

> ⚠ **Never commit `appsettings.json` with real credentials.**

The `.gitignore` already excludes `appsettings.Development.json`. For production, use environment variables or a secrets manager:

```bash
# Environment variable override example
ConnectionStrings__SaudaDb="Server=prod-server;..."
JwtSettings__Key="your-production-secret"
```

---

## Frontend

This API is consumed by **sauda-ui** — the React frontend:  
👉 [github.com/RanveerSidhu/sauda-ui](https://github.com/RanveerSidhu/sauda-ui)

---

## Author

**Ranveer Singh Sidhu** — Full-Stack .NET Developer  
[LinkedIn](https://www.linkedin.com/in/ranveersinghsidhu) · [GitHub](https://github.com/RanveerSidhu)
