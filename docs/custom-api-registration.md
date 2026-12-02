
# Dynamics 365 Custom API Registration Guide

## 1. Overview

This guide describes how to build, register, configure,
secure and test the Custom APIs provided by this project.

The project demonstrates enterprise integration patterns
for Microsoft Dataverse and Dynamics 365 Customer Service.

All business rules and examples are fictional and were
created exclusively for educational and portfolio purposes.

## 2. Prerequisites

- Microsoft Dataverse environment
- Dynamics 365 Customer Service
- Power Apps Maker Portal
- Visual Studio or .NET SDK
- .NET Framework 4.6.2 reference assemblies
- Plugin Registration Tool (PRT)
- Postman or another REST API client
- Appropriate Dataverse security privileges

## 3. Solution Configuration

Create an unmanaged solution in the development environment.

| Property | Value |
|---|---|
| Display Name | Customer Service Custom APIs |
| Name | CustomerServiceCustomAPIs |
| Publisher | Demo Publisher |
| Publisher Prefix | demo |
| Version | 1.0.0.0 |

The `demo` publisher prefix is used throughout this project.

If a different prefix is selected, update the Custom API
unique names, C# message constants and integration examples.

## 4. Build the Plugin Assembly

Restore the project dependencies:

```bash
dotnet restore src/Dynamics365.CustomApi/Dynamics365.CustomApi.csproj
```

Build the project:

```bash
dotnet build src/Dynamics365.CustomApi/Dynamics365.CustomApi.csproj --configuration Release
```

Expected assembly location:

```text
src/Dynamics365.CustomApi/bin/Release/net462/Dynamics365.CustomApi.dll
```

Before registering the assembly, configure strong-name signing
using a locally generated signing key.

Do not commit private signing keys or credentials to GitHub.

## 5. Register the Plugin Assembly

Open the Plugin Registration Tool and connect to the
development Dataverse environment.

1. Select Register.
2. Select Register New Assembly.
3. Browse to Dynamics365.CustomApi.dll.
4. Select Sandbox isolation mode.
5. Select Database as the storage location.
6. Select the concrete plugin classes.
7. Register the assembly.

The following plugin types should be available:

- Dynamics365.CustomApi.Apis.GetCaseDetailsApi
- Dynamics365.CustomApi.Apis.CreateCaseApi
- Dynamics365.CustomApi.Apis.ResolveCaseApi
- Dynamics365.CustomApi.Apis.ReopenCaseApi
- Dynamics365.CustomApi.Apis.AssignCaseApi
- Dynamics365.CustomApi.Apis.RouteCaseApi
- Dynamics365.CustomApi.Apis.ValidateCaseApi
- Dynamics365.CustomApi.Apis.GetCustomerCaseHistoryApi

BaseCustomApi is an abstract class and is not registered
as an executable plugin type.

A separate plugin step is not required for the main
operation of a Custom API.

The implementation is associated through the Plugin Type
property of the Custom API definition.

## 6. Custom API Configuration

Navigate to:

Power Apps Maker Portal > Solutions >
Customer Service Custom APIs > New > More > Custom API

Use the following common configuration:

| Property | Value |
|---|---|
| Is Function | No |
| Is Private | No |
| Enabled for Workflow | No |
| Allowed Custom Processing Step Type | None |

All operations are implemented as Actions and are
consumed using HTTP POST.

Read-only operations are also implemented as Actions
to maintain a consistent integration contract.

Enabled for Workflow is disabled because some operations
use parameter types that are not supported by classic
Dataverse workflows.

This does not prevent consumption through the Web API.

## 7. API Catalog

| Custom API | Binding | Entity | Operation |
|---|---|---|---|
| demo_GetCaseDetails | Global | N/A | Read |
| demo_CreateCase | Global | N/A | Create |
| demo_ResolveCase | Entity | incident | Resolve |
| demo_ReopenCase | Entity | incident | Reopen |
| demo_AssignCase | Entity | incident | Assign |
| demo_RouteCase | Entity | incident | Route |
| demo_ValidateCase | Entity | incident | Validate |
| demo_GetCustomerCaseHistory | Global | N/A | Read |

