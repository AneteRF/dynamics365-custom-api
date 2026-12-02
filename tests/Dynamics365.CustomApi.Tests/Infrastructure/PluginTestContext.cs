
using System;
using Microsoft.Xrm.Sdk;
using Moq;

namespace Dynamics365.CustomApi.Tests.Infrastructure
{
    /// <summary>
    /// Provides reusable mocked Dataverse services
    /// for Custom API unit tests.
    /// </summary>
    public sealed class PluginTestContext
    {
        public Mock<IPluginExecutionContext> Context
        {
            get;
        }

        public Mock<IOrganizationService> Service
        {
            get;
        }

        public Mock<IOrganizationServiceFactory> Factory
        {
            get;
        }

        public Mock<ITracingService> Tracing
        {
            get;
        }

        public Mock<IServiceProvider> ServiceProvider
        {
            get;
        }

        public ParameterCollection InputParameters
        {
            get;
        }

        public ParameterCollection OutputParameters
        {
            get;
        }

        public Guid UserId { get; }

        public PluginTestContext(string messageName)
        {
            UserId = Guid.NewGuid();

            InputParameters = new ParameterCollection();
            OutputParameters = new ParameterCollection();

            Context = new Mock<IPluginExecutionContext>();
            Service = new Mock<IOrganizationService>();
            Factory = new Mock<IOrganizationServiceFactory>();
            Tracing = new Mock<ITracingService>();
            ServiceProvider = new Mock<IServiceProvider>();

            ConfigureExecutionContext(messageName);
            ConfigureOrganizationService();
            ConfigureServiceProvider();
        }

        private void ConfigureExecutionContext(
            string messageName)
        {
            Context.SetupGet(x => x.MessageName)
                .Returns(messageName);

            Context.SetupGet(x => x.InputParameters)
                .Returns(InputParameters);

            Context.SetupGet(x => x.OutputParameters)
                .Returns(OutputParameters);

            Context.SetupGet(x => x.UserId)
                .Returns(UserId);

            Context.SetupGet(x => x.InitiatingUserId)
                .Returns(UserId);

            Context.SetupGet(x => x.CorrelationId)
                .Returns(Guid.NewGuid());

            Context.SetupGet(x => x.Stage)
                .Returns(30);

            Context.SetupGet(x => x.Depth)
                .Returns(1);

            Context.SetupGet(x => x.Mode)
                .Returns(0);
        }

        private void ConfigureOrganizationService()
        {
            Factory.Setup(x =>
                x.CreateOrganizationService(
                    It.IsAny<Guid?>()))
                .Returns(Service.Object);
        }

        private void ConfigureServiceProvider()
        {
            ServiceProvider.Setup(x =>
                x.GetService(
                    typeof(IPluginExecutionContext)))
                .Returns(Context.Object);

            ServiceProvider.Setup(x =>
                x.GetService(
                    typeof(IOrganizationServiceFactory)))
                .Returns(Factory.Object);

            ServiceProvider.Setup(x =>
                x.GetService(
                    typeof(ITracingService)))
                .Returns(Tracing.Object);
        }

        public void SetTarget(
            string entityName,
            Guid recordId)
        {
            InputParameters["Target"] =
                new EntityReference(
                    entityName,
                    recordId);
        }

        public void SetInput(
            string parameterName,
            object value)
        {
            InputParameters[parameterName] = value;
        }

        public T GetOutput<T>(string parameterName)
        {
            return (T)OutputParameters[parameterName];
        }

        public void Execute(IPlugin plugin)
        {
            plugin.Execute(ServiceProvider.Object);
        }
    }
}
