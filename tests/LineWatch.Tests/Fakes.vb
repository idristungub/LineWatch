Imports LineWatch.Core

Public Class FakeClock
    Implements IClock
    Public Property UtcNow As Date = New Date(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc)
    Private ReadOnly Property IClock_UtcNow As Date Implements IClock.UtcNow
        Get
            Return UtcNow
        End Get
    End Property
End Class

''' <summary>Reports exactly the faults a test asks for, once each.</summary>
Public Class FakeHardware
    Implements ILineHardware
    Public ReadOnly Property NextFaults As New Dictionary(Of String, String)

    Public Function ReadFault(machine As Machine) As String Implements ILineHardware.ReadFault
        Dim code As String = Nothing
        NextFaults.Remove(machine.Code, code)
        Return code
    End Function
End Class

''' <summary>Keeps data in memory and can pretend the database is down.</summary>
Public Class FakeRepository
    Implements ILineRepository

    Public ReadOnly Property Faults As New List(Of FaultEvent)
    Public ReadOnly Property States As New Dictionary(Of Integer, MachineState)
    Public Property IsDown As Boolean

    Public Function GetMachines() As IReadOnlyList(Of Machine) Implements ILineRepository.GetMachines
        Return TestLine.Machines()
    End Function

    Public Function GetOpenFaults() As IReadOnlyList(Of FaultEvent) Implements ILineRepository.GetOpenFaults
        Return Faults.Where(Function(f) Not f.ClearedAtUtc.HasValue).ToList()
    End Function

    Public Function GetRecentFaults(maxRows As Integer) As IReadOnlyList(Of FaultEvent) Implements ILineRepository.GetRecentFaults
        Return Faults.Take(maxRows).ToList()
    End Function

    Public Function GetDowntime(fromUtc As Date, toUtc As Date) As IReadOnlyList(Of DowntimeSummary) Implements ILineRepository.GetDowntime
        Return Array.Empty(Of DowntimeSummary)()
    End Function

    Public Function AddFault(faultEvent As FaultEvent) As Integer Implements ILineRepository.AddFault
        ThrowIfDown()
        Faults.Add(faultEvent)
        Return Faults.Count
    End Function

    Public Sub CloseFault(faultEvent As FaultEvent) Implements ILineRepository.CloseFault
        ThrowIfDown()
    End Sub

    Public Sub SaveState(machineId As Integer, state As MachineState, changedAtUtc As Date) Implements ILineRepository.SaveState
        ThrowIfDown()
        States(machineId) = state
    End Sub

    Private Sub ThrowIfDown()
        If IsDown Then Throw New TimeoutException("Database is down.")
    End Sub
End Class

Public Module TestLine
    Public Function Machines() As IReadOnlyList(Of Machine)
        Return {
            New Conveyor(1, "CNV-01", "Infeed", 1),
            New BarcodeScanner(2, "SCN-01", "Scanner", 2),
            New RobotArm(3, "ROB-01", "Robot", 3),
            New Conveyor(4, "CNV-02", "Outfeed", 4)
        }
    End Function
End Module
