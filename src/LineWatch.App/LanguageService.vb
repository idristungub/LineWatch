Imports System.Globalization

Public Class Language
    Public Sub New(code As String, name As String, culture As String)
        Me.Code = code
        Me.Name = name
        Me.Culture = culture
    End Sub

    Public ReadOnly Property Code As String
    Public ReadOnly Property Name As String

    ''' <summary>Controls how dates and numbers are written.</summary>
    Public ReadOnly Property Culture As String
End Class

''' <summary>
''' Changes the language while the program is running by swapping the text dictionary.
''' To add a language, add Strings.xx.xaml and one line here.
''' </summary>
Public Module LanguageService
    Public ReadOnly Property Available As IReadOnlyList(Of Language) = {
        New Language("en", "English", "en-GB"),
        New Language("de", "Deutsch", "de-DE"),
        New Language("fr", "Français", "fr-FR")
    }

    Public Sub Apply(language As Language)
        Dim strings As New ResourceDictionary With {
            .Source = New Uri($"/LineWatch.App;component/Languages/Strings.{language.Code}.xaml", UriKind.Relative)
        }
        Dim dictionaries = System.Windows.Application.Current.Resources.MergedDictionaries
        dictionaries.Clear()
        dictionaries.Add(strings)
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(language.Culture)
    End Sub

    Public Function Text(key As String) As String
        Return If(TryCast(System.Windows.Application.Current?.TryFindResource(key), String), key)
    End Function
End Module
