using System;
using Microsoft.Xrm.Sdk;

namespace Dynamics365Internship.Plugins
{
    public class UpdateContactJobTitlePlugin : IPlugin
    {
        private const string UpdateMessage = "Update";
        private const int PostOperationStage = 40;
        private const string TargetParameter = "Target";
        private const string PreImageAlias = "PreImage";
        private const string PostImageAlias = "PostImage";

        private const string AccountEntity = "account";
        private const string AccountNameField = "name";
        private const string PrimaryContactField = "primarycontactid";
        private const string ContactEntity = "contact";
        private const string JobTitleField = "jobtitle";
        private const int MaxJobTitleLength = 100;

        public void Execute(IServiceProvider serviceProvider)
        {
            var trace = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(
                typeof(IPluginExecutionContext));

            trace.Trace("UpdateContactJobTitlePlugin started.");

            try
            {
                if (!IsValidAccountUpdate(context, trace))
                {
                    return;
                }

                if (!TryGetContactUpdate(context, trace, out Guid contactId, out string newName))
                {
                    return;
                }

                var factory = (IOrganizationServiceFactory)serviceProvider.GetService(
                    typeof(IOrganizationServiceFactory));
                IOrganizationService service = factory.CreateOrganizationService(context.UserId);
                trace.Trace("Organization service created.");

                var contact = new Entity(ContactEntity, contactId);
                contact[JobTitleField] = BuildJobTitle(newName);
                service.Update(contact);

                trace.Trace("Contact job title updated successfully.");
            }
            catch (Exception ex)
            {
                trace.Trace("Plugin error: " + ex.ToString());
                throw new InvalidPluginExecutionException(
                    "An error occurred while updating the contact job title.", ex);
            }
        }

        private static bool IsValidAccountUpdate(IPluginExecutionContext context, ITracingService trace)
        {
            if (context.Depth > 1)
            {
                trace.Trace("Execution depth exceeded.");
                return false;
            }

            if (context.MessageName != UpdateMessage ||
                context.PrimaryEntityName != AccountEntity ||
                context.Stage != PostOperationStage)
            {
                trace.Trace("Invalid execution context.");
                return false;
            }

            if (!context.InputParameters.Contains(TargetParameter) ||
                !(context.InputParameters[TargetParameter] is Entity target))
            {
                trace.Trace("Target entity not found.");
                return false;
            }

            if (!target.Contains(AccountNameField))
            {
                trace.Trace("Account name not included in update.");
                return false;
            }

            trace.Trace("Validation completed successfully.");
            return true;
        }

        private static bool TryGetContactUpdate(
            IPluginExecutionContext context,
            ITracingService trace,
            out Guid contactId,
            out string newName)
        {
            contactId = Guid.Empty;
            newName = null;

            if (!context.PreEntityImages.Contains(PreImageAlias) ||
                !context.PostEntityImages.Contains(PostImageAlias))
            {
                trace.Trace("Required entity images are missing.");
                return false;
            }

            Entity preImage = context.PreEntityImages[PreImageAlias];
            Entity postImage = context.PostEntityImages[PostImageAlias];

            // An update can include the name even when its value is unchanged.
            string oldName = preImage.GetAttributeValue<string>(AccountNameField);
            newName = postImage.GetAttributeValue<string>(AccountNameField);

            if (string.Equals(oldName, newName, StringComparison.Ordinal))
            {
                trace.Trace("Account name has not changed.");
                return false;
            }

            trace.Trace("Account name has changed.");

            EntityReference primaryContact =
                postImage.GetAttributeValue<EntityReference>(PrimaryContactField);

            if (primaryContact == null)
            {
                trace.Trace("Primary contact not found.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(newName))
            {
                trace.Trace("Account name is empty.");
                return false;
            }

            contactId = primaryContact.Id;
            return true;
        }

        private static string BuildJobTitle(string accountName)
        {
            string jobTitle = $"Employee at {accountName}";
            return jobTitle.Length > MaxJobTitleLength
                ? jobTitle.Substring(0, MaxJobTitleLength)
                : jobTitle;
        }
    }
}
