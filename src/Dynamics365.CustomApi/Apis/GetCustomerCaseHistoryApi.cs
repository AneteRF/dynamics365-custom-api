
using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Dynamics365.CustomApi.Core;

namespace Dynamics365.CustomApi.Apis
{
    /// <summary>
    /// Retrieves customer service case history
    /// with dynamic filters and pagination.
    /// </summary>
    public sealed class GetCustomerCaseHistoryApi : BaseCustomApi
    {
        private const string ApiName =
            "demo_GetCustomerCaseHistory";

        private const string CaseEntity = "incident";

        private const int DefaultPageSize = 20;
        private const int MaxPageSize = 100;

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

            // Retrieve required parameters.
            var customerId = GetRequiredParameter<Guid>(
                context,
                "CustomerId");

            var customerType = GetRequiredParameter<string>(
                context,
                "CustomerType")
                .Trim()
                .ToLowerInvariant();

            // Retrieve optional filters.
            var state = GetOptionalParameter<int>(
                context,
                "State",
                -1);

            var priority = GetOptionalParameter<int>(
                context,
                "Priority",
                -1);

            var pageNumber = GetOptionalParameter<int>(
                context,
                "PageNumber",
                1);

            var pageSize = GetOptionalParameter<int>(
                context,
                "PageSize",
                DefaultPageSize);

            var pagingCookie = GetOptionalParameter<string>(
                context,
                "PagingCookie",
                string.Empty);

            var startDate = GetOptionalParameter<DateTime>(
                context,
                "StartDate",
                DateTime.MinValue);

            var endDate = GetOptionalParameter<DateTime>(
                context,
                "EndDate",
                DateTime.MinValue);

            ValidateInput(
                customerType,
                state,
                priority,
                pageNumber,
                pageSize,
                startDate,
                endDate);

            tracingService.Trace(
                "Retrieving customer case history. " +
                "Customer ID: {0} | Page: {1} | Size: {2}",
                customerId,
                pageNumber,
                pageSize);

            // Validate the customer reference.
            var customer = RetrieveCustomer(
                service,
                customerId,
                customerType);

            // Build the query dynamically.
            var query = BuildQuery(
                customerId,
                customerType,
                state,
                priority,
                pageNumber,
                pageSize,
                pagingCookie,
                startDate,
                endDate);

            // Retrieve the requested page.
            var result = service.RetrieveMultiple(query);

            PopulateResponse(
                context,
                customer,
                result,
                pageNumber,
                pageSize);

            tracingService.Trace(
                "Customer case history retrieved. " +
                "Records: {0} | More records: {1}",
                result.Entities.Count,
                result.MoreRecords);
        }

        private static void ValidateInput(
            string customerType,
            int state,
            int priority,
            int pageNumber,
            int pageSize,
            DateTime startDate,
            DateTime endDate)
        {
            if (customerType != "contact" &&
                customerType != "account")
            {
                throw new InvalidPluginExecutionException(
                    "CustomerType must be 'contact' or 'account'.");
            }

            if (state < -1 || state > 2)
            {
                throw new InvalidPluginExecutionException(
                    "State must be -1, 0, 1 or 2.");
            }

            if (priority != -1 &&
                priority != 1 &&
                priority != 2 &&
                priority != 3)
            {
                throw new InvalidPluginExecutionException(
                    "Priority must be -1, 1, 2 or 3.");
            }

            if (pageNumber < 1)
            {
                throw new InvalidPluginExecutionException(
                    "PageNumber must be greater than zero.");
            }

            if (pageSize < 1 ||
                pageSize > MaxPageSize)
            {
                throw new InvalidPluginExecutionException(
                    "PageSize must be between 1 and 100.");
            }

            if (startDate != DateTime.MinValue &&
                endDate != DateTime.MinValue &&
                startDate > endDate)
            {
                throw new InvalidPluginExecutionException(
                    "StartDate cannot be greater than EndDate.");
            }
        }

