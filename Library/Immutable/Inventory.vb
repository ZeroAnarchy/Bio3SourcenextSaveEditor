Namespace Immutable
    ''' <summary>
    ''' An inventory or item box that never changes after it is created.
    ''' Every <c>With...</c> method returns a new <see cref="Inventory"/> and leaves this one untouched.
    ''' </summary>
    ''' <remarks>
    ''' This is the immutable counterpart of <see cref="Global.Library.Inventory"/>.
    ''' <see cref="Item"/> is a value type, so items handed out by this class are copies.
    ''' </remarks>
    Public NotInheritable Class Inventory
        Implements IEquatable(Of Inventory)

        Private ReadOnly _items() As Item

        ''' <summary>
        ''' Creates an inventory from items. The array is copied.
        ''' </summary>
        Public Sub New(items As IEnumerable(Of Item))
            If items Is Nothing Then Throw New ArgumentNullException(NameOf(items))
            _items = items.ToArray()
        End Sub

        ''' <summary>
        ''' Creates an inventory from raw bytes (4 per item).
        ''' </summary>
        Public Sub New(data As Byte())
            Me.New(New Global.Library.Inventory(data).GetItems())
        End Sub

        ''' <summary>
        ''' Gets the number of item slots.
        ''' </summary>
        Public ReadOnly Property Size As Integer
            Get
                Return _items.Length
            End Get
        End Property

        ''' <summary>
        ''' Gets the item at <paramref name="index"/>.
        ''' </summary>
        ''' <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of range.</exception>
        Default Public ReadOnly Property Item(index As Integer) As Item
            Get
                CheckIndex(index)
                Return _items(index)
            End Get
        End Property

        ''' <summary>
        ''' Gets a read-only copy of all items.
        ''' </summary>
        Public ReadOnly Property Items As IReadOnlyList(Of Item)
            Get
                Return Array.AsReadOnly(CType(_items.Clone(), Item()))
            End Get
        End Property

        ''' <summary>
        ''' Gets whether every item has an ID the game accepts (0x00 to 0x85).
        ''' </summary>
        Public ReadOnly Property IsValid As Boolean
            Get
                Return _items.All(Function(i) i.IsValid)
            End Get
        End Property

        ''' <summary>
        ''' Returns a new inventory with the item at <paramref name="index"/> replaced.
        ''' </summary>
        ''' <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of range.</exception>
        Public Function WithItem(index As Integer, newItem As Item) As Inventory
            CheckIndex(index)
            Dim copy = CType(_items.Clone(), Item())
            copy(index) = newItem
            Return New Inventory(copy)
        End Function

        ''' <summary>
        ''' Returns a new inventory with the item at <paramref name="index"/> replaced by the given properties.
        ''' </summary>
        Public Function WithItem(index As Integer, id As ItemID, ammo As Byte, attribute As ItemAttribute) As Inventory
            Return WithItem(index, New Item(id, ammo, attribute))
        End Function

        ''' <summary>
        ''' Returns a new inventory with the item at <paramref name="index"/> changed by <paramref name="update"/>,
        ''' e.g. <c>inv.WithItem(0, Function(i) i.WithAmmo(15))</c>.
        ''' </summary>
        Public Function WithItem(index As Integer, update As Func(Of Item, Item)) As Inventory
            If update Is Nothing Then Throw New ArgumentNullException(NameOf(update))
            Return WithItem(index, update(Me(index)))
        End Function

        ''' <summary>
        ''' Returns a new inventory with the item at <paramref name="index"/> emptied.
        ''' </summary>
        Public Function WithoutItem(index As Integer) As Inventory
            Return WithItem(index, New Item(ItemID.Empty, 0, ItemAttribute.NoAmmoDisplay))
        End Function

        ''' <summary>
        ''' Returns a new inventory with all items replaced. The count must match <see cref="Size"/>.
        ''' </summary>
        ''' <exception cref="ArgumentException">Thrown when the count differs.</exception>
        Public Function WithItems(newItems As IEnumerable(Of Item)) As Inventory
            If newItems Is Nothing Then Throw New ArgumentNullException(NameOf(newItems))
            Dim list = newItems.ToArray()
            If list.Length <> _items.Length Then
                Throw New ArgumentException($"newItems must have exactly {_items.Length} items.", NameOf(newItems))
            End If
            Return New Inventory(list)
        End Function

        ''' <summary>
        ''' Converts the inventory to its raw byte representation.
        ''' </summary>
        Public Function ToBytes() As Byte()
            Return ToMutable().ToBytes()
        End Function

        ''' <summary>
        ''' Creates a mutable <see cref="Global.Library.Inventory"/> with the same items.
        ''' </summary>
        Public Function ToMutable() As Global.Library.Inventory
            Return New Global.Library.Inventory(_items)
        End Function

        ''' <summary>
        ''' Creates an immutable inventory from a mutable one.
        ''' </summary>
        Public Shared Function FromMutable(source As Global.Library.Inventory) As Inventory
            If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))
            Return New Inventory(source.GetItems())
        End Function

        ''' <summary>
        ''' Value equality: same size and same item bytes.
        ''' </summary>
        Public Overloads Function Equals(other As Inventory) As Boolean Implements IEquatable(Of Inventory).Equals
            Return other IsNot Nothing AndAlso ToBytes().SequenceEqual(other.ToBytes())
        End Function

        Public Overrides Function Equals(obj As Object) As Boolean
            Return Equals(TryCast(obj, Inventory))
        End Function

        Public Overrides Function GetHashCode() As Integer
            Dim h As New HashCode()
            For Each b In ToBytes()
                h.Add(b)
            Next
            Return h.ToHashCode()
        End Function

        Private Sub CheckIndex(index As Integer)
            If index < 0 OrElse index >= _items.Length Then
                Throw New ArgumentOutOfRangeException(NameOf(index), index, $"Index must be between 0 and {_items.Length - 1}.")
            End If
        End Sub
    End Class
End Namespace
