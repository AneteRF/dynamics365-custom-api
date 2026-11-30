
using System;
using Microsoft.Xrm.Sdk;

namespace Dynamics365.CustomApi.Core
{
    /// <summary>
    /// Provides reusable execution infrastructure
    /// for Microsoft Dataverse Custom APIs.
    /// </summary>
    public abstract class BaseCustomApi : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            if (serviceProvider == null)
            {
                throw new ArgumentNullException(
                    nameof(serviceProvider));
            }

            var tracingService =
                (ITracingService)serviceProvider.GetService(
                    typeof(ITracingService));

            var context =
                (IPluginExecutionContext)serviceProvider.GetService(
                    typeof(IPluginExecutionContext));

            var serviceFactory =
                (IOrganizationServiceFactory)serviceProvider.GetService(
                    typeof(IOrganizationServiceFactory));

            var service = serviceFactory.CreateOrganizationService(
                context.UserId);

            var apiName = GetType().Name;

            try
            {
                tracingService.Trace(
                    "Starting Custom API: {0}",
                    apiName);

                tracingService.Trace(
                    "Message: {0} | Stage: {1} | Depth: {2}",
                    context.MessageName,
                    context.Stage,
                    context.Depth);

                tracingService.Trace(
                    "Correlation ID: {0}",
                    context.CorrelationId);

                tracingService.Trace(
                    "Execution User: {0} | Initiating User: {1}",
                    context.UserId,
                    context.InitiatingUserId);

                ExecuteApi(
                    context,
                    service,
                    tracingService);

                tracingService.Trace(
                    "Custom API completed successfully: {0}",
                    apiName);
            }
            catch (InvalidPluginExecutionException ex)
            {
                tracingService.Trace(
                    "Business validation error: {0}",
                    ex.Message);

                throw;
            }
            catch (Exception ex)
            {
                tracingService.Trace(
                    "Unexpected error in {0}: {1}",
                    apiName,
                    ex.ToString());

                throw new InvalidPluginExecutionException(
                    $"An unexpected error occurred in {apiName}.",
                    ex);
            }
            finally
            {
                tracingService.Trace(
                    "Finished Custom API execution: {0}",
                    apiName);
            }
        }

        /// <summary>
        /// Executes the business logic of a Custom API.
        /// </summary>
        protected abstract void ExecuteApi(
            IPluginExecutionContext context,
            IOrganizationService service,
            ITracingService tracingService);

        /// <summary>
        /// Retrieves and validates a required input parameter.
        /// </summary>
        protected static T GetRequiredParameter<T>(
            IPluginExecutionContext context,
            string parameterName)
        {
            if (!context.InputParameters.Contains(parameterName))
            {
                throw new InvalidPluginExecutionException(
                    $"Required parameter '{parameterName}' is missing.");
            }

            var value = context.InputParameters[parameterName];

            if (!(value is T))
            {
                throw new InvalidPluginExecutionException(
                    $"Invalid type or null value for parameter " +
                    $"'{parameterName}'. Expected: {typeof(T).Name}.");
            }

            if (value is string text &&
                string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidPluginExecutionException(
                    $"Parameter '{parameterName}' cannot be empty.");
            }

            if (value is Guid id && id == Guid.Empty)
            {
                throw new InvalidPluginExecutionException(
                    $"Parameter '{parameterName}' cannot be an empty GUID.");
            }

            return (T)value;
        }

        /// <summary>
        /// Retrieves an optional input parameter.
        /// </summary>
        protected static T GetOptionalParameter<T>(
            IPluginExecutionContext context,
            string parameterName,
            T defaultValue = default(T))
        {
            if (!context.InputParameters.Contains(parameterName) ||
                context.InputParameters[parameterName] == null)
            {
                return defaultValue;
            }

            var value = context.InputParameters[parameterName];

            if (!(value is T))
            {
                throw new InvalidPluginExecutionException(
                    $"Invalid type for parameter '{parameterName}'. " +
                    $"Expected: {typeof(T).Name}.");
            }

            return (T)value;
        }

        /// <summary>
        /// Retrieves the target record of an entity-bound Custom API.
        /// </summary>
        protected static EntityReference GetTargetReference(
            IPluginExecutionContext context,
            string expectedEntityName)
        {
            var target = GetRequiredParameter<EntityReference>(
                context,
                "Target");

            if (!string.Equals(
                target.LogicalName,
                expectedEntityName,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidPluginExecutionException(
                    $"Invalid target entity. " +
                    $"Expected: {expectedEntityName}.");
            }

            if (target.Id == Guid.Empty)
            {
                throw new InvalidPluginExecutionException(
                    "The target record ID cannot be empty.");
            }

            return target;
        }

        /// <summary>
        /// Sets a Custom API response parameter.
        /// </summary>
        protected static void SetOutputParameter<T>(
            IPluginExecutionContext context,
            string parameterName,
            T value)
        {
            context.OutputParameters[parameterName] = value;
        }
    }
}
