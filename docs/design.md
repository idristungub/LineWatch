# LineWatch specification and design

## Users

- **Operator**: starts and stops the line, sees faults and resets them.
- **Maintenance engineer**: uses the history and report to decide what to repair first.
- **Supervisor**: checks the line from a phone.

## Requirements

| No. | Requirement | Where it is tested |
| --- | --- | --- |
| R1 | A machine with a fault cannot start until it is reset. | `MachineTests` |
| R2 | After a reset the machine is stopped. It never restarts by itself. | `MachineTests` |
| R3 | A fault stops every machine before it on the line. Machines after it keep running. | `LineMonitorTests` |
| R4 | The start and end time of every fault is stored. | `LineMonitorTests`, `DatabaseTests` |
| R5 | A fault that is still open is shown again after the program restarts. | `LineMonitorTests` |
| R6 | A database failure does not delay a stop or lose a record while the program is open. | `LineMonitorTests` |
| R7 | The report counts only downtime inside the chosen period. | `DatabaseTests` |
| R8 | Every text is available in English, German and French. | `AppTests` |
| R9 | The phone page can only read data. | By design: it has no other endpoint |

## Structure

```mermaid
flowchart LR
    App[LineWatch.App<br>WPF] --> Core[LineWatch.Core<br>rules]
    App --> Data[LineWatch.Data<br>ADO.NET]
    Web[LineWatch.Web<br>phone page] --> Data
    Data --> Core
    Data --> DB[(SQL Server)]
```

Core does not depend on any other project. It defines the interfaces `ILineRepository`, `ILineHardware` and `IClock`, and the other projects supply the implementations. This lets the rules be tested without a database, real machines or waiting.

## Machine states

```mermaid
stateDiagram-v2
    [*] --> Stopped
    Stopped --> Running: start
    Running --> Stopped: stop
    Running --> Faulted: fault
    Stopped --> Faulted: fault restored at startup
    Faulted --> Stopped: reset
```

## Database

```mermaid
erDiagram
    Machine ||--o{ FaultEvent : has
    FaultType ||--o{ FaultEvent : describes
    Machine {
        int MachineId PK
        nvarchar Code UK
        nvarchar Name
        nvarchar MachineType
        int LinePosition UK
        tinyint State
        datetime2 StateChangedUtc
    }
    FaultType {
        nvarchar FaultCode PK
        nvarchar Description
    }
    FaultEvent {
        int FaultEventId PK
        int MachineId FK
        nvarchar FaultCode FK
        datetime2 StartedAtUtc
        datetime2 ClearedAtUtc "empty while the fault is open"
    }
```

A filtered unique index allows one open fault per machine. A check constraint stops a fault from ending before it starts. Times are stored in UTC and shown in local time.

## Decisions

**Change the machine first, save second.** Stopping must not wait for a database. Unsaved records stay in memory and are tried again every second.

**The database rules repeat the most important code rules.** Other programs may write to the database one day, so it protects its own data.

**Downtime is added up in a stored procedure.** The database returns one row per machine instead of sending every fault to the program.

**ADO.NET instead of an ORM.** There are few queries, and the SQL is visible and easy to check.

**The phone page is read-only.** A machine should be started or reset only by someone who can see it.

## Known limits

- Machines are simulated.
- Database calls run on the screen's thread. A very slow database would make the window pause. The next step is to make the calls asynchronous.
- Unsaved records are lost if the program closes while the database is unavailable.
- If the program is killed, the phone page keeps showing the last saved state.
- There are no user accounts, so a reset does not record who did it. The phone page has no login and should stay on a trusted network.
