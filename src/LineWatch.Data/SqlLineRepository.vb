Imports System.Data
Imports LineWatch.Core
Imports Microsoft.Data.SqlClient

''' <summary>ADO.NET implementation of the repository. All values are passed as parameters.</summary>
Public Class SqlLineRepository
    Implements ILineRepository

    Private ReadOnly _connectionString As String

    Public Sub New(connectionString As String)
        _connectionString = connectionString
    End Sub

    Public Function GetMachines() As IReadOnlyList(Of Machine) Implements ILineRepository.GetMachines
        Return Query("SELECT MachineType, MachineId, Code, Name, LinePosition FROM dbo.Machine ORDER BY LinePosition",
                     Function(r) MachineFactory.Create(r.GetString(0), r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetInt32(4)))
    End Function

    Public Function GetOpenFaults() As IReadOnlyList(Of FaultEvent) Implements ILineRepository.GetOpenFaults
        Return Query("SELECT f.FaultEventId, f.MachineId, m.Code, f.FaultCode, f.StartedAtUtc, f.ClearedAtUtc
                      FROM dbo.FaultEvent AS f
                      JOIN dbo.Machine AS m ON m.MachineId = f.MachineId
                      WHERE f.ClearedAtUtc IS NULL", AddressOf ReadFaultEvent)
    End Function

    Public Function GetRecentFaults(maxRows As Integer) As IReadOnlyList(Of FaultEvent) Implements ILineRepository.GetRecentFaults
        Return Query("SELECT TOP (@max) f.FaultEventId, f.MachineId, m.Code, f.FaultCode, f.StartedAtUtc, f.ClearedAtUtc
                      FROM dbo.FaultEvent AS f
                      JOIN dbo.Machine AS m ON m.MachineId = f.MachineId
                      ORDER BY f.StartedAtUtc DESC", AddressOf ReadFaultEvent,
                     Parameter("@max", SqlDbType.Int, maxRows))
    End Function

    Public Function GetDowntime(fromUtc As Date, toUtc As Date) As IReadOnlyList(Of DowntimeSummary) Implements ILineRepository.GetDowntime
        Return Query("EXEC dbo.usp_GetDowntime @from, @to",
                     Function(r) New DowntimeSummary(r.GetString(0), r.GetString(1), r.GetInt32(2),
                                                     TimeSpan.FromMilliseconds(CDbl(r.GetInt64(3))), toUtc - fromUtc),
                     Parameter("@from", SqlDbType.DateTime2, fromUtc),
                     Parameter("@to", SqlDbType.DateTime2, toUtc))
    End Function

    ''' <summary>Current state of each machine, for the read-only mobile page.</summary>
    Public Function GetStatus() As IReadOnlyList(Of MachineStatus)
        Return Query("SELECT m.Code, m.Name, m.State, m.StateChangedUtc, t.Description
                      FROM dbo.Machine AS m
                      LEFT JOIN dbo.FaultEvent AS f ON f.MachineId = m.MachineId AND f.ClearedAtUtc IS NULL
                      LEFT JOIN dbo.FaultType AS t ON t.FaultCode = f.FaultCode
                      ORDER BY m.LinePosition",
                     Function(r) New MachineStatus With {
                         .Code = r.GetString(0),
                         .Name = r.GetString(1),
                         .State = CType(r.GetByte(2), MachineState).ToString(),
                         .ChangedAtUtc = AsUtc(r.GetDateTime(3)),
                         .Fault = If(r.IsDBNull(4), Nothing, r.GetString(4))
                     })
    End Function

    Public Function AddFault(faultEvent As FaultEvent) As Integer Implements ILineRepository.AddFault
        Using connection As New SqlConnection(_connectionString),
              command As New SqlCommand("INSERT INTO dbo.FaultEvent (MachineId, FaultCode, StartedAtUtc, ClearedAtUtc)
                                         OUTPUT INSERTED.FaultEventId
                                         VALUES (@machine, @code, @started, @cleared)", connection)
            command.Parameters.Add(Parameter("@machine", SqlDbType.Int, faultEvent.MachineId))
            command.Parameters.Add(Parameter("@code", SqlDbType.NVarChar, faultEvent.FaultCode))
            command.Parameters.Add(Parameter("@started", SqlDbType.DateTime2, faultEvent.StartedAtUtc))
            command.Parameters.Add(Parameter("@cleared", SqlDbType.DateTime2, faultEvent.ClearedAtUtc))
            connection.Open()
            Return CInt(command.ExecuteScalar())
        End Using
    End Function

    Public Sub CloseFault(faultEvent As FaultEvent) Implements ILineRepository.CloseFault
        Execute("UPDATE dbo.FaultEvent SET ClearedAtUtc = @cleared WHERE FaultEventId = @id",
                Parameter("@cleared", SqlDbType.DateTime2, faultEvent.ClearedAtUtc),
                Parameter("@id", SqlDbType.Int, faultEvent.Id))
    End Sub

    Public Sub SaveState(machineId As Integer, state As MachineState, changedAtUtc As Date) Implements ILineRepository.SaveState
        Execute("UPDATE dbo.Machine SET State = @state, StateChangedUtc = @changed WHERE MachineId = @id",
                Parameter("@state", SqlDbType.TinyInt, CByte(state)),
                Parameter("@changed", SqlDbType.DateTime2, changedAtUtc),
                Parameter("@id", SqlDbType.Int, machineId))
    End Sub

    Private Shared Function ReadFaultEvent(reader As SqlDataReader) As FaultEvent
        Dim fault As New FaultEvent With {
            .Id = reader.GetInt32(0),
            .MachineId = reader.GetInt32(1),
            .MachineCode = reader.GetString(2),
            .FaultCode = reader.GetString(3),
            .StartedAtUtc = AsUtc(reader.GetDateTime(4))
        }
        If Not reader.IsDBNull(5) Then fault.ClearedAtUtc = AsUtc(reader.GetDateTime(5))
        Return fault
    End Function

    ''' <summary>SQL Server does not store the time zone, so mark the value as UTC when reading it.</summary>
    Private Shared Function AsUtc(value As Date) As Date
        Return Date.SpecifyKind(value, DateTimeKind.Utc)
    End Function

    Private Shared Function Parameter(name As String, type As SqlDbType, value As Object) As SqlParameter
        Return New SqlParameter(name, type) With {.Value = If(value, DBNull.Value)}
    End Function

    Private Function Query(Of T)(sql As String, read As Func(Of SqlDataReader, T), ParamArray parameters As SqlParameter()) As IReadOnlyList(Of T)
        Using connection As New SqlConnection(_connectionString), command As New SqlCommand(sql, connection)
            command.Parameters.AddRange(parameters)
            connection.Open()
            Using reader = command.ExecuteReader()
                Dim results As New List(Of T)
                While reader.Read()
                    results.Add(read(reader))
                End While
                Return results
            End Using
        End Using
    End Function

    Private Sub Execute(sql As String, ParamArray parameters As SqlParameter())
        Using connection As New SqlConnection(_connectionString), command As New SqlCommand(sql, connection)
            command.Parameters.AddRange(parameters)
            connection.Open()
            command.ExecuteNonQuery()
        End Using
    End Sub
End Class

Public Class MachineStatus
    Public Property Code As String
    Public Property Name As String
    Public Property State As String
    Public Property ChangedAtUtc As Date
    Public Property Fault As String
End Class
