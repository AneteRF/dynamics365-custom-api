
# Power Automate Integration

## Overview

This guide demonstrates how to consume Dynamics 365
Customer Service Custom APIs using Microsoft Power Automate
and the Microsoft Dataverse connector.

The integration centralizes business rules in C# while
using cloud flows for process orchestration.

All examples are fictional and intended for educational
and portfolio purposes.

## 1. Architecture

```mermaid
flowchart TD
    A[Cloud Flow Trigger] --> B[Input Validation]
    B --> C[Dataverse Connector]
    C --> D[Custom API]
    D --> E[C# Plugin]
    E --> F[Dataverse Tables]
    F --> G[Structured Response]
    G --> H[Flow Decision]
    H --> I[Success Handling]
    H --> J[Business Error Handling]
```

## 2. Prerequisites

- Microsoft Power Automate
- Microsoft Dataverse connector
- Registered Custom APIs
- Appropriate Dataverse security roles
- Development environment
- Solution-aware cloud flows
- Connection references

The Custom APIs must be registered before creating
the integration flows.

## 3. Available Custom APIs

| Custom API | Action Type |
|---|---|
| demo_GetCaseDetails | Unbound |
| demo_CreateCase | Unbound |
| demo_ResolveCase | Bound |
| demo_ReopenCase | Bound |
| demo_AssignCase | Bound |
| demo_RouteCase | Bound |
| demo_ValidateCase | Bound |
| demo_GetCustomerCaseHistory | Unbound |

All APIs are implemented as Actions.

The Enabled for Workflow property is disabled because
of classic workflow parameter type restrictions.

Power Automate uses the Dataverse connector rather
than the classic workflow designer.

Verify that each operation and its parameters are
available in the connector before implementation.

## 4. Unbound Actions

Use the Microsoft Dataverse connector action:

Perform an unbound action

Unbound actions are not associated with a specific
Dataverse record.

### 4.1 Get Case Details

Action name:

demo_GetCaseDetails

Input parameters:

| Parameter | Example |
|---|---|
| CaseId | Case record GUID |

Example expression:

```text
body('Get_Case_Details')?['TicketNumber']
```

Retrieve the current case state:

```text
body('Get_Case_Details')?['State']
```

### 4.2 Create Case

Action name:

demo_CreateCase

Input parameters:

| Parameter | Example |
|---|---|
| Title | Payment issue |
| Description | Customer reported an incorrect invoice amount. |
| CustomerId | Customer GUID |
| CustomerType | contact |
| SubjectId | Subject GUID |
| Priority | 2 |

Retrieve the generated case identifier:

```text
body('Create_Case')?['CaseId']
```

Retrieve the generated ticket number:

```text
body('Create_Case')?['TicketNumber']
```

Store the returned CaseId for subsequent operations.

### 4.3 Get Customer Case History

Action name:

demo_GetCustomerCaseHistory

Input parameters:

| Parameter | Example |
|---|---|
| CustomerId | Customer GUID |
| CustomerType | contact |
| State | 0 |
| Priority | -1 |
| PageNumber | 1 |
| PageSize | 20 |

Retrieve the returned records:

```text
body('Get_Customer_Case_History')?['Cases']
```

Check whether additional pages exist:

```text
equals(
    body('Get_Customer_Case_History')?['HasMoreRecords'],
    true
)
```

Retrieve the paging cookie:

```text
body('Get_Customer_Case_History')?['PagingCookie']
```

## 5. Bound Actions

Use the Microsoft Dataverse connector action:

Perform a bound action

Configure the following properties:

- Table name: Cases
- Row ID: Case record GUID
- Action name: Custom API unique name

The connector supplies the bound record reference.

Do not create a separate Target request parameter.

### 5.1 Validate Case

Action name:

demo_ValidateCase

No additional request parameters are required.

Check whether the case can be resolved:

```text
equals(
    body('Validate_Case')?['CanResolve'],
    true
)
```

Retrieve validation errors:

```text
join(
    coalesce(
        body('Validate_Case')?['Errors'],
        json('[]')
    ),
    decodeUriComponent('%0A')
)
```

Retrieve validation warnings:

```text
join(
    coalesce(
        body('Validate_Case')?['Warnings'],
        json('[]')
    ),
    decodeUriComponent('%0A')
)
```

A successful HTTP response does not necessarily
mean that business validation passed.

Always evaluate CanResolve and IsValid.

### 5.2 Resolve Case

Action name:

demo_ResolveCase

| Parameter | Example |
|---|---|
| ResolutionSubject | Issue resolved |
| ResolutionDescription | The customer confirmed that the issue was resolved. |

Check the resulting state:

