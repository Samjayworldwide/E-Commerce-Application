# - Production-Ready E-Commerce Backend API (.NET 10)

A full-featured, scalable, and cloud-native e-commerce backend built with **ASP.NET Core 10**. This project demonstrates modern backend engineering best practices and is designed to showcase senior-level .NET development skills.

## Key Features

- Complete product catalog with admin CRUD operations
- Per-user shopping cart management
- Order creation with price snapshotting for historical accuracy
- Secure payment processing with **Paystack** (test modes supported)
- Product image upload and storage using **Azure Blob Storage**
- **JWT-based authentication** with Role-Based Access Control (RBAC) – User & Admin roles
- **Hybrid caching** for high-performance reads (in-memory + Redis distributed)
- **Asynchronous event processing** using Azure Service Bus (order confirmations, notifications)
- Email delivery powered by **MailKit** (SMTP/SendGrid compatible)
- Comprehensive **unit tests** using xUnit and Moq
- Clean Architecture
- Full OpenAPI/Swagger/Scalar documentation
- Ready for deployment on Microsoft Azure

This is not a simple tutorial CRUD app. It combines real-world concerns that senior backend engineers handle daily:

- Secure authentication & authorization
- Third-party payment integration
- Cloud storage & distributed messaging
- Advanced caching strategies
- Asynchronous processing
- Testable, maintainable architecture

Perfect for backend, full-stack, or fintech roles.

## Tech Stack

| Category                  | Technology                                           |
|---------------------------|------------------------------------------------------|
| Framework                 | ASP.NET Core 10                                      |
| Architecture              | Clean Architecture + CQRS (MediatR)                  |
| ORM                       | Entity Framework Core 10                             |
| Database                  | Postgres SQL Server                                  |
| Authentication            | ASP.NET Core Identity + JWT + RBAC                   |
| Caching                   | **Microsoft.Extensions.Caching.Hybrid** (Memory + Redis) |
| Distributed Cache         | Azure Cache for Redis / Redis                        |
| Messaging                 | **Azure Service Bus** (Queues for async events)      |
| Email                     | **MailKit** + SMTP (SendGrid, Gmail, etc.)           |
| Payments                  | **Paystack** (Initialize, Verify)                    |
| File Storage              | **Azure Blob Storage**                               |
| Testing                   | xUnit, Moq, FluentAssertions                         |
| API Documentation         | Swashbuckle (Swagger/OpenAPI)                        |
| Logging                   | Serilog + Console/Application Insights               |

## ⚡ Hybrid Caching with Microsoft.Extensions.Caching.Hybrid

High-performance read operations are optimized using the **official HybridCache** package:

- Combines **IMemoryCache** (L1 - ultra-fast in-process)  
- With **IDistributedCache** (L2 - Redis, shared across instances)

**Benefits**

- Reduced database load
- Faster response times
- Horizontally scalable

**Authentication & Authorization**

- JWT tokens issued on login
- Claims-based identity
- Refresh tokens on token expiry
- Role enforcement via [Authorize(Roles = "Admin")]
- Secure password hashing
- Token validation middleware

**Paystack Payment Flow**

- Client initializes payment
- Backend calls Paystack Initialize API
- User completes payment on Paystack
- Backend verifies transaction server-side
- Order status updated securely
- No trust is placed on client payment confirmation.

**Azure Blob Storage**

- Product images uploaded securely
- Blob URLs stored in database
- Containers configured for private or controlled public access
- Scalable and CDN-ready

**Email Delivery (MailKit)**

- SMTP-based email sending
- Decoupled via Service Bus events

Used for:
- Order confirmations
- Payment success notifications

**Asynchronous Messaging (Azure Service Bus)**

- Event-driven architecture
- Producers publish domain events
- Consumers handle side effects
- Improves responsiveness and reliability

**Testing Strategy**

- xUnit for test framework
- Moq for dependency mocking
- Business logic tested in isolation
- Repository and service layers verified
- Ensures regressions are caught early