## 8. Get Case Details

### Configuration

- Display Name: Get Case Details
- Unique Name: demo_GetCaseDetails
- Binding Type: Global
- Plugin Type: GetCaseDetailsApi

### Request Parameters

| Unique Name | Type | Optional |
|---|---|---|
| CaseId | Guid | No |

### Response Properties

| Unique Name | Type |
|---|---|
| CaseId | Guid |
| TicketNumber | String |
| Title | String |
| CustomerId | Guid |
| CustomerName | String |
| CustomerType | String |
| OwnerName | String |
| Priority | Integer |
| State | Integer |
| Status | Integer |
| CreatedOn | DateTime |
| ModifiedOn | DateTime |
| Success | Boolean |
| Message | String |

### Endpoint

```http
POST /api/data/v9.2/demo_GetCaseDetails
```

## 9. Create Case

### Configuration

- Display Name: Create Case
- Unique Name: demo_CreateCase
- Binding Type: Global
- Plugin Type: CreateCaseApi

### Request Parameters

| Unique Name | Type | Optional |
|---|---|---|
| Title | String | No |
| Description | String | No |
| CustomerId | Guid | No |
| CustomerType | String | No |
| SubjectId | Guid | No |
| Priority | Integer | Yes |

### Response Properties

| Unique Name | Type |
|---|---|
| CaseId | Guid |
| TicketNumber | String |
| CreatedOn | DateTime |
| Success | Boolean |
| Message | String |

### Endpoint

```http
POST /api/data/v9.2/demo_CreateCase
```

## 10. Resolve Case

### Configuration

- Display Name: Resolve Case
- Unique Name: demo_ResolveCase
- Binding Type: Entity
- Bound Entity Logical Name: incident
- Plugin Type: ResolveCaseApi

### Request Parameters

| Unique Name | Type | Optional |
|---|---|---|
| ResolutionSubject | String | No |
| ResolutionDescription | String | No |

### Response Properties

| Unique Name | Type |
|---|---|
| CaseId | Guid |
| TicketNumber | String |
| ResolutionId | Guid |
| State | Integer |
| Status | Integer |
| Success | Boolean |
| Message | String |

### Endpoint

```http
POST /api/data/v9.2/incidents({caseId})/Microsoft.Dynamics.CRM.demo_ResolveCase
```

### Business Rules

- Only active cases can be resolved.
- Related open tasks prevent resolution.
- Resolution subject and description are required.
- Native CloseIncidentRequest is used.
- The resolution activity is created by the native operation.

## 11. Reopen Case

### Configuration

- Display Name: Reopen Case
- Unique Name: demo_ReopenCase
- Binding Type: Entity
- Bound Entity Logical Name: incident
- Plugin Type: ReopenCaseApi

### Request Parameters

| Unique Name | Type | Optional |
|---|---|---|
| ReopenReason | String | No |

### Response Properties

| Unique Name | Type |
|---|---|
| CaseId | Guid |
| TicketNumber | String |
| PreviousState | Integer |
| PreviousStatus | Integer |
| State | Integer |
| Status | Integer |
| NoteId | Guid |
| Success | Boolean |
| Message | String |

### Endpoint

```http
POST /api/data/v9.2/incidents({caseId})/Microsoft.Dynamics.CRM.demo_ReopenCase
```

### Business Rules

- Only resolved cases can be reopened.
- A reopening reason is required.
- The case is reactivated.
- A timeline note records the reopening operation.

## 12. Assign Case

### Configuration

- Display Name: Assign Case
- Unique Name: demo_AssignCase
- Binding Type: Entity
- Bound Entity Logical Name: incident
- Plugin Type: AssignCaseApi

### Request Parameters

| Unique Name | Type | Optional |
|---|---|---|
| OwnerId | Guid | No |
| OwnerType | String | No |
| AssignmentReason | String | No |

### Response Properties

| Unique Name | Type |
|---|---|
| CaseId | Guid |
| TicketNumber | String |
| PreviousOwnerId | Guid |
| PreviousOwnerName | String |
| NewOwnerId | Guid |
| NewOwnerName | String |
| NewOwnerType | String |
| NoteId | Guid |
| Success | Boolean |
| Message | String |

