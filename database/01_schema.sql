-- Tables and indexes. Safe to run more than once.
IF OBJECT_ID('dbo.Machine') IS NULL
CREATE TABLE dbo.Machine
(
    MachineId       INT IDENTITY(1,1) CONSTRAINT PK_Machine PRIMARY KEY,
    Code            NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Machine_Code UNIQUE,
    Name            NVARCHAR(100) NOT NULL,
    MachineType     NVARCHAR(30)  NOT NULL
        CONSTRAINT CK_Machine_Type CHECK (MachineType IN ('Conveyor', 'BarcodeScanner', 'RobotArm')),
    LinePosition    INT           NOT NULL CONSTRAINT UQ_Machine_Position UNIQUE,
    State           TINYINT       NOT NULL CONSTRAINT DF_Machine_State DEFAULT 0
        CONSTRAINT CK_Machine_State CHECK (State IN (0, 1, 2)),
    StateChangedUtc DATETIME2(3)  NOT NULL CONSTRAINT DF_Machine_Changed DEFAULT SYSUTCDATETIME()
);
GO

IF OBJECT_ID('dbo.FaultType') IS NULL
CREATE TABLE dbo.FaultType
(
    FaultCode   NVARCHAR(10)  NOT NULL CONSTRAINT PK_FaultType PRIMARY KEY,
    Description NVARCHAR(100) NOT NULL
);
GO

IF OBJECT_ID('dbo.FaultEvent') IS NULL
CREATE TABLE dbo.FaultEvent
(
    FaultEventId INT IDENTITY(1,1) CONSTRAINT PK_FaultEvent PRIMARY KEY,
    MachineId    INT          NOT NULL CONSTRAINT FK_FaultEvent_Machine REFERENCES dbo.Machine (MachineId),
    FaultCode    NVARCHAR(10) NOT NULL CONSTRAINT FK_FaultEvent_FaultType REFERENCES dbo.FaultType (FaultCode),
    StartedAtUtc DATETIME2(3) NOT NULL,
    ClearedAtUtc DATETIME2(3) NULL,
    CONSTRAINT CK_FaultEvent_Times CHECK (ClearedAtUtc IS NULL OR ClearedAtUtc >= StartedAtUtc)
);
GO

-- A machine can have only one open fault at a time.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_FaultEvent_OneOpenPerMachine')
CREATE UNIQUE INDEX UX_FaultEvent_OneOpenPerMachine
    ON dbo.FaultEvent (MachineId) WHERE ClearedAtUtc IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FaultEvent_Started')
CREATE INDEX IX_FaultEvent_Started ON dbo.FaultEvent (StartedAtUtc) INCLUDE (MachineId, ClearedAtUtc);
GO