```text
equals(
    body('Resolve_Case')?['State'],
    1
)
```

The Custom API uses the native CloseIncidentRequest
message to resolve the case.

Avoid replacing the resolution operation with a
direct statecode and statuscode update.

### 5.3 Reopen Case

Action name:

demo_ReopenCase

| Parameter | Example |
|---|---|
| ReopenReason | Customer reported that the original issue persists. |

Check the resulting state:

```text
equals(
    body('Reopen_Case')?['State'],
    0
)
```

### 5.4 Assign Case

Action name:

demo_AssignCase

| Parameter | Example |
|---|---|
| OwnerId | User or team GUID |
| OwnerType | systemuser |
| AssignmentReason | Assign case to a specialized support agent. |

Retrieve the new owner:

```text
body('Assign_Case')?['NewOwnerName']
```

### 5.5 Route Case

Action name:

demo_RouteCase

| Parameter | Example |
|---|---|
| DestinationQueueId | Queue GUID |
| RoutingReason | Route case to the financial support queue. |

Retrieve the resulting queue item:

```text
body('Route_Case')?['QueueItemId']
```

Retrieve the destination queue name:

```text
body('Route_Case')?['DestinationQueueName']
```

## 6. Automated Case Resolution

This example demonstrates a controlled case
resolution process.

### Trigger

Use a manually triggered cloud flow for initial testing.

Input parameters:

- CaseId
- ResolutionSubject
- ResolutionDescription

For event-driven automation, use the Dataverse trigger:

When a row is added, modified or deleted

Configure trigger filtering according to the
organization's business requirements.

### Process

```mermaid
flowchart TD
    A[Trigger] --> B[Get Case Details]
    B --> C[Validate Case]
    C --> D{CanResolve}
    D -->|Yes| E[Resolve Case]
    D -->|No| F[Return Validation Errors]
    E --> G[Verify Result]
    G --> H[Record Success]
    F --> I[Record Business Rejection]
```

### Resolution Condition

```text
and(
    equals(
        body('Validate_Case')?['Success'],
        true
    ),
    equals(
        body('Validate_Case')?['CanResolve'],
        true
    )
)
```

If the condition is true, execute demo_ResolveCase.

Otherwise, record the business validation errors
without attempting to resolve the case.

The resolution API must still perform its own
mandatory validations.

## 7. Try, Catch and Finally Pattern

Use Power Automate scopes to organize error handling.

### Scope_Try

Contains the main business operations:

- Get case details
- Validate case
- Evaluate business conditions
- Resolve case when allowed
- Store the processing result

### Scope_Catch

Configure Run After for Scope_Try:

- Has failed
- Has timed out

Capture execution details:

```text
result('Scope_Try')
```

Retrieve the current flow run identifier:

```text
workflow()?['run']?['name']
```

Record diagnostic information without exposing
credentials or unnecessary customer data.

### Scope_Finally

Configure Run After for Scope_Catch:

- Is successful
- Has failed
- Is skipped
- Has timed out

Use this scope for:

- Final processing status
- Execution duration
- Temporary flag cleanup
- Operational logging

If the Catch scope handles a technical failure,
preserve that failure in the final flow outcome.

Use a final condition and Terminate action after
cleanup when a failed run status is required.

Do not terminate the flow before required cleanup.

## 8. Business Errors vs. Technical Errors

| Scenario | Classification | Handling |
|---|---|---|
| Missing required case field | Business | Correct case data |
| Open related tasks | Business | Complete pending tasks |
| Inactive destination queue | Business | Review queue configuration |
| Authentication failure | Technical | Review connection |
| Missing privileges | Technical | Review security roles |
| HTTP 429 | Transient | Controlled retry |
| Network timeout | Potentially transient | Verify operation outcome |
| Unexpected plugin exception | Technical | Investigate diagnostics |

A Custom API may return a successful HTTP response
with business validation errors.

Other business rule violations may be returned as
Dataverse errors through InvalidPluginExecutionException.

Do not classify every failed connector action as
a transient technical failure.

## 9. Retry Policy

Read-only operations may use an exponential
retry policy for transient failures.

Examples:

- Get Case Details
- Validate Case
- Get Customer Case History

Write operations require additional care:

- Create Case
- Resolve Case
- Reopen Case
- Assign Case
- Route Case

Disable automatic retries for write operations
when idempotency cannot be guaranteed.

A timeout does not necessarily mean that the
operation failed.

Verify the current Dataverse record before
attempting another write operation.

## 10. Idempotency and Reprocessing

A production integration should use a persistent
processing control mechanism.

Example custom table:

demo_integrationexecution

Suggested columns:

