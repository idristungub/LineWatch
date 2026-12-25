''' <summary>
''' Runs the line: reads the hardware, applies the rules and records what happened.
''' Machines always change state before anything is saved, so a database problem can
''' never delay a stop. Unsaved changes are kept and tried again on the next call.
''' </summary>
Public Class LineMonitor
    Private ReadOnly _repository As ILineRepository
    Private ReadOnly _hardware As ILineHardware
    Private ReadOnly _clock As IClock
    Private ReadOnly _activeFaults As New Dictionary(Of Integer, FaultEvent)
    Private ReadOnly _unsavedFaults As New List(Of FaultEvent)
    Private ReadOnly _savedStates As New Dictionary(Of Integer, MachineState)

    Public Sub New(repository As ILineRepository, hardware As ILineHardware, clock As IClock)
        _repository = repository
        _hardware = hardware
        _clock = clock
        Line = New ProductionLine(repository.GetMachines())
        RestoreOpenFaults()
        SaveChanges()
    End Sub

    Public ReadOnly Property Line As ProductionLine

    Public Sub StartLine()
        Line.Start()
        SaveChanges()
    End Sub

    Public Sub StopLine()
        Line.Stop()
        SaveChanges()
    End Sub

    ''' <summary>One monitoring cycle. The app calls this once a second.</summary>
    Public Sub Tick(elapsed As TimeSpan)
        For Each machine In Line.Machines
            machine.Advance(elapsed)
            If machine.State = MachineState.Running Then
                Dim faultCode = _hardware.ReadFault(machine)
                If faultCode IsNot Nothing Then RecordFault(machine, faultCode)
            End If
        Next
        SaveChanges()
    End Sub

    Public Sub ResetMachine(machine As Machine)
        machine.ResetFault()
        Dim fault = _activeFaults(machine.Id)
        fault.ClearedAtUtc = _clock.UtcNow
        _activeFaults.Remove(machine.Id)
        If Not _unsavedFaults.Contains(fault) Then _unsavedFaults.Add(fault)
        SaveChanges()
    End Sub

    Private Sub RecordFault(machine As Machine, faultCode As String)
        Line.RaiseFault(machine, faultCode)
        Dim fault As New FaultEvent With {
            .MachineId = machine.Id,
            .MachineCode = machine.Code,
            .FaultCode = faultCode,
            .StartedAtUtc = _clock.UtcNow
        }
        _activeFaults.Add(machine.Id, fault)
        _unsavedFaults.Add(fault)
    End Sub

    ''' <summary>If the app was closed during a fault, the machine must still show it.</summary>
    Private Sub RestoreOpenFaults()
        For Each fault In _repository.GetOpenFaults()
            Dim machine = Line.Machines.Single(Function(m) m.Id = fault.MachineId)
            machine.RaiseFault(fault.FaultCode)
            _activeFaults.Add(machine.Id, fault)
        Next
    End Sub

    Private Sub SaveChanges()
        While _unsavedFaults.Count > 0
            Dim fault = _unsavedFaults(0)
            If fault.Id = 0 Then
                fault.Id = _repository.AddFault(fault)
            Else
                _repository.CloseFault(fault)
            End If
            _unsavedFaults.RemoveAt(0)
        End While

        For Each machine In Line.Machines
            Dim saved As MachineState
            If Not _savedStates.TryGetValue(machine.Id, saved) OrElse saved <> machine.State Then
                _repository.SaveState(machine.Id, machine.State, _clock.UtcNow)
                _savedStates(machine.Id) = machine.State
            End If
        Next
    End Sub
End Class
