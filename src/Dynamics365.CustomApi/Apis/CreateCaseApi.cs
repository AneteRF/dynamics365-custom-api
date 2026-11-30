
using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Dynamics365.CustomApi.Core;

namespace Dynamics365.CustomApi.Apis
{
    /// <summary>
    /// Creates customer service cases through
    /// an unbound Dataverse Custom API.
    /// </summary>
    public sealed class CreateCaseApi : BaseCustomApi
    {
        private const string ApiName = "demo_CreateCase";
        private const string CaseEntity = "incident";

        private const int HighPriority = 1;
        private const int NormalPriority = 2;
        private const int LowPriority = 3;

        private const int WebOrigin = 3;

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

            // Retrieve required input parameters.
            var title = GetRequiredParameter<string>(
                context,
                "Title").Trim();

            var description = GetRequiredParameter<string>(
                context,
                "Description").Trim();

            var customerId = GetRequiredParameter<Guid>(
                context,
                "CustomerId");

            var customerType = GetRequiredParameter<string>(
                context,
                "CustomerType").Trim().ToLowerInvariant();

            var subjectId = GetRequiredParameter<Guid>(
                context,
                "SubjectId");

            // Retrieve optional input parameters.
            var priority = GetOptionalParameter<int>(
                context,
                "Priority",
                NormalPriority);

            ValidateInput(
                title,
                description,
                customerType,
                priority);

            tracingService.Trace(
                "Creating case for customer: {0}",
                customerId);

            // Build the case entity.
            var caseRecord = new Entity(CaseEntity)
            {
                ["title"] = title,
                ["description"] = description,

                ["customerid"] = new EntityReference(
                    customerType,
                    customerId),

                ["subjectid"] = new EntityReference(
                    "subject",
                    subjectId),

                ["prioritycode"] = new OptionSetValue(
                    priority),

                ["caseorigincode"] = new OptionSetValue(
                    WebOrigin)
            };

            // Create the case in Dataverse.
            var caseId = service.Create(caseRecord);

            tracingService.Trace(
                "Case created successfully. Case ID: {0}",
                caseId);

            // Retrieve the automatically generated ticket number.
            var createdCase = service.Retrieve(
                CaseEntity,
                caseId,
                new ColumnSet(
                    "ticketnumber",
                    "createdon",
                    "statecode",
                    "statuscode"));

            PopulateResponse(
                context,
                createdCase);
        }

        private static void ValidateInput(
            string title,
            string description,
            string customerType,
            int priority)
        {
            if (title.Length > 200)
            {
                throw new InvalidPluginExecutionException(
                    "The case title cannot exceed 200 characters.");
            }

            if (description.Length < 20)
            {
                throw new InvalidPluginExecutionException(
                    "The case description must contain " +
                    "at least 20 characters.");
            }

            if (customerType != "contact" &&
                customerType != "account")
            {
                throw new InvalidPluginExecutionException(
                    "CustomerType must be 'contact' or 'account'.");
            }

            if (priority != HighPriority &&
                priority != NormalPriority &&
                priority != LowPriority)
            {
                throw new InvalidPluginExecutionException(
                    "Invalid priority. Accepted values: " +
                    "1 (High), 2 (Normal), 3 (Low).");
            }
        }

        private static void PopulateResponse(
            IPluginExecutionContext context,
            Entity caseRecord)
        {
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
                "CreatedOn",
                caseRecord.GetAttributeValue<DateTime>(
                    "createdon"));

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
                "Case created successfully.");
        }
    }
}
