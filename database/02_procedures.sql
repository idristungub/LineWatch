-- Downtime per machine between two times. A fault that crosses the start or end
-- of the period only counts for the part inside it. Open faults count up to now.
CREATE OR ALTER PROCEDURE dbo.usp_GetDowntime
    @FromUtc DATETIME2(3),
    @ToUtc   DATETIME2(3)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(3) = SYSUTCDATETIME();

    SELECT m.Code,
           m.Name,
           COUNT(f.FaultEventId) AS FaultCount,
           COALESCE(SUM(DATEDIFF_BIG(MILLISECOND, p.StartUtc, p.EndUtc)), 0) AS DowntimeMs
    FROM dbo.Machine AS m
    LEFT JOIN dbo.FaultEvent AS f
           ON f.MachineId = m.MachineId
          AND f.StartedAtUtc < @ToUtc
          AND COALESCE(f.ClearedAtUtc, @Now) > @FromUtc
    OUTER APPLY
    (
        SELECT CASE WHEN f.StartedAtUtc > @FromUtc THEN f.StartedAtUtc ELSE @FromUtc END AS StartUtc,
               CASE WHEN COALESCE(f.ClearedAtUtc, @Now) < @ToUtc THEN COALESCE(f.ClearedAtUtc, @Now) ELSE @ToUtc END AS EndUtc
        WHERE f.FaultEventId IS NOT NULL
    ) AS p
    GROUP BY m.Code, m.Name, m.LinePosition
    ORDER BY m.LinePosition;
END;
GO
