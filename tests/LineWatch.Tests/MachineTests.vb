Imports LineWatch.Core
Imports Xunit

Public Class MachineTests
    Private ReadOnly _machine As New Conveyor(1, "CNV-01", "Infeed", 1)

    <Fact>
    Public Sub NewMachineIsStopped()
        Assert.Equal(MachineState.Stopped, _machine.State)
    End Sub

    <Fact>
    Public Sub FaultedMachineCannotStart()
        _machine.RaiseFault(FaultCodes.BeltJam)
        Assert.Throws(Of InvalidOperationException)(Sub() _machine.Start())
        Assert.Equal(MachineState.Faulted, _machine.State)
    End Sub

    <Fact>
    Public Sub StopDoesNotHideAFault()
        _machine.RaiseFault(FaultCodes.BeltJam)
        _machine.Stop()
        Assert.Equal(MachineState.Faulted, _machine.State)
    End Sub

    <Fact>
    Public Sub ResetGoesToStoppedNotRunning()
        _machine.Start()
        _machine.RaiseFault(FaultCodes.BeltJam)
        _machine.ResetFault()
        Assert.Equal(MachineState.Stopped, _machine.State)
        Assert.Null(_machine.ActiveFaultCode)
    End Sub

    <Fact>
    Public Sub MachineRejectsAFaultItCannotHave()
        Assert.Throws(Of ArgumentException)(Sub() _machine.RaiseFault(FaultCodes.GripperFailure))
    End Sub

    <Fact>
    Public Sub PartsAreCountedOnlyWhileRunning()
        _machine.Advance(TimeSpan.FromSeconds(10))
        Assert.Equal(0, _machine.PartsHandled)
        _machine.Start()
        _machine.Advance(TimeSpan.FromSeconds(10))
        Assert.Equal(5, _machine.PartsHandled)
    End Sub

    <Theory>
    <InlineData("Conveyor", GetType(Conveyor))>
    <InlineData("BarcodeScanner", GetType(BarcodeScanner))>
    <InlineData("RobotArm", GetType(RobotArm))>
    Public Sub FactoryCreatesTheRightClass(typeName As String, expected As Type)
        Assert.IsType(expected, MachineFactory.Create(typeName, 1, "X-01", "Test", 1))
    End Sub
End Class

Public Class DowntimeSummaryTests
    <Fact>
    Public Sub CalculatesAvailabilityAndAverageRepair()
        Dim summary As New DowntimeSummary("CNV-01", "Infeed", 3, TimeSpan.FromMinutes(6), TimeSpan.FromHours(1))
        Assert.Equal(90, summary.AvailabilityPercent, 6)
        Assert.Equal(2, summary.AverageRepairMinutes, 6)
    End Sub

    <Fact>
    Public Sub NoFaultsMeansFullAvailability()
        Dim summary As New DowntimeSummary("CNV-01", "Infeed", 0, TimeSpan.Zero, TimeSpan.FromHours(1))
        Assert.Equal(100, summary.AvailabilityPercent, 6)
        Assert.Equal(0, summary.AverageRepairMinutes)
    End Sub
End Class
