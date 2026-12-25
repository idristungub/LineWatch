# Deployment

## Requirements

- Windows 10 or 11 PC with the .NET 10 Desktop Runtime
- SQL Server 2019 or later. Express edition is enough. LocalDB is for development only.
- For the phone page: the ASP.NET Core 10 Runtime

## Build

```powershell
dotnet publish src/LineWatch.App -c Release -o publish/app
dotnet publish src/LineWatch.Web -c Release -o publish/web
```

## Install

1. Copy `publish/app` to the line PC, for example to `C:\LineWatch`.
2. Set the server name in `linewatch.json`, or set the `LINEWATCH_DB` environment variable, which is used first.
3. Start `LineWatch.App.exe`. It creates the database and tables. The Windows user needs permission to create a database for this first start.
4. After that, reduce the user's database permissions to reading, writing, altering the schema and running procedures. The program runs its scripts at every start.

Only one copy of the desktop program should run against a database, because it controls the line.

## Phone page

Run it on a PC on the same network, using the same connection setting:

```powershell
.\LineWatch.Web.exe --urls http://0.0.0.0:5080
```

Allow port 5080 through Windows Firewall for the private network, then open `http://<pc-name>:5080` on the phone. The page has no login, so do not make it reachable from the internet.

## Update

Close the program, back up the database, replace the files except `linewatch.json`, and start it again. The scripts can be run repeatedly and do not delete data.

## Check after installing

1. All four machines are shown.
2. **Start line** changes them to Running.
3. After a fault, machines before it stop. **Reset fault** clears it.
4. The fault is in **Fault history**, and **Export PDF** creates a file.
5. The phone page shows the same states.
