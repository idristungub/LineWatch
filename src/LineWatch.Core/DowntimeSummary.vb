''' <summary>Downtime for one machine over a reporting period.</summary>
Public Class DowntimeSummary
    Public Sub New(machineCode As String, machineName As String, faultCount As Integer, downtime As TimeSpan, period As TimeSpan)
        If period <= TimeSpan.Zero Then Throw New ArgumentException("The period must be longer than zero.", NameOf(period))
        Me.MachineCode = machineCode
        Me.MachineName = machineName
        Me.FaultCount = faultCount
        Me.Downtime = downtime
        Me.Period = period
    End Sub

    Public ReadOnly Property MachineCode As String
    Public ReadOnly Property MachineName As String
    Public ReadOnly Property FaultCount As Integer
    Public ReadOnly Property Downtime As TimeSpan
    Public ReadOnly Property Period As TimeSpan

    Public ReadOnly Property DowntimeMinutes As Double
        Get
            Return Downtime.TotalMinutes
        End Get
    End Property

    ''' <summary>Share of the period without a fault, from 0 to 100.</summary>
    Public ReadOnly Property AvailabilityPercent As Double
        Get
            Return 100 * (1 - Downtime / Period)
        End Get
    End Property

    ''' <summary>Average minutes per stoppage in the period (mean time to repair).</summary>
    Public ReadOnly Property AverageRepairMinutes As Double
        Get
            Return If(FaultCount = 0, 0, Downtime.TotalMinutes / FaultCount)
        End Get
    End Property
End Class
