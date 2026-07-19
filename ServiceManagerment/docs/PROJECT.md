# E-Soft Health Check Desktop

## Overview

E-Soft Health Check is a cross-platform desktop application built with **.NET 10** and **Avalonia UI**. It provides a centralized dashboard for monitoring the health of all E-Soft microservices in real time.

The application is designed for Developers, QA Engineers, DevOps Engineers, Technical Leads, and Solution Architects to quickly identify service issues, inspect API documentation, and manage service configurations.

The application acts as a lightweight client and does not store any business data.

---

# Technology Stack

- .NET 10
- Avalonia UI
- MVVM Pattern
- CommunityToolkit.Mvvm
- FluentAvalonia
- HttpClientFactory
- Polly
- System.Text.Json
- Serilog

---

# Main Features

- Monitor the health status of all microservices.
- Display overall system health statistics.
- Automatically refresh service health.
- View ASP.NET Core Swagger documentation directly inside the application.
- Configure service endpoints without rebuilding the application.
- Import and export service configurations.
- Support multiple environments (Development, UAT, Production).

---

# Application Layout

The application consists of three main areas.

## 1. Left Navigation

The left sidebar remains visible throughout the application.

Menu items:

- Overview
- Cart
- Contracts
- Core
- CRM
- Identity
- Inventory
- Notifications
- Orders
- Payments
- Products
- Promotions
- Search
- Shippings
- SignalR

Bottom menu:

- Settings
- About

The service list is loaded dynamically from the configuration file.

---

## 2. Overview Dashboard

This is the default page displayed when the application starts.

### Summary Cards

Display the following metrics:

- Healthy Services
- Degraded Services
- Unhealthy Services
- Total Services
- Average Response Time

Status colors:

- 🟢 Healthy
- 🟡 Degraded
- 🔴 Unhealthy

---

### Service Health Table

Display all configured services.

Columns:

- Service Name
- Status
- Response Time
- Last Check
- Uptime
- Details

Status is displayed using colored badges.

Example:

- Healthy
- Degraded
- Unhealthy

Response Time is displayed in milliseconds.

Last Check shows the timestamp of the latest successful health check.

Uptime is calculated based on historical health check results.

The Details button opens the Service Details page.

---

### Top Toolbar

Contains:

- Refresh button
- Auto Refresh selector

Supported refresh intervals:

- Off
- 10 seconds
- 30 seconds
- 1 minute
- 5 minutes

Environment selector:

- Development
- UAT
- Production

---

### Footer

Displays:

- Last Updated Time
- Connection Status

---

# 3. Service Details

Selecting a service from the left navigation opens the Service Details page.

Example:

```
ESoft.Cart
```

The Service Details page contains three tabs.

---

## Overview Tab

Displays high-level information about the selected service.

Information includes:

- Current Health Status
- Response Time
- Last Health Check
- Uptime
- Base URL
- Environment

Future enhancements may include:

- Dependency Health
- CPU Usage
- Memory Usage
- Request Rate
- Error Rate

---

## Health Tab

Displays the complete response from the Health Check endpoint.

Example:

```
GET {BaseUrl}{HealthPath}
```

Example:

```
GET http://localhost:5001/health
```

If the service uses the standard ASP.NET Core Health Checks package, display:

- Overall Status
- Total Duration
- Individual Health Checks
- Database Status
- Redis Status
- RabbitMQ Status
- Elasticsearch Status
- External API Status
- Additional Dependency Checks

Each dependency should display its own status badge.

---

## Swagger Tab

The application retrieves the OpenAPI document from the configured Swagger endpoint.

Example:

```
GET {BaseUrl}{SwaggerPath}
```

Example:

```
GET http://localhost:5001/swagger/v1/swagger.json
```

The application parses the OpenAPI specification and renders an interface similar to the default ASP.NET Core Swagger UI.

Display:

