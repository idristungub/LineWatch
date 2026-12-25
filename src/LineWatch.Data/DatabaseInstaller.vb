Imports System.Data
Imports System.IO
Imports System.Reflection
Imports System.Text.RegularExpressions
Imports Microsoft.Data.SqlClient

''' <summary>Creates the database if needed and runs the scripts from the database folder.</summary>
Public Module DatabaseInstaller
    Public Sub Install(connectionString As String)
        CreateDatabaseIfMissing(connectionString)

        Dim source = Assembly.GetExecutingAssembly()
        Dim scripts = source.GetManifestResourceNames().
            Where(Function(n) n.EndsWith(".sql")).
            OrderBy(Function(n) n, StringComparer.Ordinal)

        Using connection As New SqlConnection(connectionString)
            connection.Open()
            For Each script In scripts
                Using reader As New StreamReader(source.GetManifestResourceStream(script))
                    RunScript(connection, reader.ReadToEnd())
                End Using
            Next
        End Using
    End Sub

    Private Sub CreateDatabaseIfMissing(connectionString As String)
        Dim builder As New SqlConnectionStringBuilder(connectionString)
        Dim databaseName = builder.InitialCatalog
        builder.InitialCatalog = "master"

        Using connection As New SqlConnection(builder.ConnectionString),
              command As New SqlCommand(
                  "IF DB_ID(@name) IS NULL
                   BEGIN
                       DECLARE @sql NVARCHAR(300) = N'CREATE DATABASE ' + QUOTENAME(@name);
                       EXEC (@sql);
                   END", connection)
            command.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = databaseName
            connection.Open()
            command.ExecuteNonQuery()
        End Using
    End Sub

    ''' <summary>GO is understood by SQL tools, not by SQL Server, so each batch is sent separately.</summary>
    Private Sub RunScript(connection As SqlConnection, script As String)
        For Each batch In Regex.Split(script, "^\s*GO\s*$", RegexOptions.Multiline)
            If String.IsNullOrWhiteSpace(batch) Then Continue For
            Using command As New SqlCommand(batch, connection)
                command.ExecuteNonQuery()
            End Using
        Next
    End Sub
End Module
