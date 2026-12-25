Imports System.Globalization
Imports System.Reflection
Imports LineWatch.Core
Imports Microsoft.Reporting.NETCore

''' <summary>Fills the RDLC report layout with data and turns it into a PDF.</summary>
Public Module DowntimeReport
    Public Function CreatePdf(rows As IEnumerable(Of DowntimeSummary), periodName As String) As Byte()
        Using layout = Assembly.GetExecutingAssembly().GetManifestResourceStream("DowntimeReport.rdlc"),
              report As New LocalReport()
            report.LoadReportDefinition(layout)
            report.DataSources.Add(New ReportDataSource("Downtime", rows))
            report.SetParameters({
                New ReportParameter("Culture", CultureInfo.CurrentCulture.Name),
                New ReportParameter("Title", LanguageService.Text("Report_Title")),
                New ReportParameter("Period", periodName),
                New ReportParameter("HeadMachine", LanguageService.Text("Column_Machine")),
                New ReportParameter("HeadName", LanguageService.Text("Column_Name")),
                New ReportParameter("HeadFaults", LanguageService.Text("Column_Faults")),
                New ReportParameter("HeadDowntime", LanguageService.Text("Column_Downtime")),
                New ReportParameter("HeadRepair", LanguageService.Text("Column_Repair")),
                New ReportParameter("HeadAvailability", LanguageService.Text("Column_Availability"))
            })
            Return report.Render("PDF")
        End Using
    End Function
End Module