- API Groups
- HTTP Methods
- Routes
- Endpoint Summary
- Parameters
- Request Body
- Response Models
- Response Status Codes

The Swagger view is read-only.

"Try It Out" functionality is intentionally not supported.

If the Swagger endpoint cannot be reached, display:

```
Swagger documentation is unavailable.
```

---

# Settings

The Settings page allows users to configure the application without recompiling.

## General Settings

Fields:

Health Check Path

Example:

```
/health
```

Swagger Path

Example:

```
/swagger/v1/swagger.json
```

Request Timeout

Example:

```
5 seconds
```

Default Auto Refresh Interval

Example:

```
30 seconds
```

---

## Service Configuration

Display a list of all configured services.

Each service contains:

- Name
- Display Name
- Base URL
- Enabled

Example:

| Property | Value |
|----------|-------|
| Name | Cart |
| Display Name | ESoft.Cart |
| Base URL | http://localhost:5001 |
| Enabled | true |

Supported operations:

- Add Service
- Edit Service
- Delete Service
- Enable / Disable Service
- Reorder Services

Changes should take effect immediately without restarting the application.

---

## Import / Export

Support:

- Import Configuration (JSON)
- Export Configuration (JSON)

This allows developers to share configurations across different environments.

---

# Configuration File

The application loads all settings from:

```
services.json
```

Example:

```json
{
  "healthPath": "/health",
  "swaggerPath": "/swagger/v1/swagger.json",
  "refreshInterval": 30,
  "requestTimeout": 5,
  "services": [
    {
      "name": "Cart",
      "displayName": "ESoft.Cart",
      "baseUrl": "http://localhost:5001",
      "enabled": true
    },
    {
      "name": "Orders",
      "displayName": "ESoft.Orders",
      "baseUrl": "http://localhost:5005",
      "enabled": true
    }
  ]
}
```

---

# Health Check Workflow

During each refresh cycle, the application performs the following steps for every enabled service.

```
GET {BaseUrl}{HealthPath}
```

Example:

```
GET http://localhost:5001/health
```

For each request, collect:

- HTTP Status Code
- Response Time
- Health Status
- Response Body

If the endpoint returns the standard ASP.NET Core Health Check response, parse:

- Overall Status
- Duration
- Individual Dependency Checks

If the endpoint does not follow the standard format, determine service health based solely on the HTTP response.

---

# Health Status Rules

## Healthy

Conditions:

- HTTP Status = 200
- Response Time < 500 ms

OR

- Health Status = Healthy

---

## Degraded

Conditions:

- HTTP Status = 200
- Response Time >= 500 ms

OR

- Health Status = Degraded

---

## Unhealthy

Conditions:

- HTTP Status >= 500
- Timeout
- Connection Failure
- Health Status = Unhealthy

---

# Refresh Strategy

The application supports both manual and automatic refresh.

Manual Refresh

Triggered by the Refresh button.

Automatic Refresh

Runs on a configurable timer.

Requirements:

- Prevent overlapping refresh operations.
- If a refresh is already running, skip the next scheduled refresh.
- Perform health checks asynchronously.
- Update the UI only after all requests have completed.

---

# Application Architecture

```
Presentation (Avalonia UI)
            │
            ▼
        ViewModels
            │
            ▼
   Application Services
            │
            ├───────────────┐
            │               │
            ▼               ▼
  HealthCheckService   SwaggerService
            │
            ▼
     HttpClientFactory
            │
            ▼
      E-Soft Microservices
```

---

# Future Enhancements

- Dark / Light Theme
- Service Search
- Favorite Services
- Pin Frequently Used Services
- Health History
- Response Time Charts
- OpenTelemetry Integration
- Prometheus Integration
- Grafana Integration
- Notification When Services Become Unhealthy
- System Tray Support
- Start with Operating System
- Multiple Environment Profiles
- Authentication
- SignalR Real-Time Updates
- Log Viewer
- Distributed Trace Viewer
- Export Health Reports
- Performance Analytics