Imports LineWatch.Core
Imports LineWatch.Data
Imports Microsoft.Data.SqlClient
Imports Xunit

''' <summary>Creates a temporary database for these tests and deletes it afterwards.</summary>
Public Class DatabaseFixture
    Implements IDisposable

    Private Const Server As String = "Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Encrypt=false;Connect Timeout=60;"
    Private ReadOnly _name As String = "LineWatch_Test_" & Guid.NewGuid().ToString("N")

    Public ReadOnly Property ConnectionString As String = $"{Server}Database={_name}"

    Public Sub New()
        DatabaseInstaller.Install(ConnectionString)
        DatabaseInstaller.Install(ConnectionString) ' Running it again must be safe.
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        SqlConnection.ClearAllPools()
        Using connection As New SqlConnection(Server & "Database=master"),
              command As New SqlCommand($"DROP DATABASE [{_name}]", connection)
            connection.Open()
            command.ExecuteNonQuery()
        End Using
    End Sub
End Class

<Trait("Category", "Database")>
Public Class DatabaseTests
    Implements IClassFixture(Of DatabaseFixture)

    Private Shared ReadOnly NineOClock As New Date(2026, 1, 5, 9, 0, 0, DateTimeKind.Utc)
    Private ReadOnly _repository As SqlLineRepository

    Public Sub New(fixture As DatabaseFixture)
        _repository = New SqlLineRepository(fixture.ConnectionString)
    End Sub

    Private Function Add(machineId As Integer, code As String, started As Date, cleared As Date?) As Integer
        Return _repository.AddFault(New FaultEvent With {
            .MachineId = machineId, .FaultCode = code, .StartedAtUtc = started, .ClearedAtUtc = cleared})
    End Function

    <Fact>
    Public Sub SeedCreatesFourMachinesInOrder()
        Assert.Equal({"CNV-01", "SCN-01", "ROB-01", "CNV-02"}, _repository.GetMachines().Select(Function(m) m.Code))
    End Sub

    <Fact>
    Public Sub DowntimeOnlyCountsTheTimeInsideThePeriod()
        Add(1, "E101", NineOClock.AddMinutes(-10), NineOClock.AddMinutes(5))
        Add(1, "E102", NineOClock.AddMinutes(20), NineOClock.AddMinutes(30))
        Add(1, "E101", NineOClock.AddMinutes(55), NineOClock.AddMinutes(75))

        Dim conveyor = _repository.GetDowntime(NineOClock, NineOClock.AddHours(1)).Single(Function(d) d.MachineCode = "CNV-01")

        Assert.Equal(3, conveyor.FaultCount)
        Assert.Equal(20, conveyor.DowntimeMinutes, 6)
    End Sub

    <Fact>
    Public Sub MachineWithNoFaultsIsStillInTheReport()
        Dim outfeed = _repository.GetDowntime(NineOClock, NineOClock.AddHours(1)).Single(Function(d) d.MachineCode = "CNV-02")
        Assert.Equal(0, outfeed.FaultCount)
        Assert.Equal(100, outfeed.AvailabilityPercent, 6)
    End Sub

    <Fact>
    Public Sub DatabaseRefusesASecondOpenFaultAndCloseFreesTheMachine()
        Dim id = Add(3, "E201", NineOClock, Nothing)
        Assert.Throws(Of SqlException)(Sub() Add(3, "E102", NineOClock.AddMinutes(1), Nothing))
        Assert.Equal("Gripper failure", _repository.GetStatus().Single(Function(s) s.Code = "ROB-01").Fault)

        _repository.CloseFault(New FaultEvent With {.Id = id, .ClearedAtUtc = NineOClock.AddMinutes(2)})
        Assert.DoesNotContain(_repository.GetOpenFaults(), Function(f) f.MachineId = 3)
    End Sub

    <Fact>
    Public Sub DatabaseRefusesAFaultThatEndsBeforeItStarts()
        Assert.Throws(Of SqlException)(Sub() Add(2, "E301", NineOClock, NineOClock.AddMinutes(-1)))
    End Sub

    <Fact>
    Public Sub SavedStateIsShownInTheStatus()
        _repository.SaveState(4, MachineState.Running, NineOClock)
        Dim status = _repository.GetStatus().Single(Function(s) s.Code = "CNV-02")
        Assert.Equal("Running", status.State)
        Assert.Equal(NineOClock, status.ChangedAtUtc)
    End Sub
End Class
