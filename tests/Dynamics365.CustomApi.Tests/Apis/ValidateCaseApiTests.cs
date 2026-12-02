
using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using Xunit;
using Dynamics365.CustomApi.Apis;
using Dynamics365.CustomApi.Tests.Infrastructure;

namespace Dynamics365.CustomApi.Tests.Apis
{
    public sealed class ValidateCaseApiTests
    {
        private readonly PluginTestContext _context;
        private readonly ValidateCaseApi _api;
        private readonly Guid _caseId;

        public ValidateCaseApiTests()
        {
            _context = new PluginTestContext(
                "demo_ValidateCase");

            _api = new ValidateCaseApi();
            _caseId = Guid.NewGuid();

            _context.SetTarget(
                "incident",
                _caseId);
        }

        private Entity CreateValidCase()
        {
            return new Entity("incident", _caseId)
            {
                ["ticketnumber"] = "CAS-10001",

                ["title"] = "Payment issue",

                ["description"] =
                    "Customer reported an incorrect invoice amount.",

                ["customerid"] =
                    new EntityReference(
                        "contact",
                        Guid.NewGuid()),

                ["subjectid"] =
                    new EntityReference(
                        "subject",
                        Guid.NewGuid()),

                ["ownerid"] =
                    new EntityReference(
                        "systemuser",
                        Guid.NewGuid()),

                ["prioritycode"] =
                    new OptionSetValue(2),

                ["statecode"] =
                    new OptionSetValue(0),

                ["statuscode"] =
                    new OptionSetValue(1)
            };
        }

        private void SetupCase(Entity caseRecord)
        {
            _context.Service.Setup(x =>
                x.Retrieve(
                    "incident",
                    _caseId,
                    It.IsAny<ColumnSet>()))
                .Returns(caseRecord);
        }

        private void SetupTasks(bool hasOpenTasks)
        {
            var tasks = new EntityCollection();

            if (hasOpenTasks)
            {
                tasks.Entities.Add(
                    new Entity(
                        "task",
                        Guid.NewGuid()));
            }

            _context.Service.Setup(x =>
                x.RetrieveMultiple(
                    It.IsAny<QueryBase>()))
                .Returns(tasks);
        }

        [Fact]
        public void Execute_ValidCase_ReturnsCanResolveTrue()
        {
            // Arrange
            SetupCase(CreateValidCase());
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.True(
                _context.GetOutput<bool>("Success"));

            Assert.True(
                _context.GetOutput<bool>("IsValid"));

            Assert.True(
                _context.GetOutput<bool>("CanResolve"));

            Assert.Equal(
                0,
                _context.GetOutput<int>("ErrorCount"));

            Assert.Empty(
                _context.GetOutput<string[]>("Errors"));
        }

        [Fact]
        public void Execute_MissingTitle_ReturnsValidationError()
        {
            // Arrange
            var caseRecord = CreateValidCase();
            caseRecord.Attributes.Remove("title");

            SetupCase(caseRecord);
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.False(
                _context.GetOutput<bool>("CanResolve"));

            Assert.Contains(
                _context.GetOutput<string[]>("Errors"),
                error => error.StartsWith(
                    "TITLE_REQUIRED:"));
        }

        [Fact]
        public void Execute_MissingCustomer_ReturnsValidationError()
        {
            // Arrange
            var caseRecord = CreateValidCase();
            caseRecord.Attributes.Remove("customerid");

            SetupCase(caseRecord);
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.False(
                _context.GetOutput<bool>("IsValid"));

            Assert.Contains(
                _context.GetOutput<string[]>("Errors"),
                error => error.StartsWith(
                    "CUSTOMER_REQUIRED:"));
        }

        [Fact]
        public void Execute_MissingSubject_ReturnsValidationError()
        {
            // Arrange
            var caseRecord = CreateValidCase();
            caseRecord.Attributes.Remove("subjectid");

            SetupCase(caseRecord);
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.Contains(
                _context.GetOutput<string[]>("Errors"),
                error => error.StartsWith(
                    "SUBJECT_REQUIRED:"));

            Assert.False(
                _context.GetOutput<bool>("CanResolve"));
        }

