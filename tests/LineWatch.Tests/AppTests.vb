Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Text
Imports System.Threading
Imports System.Windows
Imports System.Windows.Threading
Imports LineWatch.App
Imports LineWatch.Core
Imports Xunit

Public Class AppTests
    <Theory>
    <InlineData("de")>
    <InlineData("fr")>
    Public Sub EveryLanguageHasTheSameTextsAsEnglish(code As String)
        Assert.Equal(ReadKeys("en"), ReadKeys(code))
    End Sub

    <Fact>
    Public Sub WindowAndReportWorkInEveryLanguage()
        RunOnWpfThread(
            Sub()
                Dim app As New System.Windows.Application()
                Dim repository As New FakeRepository()
                Dim viewModel As New MainViewModel(New LineMonitor(repository, New FakeHardware(), New FakeClock()), repository)
                Dim window As New MainWindow With {.DataContext = viewModel, .ShowActivated = False}
                window.Show()

                Dim tabs = CType(window.FindName("Tabs"), System.Windows.Controls.TabControl)
                Dim grid = CType(window.FindName("DowntimeGrid"), System.Windows.Controls.DataGrid)
                tabs.SelectedIndex = 2

                Dim rows = {New DowntimeSummary("CNV-01", "Infeed", 2, TimeSpan.FromMinutes(6), TimeSpan.FromHours(1))}
                For Each language In viewModel.Languages
                    viewModel.SelectedLanguage = language
                    window.Dispatcher.Invoke(Sub() Return, DispatcherPriority.ApplicationIdle)

                    Assert.Equal(language.Culture, window.Language.IetfLanguageTag, ignoreCase:=True)
                    Dim header = grid.Columns(0).Header
                    Dim headerText = If(TryCast(header, System.Windows.Controls.TextBlock)?.Text, TryCast(header, String))
                    Assert.Equal(LanguageService.Text("Column_Machine"), headerText)
                    Assert.Equal(1, CType(window.FindName("PeriodBox"), System.Windows.Controls.ComboBox).SelectedValue)
                    Assert.NotEqual("State_Stopped", viewModel.Machines(0).StateText)
                    Assert.Equal("%PDF", Encoding.ASCII.GetString(DowntimeReport.CreatePdf(rows, "Test period"), 0, 4))
                Next
                window.Close()
            End Sub)
    End Sub

    ''' <summary>WPF windows only work on a single-threaded apartment (STA) thread.</summary>
    Private Shared Sub RunOnWpfThread(action As Action)
        Dim failure As Exception = Nothing
        Dim thread As New Thread(
            Sub()
                Try
                    action()
                Catch ex As Exception
                    failure = ex
                End Try
            End Sub)
        thread.SetApartmentState(ApartmentState.STA)
        thread.Start()
        thread.Join()
        If failure IsNot Nothing Then ExceptionDispatchInfo.Capture(failure).Throw()
    End Sub

    Private Shared Function ReadKeys(code As String) As IEnumerable(Of String)
        Dim keyName = XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")
        Dim path = IO.Path.Combine(AppContext.BaseDirectory, "Languages", $"Strings.{code}.xaml")
        Return XDocument.Parse(File.ReadAllText(path)).Root.Elements().Select(Function(e) e.Attribute(keyName).Value).OrderBy(Function(k) k).ToList()
    End Function
End Class