### Endpoint

```http
POST /api/data/v9.2/incidents({caseId})/Microsoft.Dynamics.CRM.demo_AssignCase
```

### Business Rules

- Only active cases can be assigned.
- Supported owner types are systemuser and team.
- Disabled users are rejected.
- Access teams cannot own records.
- Redundant ownership changes are rejected.
- Assignment history is recorded in a timeline note.

AssignRequest is included to demonstrate a specialized
SDK message. Updating ownerid is the recommended
alternative for modern Dataverse implementations.

## 13. Route Case

### Configuration

- Display Name: Route Case
- Unique Name: demo_RouteCase
- Binding Type: Entity
- Bound Entity Logical Name: incident
- Plugin Type: RouteCaseApi

### Request Parameters

| Unique Name | Type | Optional |
|---|---|---|
| DestinationQueueId | Guid | No |
| RoutingReason | String | No |

### Response Properties

| Unique Name | Type |
|---|---|
| CaseId | Guid |
| TicketNumber | String |
| PreviousQueueId | Guid |
| PreviousQueueName | String |
| DestinationQueueId | Guid |
| DestinationQueueName | String |
| QueueItemId | Guid |
| NoteId | Guid |
| Success | Boolean |
| Message | String |

### Endpoint

```http
POST /api/data/v9.2/incidents({caseId})/Microsoft.Dynamics.CRM.demo_RouteCase
```

### Business Rules

- Only active cases can be routed.
- The destination queue must be active.
- Existing queue items are evaluated.
- Redundant routing operations are rejected.
- Ambiguous queue item relationships require manual review.
- AddToQueueRequest performs the routing operation.
- Routing history is recorded in a timeline note.

This implementation demonstrates conventional queue
management and does not implement Unified Routing.

## 14. Validate Case

### Configuration

- Display Name: Validate Case
- Unique Name: demo_ValidateCase
- Binding Type: Entity
- Bound Entity Logical Name: incident
- Plugin Type: ValidateCaseApi

### Request Parameters

No additional request parameters are required.

### Response Properties

| Unique Name | Type |
|---|---|
| CaseId | Guid |
| TicketNumber | String |
| IsValid | Boolean |
| CanResolve | Boolean |
| HasOpenTasks | Boolean |
| ErrorCount | Integer |
| WarningCount | Integer |
| Errors | StringArray |
| Warnings | StringArray |
| Success | Boolean |
| Message | String |

### Endpoint

```http
POST /api/data/v9.2/incidents({caseId})/Microsoft.Dynamics.CRM.demo_ValidateCase
```

### Business Rules

- Validate required case attributes.
- Validate customer reference type.
- Validate current case state.
- Detect related open tasks.
- Return priority warnings.
- Return structured validation results.
- Do not modify Dataverse records.

A successful API execution does not necessarily mean
that the case passed business validation.

Consumers must evaluate the IsValid and CanResolve
response properties.

## 15. Get Customer Case History

### Configuration

- Display Name: Get Customer Case History
- Unique Name: demo_GetCustomerCaseHistory
- Binding Type: Global
- Plugin Type: GetCustomerCaseHistoryApi

### Request Parameters

| Unique Name | Type | Optional |
|---|---|---|
| CustomerId | Guid | No |
| CustomerType | String | No |
| State | Integer | Yes |
| Priority | Integer | Yes |
| PageNumber | Integer | Yes |
| PageSize | Integer | Yes |
| PagingCookie | String | Yes |
| StartDate | DateTime | Yes |
| EndDate | DateTime | Yes |

### Response Properties

| Unique Name | Type |
|---|---|
| CustomerId | Guid |
| CustomerName | String |
| CustomerType | String |
| Cases | EntityCollection |
| RecordCount | Integer |
| TotalRecordCount | Integer |
| TotalRecordCountLimitExceeded | Boolean |
| PageNumber | Integer |
| PageSize | Integer |
| HasMoreRecords | Boolean |
| PagingCookie | String |
| Success | Boolean |
| Message | String |