        private static Entity RetrieveCustomer(
            IOrganizationService service,
            Guid customerId,
            string customerType)
        {
            var nameAttribute = customerType == "contact"
                ? "fullname"
                : "name";

            return service.Retrieve(
                customerType,
                customerId,
                new ColumnSet(nameAttribute));
        }

        private static QueryExpression BuildQuery(
            Guid customerId,
            string customerType,
            int state,
            int priority,
            int pageNumber,
            int pageSize,
            string pagingCookie,
            DateTime startDate,
            DateTime endDate)
        {
            var query = new QueryExpression(CaseEntity)
            {
                ColumnSet = new ColumnSet(
                    "incidentid",
                    "ticketnumber",
                    "title",
                    "customerid",
                    "subjectid",
                    "ownerid",
                    "prioritycode",
                    "statecode",
                    "statuscode",
                    "createdon",
                    "modifiedon"),

                Criteria = new FilterExpression(
                    LogicalOperator.And),

                PageInfo = new PagingInfo
                {
                    PageNumber = pageNumber,
                    Count = pageSize,

                    PagingCookie =
                        string.IsNullOrWhiteSpace(pagingCookie)
                            ? null
                            : pagingCookie,

                    ReturnTotalRecordCount = true
                }
            };

            // Filter by customer.
            query.Criteria.AddCondition(
                "customerid",
                ConditionOperator.Equal,
                customerId);

            // Restrict the polymorphic customer lookup
            // to the requested customer entity type.
            var customerLink = query.AddLink(
                customerType,
                "customerid",
                customerType + "id",
                JoinOperator.Inner);

            customerLink.LinkCriteria.AddCondition(
                customerType + "id",
                ConditionOperator.Equal,
                customerId);

            // Apply optional state filter.
            if (state != -1)
            {
                query.Criteria.AddCondition(
                    "statecode",
                    ConditionOperator.Equal,
                    state);
            }

            // Apply optional priority filter.
            if (priority != -1)
            {
                query.Criteria.AddCondition(
                    "prioritycode",
                    ConditionOperator.Equal,
                    priority);
            }

            // Apply optional creation date filters.
            if (startDate != DateTime.MinValue)
            {
                query.Criteria.AddCondition(
                    "createdon",
                    ConditionOperator.GreaterEqual,
                    startDate);
            }

            if (endDate != DateTime.MinValue)
            {
                query.Criteria.AddCondition(
                    "createdon",
                    ConditionOperator.LessEqual,
                    endDate);
            }

            // Use deterministic ordering for pagination.
            query.AddOrder(
                "createdon",
                OrderType.Descending);

            query.AddOrder(
                "incidentid",
                OrderType.Ascending);

            return query;
        }

        private static void PopulateResponse(
            IPluginExecutionContext context,
            Entity customer,
            EntityCollection result,
            int pageNumber,
            int pageSize)
        {
            var nameAttribute =
                customer.LogicalName == "contact"
                    ? "fullname"
                    : "name";

            SetOutputParameter(
                context,
                "CustomerId",
                customer.Id);

            SetOutputParameter(
                context,
                "CustomerName",
                customer.GetAttributeValue<string>(
                    nameAttribute) ?? string.Empty);

            SetOutputParameter(
                context,
                "CustomerType",
                customer.LogicalName);

            SetOutputParameter(
                context,
                "Cases",
                result);

            SetOutputParameter(
                context,
                "RecordCount",
                result.Entities.Count);

            SetOutputParameter(
                context,
                "TotalRecordCount",
                result.TotalRecordCount);

            SetOutputParameter(
                context,
                "TotalRecordCountLimitExceeded",
                result.TotalRecordCountLimitExceeded);

            SetOutputParameter(
                context,
                "PageNumber",
                pageNumber);

            SetOutputParameter(
                context,
                "PageSize",
                pageSize);

            SetOutputParameter(
                context,
                "HasMoreRecords",
                result.MoreRecords);

            SetOutputParameter(
                context,
                "PagingCookie",
                result.PagingCookie ?? string.Empty);

            SetOutputParameter(
                context,
                "Success",
                true);

            SetOutputParameter(
                context,
                "Message",
                "Customer case history retrieved successfully.");
        }
    }
}
