-- Starting data. Only adds rows that are missing.
INSERT INTO dbo.FaultType (FaultCode, Description)
SELECT v.FaultCode, v.Description
FROM (VALUES
    ('E101', 'Belt jam'),
    ('E102', 'Motor overload'),
    ('E201', 'Gripper failure'),
    ('E301', 'Barcode unreadable')
) AS v (FaultCode, Description)
WHERE NOT EXISTS (SELECT 1 FROM dbo.FaultType AS t WHERE t.FaultCode = v.FaultCode);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Machine)
INSERT INTO dbo.Machine (Code, Name, MachineType, LinePosition)
VALUES ('CNV-01', 'Infeed conveyor',  'Conveyor',       1),
       ('SCN-01', 'Barcode scanner',  'BarcodeScanner', 2),
       ('ROB-01', 'Pick and place robot', 'RobotArm',   3),
       ('CNV-02', 'Outfeed conveyor', 'Conveyor',       4);
GO
