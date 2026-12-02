
# Dynamics 365 Customer Service — Custom APIs

![C#](https://img.shields.io/badge/C%23-239120?style=flat-square)
![.NET Framework](https://img.shields.io/badge/.NET_Framework-4.6.2-512BD4?style=flat-square)
![Dynamics 365](https://img.shields.io/badge/Dynamics_365-Customer_Service-0078D4?style=flat-square)
![Dataverse](https://img.shields.io/badge/Microsoft-Dataverse-107C10?style=flat-square)
![Power Automate](https://img.shields.io/badge/Power_Automate-Integration-0066FF?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-green?style=flat-square)

[![CI](https://github.com/AneteRF/dynamics365-custom-api/actions/workflows/dotnet-ci.yml/badge.svg)](https://github.com/AneteRF/dynamics365-custom-api/actions/workflows/dotnet-ci.yml)

## Overview

A collection of reusable Custom APIs for Microsoft
Dynamics 365 Customer Service and Dataverse, developed
using C# and the Microsoft Dataverse SDK.

This project demonstrates enterprise-oriented backend
development, centralized business rules, API design,
system integration and automated testing.

The solution focuses on customer service operations,
including case creation, resolution, reopening,
ownership assignment, queue routing, business validation
and customer service history.

All implementations are independent, fictional examples
created for educational and professional portfolio purposes.

## Key Features

- Eight Customer Service Custom APIs
- Bound and unbound Dataverse actions
- Reusable plugin base class
- Centralized business validation
- Structured request and response contracts
- Native Dataverse SDK operations
- Diagnostic tracing and exception handling
- Postman integration with OAuth 2.0
- Reusable JavaScript API client
- Power Automate integration patterns
- Unit testing with xUnit and Moq
- Continuous integration with GitHub Actions
- Technical registration and deployment documentation

## Technology Stack

| Technology | Purpose |
|---|---|
| C# | Backend development |
| .NET Framework 4.6.2 | Plugin runtime target |
| Dynamics 365 Customer Service | Customer service operations |
| Microsoft Dataverse | Data platform |
| Dataverse SDK | Entity and organization operations |
| QueryExpression | Data retrieval |
| Custom APIs | Reusable business operations |
| Dataverse Web API | REST integration |
| JavaScript | Model-Driven App integration |
| Power Automate | Process orchestration |
| Microsoft Entra ID | Authentication |
| Postman | API integration testing |
| xUnit | Unit testing |
| Moq | Dependency mocking |
| GitHub Actions | Continuous integration |
| Git | Source control |

## Solution Architecture

```mermaid
flowchart TD
    A[Model-Driven Apps] --> D[Dataverse Custom APIs]
    B[Power Automate] --> D
    C[External Systems / Postman] --> D

    D --> E[BaseCustomApi]

    E --> F[Business Validation]
    E --> G[Case Operations]
    E --> H[Customer History]

    F --> I[Dataverse SDK]
    G --> I
    H --> I

    I --> J[(Microsoft Dataverse)]

    E --> K[Diagnostic Tracing]
    E --> L[Structured Responses]
```

The architecture separates integration consumers
from backend business rules.

Custom APIs expose reusable business operations,
while C# plugins implement validation, data access
and native Dataverse operations.

This approach reduces duplicated business logic
across different integration channels.

## Custom API Catalog

| Custom API | Binding | Description |
|---|---|---|
| demo_GetCaseDetails | Global | Retrieve case information |
| demo_CreateCase | Global | Create a customer service case |
| demo_ResolveCase | Entity | Resolve an active case |
| demo_ReopenCase | Entity | Reopen a resolved case |
| demo_AssignCase | Entity | Assign a case to a user or team |
| demo_RouteCase | Entity | Route a case to a queue |
| demo_ValidateCase | Entity | Validate case business requirements |
| demo_GetCustomerCaseHistory | Global | Retrieve paginated customer history |

All operations are implemented as Dataverse Actions
and consumed through HTTP POST.

## Project Structure

```text
dynamics365-custom-api/
│
├── .github/
│   └── workflows/
│       └── dotnet-ci.yml
│
├── docs/
│   └── custom-api-registration.md
│
├── integrations/
│   ├── javascript/
│   │   └── custom-api-client.js
│   │
│   ├── postman/
│   │   └── Dynamics365.CustomApi.postman_collection.json
│   │
│   └── power-automate/
│       └── README.md
│
├── src/
│   └── Dynamics365.CustomApi/
│       ├── Core/
│       │   └── BaseCustomApi.cs
│       │
│       ├── Apis/
│       │   ├── GetCaseDetailsApi.cs
│       │   ├── CreateCaseApi.cs
│       │   ├── ResolveCaseApi.cs
│       │   ├── ReopenCaseApi.cs
│       │   ├── AssignCaseApi.cs
│       │   ├── RouteCaseApi.cs
│       │   ├── ValidateCaseApi.cs
│       │   └── GetCustomerCaseHistoryApi.cs
│       │
│       └── Dynamics365.CustomApi.csproj
│
├── tests/
│   └── Dynamics365.CustomApi.Tests/
│       ├── Apis/
│       │   └── ValidateCaseApiTests.cs
│       ├── Infrastructure/
│       │   └── PluginTestContext.cs
│       └── Dynamics365.CustomApi.Tests.csproj
│
├── .gitignore
├── LICENSE
└── README.md
```

## Backend Architecture

### BaseCustomApi

The reusable base class centralizes common
Custom API execution responsibilities:

- Plugin execution context initialization
- Organization service initialization
- Required and optional parameter validation
- Bound entity reference validation
- Output parameter management
- Exception handling
- Diagnostic tracing

Each concrete API implements its own business
operation while sharing the same execution foundation.

### Native Dataverse Operations

The project demonstrates native SDK operations,
including:

- Create
- Retrieve
- RetrieveMultiple
- Update
- CloseIncidentRequest
- AssignRequest
- AddToQueueRequest

Specialized SDK messages are used where appropriate
to demonstrate platform-specific business operations.

AssignRequest is included for educational purposes.
Updating ownerid is the recommended modern alternative.

## Business Rules

### Case Creation

- Validate required input parameters.
- Validate customer and subject references.
- Validate supported customer types.
- Configure case priority.
- Return the generated case identifier and ticket number.

### Case Resolution

- Validate the current case state.
- Prevent resolution when related open tasks exist.
- Require resolution information.
- Execute the native CloseIncidentRequest operation.
- Return the resulting case state.

### Case Reopening

- Allow reopening of resolved cases.
- Require a reopening reason.
- Reactivate the case.
- Record the operation in a timeline note.

### Case Assignment

- Validate the destination user or team.
- Reject disabled users and access teams.
- Prevent redundant ownership changes.
- Record assignment history.

### Queue Routing

- Validate the destination queue.
- Evaluate existing queue items.
- Prevent redundant routing.
- Execute the native AddToQueueRequest operation.
- Record routing history.

### Case Validation

- Validate required attributes.
- Detect pending tasks.
- Validate case state.
- Return structured errors and warnings.
- Evaluate resolution eligibility without modifying records.

### Customer Case History

- Support account and contact customers.
- Filter by case state and priority.
- Filter by creation date.
- Support pagination and paging cookies.
- Return structured case collections.

## API Usage Examples

### Unbound Action — Create Case

```http
POST /api/data/v9.2/demo_CreateCase
```

Request body:

```json
{
  "Title": "Payment issue",
  "Description": "Customer reported an incorrect invoice amount.",
  "CustomerId": "11111111-1111-1111-1111-111111111111",
  "CustomerType": "contact",
  "SubjectId": "22222222-2222-2222-2222-222222222222",
  "Priority": 2
}
```

Illustrative response:

```json
{
  "CaseId": "33333333-3333-3333-3333-333333333333",
  "TicketNumber": "CAS-10001",
  "CreatedOn": "2026-01-01T12:00:00Z",
  "Success": true,
  "Message": "Case created successfully."
}
```

### Bound Action — Resolve Case

```http
POST /api/data/v9.2/incidents({caseId})/Microsoft.Dynamics.CRM.demo_ResolveCase
```

Request body:

```json
{
  "ResolutionSubject": "Issue resolved",
  "ResolutionDescription": "The customer confirmed that the issue was resolved."
}
```

### Bound Action — Validate Case

```http
POST /api/data/v9.2/incidents({caseId})/Microsoft.Dynamics.CRM.demo_ValidateCase
```

Request body:

```json
{}
```

Illustrative response:

```json
{
  "IsValid": false,
  "CanResolve": false,
  "HasOpenTasks": true,
  "ErrorCount": 1,
  "WarningCount": 0,
  "Errors": [
    "OPEN_TASKS: The case has pending tasks."
  ],
  "Warnings": [],
  "Success": true
}
```

The response examples are illustrative and may omit
additional response properties.

Consumers must evaluate business validation results
independently from HTTP execution success.

## JavaScript Integration

The project includes a reusable JavaScript client
for Model-Driven Apps.

Example:

```javascript
const result = await Demo.CustomApi.validateCase(
    formContext.data.entity.getId()
);

if (result.CanResolve) {
    console.log("Case is eligible for resolution.");
} else {
    console.log(result.Errors);
}
```

The integration uses:

- Xrm.WebApi.online.execute
- Dynamic request metadata
- Async/await
- Bound and unbound actions
- GUID validation
- Centralized error handling

Source:

[JavaScript Custom API Client](integrations/javascript/custom-api-client.js)

## Power Automate Integration

The integration guide demonstrates how cloud flows
can orchestrate Custom API operations while keeping
business rules centralized in C#.

```mermaid
flowchart TD
    A[Cloud Flow Trigger] --> B[Scope: Try]
    B --> C[Validate Case]
    C --> D{Can Resolve?}

    D -->|Yes| E[Resolve Case]
    D -->|No| F[Record Business Errors]

    E --> G[Scope: Finally]
    F --> G

    B -. Technical Failure .-> H[Scope: Catch]
    H --> G

    G --> I[Processing Status]
```

Documented patterns include:

- Perform a bound action
- Perform an unbound action
- Try, Catch and Finally scopes
- Business and technical error handling
- Retry policies
- Pagination
- Idempotency strategies
- Trigger filtering
- Connection references
- Solution-aware deployment

[Power Automate Integration Guide](integrations/power-automate/README.md)

## Postman Integration

An importable Postman collection provides request
examples for all eight Custom APIs.

Features include:

- OAuth 2.0 client credentials authentication
- Microsoft Entra ID token acquisition
- Bearer token authentication
- Reusable environment variables
- Automated response assertions
- Read and write operation organization

[Postman Collection](integrations/postman/Dynamics365.CustomApi.postman_collection.json)

Use a dedicated development environment for
operations that modify Dataverse records.

Never commit access tokens or application secrets.

## Authentication and Security

External integrations authenticate through
Microsoft Entra ID.

The project demonstrates the following principles:

- Least-privilege access
- Dataverse security roles
- Application users
- Secure credential management
- Execution context permissions
- Controlled exception messages
- Diagnostic tracing without credentials

Custom APIs do not replace the Dataverse
security model.

## Getting Started

### Prerequisites

- Windows development environment
- .NET SDK
- .NET Framework 4.6.2 reference assemblies
- Microsoft Dataverse development environment
- Dynamics 365 Customer Service
- Plugin Registration Tool
- Appropriate security privileges

### Clone the Repository

```bash
git clone https://github.com/AneteRF/dynamics365-custom-api.git
cd dynamics365-custom-api
```

### Restore Dependencies

```bash
dotnet restore src/Dynamics365.CustomApi/Dynamics365.CustomApi.csproj
```

### Build the Project

```bash
dotnet build src/Dynamics365.CustomApi/Dynamics365.CustomApi.csproj --configuration Release
```

### Register the Assembly

Configure strong-name signing before registering
the assembly in Dataverse.

Register the concrete plugin classes using
the Plugin Registration Tool.

Create the Custom API definitions, request parameters
and response properties in an unmanaged solution.

For detailed configuration instructions:

[Custom API Registration Guide](docs/custom-api-registration.md)

## Unit Testing

The test project uses xUnit and Moq to simulate
Dataverse plugin execution.

The reusable test infrastructure mocks:

- IPluginExecutionContext
- IOrganizationService
- IOrganizationServiceFactory
- ITracingService
- IServiceProvider

Initial test scenarios cover:

- Valid case data
- Missing required attributes
- Invalid case states
- Pending related tasks
- Priority warnings
- Multiple validation errors
- Invalid execution contexts
- QueryExpression verification
- Read-only operation behavior

Run the tests:

```bash
dotnet test tests/Dynamics365.CustomApi.Tests/Dynamics365.CustomApi.Tests.csproj --configuration Release
```

The initial test suite focuses on ValidateCaseApi.
Additional API-specific tests are planned.

## Continuous Integration

GitHub Actions is configured to execute the
following steps:

```mermaid
flowchart LR
    A[Push / Pull Request] --> B[Restore]
    B --> C[Build]
    C --> D[Unit Tests]
    D --> E[Artifacts]
```

The workflow includes:

- Windows-based build environment
- .NET SDK configuration
- NuGet dependency restoration
- Release compilation
- Automated unit test execution
- TRX test reports
- Assembly artifact publication

[View GitHub Actions](https://github.com/AneteRF/dynamics365-custom-api/actions)

The CI workflow does not deploy solutions
to Dataverse environments.

## Application Lifecycle Management

Recommended deployment approach:

```text
Development
    |
    v
Source Control
    |
    v
Continuous Integration
    |
    v
Solution Export
    |
    v
Quality Assurance
    |
    v
Integration Testing
    |
    v
Production
```

The project follows solution-aware development
principles and separates source code, integration
examples, documentation and automated tests.

## Design Principles

- Separation of concerns
- Reusable components
- Centralized business logic
- Explicit integration contracts
- Defensive programming
- Least-privilege security
- Maintainability
- Diagnostic traceability
- Testability
- Controlled error handling

## Project Status and Limitations

This repository is an educational portfolio project,
not a production-ready managed solution.

Current limitations:

- Live Dataverse integration tests are pending.
- Strong-name assembly signing requires configuration.
- Unit tests currently focus on case validation.
- Full idempotency is not implemented.
- Optimistic concurrency is not implemented.
- Queue routing does not implement Unified Routing.
- Power Automate examples are documentation rather
  than exported cloud flow solutions.
- State and status values require environment validation.
- Build and test results should be verified through CI.

## Roadmap

- [x] Reusable Custom API base class
- [x] Eight Customer Service Custom API implementations
- [x] Technical registration documentation
- [x] Postman integration collection
- [x] JavaScript integration library
- [x] Power Automate integration guide
- [x] Initial unit test suite
- [x] GitHub Actions workflow
- [ ] Validate successful CI execution
- [ ] Expand unit tests to all Custom APIs
- [ ] Execute live Dataverse integration tests
- [ ] Implement idempotency controls
- [ ] Implement optimistic concurrency
- [ ] Add automated solution deployment
- [ ] Add Azure Functions integration examples

## Related Projects

### Dynamics 365 JavaScript Toolkit

Reusable client-side scripts for Model-Driven Apps,
form customization, validation, command bar operations
and Customer Service scenarios.

https://github.com/AneteRF/dynamics365-javascript-toolkit

### Dynamics 365 C# Plugins

Server-side business logic, plugin execution pipeline,
case management, repositories, unit tests and
continuous integration.

https://github.com/AneteRF/dynamics365-csharp-plugins

## Author

**Anete Rodrigues Ferreira**

Power Platform & Dynamics 365 Developer

Professional interests:

- Microsoft Dynamics 365
- Microsoft Power Platform
- Dataverse
- C# Backend Development
- Azure Functions
- System Integration
- REST APIs
- Event-Driven Architecture
- DevOps and ALM

GitHub: https://github.com/AneteRF

## License

This project is licensed under the MIT License.

See the [LICENSE](LICENSE) file for details.

---

Independent educational portfolio project.

All examples and business rules are fictional.
This repository is not affiliated with Microsoft
or any employer.
