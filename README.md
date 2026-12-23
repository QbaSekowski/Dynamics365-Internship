# Dynamics 365 | Dataverse contact job title plug-in

When an account is renamed, this C# plug-in updates the job title of its primary contact. For example, renaming an account from `Old Company` to `New Company` changes the contact’s job title from `Sales Manager` to `Employee at New Company`.

**Use test records.** This training exercise overwrites the existing job title and limits the new value to 100 characters. Other contacts on the account are unaffected.

[Plug-in source](Dynamics365Internship.Plugins/UpdateContactJobTitlePlugin.cs) · [Unit tests](Dynamics365Internship.Plugins.Tests/UpdateContactJobTitlePluginTests.cs)

## Run the tests locally

Use Visual Studio on Windows with .NET Framework 4.8 development tools and support for the `.slnx` solution format. The NUnit tests use FakeXrmEasy to simulate Dataverse in memory. They require no Dynamics 365 connection.

1. Clone the repository and open Developer PowerShell in its root directory.
2. On a fresh clone, generate a local strong-name key with the command below. The original signing key is excluded from Git. Keep any existing key for an assembly you already deployed.

   ```powershell
   $key = '.\Dynamics365Internship.Plugins\Dynamics365InternshipKey.snk'
   if (-not (Test-Path $key)) { sn -k $key }
   ```

3. Open `Dynamics365Internship.Plugins.slnx`, restore NuGet packages and build the solution.
4. Review the [FakeXrmEasy license options](https://dynamicsvalue.github.io/fake-xrm-easy-docs/licensing/license/) before running the tests. The training fixture selects `NonCommercial`.
5. In **Test > Test Explorer**, select **Run All**.

| NUnit scenario | Expected result |
| --- | --- |
| The account name changes and a primary contact exists | The contact’s job title becomes `Employee at New Company`. |
| The input parameters omit `Target` | Execution finishes without an exception and the title remains `Sales Manager`. |

## Register in a Dataverse test environment

Build the plug-in project and use the Plug-in Registration Tool to register `Dynamics365Internship.Plugins.dll`. The repository contains source code. Register the following step and images separately in each test environment.

| Setting | Value |
| --- | --- |
| Plug-in class | `UpdateContactJobTitlePlugin` |
| Isolation and storage | Sandbox, Database |
| Message and table | `Update` on `account` |
| Filtering attribute | `name` |
| Stage and execution mode | PostOperation (40), synchronous |
| Pre-image alias and columns | `PreImage` — `name` |
| Post-image alias and columns | `PostImage` — `name`, `primarycontactid` |

The plug-in compares the two names using an ordinal comparison. If they match, the new name is blank, or the primary contact is missing, it skips the update. When the name changes, it writes only the contact’s `jobtitle` field.

To verify the registration, assign a primary contact to a test account, save it, then rename the account and save again. Refresh the contact and check **Job Title**. The Plug-in Profiler can capture the update for replay in Visual Studio.
