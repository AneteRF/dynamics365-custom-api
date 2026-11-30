
using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Crm.Sdk.Messages;
using Dynamics365.CustomApi.Core;

namespace Dynamics365.CustomApi.Apis
{
    /// <summary>
    /// Assigns customer service cases to users or teams
    /// and records ownership changes.
    /// </summary>
    public sealed class AssignCaseApi : BaseCustomApi
    {
        private const string ApiName = "demo_AssignCase";
        private const string CaseEntity = "incident";

        private const int ActiveState = 0;
        private const int AccessTeamType = 1;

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

            var ownerId = GetRequiredParameter<Guid>(
                context,
                "OwnerId");

            var ownerType = GetRequiredParameter<string>(
                context,
                "OwnerType");

            var reason = GetRequiredParameter<string>(
                context,
                "AssignmentReason");

            ownerType = ownerType
                .Trim()
                .ToLowerInvariant();

            ValidateInput(ownerType, reason);

            tracingService.Trace(
                "Starting case assignment. Case ID: {0}",
                target.Id);

            var caseRecord = service.Retrieve(
                CaseEntity,
                target.Id,
                new ColumnSet(
                    "ticketnumber",
                    "ownerid",
                    "statecode"));

            ValidateCaseState(caseRecord);

            var previousOwner = caseRecord
                .GetAttributeValue<EntityReference>(
                    "ownerid");

            if (previousOwner == null)
            {
                throw new InvalidPluginExecutionException(
                    "Unable to identify the current case owner.");
            }

            var newOwner = ValidateOwner(
                service,
                ownerId,
                ownerType);

            // Prevent unnecessary ownership changes.
            if (previousOwner.Id == newOwner.Id &&
                previousOwner.LogicalName == newOwner.LogicalName)
            {
                throw new InvalidPluginExecutionException(
                    "The selected owner already owns this case.");
            }

            // Execute the ownership assignment.
            var request = new AssignRequest
            {
                Target = target,
                Assignee = newOwner
            };

            service.Execute(request);

            tracingService.Trace(
                "Assignment executed. New owner ID: {0}",
                newOwner.Id);

            // Verify the final owner.
            var updatedCase = service.Retrieve(
                CaseEntity,
                target.Id,
                new ColumnSet(
                    "ticketnumber",
                    "ownerid"));

            var currentOwner = updatedCase
                .GetAttributeValue<EntityReference>(
                    "ownerid");

            if (currentOwner == null ||
                currentOwner.Id != newOwner.Id ||
                currentOwner.LogicalName != newOwner.LogicalName)
            {
                throw new InvalidPluginExecutionException(
                    "The expected ownership change could not be verified.");
            }

            // Record the assignment in the timeline.
            var noteId = CreateAssignmentNote(
                context,
                service,
                target,
                previousOwner,
                newOwner,
                reason);

            PopulateResponse(
                context,
                updatedCase,
                previousOwner,
                newOwner,
                noteId);

            tracingService.Trace(
                "Case assignment completed. " +
                "Case ID: {0} | Note ID: {1}",
                target.Id,
                noteId);
        }

        private static void ValidateInput(
            string ownerType,
            string reason)
        {
            if (ownerType != "systemuser" &&
                ownerType != "team")
            {
                throw new InvalidPluginExecutionException(
                    "OwnerType must be 'systemuser' or 'team'.");
            }

            if (reason.Trim().Length < 10 ||
                reason.Trim().Length > 2000)
            {
                throw new InvalidPluginExecutionException(
                    "Assignment reason must contain between " +
                    "10 and 2000 characters.");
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
                    "Only active cases can be assigned.");
            }
        }

        private static EntityReference ValidateOwner(
            IOrganizationService service,
            Guid ownerId,
            string ownerType)
        {
            if (ownerType == "systemuser")
            {
                var user = service.Retrieve(
                    "systemuser",
                    ownerId,
                    new ColumnSet(
                        "fullname",
                        "isdisabled"));

                if (user.GetAttributeValue<bool>(
                    "isdisabled"))
                {
                    throw new InvalidPluginExecutionException(
                        "The selected user is disabled.");
                }

                return new EntityReference(
                    "systemuser",
                    user.Id)
                {
                    Name = user.GetAttributeValue<string>(
                        "fullname")
                };
            }

            var team = service.Retrieve(
                "team",
                ownerId,
                new ColumnSet(
                    "name",
                    "teamtype"));

            var teamType = team
                .GetAttributeValue<OptionSetValue>(
                    "teamtype");

            if (teamType == null ||
                teamType.Value == AccessTeamType)
            {
                throw new InvalidPluginExecutionException(
                    "The selected team cannot own records.");
            }

            return new EntityReference(
                "team",
                team.Id)
            {
                Name = team.GetAttributeValue<string>(
                    "name")
            };
        }

        private static Guid CreateAssignmentNote(
            IPluginExecutionContext context,
            IOrganizationService service,
            EntityReference target,
            EntityReference previousOwner,
            EntityReference newOwner,
            string reason)
        {
            var note = new Entity("annotation")
            {
                ["objectid"] = target,

                ["subject"] = "Case ownership changed",

                ["notetext"] =
                    $"Assignment reason: {reason.Trim()}\n\n" +
                    $"Previous owner: {previousOwner.Name}\n" +
                    $"Previous owner ID: {previousOwner.Id}\n" +
                    $"New owner: {newOwner.Name}\n" +
                    $"New owner ID: {newOwner.Id}\n" +
                    $"New owner type: {newOwner.LogicalName}\n" +
                    $"Initiating user: {context.InitiatingUserId}\n" +
                    $"Correlation ID: {context.CorrelationId}\n" +
                    $"Assigned at (UTC): {DateTime.UtcNow:O}"
            };

            return service.Create(note);
        }

        private static void PopulateResponse(
            IPluginExecutionContext context,
            Entity caseRecord,
            EntityReference previousOwner,
            EntityReference newOwner,
            Guid noteId)
        {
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
                "PreviousOwnerId",
                previousOwner.Id);

            SetOutputParameter(
                context,
                "PreviousOwnerName",
                previousOwner.Name ?? string.Empty);

            SetOutputParameter(
                context,
                "NewOwnerId",
                newOwner.Id);

            SetOutputParameter(
                context,
                "NewOwnerName",
                newOwner.Name ?? string.Empty);

            SetOutputParameter(
                context,
                "NewOwnerType",
                newOwner.LogicalName);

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
                "Case assigned successfully.");
        }
    }
}
