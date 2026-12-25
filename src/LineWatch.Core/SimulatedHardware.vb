''' <summary>Stands in for real machines by producing occasional random faults.</summary>
Public Class SimulatedHardware
    Implements ILineHardware

    Private ReadOnly _faultChance As Double
    Private ReadOnly _random As Random

    ''' <param name="faultChance">Chance of a fault each time a machine is read, from 0 to 1.</param>
    Public Sub New(faultChance As Double, Optional random As Random = Nothing)
        If faultChance < 0 OrElse faultChance > 1 Then Throw New ArgumentOutOfRangeException(NameOf(faultChance))
        _faultChance = faultChance
        _random = If(random, New Random())
    End Sub

    Public Function ReadFault(machine As Machine) As String Implements ILineHardware.ReadFault
        If _random.NextDouble() >= _faultChance Then Return Nothing
        Return machine.PossibleFaults(_random.Next(machine.PossibleFaults.Count))
    End Function
End Class
