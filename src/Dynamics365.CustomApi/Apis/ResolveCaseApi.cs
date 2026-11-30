
using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Crm.Sdk.Messages;
using Dynamics365.CustomApi.Core;

namespace Dynamics365.CustomApi.Apis
{
    /// <summary>
    /// Resolves customer service cases using the
    /// native Dataverse CloseIncident message.
    /// </summary>
    public sealed class ResolveCaseApi : BaseCustomApi
    {
        private const string ApiName = "demo_ResolveCase";
        private const string CaseEntity = "incident";

        private const int ActiveState = 0;
        private const int OpenTaskState = 0;
        private const int ResolvedStatus = 5;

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

            // Retrieve the bound case reference.
            var target = GetTargetReference(
                context,
                CaseEntity);

            var resolutionSubject = GetRequiredParameter<string>(
                context,
                "ResolutionSubject");

            var resolutionDescription = GetRequiredParameter<string>(
                context,
                "ResolutionDescription");

            ValidateInput(
                resolutionSubject,
                resolutionDescription);

            tracingService.Trace(
                "Starting case resolution. Case ID: {0}",
                target.Id);

            var caseRecord = service.Retrieve(
                CaseEntity,
                target.Id,
                new ColumnSet(
                    "ticketnumber",
                    "statecode",
                    "statuscode"));

            ValidateCaseState(caseRecord);

            ValidatePendingTasks(
                service,
                target.Id);

            // Build the incident resolution entity.
            var resolutionId = Guid.NewGuid();

            var resolution = new Entity(
                "incidentresolution",
                resolutionId)
            {
                ["incidentid"] = target,
                ["subject"] = resolutionSubject.Trim(),
                ["description"] = resolutionDescription.Trim()
            };

            // Execute the native case resolution operation.
            var request = new CloseIncidentRequest
            {
                IncidentResolution = resolution,

                Status = new OptionSetValue(
                    ResolvedStatus)
            };

            service.Execute(request);

            tracingService.Trace(
                "CloseIncident executed successfully.");

            // Retrieve the final case state.
            var resolvedCase = service.Retrieve(
                CaseEntity,
                target.Id,
                new ColumnSet(
                    "ticketnumber",
                    "statecode",
                    "statuscode"));

            PopulateResponse(
                context,
                resolvedCase,
                resolutionId);

            tracingService.Trace(
                "Case resolution completed. Case ID: {0}",
                target.Id);
        }

        private static void ValidateInput(
            string subject,
            string description)
        {
            if (subject.Trim().Length > 200)
            {
                throw new InvalidPluginExecutionException(
                    "Resolution subject cannot exceed " +
                    "200 characters.");
            }

            if (description.Trim().Length < 20)
            {
                throw new InvalidPluginExecutionException(
                    "Resolution description must contain " +
                    "at least 20 characters.");
            }
        }

        private static void ValidateCaseState(
            Entity caseRecord)
        {
            var state = caseRecord
                .GetAttributeValue<OptionSetValue>(
                    "statecode");

            if (state == null ||
                state.Value != ActiveState)
            {
                throw new InvalidPluginExecutionException(
                    "Only active cases can be resolved.");
            }
        }

        private static void ValidatePendingTasks(
            IOrganizationService service,
            Guid caseId)
        {
            var query = new QueryExpression("task")
            {
                ColumnSet = new ColumnSet(
                    "activityid",
                    "subject"),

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

            if (result.Entities.Count > 0)
            {
                throw new InvalidPluginExecutionException(
                    "The case cannot be resolved while " +
                    "related tasks remain open.");
            }
        }

        private static void PopulateResponse(
            IPluginExecutionContext context,
            Entity caseRecord,
            Guid resolutionId)
        {
            var state = caseRecord
                .GetAttributeValue<OptionSetValue>(
                    "statecode");

            var status = caseRecord
                .GetAttributeValue<OptionSetValue>(
                    "statuscode");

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
                "ResolutionId",
                resolutionId);

            SetOutputParameter(
                context,
                "State",
                state?.Value ?? -1);

            SetOutputParameter(
                context,
                "Status",
                status?.Value ?? -1);

            SetOutputParameter(
                context,
                "Success",
                true);

            SetOutputParameter(
                context,
                "Message",
                "Case resolved successfully.");
        }
    }
}
