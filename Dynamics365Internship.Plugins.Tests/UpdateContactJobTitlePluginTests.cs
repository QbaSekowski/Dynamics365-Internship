using System;
using FakeXrmEasy.Abstractions;
using FakeXrmEasy.Abstractions.Enums;
using FakeXrmEasy.Abstractions.Plugins;
using FakeXrmEasy.Middleware;
using FakeXrmEasy.Middleware.Crud;
using FakeXrmEasy.Plugins;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using NUnit.Framework;

namespace Dynamics365Internship.Plugins.Tests
{
    [TestFixture]
    public class UpdateContactJobTitlePluginTests
    {
        private IXrmFakedContext context;
        private IOrganizationService service;

        private Guid contactId;
        private Guid accountId;

        [SetUp]
        public void SetUp()
        {
            // Initialize the simulated Dataverse environment
            context = MiddlewareBuilder
                .New()
                .AddCrud()
                .UseCrud()
                .SetLicense(FakeXrmEasyLicense.NonCommercial)
                .Build();

            service = context.GetOrganizationService();

            contactId = Guid.NewGuid();
            accountId = Guid.NewGuid();

            // Create a test contact
            Entity contact = new Entity("contact", contactId);
            contact["firstname"] = "John";
            contact["lastname"] = "PluginTest";
            contact["jobtitle"] = "Sales Manager";

            context.Initialize(new[] { contact });
        }

        [Test]
        public void Execute_WhenAccountNameChanges_ShouldUpdateContactJobTitle()
        {
            // Arrange
            var pluginContext = context.GetDefaultPluginContext();

            pluginContext.MessageName = "Update";
            pluginContext.PrimaryEntityName = "account";
            pluginContext.PrimaryEntityId = accountId;
            pluginContext.Stage = 40;
            pluginContext.Depth = 1;

            Entity target = new Entity("account", accountId);
            target["name"] = "New Company";

            pluginContext.InputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            Entity preImage = new Entity("account", accountId);
            preImage["name"] = "Old Company";

            Entity postImage = new Entity("account", accountId);
            postImage["name"] = "New Company";
            postImage["primarycontactid"] =
                new EntityReference("contact", contactId);

            pluginContext.PreEntityImages = new EntityImageCollection
            {
                { "PreImage", preImage }
            };

            pluginContext.PostEntityImages = new EntityImageCollection
            {
                { "PostImage", postImage }
            };

            // Act
            context.ExecutePluginWith<UpdateContactJobTitlePlugin>(
                pluginContext);

            // Assert
            Entity updatedContact = service.Retrieve(
                "contact",
                contactId,
                new ColumnSet("jobtitle"));

            Assert.That(
                updatedContact.GetAttributeValue<string>("jobtitle"),
                Is.EqualTo("Employee at New Company"));
        }

        [Test]
        public void Execute_WhenTargetIsMissing_ShouldNotUpdateContactJobTitle()
        {
            // Arrange
            var pluginContext = context.GetDefaultPluginContext();

            pluginContext.MessageName = "Update";
            pluginContext.PrimaryEntityName = "account";
            pluginContext.PrimaryEntityId = accountId;
            pluginContext.Stage = 40;
            pluginContext.Depth = 1;

            // Target is intentionally missing
            pluginContext.InputParameters = new ParameterCollection();

            Entity preImage = new Entity("account", accountId);
            preImage["name"] = "Old Company";

            Entity postImage = new Entity("account", accountId);
            postImage["name"] = "New Company";
            postImage["primarycontactid"] =
                new EntityReference("contact", contactId);

            pluginContext.PreEntityImages = new EntityImageCollection
            {
                { "PreImage", preImage }
            };

            pluginContext.PostEntityImages = new EntityImageCollection
            {
                { "PostImage", postImage }
            };

            // Act & Assert
            Assert.DoesNotThrow(() =>
                context.ExecutePluginWith<UpdateContactJobTitlePlugin>(
                    pluginContext));

            Entity unchangedContact = service.Retrieve(
                "contact",
                contactId,
                new ColumnSet("jobtitle"));

            Assert.That(
                unchangedContact.GetAttributeValue<string>("jobtitle"),
                Is.EqualTo("Sales Manager"));
        }
    }
}