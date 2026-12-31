# InstantKill

InstantKill is a dark-themed Windows 11 process manager. It displays running processes with live CPU and memory usage, supports searching and sorting, and can end a process or its child-process tree. Process details, file-location shortcuts, PID copying, and configurable refresh and confirmation preferences are included.

Process termination can require elevated permissions for protected or other users' processes. InstantKill runs as the current user and does not request administrator privileges automatically.

## Build

Build the Windows x64 application with the .NET 8 SDK:

```powershell
dotnet publish InstantKill.csproj -c Release -r win-x64 --self-contained false -p:Platform=x64 -o artifacts/InstantKill-win-x64
```

The Windows x64 build is also published as a downloadable `InstantKill-win-x64` artifact by the GitHub Actions workflow on pushes to `main` and manual runs.
