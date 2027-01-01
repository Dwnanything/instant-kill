# InstantKill

InstantKill is a dark-themed Windows 11 process manager. It displays running processes with live CPU and memory usage, supports searching and sorting, and can end a process or its child-process tree. Process details, file-location shortcuts, PID copying, and configurable refresh and confirmation preferences are included.

Process termination can require elevated permissions for protected or other users' processes. InstantKill runs as the current user and does not request administrator privileges automatically.

## Download a Windows build

You can build InstantKill on GitHub without installing development tools or running commands on your computer:

1. Open the InstantKill repository on GitHub and select the **Actions** tab.
2. In the workflow list, select **Build Windows x64**.
3. Select **Run workflow**, leave the branch set to `main`, then select the green **Run workflow** button.
4. Wait for the new run to finish. A green check mark means the build succeeded; select the run to see its details.
5. On the run page, scroll to **Artifacts** and select **InstantKill-win-x64** to download the ZIP file.
6. Extract the ZIP and open `InstantKill.exe` to launch the app.

GitHub Actions runs the Windows x64 publish command automatically and uploads its output. You do not need to run `dotnet publish` yourself. The app requires the .NET 8 Windows Desktop Runtime.

## Microsoft Store MSIX package

The separate **Package MSIX for Windows x64** GitHub Actions workflow creates a self-contained, unsigned x64 MSIX and checks its package structure with the Windows SDK MakeAppx tool. It runs for pull requests and pushes to `main`, or you can start it from the **Actions** tab with **Run workflow**. Download the `InstantKill-MSIX-x64-not-store-validated` artifact from a completed run. The artifact contains `InstantKill.msix` and a status note. This does not change the existing EXE build workflow.

### Configure the Store identity

The package currently uses temporary identity values and is **not ready for Microsoft Store submission**. First reserve the app name in Microsoft Partner Center. Copy the exact package identity **Name**, **Publisher**, and **Publisher display name** shown there into `packaging/StoreIdentity.json`. Keep the four-part version format and increase it for each new Store submission. Set `partnerCenterIdentityVerified` to `true` only after checking those values against Partner Center. The packaging workflow rejects a verified flag when the values still contain placeholders.

MakeAppx checks the MSIX structure, manifest, architecture, and required files; it cannot verify that an identity belongs to your Partner Center account or certify the app. Even with the real identity configured, do not call a package Store-ready until Partner Center accepts it and completes certification. The downloadable package is unsigned and is intended for Store submission, not direct installation.

### Submit through Partner Center

1. Sign in to [Microsoft Partner Center](https://partner.microsoft.com/dashboard/) and open **Apps and games**.
2. Reserve the InstantKill name or open its existing product. Complete the product setup and store listing.
3. Build the MSIX from a run of **Package MSIX for Windows x64** after updating and verifying `packaging/StoreIdentity.json`.
4. In the product submission, open the package upload section and upload `InstantKill.msix` from the downloaded artifact. Confirm the package identity and version shown by Partner Center.
5. Complete the remaining submission sections, such as properties, age ratings, pricing and availability, and any requested declarations. Save and submit for certification.
6. Follow Partner Center's validation results. Fix any reported issues, increase the package version, build a new artifact, and resubmit. Only describe the app as Store-ready after certification succeeds.