For the Cases response property, configure:

- Type: EntityCollection
- Logical Entity Name: incident

### Endpoint

```http
POST /api/data/v9.2/demo_GetCustomerCaseHistory
```

### Pagination

The default page size is 20 records.

The maximum page size is 100 records.

When HasMoreRecords is true, increment PageNumber
and submit the returned PagingCookie with the same
filters and ordering.

TotalRecordCount is subject to Dataverse counting limits.

The implementation does not provide snapshot isolation
across multiple page requests.

## 16. Bound vs. Unbound Custom APIs

### Unbound Custom API

An unbound Custom API is not associated with a specific
Dataverse record.

```http
POST /api/data/v9.2/demo_CreateCase
```

Required identifiers are provided through request parameters.

### Bound Custom API

A bound Custom API is associated with a specific
Dataverse entity or entity collection.

```http
POST /api/data/v9.2/incidents({caseId})/Microsoft.Dynamics.CRM.demo_ResolveCase
```

For entity-bound operations, Dataverse automatically
provides the Target input parameter.

Do not create an additional Target request parameter.

The C# implementation retrieves the Target as an
EntityReference.

## 17. Authentication

External consumers must authenticate using Microsoft Entra ID.

Supported integration scenarios include:

- Delegated user authentication
- Application authentication
- Dataverse application users
- Service-to-service integrations

For application authentication, configure:

1. Microsoft Entra application registration.
2. Appropriate application credentials.
3. Dataverse application user.
4. Required Dataverse security roles.
5. Access token acquisition.

Example token endpoint:

```http
POST https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token
```

Example OAuth parameters:

```text
grant_type=client_credentials
client_id={clientId}
client_secret={clientSecret}
scope=https://{organization}.crm.dynamics.com/.default
```

Use application certificates or securely managed credentials
where appropriate.

Never commit access tokens, client secrets, certificates
or private keys to source control.

## 18. HTTP Request Headers

Use the following headers when consuming the Web API:

```http
Authorization: Bearer {access_token}
Content-Type: application/json
Accept: application/json
OData-Version: 4.0
OData-MaxVersion: 4.0
```

## 19. Security and Permissions

The BaseCustomApi class creates the organization service
using the execution context user.

The implementation does not intentionally elevate privileges.

Required privileges depend on the operation.

| Operation | Main privileges |
|---|---|
| Get Case Details | Read Case |
| Create Case | Create Case, Read related records, Append, Append To |
| Resolve Case | Read and Write Case, Create Case Resolution |
| Reopen Case | Read and Write Case, Create Note |
| Assign Case | Read, Write and Assign Case, Read User or Team, Create Note |
| Route Case | Read Case, Queue and Queue Item, required queue operation privileges |
| Validate Case | Read Case and Task |
| Get Customer Case History | Read Case, Contact or Account |

This table is a starting point, not an exhaustive
security role specification.

Validate record ownership, business unit access,
privilege depth, Append and Append To permissions,
queue membership and cascading behavior.

Custom APIs can also use the Execute Privilege Name
property to require an existing Dataverse privilege.

Select an appropriate privilege based on the
organization's security model.

Is Private is not an authorization mechanism.

## 20. Error Handling

The implementation uses InvalidPluginExecutionException
for business rule violations.

Unexpected exceptions are traced and returned through
a controlled plugin error.

Example error response:

```json
{
    "error": {
        "code": "<dataverse_error_code>",
        "message": "Only active cases can be resolved."
    }
}
```

Actual HTTP status codes and error codes depend on
the Dataverse platform and the underlying failure.

Consumers must handle:

- Authentication failures
- Authorization failures
- Invalid request parameters
- Missing or inaccessible records
- Business validation failures
- Service protection limits
- Transient integration failures

Do not automatically retry non-idempotent operations
without evaluating whether the previous request succeeded.

## 21. Diagnostic Tracing

The BaseCustomApi class uses ITracingService.

Diagnostic information includes:

- Custom API message name
- Execution stage
- Execution depth
- Correlation ID
- Execution user
- Operation progress
- Exception information

