''' <summary>Saves and loads line data. Core does not know that SQL Server is behind it.</summary>
Public Interface ILineRepository
    Function GetMachines() As IReadOnlyList(Of Machine)
    Function GetOpenFaults() As IReadOnlyList(Of FaultEvent)
    Function GetRecentFaults(maxRows As Integer) As IReadOnlyList(Of FaultEvent)
    Function GetDowntime(fromUtc As Date, toUtc As Date) As IReadOnlyList(Of DowntimeSummary)
    ''' <summary>Inserts the event and returns its new id.</summary>
    Function AddFault(faultEvent As FaultEvent) As Integer
    Sub CloseFault(faultEvent As FaultEvent)
    Sub SaveState(machineId As Integer, state As MachineState, changedAtUtc As Date)
End Interface

''' <summary>The connection to the machines. A PLC driver would implement this on a real line.</summary>
Public Interface ILineHardware
    ''' <summary>Returns a fault code, or Nothing when the machine is healthy.</summary>
    Function ReadFault(machine As Machine) As String
End Interface

''' <summary>Supplies the time, so tests can control it.</summary>
Public Interface IClock
    ReadOnly Property UtcNow As Date
End Interface

Public Class SystemClock
    Implements IClock

    Public ReadOnly Property UtcNow As Date Implements IClock.UtcNow
        Get
            Return Date.UtcNow
        End Get
    End Property
End Class
