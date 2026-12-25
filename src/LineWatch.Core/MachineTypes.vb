Public Class Conveyor
    Inherits Machine

    Public Sub New(id As Integer, code As String, name As String, position As Integer)
        MyBase.New(id, code, name, position)
    End Sub

    Public Overrides ReadOnly Property CycleSeconds As Double = 2
    Public Overrides ReadOnly Property PossibleFaults As IReadOnlyList(Of String) = {FaultCodes.BeltJam, FaultCodes.MotorOverload}
End Class

Public Class BarcodeScanner
    Inherits Machine

    Public Sub New(id As Integer, code As String, name As String, position As Integer)
        MyBase.New(id, code, name, position)
    End Sub

    Public Overrides ReadOnly Property CycleSeconds As Double = 1
    Public Overrides ReadOnly Property PossibleFaults As IReadOnlyList(Of String) = {FaultCodes.BarcodeUnreadable}
End Class

Public Class RobotArm
    Inherits Machine

    Public Sub New(id As Integer, code As String, name As String, position As Integer)
        MyBase.New(id, code, name, position)
    End Sub

    Public Overrides ReadOnly Property CycleSeconds As Double = 4
    Public Overrides ReadOnly Property PossibleFaults As IReadOnlyList(Of String) = {FaultCodes.GripperFailure, FaultCodes.MotorOverload}
End Class

Public Module FaultCodes
    Public Const BeltJam As String = "E101"
    Public Const MotorOverload As String = "E102"
    Public Const GripperFailure As String = "E201"
    Public Const BarcodeUnreadable As String = "E301"
End Module

''' <summary>Turns the machine type stored in the database into the matching class.</summary>
Public Module MachineFactory
    Public Function Create(machineType As String, id As Integer, code As String, name As String, position As Integer) As Machine
        Select Case machineType
            Case "Conveyor" : Return New Conveyor(id, code, name, position)
            Case "BarcodeScanner" : Return New BarcodeScanner(id, code, name, position)
            Case "RobotArm" : Return New RobotArm(id, code, name, position)
            Case Else : Throw New ArgumentException($"Unknown machine type '{machineType}'.", NameOf(machineType))
        End Select
    End Function
End Module
