Imports System.Windows.Threading
Imports LineWatch.Core
Imports Microsoft.Data.SqlClient
Imports Microsoft.Win32

''' <summary>One row in the fault history, with times converted for the reader.</summary>
Public Class FaultRow
    Public Property Machine As String
    Public Property Fault As String
    Public Property Started As String
    Public Property Cleared As String
End Class

''' <summary>A reporting period. The object stays the same when the language changes; only its text does.</summary>
Public Class PeriodOption
    Inherits ViewModelBase

    Public Sub New(days As Integer)
        Me.Days = days
    End Sub

    Public ReadOnly Property Days As Integer

    Public ReadOnly Property Name As String
        Get
            Return LanguageService.Text($"Period_{Days}")
        End Get
    End Property

    Public Sub Refresh()
        NotifyAll()
    End Sub
End Class

''' <summary>Everything the main window shows and every action the user can take.</summary>
Public Class MainViewModel
    Inherits ViewModelBase

    Private ReadOnly _monitor As LineMonitor
    Private ReadOnly _repository As ILineRepository
    Private ReadOnly _timer As New DispatcherTimer With {.Interval = TimeSpan.FromSeconds(1)}
    Private _language As Language = LanguageService.Available(0)
    Private _selectedDays As Integer = 1
    Private _message As String = String.Empty
    Private _databaseFailed As Boolean

    Public Sub New(monitor As LineMonitor, repository As ILineRepository)
        _monitor = monitor
        _repository = repository
        LanguageService.Apply(_language)
        Machines = monitor.Line.Machines.Select(Function(m) New MachineViewModel(m, AddressOf ResetMachine)).ToList()

        StartCommand = New RelayCommand(Sub() Run(AddressOf _monitor.StartLine), Function() _monitor.Line.CanStart)
        StopCommand = New RelayCommand(Sub() Run(AddressOf _monitor.StopLine))
        RefreshCommand = New RelayCommand(Sub() Run(AddressOf LoadReports))
        ExportCommand = New RelayCommand(AddressOf Export)

        AddHandler _timer.Tick, Sub() Run(Sub() _monitor.Tick(_timer.Interval))
        Run(AddressOf LoadReports)
    End Sub

    Public ReadOnly Property Machines As IReadOnlyList(Of MachineViewModel)
    Public ReadOnly Property StartCommand As ICommand
    Public ReadOnly Property StopCommand As ICommand
    Public ReadOnly Property RefreshCommand As ICommand
    Public ReadOnly Property ExportCommand As ICommand
    Public Property History As IReadOnlyList(Of FaultRow) = Array.Empty(Of FaultRow)()
    Public Property Downtime As IReadOnlyList(Of DowntimeSummary) = Array.Empty(Of DowntimeSummary)()

    Public ReadOnly Property Languages As IReadOnlyList(Of Language) = LanguageService.Available

    Public Property SelectedLanguage As Language
        Get
            Return _language
        End Get
        Set(value As Language)
            _language = value
            LanguageService.Apply(value)
            Notify(NameOf(CultureName))
            Message = String.Empty
            For Each period In Periods
                period.Refresh()
            Next
            Run(AddressOf LoadReports)
            NotifyAll()
        End Set
    End Property

    ''' <summary>The window uses this to format numbers in the tables.</summary>
    Public ReadOnly Property CultureName As String
        Get
            Return _language.Culture
        End Get
    End Property

    Public ReadOnly Property Periods As IReadOnlyList(Of PeriodOption) = {New PeriodOption(1), New PeriodOption(7), New PeriodOption(30)}

    Public Property SelectedDays As Integer
        Get
            Return _selectedDays
        End Get
        Set(value As Integer)
            If value = _selectedDays Then Return
            _selectedDays = value
            Run(AddressOf LoadReports)
            Notify()
        End Set
    End Property

    Public Property Message As String
        Get
            Return _message
        End Get
        Private Set(value As String)
            _message = value
            Notify()
        End Set
    End Property

    Public Sub StartMonitoring()
        _timer.Start()
    End Sub

    Public Sub Shutdown()
        _timer.Stop()
        Run(AddressOf _monitor.StopLine)
    End Sub

    Private Sub ResetMachine(machine As Machine)
        Run(Sub() _monitor.ResetMachine(machine))
    End Sub

    ''' <summary>Runs an action, reports a database failure, and updates the machine cards.</summary>
    Private Sub Run(action As Action)
        Try
            action()
            If _databaseFailed Then Message = String.Empty
            _databaseFailed = False
        Catch ex As SqlException
            _databaseFailed = True
            Message = LanguageService.Text("Error_Database")
        End Try
        For Each machine In Machines
            machine.Refresh()
        Next
        CommandManager.InvalidateRequerySuggested()
    End Sub

    Private Sub LoadReports()
        History = _repository.GetRecentFaults(100).Select(
            Function(f) New FaultRow With {
                .Machine = f.MachineCode,
                .Fault = $"{f.FaultCode}: {LanguageService.Text("Fault_" & f.FaultCode)}",
                .Started = f.StartedAtUtc.ToLocalTime().ToString("g"),
                .Cleared = If(f.ClearedAtUtc.HasValue, f.ClearedAtUtc.Value.ToLocalTime().ToString("g"), "-")
            }).ToList()

        Dim toUtc = Date.UtcNow
        Downtime = _repository.GetDowntime(toUtc.AddDays(-_selectedDays), toUtc)
        Notify(NameOf(History))
        Notify(NameOf(Downtime))
    End Sub

    Private Sub Export()
        Dim dialog As New SaveFileDialog With {
            .Filter = "PDF (*.pdf)|*.pdf",
            .FileName = $"downtime-{Date.Now:yyyy-MM-dd}.pdf"
        }
        If dialog.ShowDialog() <> True Then Return

        Run(AddressOf LoadReports)
        If _databaseFailed Then Return
        Try
            IO.File.WriteAllBytes(dialog.FileName, DowntimeReport.CreatePdf(Downtime, LanguageService.Text($"Period_{_selectedDays}")))
            Message = $"{LanguageService.Text("Message_Exported")} {dialog.FileName}"
        Catch ex As IO.IOException
            Message = ex.Message
        Catch ex As UnauthorizedAccessException
            Message = ex.Message
        End Try
    End Sub
End Class
