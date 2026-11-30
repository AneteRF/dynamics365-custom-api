
using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Dynamics365.CustomApi.Core;

namespace Dynamics365.CustomApi.Apis
{
    /// <summary>
    /// Retrieves customer service case details
    /// through an unbound Dataverse Custom API.
    /// </summary>
    public sealed class GetCaseDetailsApi : BaseCustomApi
    {
        private const string ApiName = "demo_GetCaseDetails";
        private const string CaseEntity = "incident";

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

            var caseId = GetRequiredParameter<Guid>(
                context,
                "CaseId");

            tracingService.Trace(
                "Retrieving case details. Case ID: {0}",
                caseId);

            var caseRecord = RetrieveCase(
                service,
                caseId);

            PopulateResponse(
                context,
                caseRecord);

            tracingService.Trace(
                "Case details retrieved successfully.");
        }

        private static Entity RetrieveCase(
            IOrganizationService service,
            Guid caseId)
        {
            var query = new QueryExpression(CaseEntity)
            {
                ColumnSet = new ColumnSet(
                    "incidentid",
                    "ticketnumber",
                    "title",
                    "customerid",
                    "ownerid",
                    "prioritycode",
                    "statecode",
                    "statuscode",
                    "createdon",
                    "modifiedon"),

                TopCount = 1
            };

            query.Criteria.AddCondition(
                "incidentid",
                ConditionOperator.Equal,
                caseId);

            var result = service.RetrieveMultiple(query);

            if (result.Entities.Count == 0)
            {
                throw new InvalidPluginExecutionException(
                    "The requested case was not found " +
                    "or is not accessible.");
            }

            return result.Entities[0];
        }

        private static void PopulateResponse(
            IPluginExecutionContext context,
            Entity caseRecord)
        {
            var customer = caseRecord
                .GetAttributeValue<EntityReference>("customerid");

            var owner = caseRecord
                .GetAttributeValue<EntityReference>("ownerid");

            var priority = caseRecord
                .GetAttributeValue<OptionSetValue>("prioritycode");

            var state = caseRecord
                .GetAttributeValue<OptionSetValue>("statecode");

            var status = caseRecord
                .GetAttributeValue<OptionSetValue>("statuscode");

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
                "Title",
                caseRecord.GetAttributeValue<string>(
                    "title") ?? string.Empty);

            SetOutputParameter(
                context,
                "CustomerId",
                customer?.Id ?? Guid.Empty);

            SetOutputParameter(
                context,
                "CustomerName",
                customer?.Name ?? string.Empty);

            SetOutputParameter(
                context,
                "CustomerType",
                customer?.LogicalName ?? string.Empty);

            SetOutputParameter(
                context,
                "OwnerName",
                owner?.Name ?? string.Empty);

            SetOutputParameter(
                context,
                "Priority",
                priority?.Value ?? -1);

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
                "CreatedOn",
                caseRecord.GetAttributeValue<DateTime>(
                    "createdon"));

            SetOutputParameter(
                context,
                "ModifiedOn",
                caseRecord.GetAttributeValue<DateTime>(
                    "modifiedon"));

            SetOutputParameter(
                context,
                "Success",
                true);

            SetOutputParameter(
                context,
                "Message",
                "Case details retrieved successfully.");
        }
    }
}
