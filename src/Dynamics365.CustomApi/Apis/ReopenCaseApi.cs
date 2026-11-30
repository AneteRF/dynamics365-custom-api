
using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Dynamics365.CustomApi.Core;

namespace Dynamics365.CustomApi.Apis
{
    /// <summary>
    /// Reopens resolved customer service cases
    /// and records the reopening reason.
    /// </summary>
    public sealed class ReopenCaseApi : BaseCustomApi
    {
        private const string ApiName = "demo_ReopenCase";
        private const string CaseEntity = "incident";

        private const int ActiveState = 0;
        private const int ResolvedState = 1;
        private const int InProgressStatus = 1;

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

            var reason = GetRequiredParameter<string>(
                context,
                "ReopenReason");

            ValidateReason(reason);

            tracingService.Trace(
                "Starting case reopening. Case ID: {0}",
                target.Id);

            // Retrieve the current case information.
            var caseRecord = service.Retrieve(
                CaseEntity,
                target.Id,
                new ColumnSet(
                    "ticketnumber",
                    "statecode",
                    "statuscode"));

            ValidateCaseState(caseRecord);

            var previousState = caseRecord
                .GetAttributeValue<OptionSetValue>(
                    "statecode").Value;

            var previousStatus = caseRecord
                .GetAttributeValue<OptionSetValue>(
                    "statuscode")?.Value ?? -1;

            // Reactivate the resolved case.
            ReopenCase(
                service,
                target.Id);

            tracingService.Trace(
                "Case state updated successfully.");

            // Retrieve the updated case information.
            var reopenedCase = service.Retrieve(
                CaseEntity,
                target.Id,
                new ColumnSet(
                    "ticketnumber",
                    "statecode",
                    "statuscode"));

            var currentState = reopenedCase
                .GetAttributeValue<OptionSetValue>(
                    "statecode");

            if (currentState == null ||
                currentState.Value != ActiveState)
            {
                throw new InvalidPluginExecutionException(
                    "The case could not be reactivated.");
            }

            // Record the reopening reason in the timeline.
            var noteId = CreateReopenNote(
                context,
                service,
                target,
                reason,
                previousState,
                previousStatus);

            PopulateResponse(
                context,
                reopenedCase,
                previousState,
                previousStatus,
                noteId);

            tracingService.Trace(
                "Case reopened successfully. " +
                "Case ID: {0} | Note ID: {1}",
                target.Id,
                noteId);
        }

        private static void ValidateReason(string reason)
        {
            if (reason.Trim().Length < 20)
            {
                throw new InvalidPluginExecutionException(
                    "The reopening reason must contain " +
                    "at least 20 characters.");
            }

            if (reason.Trim().Length > 2000)
            {
                throw new InvalidPluginExecutionException(
                    "The reopening reason cannot exceed " +
                    "2000 characters.");
            }
        }

        private static void ValidateCaseState(
            Entity caseRecord)
        {
            var state = caseRecord
                .GetAttributeValue<OptionSetValue>(
                    "statecode");

            if (state == null ||
                state.Value != ResolvedState)
            {
                throw new InvalidPluginExecutionException(
                    "Only resolved cases can be reopened.");
            }
        }

        private static void ReopenCase(
            IOrganizationService service,
            Guid caseId)
        {
            var caseUpdate = new Entity(
                CaseEntity,
                caseId)
            {
                ["statecode"] =
                    new OptionSetValue(ActiveState),

                ["statuscode"] =
                    new OptionSetValue(InProgressStatus)
            };

            service.Update(caseUpdate);
        }

        private static Guid CreateReopenNote(
            IPluginExecutionContext context,
            IOrganizationService service,
            EntityReference target,
            string reason,
            int previousState,
            int previousStatus)
        {
            var note = new Entity("annotation")
            {
                ["objectid"] = target,

                ["subject"] = "Case reopened",

                ["notetext"] =
                    $"Reopening reason: {reason.Trim()}\n\n" +
                    $"Previous state: {previousState}\n" +
                    $"Previous status: {previousStatus}\n" +
                    $"Initiating user: {context.InitiatingUserId}\n" +
                    $"Correlation ID: {context.CorrelationId}\n" +
                    $"Reopened at (UTC): {DateTime.UtcNow:O}"
            };

            return service.Create(note);
        }

        private static void PopulateResponse(
            IPluginExecutionContext context,
            Entity caseRecord,
            int previousState,
            int previousStatus,
            Guid noteId)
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
                "PreviousState",
                previousState);

            SetOutputParameter(
                context,
                "PreviousStatus",
                previousStatus);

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
                "NoteId",
                noteId);

            SetOutputParameter(
                context,
                "Success",
                true);

            SetOutputParameter(
                context,
                "Message",
                "Case reopened successfully.");
        }
    }
}
