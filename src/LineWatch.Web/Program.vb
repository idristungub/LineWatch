Imports LineWatch.Data
Imports Microsoft.AspNetCore.Builder
Imports Microsoft.AspNetCore.Http

''' <summary>
''' Read-only status page for phones. It has no way to start or reset a machine,
''' because that must be done by someone who can see the line.
''' </summary>
Module Program
    Sub Main(args As String())
        Dim repository As New SqlLineRepository(ConnectionSettings.GetConnectionString())

        Dim options As New WebApplicationOptions With {.Args = args, .ContentRootPath = AppContext.BaseDirectory}
        Dim app = WebApplication.CreateBuilder(options).Build()
        app.UseDefaultFiles()
        app.UseStaticFiles()

        Dim getStatus As Func(Of IResult) = Function() Results.Ok(repository.GetStatus())
        app.MapGet("/api/status", CType(getStatus, [Delegate]))
        app.Run()
    End Sub
End Module
