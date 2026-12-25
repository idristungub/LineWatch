''' <summary>A set of machines in order, and the rules that apply between them.</summary>
Public Class ProductionLine
    Public Sub New(machines As IEnumerable(Of Machine))
        Me.Machines = machines.OrderBy(Function(m) m.Position).ToList()
        If Me.Machines.Count = 0 Then Throw New ArgumentException("A line needs at least one machine.", NameOf(machines))
    End Sub

    Public ReadOnly Property Machines As IReadOnlyList(Of Machine)

    Public ReadOnly Property CanStart As Boolean
        Get
            Return Machines.All(Function(m) m.State <> MachineState.Faulted)
        End Get
    End Property

    ''' <summary>Starts from the end of the line, so each machine has somewhere to send its parts.</summary>
    Public Sub Start()
        If Not CanStart Then Throw New InvalidOperationException("Reset all faults before starting the line.")
        For Each machine In Machines.Reverse()
            machine.Start()
        Next
    End Sub

    Public Sub [Stop]()
        For Each machine In Machines
            machine.Stop()
        Next
    End Sub

    ''' <summary>
    ''' Interlock: when a machine faults, every machine before it stops so parts
    ''' do not pile up. Machines after it keep running and empty the line.
    ''' </summary>
    Public Sub RaiseFault(machine As Machine, faultCode As String)
        machine.RaiseFault(faultCode)
        For Each upstream In Machines.Where(Function(m) m.Position < machine.Position)
            upstream.Stop()
        Next
    End Sub
End Class
