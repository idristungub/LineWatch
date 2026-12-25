Imports System.IO
Imports System.Text.Json

''' <summary>
''' Finds the connection string: the LINEWATCH_DB environment variable first,
''' then linewatch.json beside the program.
''' </summary>
Public Module ConnectionSettings
    Public Function GetConnectionString() As String
        Dim fromEnvironment = Environment.GetEnvironmentVariable("LINEWATCH_DB")
        If Not String.IsNullOrWhiteSpace(fromEnvironment) Then Return fromEnvironment

        Dim path = IO.Path.Combine(AppContext.BaseDirectory, "linewatch.json")
        Using document = JsonDocument.Parse(File.ReadAllText(path))
            Return document.RootElement.GetProperty("ConnectionString").GetString()
        End Using
    End Function
End Module
