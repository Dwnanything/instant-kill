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
