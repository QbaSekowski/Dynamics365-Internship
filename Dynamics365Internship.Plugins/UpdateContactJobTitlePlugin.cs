using System;
using Microsoft.Xrm.Sdk;

namespace Dynamics365Internship.Plugins
{
    public class UpdateContactJobTitlePlugin : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracingService =
                (ITracingService)serviceProvider.GetService(
                    typeof(ITracingService));

            IPluginExecutionContext context =
                (IPluginExecutionContext)serviceProvider.GetService(
                    typeof(IPluginExecutionContext));

            tracingService.Trace("UpdateContactJobTitlePlugin started.");

            try
            {
                if (context.Depth > 1)
                {
                    tracingService.Trace("Execution depth exceeded.");
                    return;
                }

                if (context.MessageName != "Update" ||
                    context.PrimaryEntityName != "account" ||
                    context.Stage != 40)
                {
                    tracingService.Trace("Invalid execution context.");
                    return;
                }

                if (!context.InputParameters.Contains("Target") ||
                    !(context.InputParameters["Target"] is Entity target))
                {
                    tracingService.Trace("Target entity not found.");
                    return;
                }

                if (!target.Contains("name"))
                {
                    tracingService.Trace("Account name not included in update.");
                    return;
                }

                tracingService.Trace("Validation completed successfully.");

                if (!context.PreEntityImages.Contains("PreImage") ||
                    !context.PostEntityImages.Contains("PostImage"))
                {
                    tracingService.Trace("Required entity images are missing.");
                    return;
                }

                Entity preImage = context.PreEntityImages["PreImage"];
                Entity postImage = context.PostEntityImages["PostImage"];

                string oldName = preImage.GetAttributeValue<string>("name");
                string newName = postImage.GetAttributeValue<string>("name");

                if (string.Equals(oldName, newName, StringComparison.Ordinal))
                {
                    tracingService.Trace("Account name has not changed.");
                    return;
                }

                tracingService.Trace("Account name has changed.");

                EntityReference primaryContact =
                    postImage.GetAttributeValue<EntityReference>(
                        "primarycontactid");

                if (primaryContact == null)
                {
                    tracingService.Trace("Primary contact not found.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(newName))
                {
                    tracingService.Trace("Account name is empty.");
                    return;
                }

                IOrganizationServiceFactory serviceFactory =
                    (IOrganizationServiceFactory)serviceProvider.GetService(
                        typeof(IOrganizationServiceFactory));

                IOrganizationService service =
                    serviceFactory.CreateOrganizationService(context.UserId);

                tracingService.Trace("Organization service created.");

                Entity contactToUpdate =
                    new Entity("contact", primaryContact.Id);

                string jobTitle = $"Employee at {newName}";

                if (jobTitle.Length > 100)
                {
                    jobTitle = jobTitle.Substring(0, 100);
                }

                contactToUpdate["jobtitle"] = jobTitle;

                service.Update(contactToUpdate);

                tracingService.Trace(
                    "Contact job title updated successfully.");
            }
            catch (Exception ex)
            {
                tracingService.Trace("Plugin error: " + ex.ToString());

                throw new InvalidPluginExecutionException(
                    "An error occurred while updating the contact job title.",
                    ex);
            }
        }
    }
}