        [Fact]
        public void Execute_ShortDescription_ReturnsValidationError()
        {
            // Arrange
            var caseRecord = CreateValidCase();
            caseRecord["description"] = "Too short";

            SetupCase(caseRecord);
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.Contains(
                _context.GetOutput<string[]>("Errors"),
                error => error.StartsWith(
                    "DESCRIPTION_TOO_SHORT:"));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void Execute_InactiveCase_PreventsResolution(
            int state)
        {
            // Arrange
            var caseRecord = CreateValidCase();

            caseRecord["statecode"] =
                new OptionSetValue(state);

            SetupCase(caseRecord);
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.False(
                _context.GetOutput<bool>("CanResolve"));

            Assert.Contains(
                _context.GetOutput<string[]>("Errors"),
                error => error.StartsWith(
                    "INVALID_STATE:"));
        }

        [Fact]
        public void Execute_OpenTasks_PreventsResolution()
        {
            // Arrange
            SetupCase(CreateValidCase());
            SetupTasks(true);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.True(
                _context.GetOutput<bool>("HasOpenTasks"));

            Assert.False(
                _context.GetOutput<bool>("CanResolve"));

            Assert.Contains(
                _context.GetOutput<string[]>("Errors"),
                error => error.StartsWith(
                    "OPEN_TASKS:"));
        }

        [Fact]
        public void Execute_HighPriority_ReturnsWarning()
        {
            // Arrange
            var caseRecord = CreateValidCase();

            caseRecord["prioritycode"] =
                new OptionSetValue(1);

            SetupCase(caseRecord);
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.True(
                _context.GetOutput<bool>("CanResolve"));

            Assert.Equal(
                1,
                _context.GetOutput<int>("WarningCount"));

            Assert.Contains(
                _context.GetOutput<string[]>("Warnings"),
                warning => warning.StartsWith(
                    "HIGH_PRIORITY:"));
        }

        [Fact]
        public void Execute_MultipleErrors_ReturnsAllErrors()
        {
            // Arrange
            var caseRecord = CreateValidCase();

            caseRecord.Attributes.Remove("title");
            caseRecord.Attributes.Remove("customerid");
            caseRecord.Attributes.Remove("subjectid");

            SetupCase(caseRecord);
            SetupTasks(true);

            // Act
            _context.Execute(_api);

            // Assert
            Assert.Equal(
                4,
                _context.GetOutput<int>("ErrorCount"));

            Assert.False(
                _context.GetOutput<bool>("CanResolve"));

            Assert.True(
                _context.GetOutput<bool>("Success"));
        }

        [Fact]
        public void Execute_DoesNotModifyDataverseRecords()
        {
            // Arrange
            SetupCase(CreateValidCase());
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            _context.Service.Verify(
                x => x.Create(It.IsAny<Entity>()),
                Times.Never());

            _context.Service.Verify(
                x => x.Update(It.IsAny<Entity>()),
                Times.Never());

            _context.Service.Verify(
                x => x.Delete(
                    It.IsAny<string>(),
                    It.IsAny<Guid>()),
                Times.Never());

            _context.Service.Verify(
                x => x.Execute(
                    It.IsAny<OrganizationRequest>()),
                Times.Never());
        }

        [Fact]
        public void Execute_QueriesOnlyOpenRelatedTasks()
        {
            // Arrange
            SetupCase(CreateValidCase());
            SetupTasks(false);

            // Act
            _context.Execute(_api);

            // Assert
            _context.Service.Verify(
                x => x.RetrieveMultiple(
                    It.Is<QueryExpression>(query =>
                        query.EntityName == "task" &&
                        query.TopCount == 1 &&
                        query.Criteria.Conditions.Count == 2 &&
                        query.Criteria.Conditions[0]
                            .AttributeName == "regardingobjectid" &&
                        query.Criteria.Conditions[0]
                            .Operator == ConditionOperator.Equal &&
                        object.Equals(
                            query.Criteria.Conditions[0].Values[0],
                            _caseId) &&
                        query.Criteria.Conditions[1]
                            .AttributeName == "statecode" &&
                        query.Criteria.Conditions[1]
                            .Operator == ConditionOperator.Equal &&
                        object.Equals(
                            query.Criteria.Conditions[1].Values[0],
                            0))),
                Times.Once());
        }

        [Fact]
        public void Execute_InvalidMessage_ThrowsException()
        {
            // Arrange
            _context.Context.SetupGet(
                x => x.MessageName)
                .Returns("demo_InvalidMessage");

            // Act and Assert
            Assert.Throws<InvalidPluginExecutionException>(
                () => _context.Execute(_api));
        }

        [Fact]
        public void Execute_MissingTarget_ThrowsException()
        {
            // Arrange
            _context.InputParameters.Remove("Target");

            // Act and Assert
            Assert.Throws<InvalidPluginExecutionException>(
                () => _context.Execute(_api));
        }

        [Fact]
        public void Execute_InvalidTargetEntity_ThrowsException()
        {
            // Arrange
            _context.SetTarget(
                "account",
                Guid.NewGuid());

            // Act and Assert
            Assert.Throws<InvalidPluginExecutionException>(
                () => _context.Execute(_api));
        }
    }
}