Enable Plugin Trace Logging in the development
environment when troubleshooting.

Use exception-only logging or an appropriate
production logging strategy outside development.

Avoid logging credentials, access tokens and
unnecessary customer information.

## 22. Application Lifecycle Management

Recommended deployment flow:

```text
Development
    |
    v
Source Control
    |
    v
Build and Unit Tests
    |
    v
Solution Export
    |
    v
Quality Assurance
    |
    v
Integration Tests
    |
    v
Production
```

Recommended practices:

- Use unmanaged solutions in development.
- Use managed solutions in downstream environments.
- Include the plugin assembly and Custom API definitions.
- Include request parameters and response properties.
- Maintain solution versioning.
- Use environment-specific configuration.
- Validate dependencies before importing.
- Review security privileges before deployment.
- Maintain backward-compatible integration contracts.

## 23. Testing Checklist

### Get Case Details

- [ ] Retrieve an existing case.
- [ ] Reject an empty CaseId.
- [ ] Handle a missing or inaccessible case.

### Create Case

- [ ] Create a case for a contact.
- [ ] Create a case for an account.
- [ ] Reject invalid customer references.
- [ ] Reject invalid priority values.
- [ ] Validate required fields.

### Resolve Case

- [ ] Resolve an active case.
- [ ] Reject a case with open tasks.
- [ ] Reject an already resolved case.
- [ ] Verify the incident resolution record.
- [ ] Verify the returned resolution identifier.

### Reopen Case

- [ ] Reopen a resolved case.
- [ ] Reject an active case.
- [ ] Reject a canceled case.
- [ ] Validate the reopening reason.
- [ ] Verify timeline note creation.

### Assign Case

- [ ] Assign a case to an enabled user.
- [ ] Assign a case to an eligible owner team.
- [ ] Reject a disabled user.
- [ ] Reject an access team.
- [ ] Reject redundant assignments.
- [ ] Verify ownership and timeline history.

### Route Case

- [ ] Add a case to a queue.
- [ ] Move a case between queues.
- [ ] Reject an inactive queue.
- [ ] Reject redundant routing.
- [ ] Review ambiguous queue item relationships.
- [ ] Verify the resulting queue item.

### Validate Case

- [ ] Validate a complete case.
- [ ] Return multiple validation errors.
- [ ] Return priority warnings.
- [ ] Detect open tasks.
- [ ] Verify that no records are modified.

### Get Customer Case History

- [ ] Retrieve contact case history.
- [ ] Retrieve account case history.
- [ ] Filter by state and priority.
- [ ] Filter by creation date.
- [ ] Validate pagination and paging cookies.
- [ ] Handle an empty result.
- [ ] Validate record count limits.

## 24. Known Limitations

- Business rules are illustrative and environment-specific.
- State and status values must be validated before deployment.
- Shared business validation logic requires further refactoring.
- Full idempotency is not implemented.
- Optimistic concurrency is not implemented.
- Queue routing does not implement Unified Routing.
- Timeline notes do not replace native Dataverse auditing.
- Pre-validation does not guarantee subsequent operation success.
- The sample assembly requires signing before registration.
- Unit tests and integration tests must be executed
  before production use.

## 25. Official Microsoft Documentation

- Custom APIs:
  https://learn.microsoft.com/power-apps/developer/data-platform/custom-api

- Create a Custom API:
  https://learn.microsoft.com/power-apps/developer/data-platform/create-custom-api-maker-portal

- Register a plugin:
  https://learn.microsoft.com/power-apps/developer/data-platform/register-plug-in

- Use Web API actions:
  https://learn.microsoft.com/power-apps/developer/data-platform/webapi/use-web-api-actions

- QueryExpression:
  https://learn.microsoft.com/power-apps/developer/data-platform/org-service/queryexpression/overview

- Dataverse authentication:
  https://learn.microsoft.com/power-apps/developer/data-platform/authentication

- Plugin tracing:
  https://learn.microsoft.com/power-apps/developer/data-platform/logging-tracing

---

This project is an independent educational portfolio
and is not affiliated with Microsoft or any employer.
