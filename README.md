# LineWatch

LineWatch monitors an automated production line. It shows the state of every machine, stops the right machines when one has a fault, records each stoppage and reports how much time was lost.

![The line screen with a robot fault](docs/images/line.png)

## The problem

When an automated line stops, operators often fix the fault and restart without writing it down. Many short stops add up to hours of lost production, and nobody can say which machine caused them. LineWatch records every stop automatically, so maintenance can be aimed at the machine that costs the most time.

![The downtime report in German](docs/images/report-german.png)

## Features

- Live state of each machine: stopped, running or fault
- Interlock: a fault stops the machines before it so parts do not pile up, while the machines after it empty the line
- Fault history stored in SQL Server
- Downtime report with fault count, average repair time and availability, exported to PDF
- English, German and French, changed while the program is running
- Read-only status page for phones
- Keeps monitoring if the database is unavailable, and saves the missing records when it returns

The machines are simulated. Real hardware would be connected by writing another class that implements `ILineHardware`.

## Built with

VB.NET on .NET 10, WPF, ADO.NET, SQL Server, RDLC reports, ASP.NET Core and xUnit. The RDLC reports are rendered by [ReportViewerCore](https://github.com/lkosson/reportviewercore), a community port of the Microsoft report viewer for modern .NET.

## Run it

You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and SQL Server LocalDB, which can be installed with Visual Studio.

```powershell
dotnet run --project src/LineWatch.App
```

The database is created the first time the program starts. Press **Start line** and wait: the simulator produces a fault after about 9 seconds on average.

To open the phone page, start the app once first, then run:

```powershell
dotnet run --project src/LineWatch.Web --urls http://localhost:5080
```

## Test it

```powershell
dotnet test
```

The database tests create a temporary LocalDB database and delete it afterwards. To skip them, add `--filter "Category!=Database"`.

## Project layout

| Folder | Contents |
| --- | --- |
| `src/LineWatch.Core` | Machines, line rules and monitoring. No database or screen code. |
| `src/LineWatch.Data` | ADO.NET data access and the database installer |
| `src/LineWatch.App` | WPF desktop program and PDF report |
| `src/LineWatch.Web` | Phone status page |
| `database` | SQL scripts |
| `tests/LineWatch.Tests` | Unit, window and database tests |

More detail: [specification and design](docs/design.md) and [deployment](docs/deployment.md).