| Column | Purpose |
|---|---|
| demo_operationid | Unique operation identifier |
| demo_operationname | Custom API operation |
| demo_recordid | Related record identifier |
| demo_processingstatus | Processing status |
| demo_attemptcount | Number of attempts |
| demo_correlationid | Diagnostic correlation |
| demo_lasterror | Last error |
| demo_processedon | Completion timestamp |

Suggested processing statuses:

- Pending
- Processing
- Completed
- Failed

Configure an alternate key using the operation
identifier to help prevent duplicate processing.

Use atomic claiming or concurrency controls
to prevent simultaneous processing.

A control table alone does not guarantee
exactly-once execution.

This table is a proposed architectural extension
and is not implemented in the current repository.

## 11. Pagination Pattern

Initialize the following variables:

| Variable | Type | Initial Value |
|---|---|---|
| PageNumber | Integer | 1 |
| PageSize | Integer | 20 |
| PagingCookie | String | Empty |
| HasMoreRecords | Boolean | true |

Create a Do Until loop with this condition:

```text
equals(
    variables('HasMoreRecords'),
    false
)
```

Inside the loop:

1. Execute demo_GetCustomerCaseHistory.
2. Process the returned Cases collection.
3. Update HasMoreRecords.
4. Store the returned PagingCookie.
5. Increment PageNumber.

Use the same customer, filters and ordering
for every page request.

Configure an appropriate loop iteration limit
and timeout.

If the iteration limit is reached before
HasMoreRecords becomes false, report incomplete
processing instead of reporting success.

Avoid storing large datasets in flow variables
when records can be processed incrementally.

## 12. Trigger Filtering and Loop Prevention

When using Dataverse update triggers:

- Configure Select Columns.
- Configure Filter Rows.
- Use trigger conditions when appropriate.
- Avoid monitoring unrelated attributes.
- Avoid updating trigger columns unnecessarily.
- Use processing flags where required.
- Consider concurrent executions.

Example trigger condition:

```text
@and(
    equals(
        triggerOutputs()?['body/demo_processingrequested'],
        true
    ),
    equals(
        triggerOutputs()?['body/statecode'],
        0
    )
)
```

The demo_processingrequested column is illustrative
and must be created before using this example.

Ensure that cleanup updates do not trigger
unintended processing.

Select Columns and trigger conditions reduce
unnecessary executions but do not replace
idempotency and concurrency controls.

## 13. Connection References and ALM

Create cloud flows inside a Dataverse solution.

Use connection references instead of relying
on personal connections.

Use environment variables for:

- Environment-specific configuration
- Default queue identifiers
- Integration endpoints
- Notification destinations

Recommended deployment process:

```text
Development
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

Validate connection references, environment
variables and security roles during deployment.

## 14. Security Best Practices

- Apply least-privilege access.
- Use approved service accounts or application
  identities where supported.
- Avoid storing secrets in flow definitions.
- Use secure inputs and outputs for sensitive data.
- Review access to flow run history.
- Avoid unnecessary customer data in logs.
- Follow organizational DLP policies.

The Custom API executes according to its configured
Dataverse security context.

The integration must not bypass security controls.

## 15. Testing Checklist

- [ ] Execute each unbound action.
- [ ] Execute each bound action.
- [ ] Validate successful case creation.
- [ ] Validate business rule rejection.
- [ ] Resolve an eligible case.
- [ ] Reject a case with open tasks.
- [ ] Validate technical exception handling.
- [ ] Verify Finally scope execution.
- [ ] Test pagination.
- [ ] Test missing privileges.
- [ ] Test duplicate processing scenarios.
- [ ] Test timeout recovery.
- [ ] Verify trigger loop prevention.
- [ ] Validate solution deployment.

## 16. Known Limitations

- This directory contains integration documentation,
  not an exported Power Automate solution.
- Connector action discovery must be verified
  in the target environment.
- Complex response parameters may require additional
  parsing or an authenticated Web API integration.
- The proposed processing control table is not implemented.
- Full idempotency is not implemented.
- Automatic retry behavior requires environment testing.
- Business rules must be adapted before production use.
- Integration scenarios have not been executed
  against a live Dataverse environment.

## 17. References

Microsoft Dataverse Connector:

https://learn.microsoft.com/connectors/commondataserviceforapps/

Dataverse Actions in Power Automate:

https://learn.microsoft.com/power-automate/dataverse/bound-unbound

Power Automate Error Handling:

https://learn.microsoft.com/power-automate/guidance/coding-guidelines/error-handling

Dataverse Custom APIs:

https://learn.microsoft.com/power-apps/developer/data-platform/custom-api

---

Independent educational portfolio project.
