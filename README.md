# API Gateway — `api-gateway`

Single public entry point for the **eCommerce Microservices** platform, built on **Ocelot** (`.NET 10`). Routes external client traffic to the internal Users, Products, and Orders microservices while applying **rate limiting**, **response caching**, and **Polly QoS circuit-breaking/timeouts** at the edge.

Part of the [eCommerce Microservices](https://github.com/debi-ecommerce-devops) backend platform alongside [`users-api`](https://github.com/debi-ecommerce-devops/users-api), [`products-api`](https://github.com/debi-ecommerce-devops/products-api), and [`orders-api`](https://github.com/debi-ecommerce-devops/orders-api).

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet) ![Ocelot](https://img.shields.io/badge/Ocelot-25.0-1E90FF) ![Polly](https://img.shields.io/badge/Polly-QoS-6C4EE3)

## Architecture & Role

```mermaid
flowchart LR
    Client((Client / Frontend / Postman)) -->|HTTP :5000| GW[API Gateway<br/>Ocelot]
    GW -->|/gateway/Auth/* & /gateway/Users/*| U[Users API]
    GW -->|/gateway/products/*| P[Products API]
    GW -->|/gateway/Orders/*| O[Orders API]

    style GW fill:#4c8bf5,color:#fff
```

### Project Layout

```text
api-gateway/
├── eCommerce.API.Gateway/
│   ├── Configuration/
│   │   └── OcelotRouteHostResolver.cs   # Maps downstream host/port env vars onto Ocelot routes
│   ├── ocelot.json                      # Gateway routes, RateLimitOptions, FileCacheOptions, QoSOptions
│   └── Program.cs                       # Gateway bootstrap, CORS, and pre-Ocelot /health probes
├── eCommerce.API.Gateway.Tests/         # Automated gateway health & route-resolution tests
└── eCommerceSolution.API.Gateway.sln
```

## Gateway Route Mapping

| Upstream Gateway Route | Methods | Downstream Target | Gateway Policies |
|---|---|---|---|
| `/gateway/Auth/register` | `POST` | `users-api` → `/api/Auth/register` | Rate Limit + Polly QoS |
| `/gateway/Auth/login` | `POST` | `users-api` → `/api/Auth/login` | Rate Limit + Polly QoS |
| `/gateway/Users/{userID}` | `GET` | `users-api` → `/api/Users/{userID}` | Rate Limit + Polly QoS + Cache (30s) |
| `/gateway/Users/search/user-ids` | `POST` | `users-api` → `/api/Users/search/user-ids` | Rate Limit + Polly QoS |
| `/gateway/products` | `GET`, `POST`, `PUT` | `products-api` → `/api/products` | Rate Limit + Polly QoS + Cache (`GET`, 5s) |
| `/gateway/products/{productId}` | `DELETE` | `products-api` → `/api/products/{productId}` | Rate Limit + Polly QoS |
| `/gateway/products/search/product-id/{productId}` | `GET` | `products-api` → `/api/products/search/product-id/{productId}` | Rate Limit + Polly QoS + Cache (5s) |
| `/gateway/products/products/search/{searchString}` | `GET` | `products-api` → `/api/products/products/search/{searchString}` | Rate Limit + Polly QoS + Cache (5s) |
| `/gateway/products/search/product-ids` | `POST` | `products-api` → `/api/products/search/product-ids` | Rate Limit + Polly QoS |
| `/gateway/Orders` | `GET`, `POST` | `orders-api` → `/api/Orders` | Rate Limit + Polly QoS + Cache (`GET`, 15s) |
| `/gateway/Orders/{orderID}` | `PUT`, `DELETE` | `orders-api` → `/api/Orders/{orderID}` | Rate Limit + Polly QoS |
| `/gateway/Orders/search/orderid/{orderID}` | `GET` | `orders-api` → `/api/Orders/search/orderid/{orderID}` | Rate Limit + Polly QoS + Cache (30s) |
| `/gateway/Orders/search/productid/{productID}` | `GET` | `orders-api` → `/api/Orders/search/productid/{productID}` | Rate Limit + Polly QoS + Cache (30s) |
| `/gateway/Orders/search/orderDate/{orderDate}` | `GET` | `orders-api` → `/api/Orders/search/orderDate/{orderDate}` | Rate Limit + Polly QoS + Cache (30s) |
| `/gateway/Orders/search/userid/{userID}` | `GET` | `orders-api` → `/api/Orders/search/userid/{userID}` | Rate Limit + Polly QoS + Cache (30s) |
| `/health`, `/health/live`, `/health/ready` | `GET` | Handled directly by Gateway | Liveness & readiness probes |

## Configuration & Environment Variables

`OcelotRouteHostResolver` dynamically maps downstream service hosts and ports at startup so no edits to `ocelot.json` are needed across environments:

| Variable | Description | Default (`Development`) | Default (`Production`) |
|---|---|---|---|
| `ASPNETCORE_URLS` | Gateway listening address(es) | `http://localhost:5000` | `http://+:8080` |
| `GATEWAY_BASE_URL` | Public `GlobalConfiguration:BaseUrl` override | `http://localhost:5000` | `http://localhost:5000` |
| `USERS_MICROSERVICE_NAME` | Downstream Users API hostname | `localhost` | `users-api` |
| `USERS_MICROSERVICE_PORT` | Downstream Users API HTTP port | `8000` | `8080` |
| `PRODUCTS_MICROSERVICE_NAME` | Downstream Products API hostname | `localhost` | `products-api` |
| `PRODUCTS_MICROSERVICE_PORT` | Downstream Products API HTTP port | `9000` | `8080` |
| `ORDERS_MICROSERVICE_NAME` | Downstream Orders API hostname | `localhost` | `orders-api` |
| `ORDERS_MICROSERVICE_PORT` | Downstream Orders API HTTP port | `7000` | `8080` |

## Build, Test & Run Locally

```bash
# Restore & build
dotnet restore eCommerceSolution.API.Gateway.sln
dotnet build eCommerceSolution.API.Gateway.sln --no-restore

# Run automated tests
dotnet test eCommerceSolution.API.Gateway.sln --no-build

# Run locally on http://localhost:5000
dotnet run --project eCommerce.API.Gateway --launch-profile http
```
