''' <summary>One stoppage: which machine, which fault, when it began and when it was reset.</summary>
Public Class FaultEvent
    ''' <summary>0 until the event has been saved.</summary>
    Public Property Id As Integer
    Public Property MachineId As Integer
    Public Property MachineCode As String
    Public Property FaultCode As String
    Public Property StartedAtUtc As Date
    Public Property ClearedAtUtc As Date?
End Class
