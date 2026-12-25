Imports LineWatch.Core
Imports Xunit

Public Class LineMonitorTests
    Private ReadOnly _repository As New FakeRepository()
    Private ReadOnly _hardware As New FakeHardware()
    Private ReadOnly _clock As New FakeClock()
    Private ReadOnly _oneSecond As TimeSpan = TimeSpan.FromSeconds(1)

    Private Function CreateMonitor() As LineMonitor
        Return New LineMonitor(_repository, _hardware, _clock)
    End Function

    Private Shared Function States(monitor As LineMonitor) As IEnumerable(Of MachineState)
        Return monitor.Line.Machines.Select(Function(m) m.State)
    End Function

    <Fact>
    Public Sub FaultStopsMachinesBeforeItAndLeavesTheRestRunning()
        Dim monitor = CreateMonitor()
        monitor.StartLine()
        _hardware.NextFaults("ROB-01") = FaultCodes.GripperFailure
        monitor.Tick(_oneSecond)
        Assert.Equal({MachineState.Stopped, MachineState.Stopped, MachineState.Faulted, MachineState.Running}, States(monitor))
    End Sub

    <Fact>
    Public Sub FaultAndResetAreRecordedWithTimes()
        Dim monitor = CreateMonitor()
        Dim started = _clock.UtcNow
        monitor.StartLine()
        _hardware.NextFaults("CNV-01") = FaultCodes.BeltJam
        monitor.Tick(_oneSecond)
        _clock.UtcNow = started.AddMinutes(5)
        monitor.ResetMachine(monitor.Line.Machines(0))

        Dim fault = Assert.Single(_repository.Faults)
        Assert.Equal(started, fault.StartedAtUtc)
        Assert.Equal(started.AddMinutes(5), fault.ClearedAtUtc)
    End Sub

    <Fact>
    Public Sub LineCannotStartUntilFaultsAreReset()
        Dim monitor = CreateMonitor()
        monitor.StartLine()
        _hardware.NextFaults("SCN-01") = FaultCodes.BarcodeUnreadable
        monitor.Tick(_oneSecond)
        Assert.Throws(Of InvalidOperationException)(Sub() monitor.StartLine())
        monitor.ResetMachine(monitor.Line.Machines(1))
        monitor.StartLine()
        Assert.All(States(monitor), Sub(s) Assert.Equal(MachineState.Running, s))
    End Sub

    <Fact>
    Public Sub OpenFaultIsRestoredAfterARestart()
        _repository.Faults.Add(New FaultEvent With {.Id = 1, .MachineId = 3, .FaultCode = FaultCodes.GripperFailure, .StartedAtUtc = _clock.UtcNow})
        Dim monitor = CreateMonitor()
        Assert.Equal(MachineState.Faulted, monitor.Line.Machines(2).State)
        Assert.False(monitor.Line.CanStart)
    End Sub

    <Fact>
    Public Sub LineStillStopsWhenTheDatabaseIsDownAndSavesLater()
        Dim monitor = CreateMonitor()
        monitor.StartLine()
        _repository.IsDown = True
        _hardware.NextFaults("CNV-02") = FaultCodes.BeltJam

        Assert.Throws(Of TimeoutException)(Sub() monitor.Tick(_oneSecond))
        Assert.Equal(MachineState.Faulted, monitor.Line.Machines(3).State)
        Assert.Equal(MachineState.Stopped, monitor.Line.Machines(0).State)
        Assert.Empty(_repository.Faults)

        _repository.IsDown = False
        monitor.Tick(_oneSecond)
        Assert.Single(_repository.Faults)
        Assert.Equal(MachineState.Faulted, _repository.States(4))
    End Sub

    <Fact>
    Public Sub FaultRaisedAndResetWhileDatabaseIsDownIsSavedOnce()
        Dim monitor = CreateMonitor()
        monitor.StartLine()
        _repository.IsDown = True
        _hardware.NextFaults("CNV-01") = FaultCodes.BeltJam
        Assert.Throws(Of TimeoutException)(Sub() monitor.Tick(_oneSecond))
        Assert.Throws(Of TimeoutException)(Sub() monitor.ResetMachine(monitor.Line.Machines(0)))

        _repository.IsDown = False
        monitor.Tick(_oneSecond)
        Assert.NotNull(Assert.Single(_repository.Faults).ClearedAtUtc)
    End Sub
End Class
