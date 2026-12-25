Imports LineWatch.Core
Imports LineWatch.Data

''' <summary>Starts the program and connects the parts together.</summary>
Class Application
    ''' <summary>Chance of a simulated fault, per machine, per second.</summary>
    Private Const SimulatedFaultChance As Double = 0.03

    Private _viewModel As MainViewModel

    Protected Overrides Sub OnStartup(e As StartupEventArgs)
        MyBase.OnStartup(e)
        Try
            Dim connectionString = ConnectionSettings.GetConnectionString()
            DatabaseInstaller.Install(connectionString)

            Dim repository As New SqlLineRepository(connectionString)
            Dim monitor As New LineMonitor(repository, New SimulatedHardware(SimulatedFaultChance), New SystemClock())
            _viewModel = New MainViewModel(monitor, repository)

            Dim window As New MainWindow With {.DataContext = _viewModel}
            window.Show()
            _viewModel.StartMonitoring()
        Catch ex As Exception
            MessageBox.Show(LanguageService.Text("Error_Startup") & Environment.NewLine & ex.Message, "LineWatch",
                            MessageBoxButton.OK, MessageBoxImage.Error)
            Shutdown(1)
        End Try
    End Sub

    Protected Overrides Sub OnExit(e As ExitEventArgs)
        _viewModel?.Shutdown()
        MyBase.OnExit(e)
    End Sub
End Class
