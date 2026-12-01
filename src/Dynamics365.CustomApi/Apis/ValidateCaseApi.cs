
using System;
using System.Collections.Generic;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Dynamics365.CustomApi.Core;

namespace Dynamics365.CustomApi.Apis
{
    /// <summary>
    /// Validates customer service cases against
    /// business rules without modifying records.
    /// </summary>
    public sealed class ValidateCaseApi : BaseCustomApi
    {
        private const string ApiName = "demo_ValidateCase";
        private const string CaseEntity = "incident";

        private const int ActiveState = 0;
        private const int OpenTaskState = 0;
        private const int HighPriority = 1;

        protected override void ExecuteApi(
            IPluginExecutionContext context,
            IOrganizationService service,
            ITracingService tracingService)
        {
            if (!string.Equals(
                context.MessageName,
                ApiName,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidPluginExecutionException(
                    "Invalid Custom API message.");
            }

            var target = GetTargetReference(
                context,
                CaseEntity);

            tracingService.Trace(
                "Starting case validation. Case ID: {0}",
                target.Id);

            var errors = new List<string>();
            var warnings = new List<string>();

            // Retrieve the required case attributes.
            var caseRecord = service.Retrieve(
                CaseEntity,
                target.Id,
                new ColumnSet(
                    "ticketnumber",
                    "title",
                    "description",
                    "customerid",
                    "subjectid",
                    "ownerid",
                    "prioritycode",
                    "statecode",
                    "statuscode"));

            // Execute independent business validations.
            ValidateRequiredFields(
                caseRecord,
                errors);

            ValidateCaseState(
                caseRecord,
                errors);

            ValidateCustomer(
                caseRecord,
                errors);

            ValidatePriority(
                caseRecord,
                warnings);

            var hasOpenTasks = HasOpenTasks(
                service,
                target.Id);

            if (hasOpenTasks)
            {
                errors.Add(
                    "OPEN_TASKS: Related tasks must be " +
                    "completed before resolving the case.");
            }

            // Return all validation results.
            PopulateResponse(
                context,
                caseRecord,
                errors,
                warnings,
                hasOpenTasks);

            tracingService.Trace(
                "Case validation completed. " +
                "Errors: {0} | Warnings: {1}",
                errors.Count,
                warnings.Count);
        }

        private static void ValidateRequiredFields(
            Entity caseRecord,
            List<string> errors)
        {
            var title = caseRecord
                .GetAttributeValue<string>("title");

            var description = caseRecord
                .GetAttributeValue<string>("description");

            var subject = caseRecord
                .GetAttributeValue<EntityReference>(
                    "subjectid");

            var owner = caseRecord
                .GetAttributeValue<EntityReference>(
                    "ownerid");

            if (string.IsNullOrWhiteSpace(title))
            {
                errors.Add(
                    "TITLE_REQUIRED: Case title is required.");
            }
            else if (title.Trim().Length > 200)
            {
                errors.Add(
                    "TITLE_TOO_LONG: Case title cannot " +
                    "exceed 200 characters.");
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                errors.Add(
                    "DESCRIPTION_REQUIRED: " +
                    "Case description is required.");
            }
            else if (description.Trim().Length < 20)
            {
                errors.Add(
                    "DESCRIPTION_TOO_SHORT: Description " +
                    "must contain at least 20 characters.");
            }

            if (subject == null ||
                subject.Id == Guid.Empty)
            {
                errors.Add(
                    "SUBJECT_REQUIRED: " +
                    "A case subject must be selected.");
            }

            if (owner == null ||
                owner.Id == Guid.Empty)
            {
                errors.Add(
                    "OWNER_REQUIRED: " +
                    "A case owner must be assigned.");
            }
        }

        private static void ValidateCaseState(
            Entity caseRecord,
            List<string> errors)
        {
            var state = caseRecord
                .GetAttributeValue<OptionSetValue>(
                    "statecode");

            if (state == null ||
                state.Value != ActiveState)
            {
                errors.Add(
                    "INVALID_STATE: Only active cases " +
                    "can be resolved.");
            }
        }

        private static void ValidateCustomer(
            Entity caseRecord,
            List<string> errors)
        {
            var customer = caseRecord
                .GetAttributeValue<EntityReference>(
                    "customerid");

            if (customer == null ||
                customer.Id == Guid.Empty)
            {
                errors.Add(
                    "CUSTOMER_REQUIRED: " +
                    "A customer must be associated with the case.");

                return;
            }

            if (customer.LogicalName != "contact" &&
                customer.LogicalName != "account")
            {
                errors.Add(
                    "INVALID_CUSTOMER_TYPE: " +
                    "Customer must be a contact or account.");
            }
        }

        private static void ValidatePriority(
            Entity caseRecord,
            List<string> warnings)
        {
            var priority = caseRecord
                .GetAttributeValue<OptionSetValue>(
                    "prioritycode");

            if (priority == null)
            {
                warnings.Add(
                    "PRIORITY_MISSING: " +
                    "Case priority has not been defined.");

                return;
            }

            if (priority.Value == HighPriority)
            {
                warnings.Add(
                    "HIGH_PRIORITY: Review the resolution " +
                    "carefully before closing this case.");
            }
            else if (priority.Value != 2 &&
                     priority.Value != 3)
            {
                warnings.Add(
                    "UNKNOWN_PRIORITY: Review the " +
                    "configured priority value.");
            }
        }

        private static bool HasOpenTasks(
            IOrganizationService service,
            Guid caseId)
        {
            var query = new QueryExpression("task")
            {
                ColumnSet = new ColumnSet("activityid"),
                TopCount = 1
            };

            query.Criteria.AddCondition(
                "regardingobjectid",
                ConditionOperator.Equal,
                caseId);

            query.Criteria.AddCondition(
                "statecode",
                ConditionOperator.Equal,
                OpenTaskState);

            var result = service.RetrieveMultiple(query);

            return result.Entities.Count > 0;
        }

        private static void PopulateResponse(
            IPluginExecutionContext context,
            Entity caseRecord,
            List<string> errors,
            List<string> warnings,
            bool hasOpenTasks)
        {
            var isValid = errors.Count == 0;

            SetOutputParameter(
                context,
                "CaseId",
                caseRecord.Id);

            SetOutputParameter(
                context,
                "TicketNumber",
                caseRecord.GetAttributeValue<string>(
                    "ticketnumber") ?? string.Empty);

            SetOutputParameter(
                context,
                "IsValid",
                isValid);

            SetOutputParameter(
                context,
                "CanResolve",
                isValid);

            SetOutputParameter(
                context,
                "HasOpenTasks",
                hasOpenTasks);

            SetOutputParameter(
                context,
                "ErrorCount",
                errors.Count);

            SetOutputParameter(
                context,
                "WarningCount",
                warnings.Count);

            SetOutputParameter(
                context,
                "Errors",
                errors.ToArray());

            SetOutputParameter(
                context,
                "Warnings",
                warnings.ToArray());

            SetOutputParameter(
                context,
                "Success",
                true);

            SetOutputParameter(
                context,
                "Message",
                isValid
                    ? "Case validation passed."
                    : "Case validation failed. Review the errors.");
        }
    }
}
