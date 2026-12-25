''' <summary>
''' Base class for every machine on the line. It owns the state rules, so no
''' other code can put a machine into an invalid state.
''' </summary>
Public MustInherit Class Machine
    Private _runningTime As TimeSpan = TimeSpan.Zero

    Protected Sub New(id As Integer, code As String, name As String, position As Integer)
        If String.IsNullOrWhiteSpace(code) Then Throw New ArgumentException("A machine needs a code.", NameOf(code))
        Me.Id = id
        Me.Code = code
        Me.Name = name
        Me.Position = position
    End Sub

    Public ReadOnly Property Id As Integer
    Public ReadOnly Property Code As String
    Public ReadOnly Property Name As String

    ''' <summary>Place on the line. 1 is the first machine that parts reach.</summary>
    Public ReadOnly Property Position As Integer

    Public ReadOnly Property State As MachineState
        Get
            Return _state
        End Get
    End Property
    Private _state As MachineState = MachineState.Stopped

    Public ReadOnly Property ActiveFaultCode As String
        Get
            Return _activeFaultCode
        End Get
    End Property
    Private _activeFaultCode As String

    ''' <summary>Seconds needed to handle one part.</summary>
    Public MustOverride ReadOnly Property CycleSeconds As Double

    ''' <summary>The faults this type of machine can report.</summary>
    Public MustOverride ReadOnly Property PossibleFaults As IReadOnlyList(Of String)

    Public ReadOnly Property PartsHandled As Integer
        Get
            Return CInt(Math.Floor(_runningTime.TotalSeconds / CycleSeconds))
        End Get
    End Property

    Public Sub Start()
        If _state = MachineState.Faulted Then
            Throw New InvalidOperationException($"{Code} has a fault. Reset it before starting.")
        End If
        _state = MachineState.Running
    End Sub

    ''' <summary>Stops a running machine. A faulted machine stays faulted.</summary>
    Public Sub [Stop]()
        If _state = MachineState.Running Then _state = MachineState.Stopped
    End Sub

    Public Sub RaiseFault(faultCode As String)
        If Not PossibleFaults.Contains(faultCode) Then
            Throw New ArgumentException($"{Code} cannot report fault {faultCode}.", NameOf(faultCode))
        End If
        If _state = MachineState.Faulted Then
            Throw New InvalidOperationException($"{Code} already has a fault.")
        End If
        _activeFaultCode = faultCode
        _state = MachineState.Faulted
    End Sub

    ''' <summary>Clears the fault. The machine goes to Stopped, never straight to Running.</summary>
    Public Sub ResetFault()
        If _state <> MachineState.Faulted Then
            Throw New InvalidOperationException($"{Code} has no fault to reset.")
        End If
        _activeFaultCode = Nothing
        _state = MachineState.Stopped
    End Sub

    ''' <summary>Tells the machine that time has passed. Only running machines handle parts.</summary>
    Public Sub Advance(elapsed As TimeSpan)
        If _state = MachineState.Running Then _runningTime += elapsed
    End Sub
End Class
