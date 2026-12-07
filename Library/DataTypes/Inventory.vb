''' <summary>
''' Defines the inventory (or item box) of a player character, containing a fixed number of items.
''' </summary>
''' <remarks>
''' An <see cref="Inventory"/> is a detached copy of the bytes held by a <see cref="SaveGame"/>.
''' Changes only reach the save once the modified inventory is assigned back to the matching
''' <see cref="SaveGame"/> property.
''' </remarks>
Public Class Inventory
    ''' <summary>
    ''' The size of each item in bytes.
    ''' </summary>
    Private Const ItemSize As Integer = 4

    ''' <summary>
    ''' The array of <see cref="Item"/> objects in the inventory.
    ''' </summary>
    Private Items() As Item

    ''' <summary>
    ''' Gets the number of item slots in this inventory.
    ''' </summary>
    Public ReadOnly Property Size As Integer
        Get
            Return Items.Length
        End Get
    End Property

    ''' <summary>
    ''' Initializes a new instance of the Inventory class from a byte array.
    ''' </summary>
    ''' <param name="Items">The byte array containing the item data. Its length must be a multiple of 4.</param>
    ''' <exception cref="ArgumentException">Thrown when the length is not a multiple of 4.</exception>
    Public Sub New(Items() As Byte)
        If Items Is Nothing Then Throw New ArgumentNullException(NameOf(Items))
        If Items.Length Mod ItemSize <> 0 Then
            Throw New ArgumentException($"Inventory data length must be a multiple of {ItemSize} bytes (was {Items.Length}).", NameOf(Items))
        End If

        Dim slots = Items.Length \ ItemSize
        ReDim Me.Items(slots - 1)
        For i = 0 To slots - 1
            Dim itemBytes(ItemSize - 1) As Byte
            Array.Copy(Items, i * ItemSize, itemBytes, 0, ItemSize)
            Me.Items(i) = New Item(itemBytes)
        Next
    End Sub

    ''' <summary>
    ''' Initializes a new instance of the Inventory class from an array of Item objects.
    ''' </summary>
    ''' <param name="Items">The array of Item objects. The array is copied.</param>
    Public Sub New(Items As Item())
        If Items Is Nothing Then Throw New ArgumentNullException(NameOf(Items))
        Me.Items = CType(Items.Clone(), Item())
    End Sub

    ''' <summary>
    ''' Converts the Inventory to a byte array.
    ''' </summary>
    ''' <returns>The byte array representation of the inventory.</returns>
    Public Function ToBytes() As Byte()
        Dim result(Items.Length * ItemSize - 1) As Byte
        For i = 0 To Items.Length - 1
            Array.Copy(Items(i).ToBytes(), 0, result, i * ItemSize, ItemSize)
        Next
        Return result
    End Function

    ''' <summary>
    ''' Gets a copy of the items in the inventory.
    ''' </summary>
    ''' <returns>A copy of the array of Item objects. Modifying it does not change the inventory;
    ''' use <see cref="SetItem(Integer, Item)"/> instead.</returns>
    Public Function GetItems() As Item()
        Return CType(Items.Clone(), Item())
    End Function

    ''' <summary>
    ''' Sets the array of Item objects in the inventory.
    ''' </summary>
    ''' <param name="NewItems">The array of Item objects to set.</param>
    ''' <returns>True if the items were set successfully; otherwise, false.</returns>
    ''' <exception cref="ArgumentException">Thrown when the length of NewItems does not match <see cref="Size"/>.</exception>
    Public Function SetItems(NewItems As Item()) As Boolean
        If NewItems Is Nothing Then Throw New ArgumentNullException(NameOf(NewItems))
        If NewItems.Length <> Items.Length Then
            Throw New ArgumentException($"NewItems must have exactly {Items.Length} items.", NameOf(NewItems))
        End If
        Items = CType(NewItems.Clone(), Item())
        Return True
    End Function

    ''' <summary>
    ''' Sets an individual item in the inventory at the specified index.
    ''' </summary>
    ''' <param name="index">The index of the item to set.</param>
    ''' <param name="NewItem">The new item to set.</param>
    ''' <returns>True if the item was set successfully; otherwise, false.</returns>
    ''' <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of range.</exception>
    Public Function SetItem(index As Integer, NewItem As Item) As Boolean
        CheckIndex(index)
        Items(index) = NewItem
        Return True
    End Function

    ''' <summary>
    ''' Sets an individual item in the inventory at the specified index using a byte array.
    ''' </summary>
    ''' <param name="index">The index of the item to set.</param>
    ''' <param name="NewItem">The new item to set, exactly 4 bytes.</param>
    ''' <returns>True if the item was set successfully; otherwise, false.</returns>
    ''' <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of range.</exception>
    Public Function SetItem(index As Integer, NewItem As Byte()) As Boolean
        CheckIndex(index)
        Items(index) = New Item(NewItem)
        Return True
    End Function

    ''' <summary>
    ''' Sets an individual item in the inventory at the specified index using item properties.
    ''' </summary>
    ''' <param name="index">The index of the item to set.</param>
    ''' <param name="ItemID">The ID of the item.</param>
    ''' <param name="Ammo">The ammo count of the item.</param>
    ''' <param name="Attribute">The attributes of the item.</param>
    ''' <returns>True if the item was set successfully; otherwise, false.</returns>
    ''' <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of range.</exception>
    Public Function SetItem(index As Integer, ItemID As ItemID, Ammo As Byte, Attribute As ItemAttribute) As Boolean
        CheckIndex(index)
        Items(index) = New Item(ItemID, Ammo, Attribute)
        Return True
    End Function

    ''' <summary>
    ''' Gets whether every item in this inventory has an ID the game accepts.
    ''' </summary>
    ''' <remarks>
    ''' Item IDs above 0x85 make the game crash when the inventory is opened, so
    ''' <see cref="SaveGame"/> refuses to write such an inventory.
    ''' </remarks>
    Public ReadOnly Property IsValid As Boolean
        Get
            For Each i In Items
                If Not i.IsValid Then Return False
            Next
            Return True
        End Get
    End Property

    Private Sub CheckIndex(index As Integer)
        If index < 0 OrElse index >= Items.Length Then
            Throw New ArgumentOutOfRangeException(NameOf(index), index, $"Index must be between 0 and {Items.Length - 1}.")
        End If
    End Sub
End Class
