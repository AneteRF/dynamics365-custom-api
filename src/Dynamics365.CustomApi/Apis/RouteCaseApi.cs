
using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Crm.Sdk.Messages;
using Dynamics365.CustomApi.Core;

namespace Dynamics365.CustomApi.Apis
{
    /// <summary>
    /// Routes customer service cases to destination queues
    /// using native Dataverse queue operations.
    /// </summary>
    public sealed class RouteCaseApi : BaseCustomApi
    {
        private const string ApiName = "demo_RouteCase";
        private const string CaseEntity = "incident";

        private const int ActiveState = 0;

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

            var destinationQueueId = GetRequiredParameter<Guid>(
                context,
                "DestinationQueueId");

            var routingReason = GetRequiredParameter<string>(
                context,
                "RoutingReason");

            ValidateRoutingReason(routingReason);

            tracingService.Trace(
                "Starting case routing. Case ID: {0}",
                target.Id);

            var caseRecord = service.Retrieve(
                CaseEntity,
                target.Id,
                new ColumnSet(
                    "ticketnumber",
                    "statecode"));

            ValidateCaseState(caseRecord);

            var destinationQueue = RetrieveActiveQueue(
                service,
                destinationQueueId);

            // Identify the current queue item.
            var currentQueueItem = RetrieveCurrentQueueItem(
                service,
                target.Id);

            var previousQueue = currentQueueItem?
                .GetAttributeValue<EntityReference>(
                    "queueid");

            // Prevent redundant routing.
            if (previousQueue != null &&
                previousQueue.Id == destinationQueueId)
            {
                throw new InvalidPluginExecutionException(
                    "The case is already in the destination queue.");
            }

            // Build the native queue routing request.
            var request = new AddToQueueRequest
            {
                Target = target,
                DestinationQueueId = destinationQueueId
            };

            if (previousQueue != null)
            {
                request.SourceQueueId = previousQueue.Id;
            }

            tracingService.Trace(
                "Routing case to destination queue: {0}",
                destinationQueueId);

            var response = (AddToQueueResponse)
                service.Execute(request);

            var queueItemId = response.QueueItemId;

            if (queueItemId == Guid.Empty)
            {
                throw new InvalidPluginExecutionException(
                    "The queue item could not be identified.");
            }

            // Verify the resulting queue item.
            VerifyQueueItem(
                service,
                queueItemId,
                target.Id,
                destinationQueueId);

            // Record the routing operation.
            var noteId = CreateRoutingNote(
                context,
                service,
                target,
                previousQueue,
                destinationQueue,
                routingReason);

            PopulateResponse(
                context,
                caseRecord,
                previousQueue,
                destinationQueue,
                queueItemId,
                noteId);

            tracingService.Trace(
                "Case routing completed. " +
                "Case ID: {0} | Queue Item ID: {1}",
                target.Id,
                queueItemId);
        }

        private static void ValidateRoutingReason(
            string reason)
        {
            if (reason.Trim().Length < 10 ||
                reason.Trim().Length > 2000)
            {
                throw new InvalidPluginExecutionException(
                    "Routing reason must contain between " +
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
                    "Only active cases can be routed.");
            }
        }

        private static Entity RetrieveActiveQueue(
            IOrganizationService service,
            Guid queueId)
        {
            var queue = service.Retrieve(
                "queue",
                queueId,
                new ColumnSet(
                    "name",
                    "statecode"));

            var state = queue
                .GetAttributeValue<OptionSetValue>(
                    "statecode");

            if (state == null ||
                state.Value != ActiveState)
            {
                throw new InvalidPluginExecutionException(
                    "The destination queue is inactive.");
            }

            return queue;
        }

        private static Entity RetrieveCurrentQueueItem(
            IOrganizationService service,
            Guid caseId)
        {
            var query = new QueryExpression("queueitem")
            {
                ColumnSet = new ColumnSet(
                    "queueitemid",
                    "queueid",
                    "objectid"),

                TopCount = 2
            };

            query.Criteria.AddCondition(
                "objectid",
                ConditionOperator.Equal,
                caseId);

            var result = service.RetrieveMultiple(query);

            // Avoid ambiguous routing operations.
            if (result.Entities.Count > 1)
            {
                throw new InvalidPluginExecutionException(
                    "Multiple queue items were found for this case. " +
                    "Manual review is required.");
            }

            return result.Entities.Count == 1
                ? result.Entities[0]
                : null;
        }

        private static void VerifyQueueItem(
            IOrganizationService service,
            Guid queueItemId,
            Guid caseId,
            Guid destinationQueueId)
        {
            var queueItem = service.Retrieve(
                "queueitem",
                queueItemId,
                new ColumnSet(
                    "queueid",
                    "objectid"));

            var queue = queueItem
                .GetAttributeValue<EntityReference>(
                    "queueid");

            var target = queueItem
                .GetAttributeValue<EntityReference>(
                    "objectid");

            if (queue == null ||
                queue.Id != destinationQueueId ||
                target == null ||
                target.Id != caseId ||
                target.LogicalName != CaseEntity)
            {
                throw new InvalidPluginExecutionException(
                    "The resulting queue item could not be verified.");
            }
        }

        private static Guid CreateRoutingNote(
            IPluginExecutionContext context,
            IOrganizationService service,
            EntityReference target,
            EntityReference previousQueue,
            Entity destinationQueue,
            string reason)
        {
            var destinationQueueName =
                destinationQueue.GetAttributeValue<string>(
                    "name");

            var note = new Entity("annotation")
            {
                ["objectid"] = target,

                ["subject"] = "Case routed to queue",

                ["notetext"] =
                    $"Routing reason: {reason.Trim()}\n\n" +
                    $"Previous queue: " +
                    $"{previousQueue?.Name ?? "Not assigned"}\n" +
                    $"Previous queue ID: {previousQueue?.Id}\n" +
                    $"Destination queue: {destinationQueueName}\n" +
                    $"Destination queue ID: {destinationQueue.Id}\n" +
                    $"Initiating user: {context.InitiatingUserId}\n" +
                    $"Correlation ID: {context.CorrelationId}\n" +
                    $"Routed at (UTC): {DateTime.UtcNow:O}"
            };

            return service.Create(note);
        }

        private static void PopulateResponse(
            IPluginExecutionContext context,
            Entity caseRecord,
            EntityReference previousQueue,
            Entity destinationQueue,
            Guid queueItemId,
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
                "PreviousQueueId",
                previousQueue?.Id ?? Guid.Empty);

            SetOutputParameter(
                context,
                "PreviousQueueName",
                previousQueue?.Name ?? string.Empty);

            SetOutputParameter(
                context,
                "DestinationQueueId",
                destinationQueue.Id);

            SetOutputParameter(
                context,
                "DestinationQueueName",
                destinationQueue.GetAttributeValue<string>(
                    "name") ?? string.Empty);

            SetOutputParameter(
                context,
                "QueueItemId",
                queueItemId);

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
                "Case routed successfully.");
        }
    }
}
