Imports LineWatch.Core

''' <summary>What one machine card shows.</summary>
Public Class MachineViewModel
    Inherits ViewModelBase

    Private ReadOnly _machine As Machine

    Public Sub New(machine As Machine, reset As Action(Of Machine))
        _machine = machine
        ResetCommand = New RelayCommand(Sub() reset(machine), Function() machine.State = MachineState.Faulted)
    End Sub

    Public ReadOnly Property ResetCommand As ICommand

    Public ReadOnly Property Code As String
        Get
            Return _machine.Code
        End Get
    End Property

    Public ReadOnly Property Name As String
        Get
            Return _machine.Name
        End Get
    End Property

    Public ReadOnly Property State As MachineState
        Get
            Return _machine.State
        End Get
    End Property

    Public ReadOnly Property StateText As String
        Get
            Return LanguageService.Text("State_" & _machine.State.ToString())
        End Get
    End Property

    Public ReadOnly Property FaultText As String
        Get
            If _machine.ActiveFaultCode Is Nothing Then Return String.Empty
            Return $"{_machine.ActiveFaultCode}: {LanguageService.Text("Fault_" & _machine.ActiveFaultCode)}"
        End Get
    End Property

    Public ReadOnly Property PartsHandled As Integer
        Get
            Return _machine.PartsHandled
        End Get
    End Property

    Public Sub Refresh()
        NotifyAll()
    End Sub
End Class
