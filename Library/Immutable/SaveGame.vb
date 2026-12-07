Imports System.IO

Namespace Immutable
    ''' <summary>
    ''' A RE3 (Sourcenext) save that never changes after it is created.
    ''' Every <c>With...</c> method returns a new <see cref="SaveGame"/> and leaves this one untouched,
    ''' so old versions stay valid (handy for undo/redo) and chains read naturally:
    ''' <c>save.WithHealth(200).WithPoisoned(False).WithJillsInventory(inv)</c>.
    ''' </summary>
    ''' <remarks>
    ''' This is the immutable counterpart of <see cref="Global.Library.SaveGame"/>. Both use the same
    ''' layout code, offsets and validation, so the same edits give byte-identical results.
    ''' Invalid values (negative health, item IDs above 0x85, ...) throw from the <c>With...</c> call,
    ''' exactly as they do from the mutable setters.
    ''' </remarks>
    Public NotInheritable Class SaveGame
        Implements IEquatable(Of SaveGame)

        Private ReadOnly _file As FileInfo
        Private ReadOnly buffer As SaveBuffer ' never exposed and never modified after construction

        ''' <summary>
        ''' The smallest data length that contains every field this class reads or writes.
        ''' </summary>
        Public Const MinimumDataLength As Integer = SaveBuffer.MinimumDataLength

        Private Sub New(buffer As SaveBuffer, file As FileInfo)
            Me.buffer = buffer
            _file = file
        End Sub

        ''' <summary>
        ''' Loads a save from a file.
        ''' </summary>
        ''' <exception cref="InvalidDataException">Thrown when the file is too small to be a save.</exception>
        Public Sub New(file As FileInfo)
            Me.New(New SaveBuffer(System.IO.File.ReadAllBytes(file.FullName)), file)
        End Sub

        ''' <summary>
        ''' Loads a save from a file path.
        ''' </summary>
        Public Sub New(filePath As String)
            Me.New(New FileInfo(filePath))
        End Sub

        ''' <summary>
        ''' Creates a save from data and a file path. The array is copied.
        ''' </summary>
        Public Sub New(data As Byte(), filePath As String)
            Me.New(New SaveBuffer(data), New FileInfo(filePath))
        End Sub

        ''' <summary>
        ''' Creates a save from data and file info. The array is copied.
        ''' </summary>
        Public Sub New(data As Byte(), fileInfo As FileInfo)
            Me.New(New SaveBuffer(data), fileInfo)
        End Sub

        ''' <summary>
        ''' Gets the file this save was loaded from and is written to by <see cref="Save"/>.
        ''' </summary>
        Public ReadOnly Property File As FileInfo
            Get
                Return _file
            End Get
        End Property

        ''' <summary>
        ''' Writes this save to <see cref="File"/>. This does not change the object.
        ''' </summary>
        Public Sub Save()
            System.IO.File.WriteAllBytes(_file.FullName, buffer.ToBytes())
        End Sub

        ''' <summary>
        ''' Gets a copy of the save data, exactly as <see cref="Save"/> would write it.
        ''' </summary>
        Public Function ToBytes() As Byte()
            Return buffer.ToBytes()
        End Function

        ''' <summary>
        ''' Creates a mutable <see cref="Global.Library.SaveGame"/> with the same data and file.
        ''' </summary>
        Public Function ToMutable() As Global.Library.SaveGame
            Return New Global.Library.SaveGame(buffer.ToBytes(), _file)
        End Function

        ''' <summary>
        ''' Creates an immutable save from a mutable one, copying its current data.
        ''' </summary>
        Public Shared Function FromMutable(source As Global.Library.SaveGame) As SaveGame
            If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))
            Return New SaveGame(source.CloneBuffer(), source.File)
        End Function

        ''' <summary>
        ''' Clones the buffer, applies <paramref name="change"/> to the clone and wraps it. This object is untouched.
        ''' </summary>
        Private Function Edit(change As Action(Of SaveBuffer)) As SaveGame
            Dim copy = buffer.Clone()
            change(copy)
            Return New SaveGame(copy, _file)
        End Function

        ''' <summary>
        ''' Returns a new save that points at a different file. The data is unchanged.
        ''' </summary>
        Public Function WithFile(newFile As FileInfo) As SaveGame
            If newFile Is Nothing Then Throw New ArgumentNullException(NameOf(newFile))
            Return New SaveGame(buffer, newFile) ' safe to share: the buffer is never modified
        End Function

        ''' <summary>
        ''' Gets the X and Y coordinates of the player.
        ''' </summary>
        Public ReadOnly Property XYCoordinates As KeyValuePair(Of Short, Short)
            Get
                Return buffer.XYCoordinates
            End Get
        End Property

        ''' <summary>
        ''' Gets the X coordinate of the player.
        ''' </summary>
        Public ReadOnly Property XCoordinate As Short
            Get
                Return buffer.XYCoordinates.Key
            End Get
        End Property

        ''' <summary>
        ''' Gets the Y coordinate of the player.
        ''' </summary>
        Public ReadOnly Property YCoordinate As Short
            Get
                Return buffer.XYCoordinates.Value
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the player's coordinates changed.
        ''' </summary>
        Public Function WithXYCoordinates(x As Short, y As Short) As SaveGame
            Return Edit(Sub(b) b.XYCoordinates = New KeyValuePair(Of Short, Short)(x, y))
        End Function

        ''' <summary>
        ''' Returns a new save with all maps unlocked (only the two documented map bytes are written).
        ''' </summary>
        Public Function WithAllMapsUnlocked() As SaveGame
            Return Edit(Sub(b) b.UnlockAllMaps())
        End Function

        ''' <summary>
        ''' Returns a new save with all files unlocked, optionally including Jill's Diary.
        ''' </summary>
        Public Function WithAllFilesUnlocked(Optional jillsDiary As Boolean = False) As SaveGame
            Return Edit(Sub(b) b.UnlockAllFiles(jillsDiary))
        End Function

        ''' <summary>
        ''' Gets the raw elapsed-time counter (0 resets the clock).
        ''' </summary>
        Public ReadOnly Property Time As UInteger
            Get
                Return buffer.Time
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the raw elapsed-time counter (0 resets the clock) changed.
        ''' </summary>
        Public Function WithTime(value As UInteger) As SaveGame
            Return Edit(Sub(b) b.Time = value)
        End Function

        ''' <summary>
        ''' Gets the player's health (negative values are rejected).
        ''' </summary>
        Public ReadOnly Property Health As Short
            Get
                Return buffer.Health
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the player's health (negative values are rejected) changed.
        ''' </summary>
        Public Function WithHealth(value As Short) As SaveGame
            Return Edit(Sub(b) b.Health = value)
        End Function

        ''' <summary>
        ''' Gets the difficulty (True = easy, False = hard).
        ''' </summary>
        Public ReadOnly Property Difficulty As Boolean
            Get
                Return buffer.Difficulty
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the difficulty (True = easy, False = hard) changed.
        ''' </summary>
        Public Function WithDifficulty(value As Boolean) As SaveGame
            Return Edit(Sub(b) b.Difficulty = value)
        End Function

        ''' <summary>
        ''' Gets the number of epilogues unlocked (0-8).
        ''' </summary>
        Public ReadOnly Property EpiloguesUnlocked As Byte
            Get
                Return buffer.EpiloguesUnlocked
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the number of epilogues unlocked (0-8) changed.
        ''' </summary>
        Public Function WithEpiloguesUnlocked(value As Byte) As SaveGame
            Return Edit(Sub(b) b.EpiloguesUnlocked = value)
        End Function

        ''' <summary>
        ''' Gets the number of saves made.
        ''' </summary>
        Public ReadOnly Property NumOfSaves As Byte
            Get
                Return buffer.NumOfSaves
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the number of saves made changed.
        ''' </summary>
        Public Function WithNumOfSaves(value As Byte) As SaveGame
            Return Edit(Sub(b) b.NumOfSaves = value)
        End Function

        ''' <summary>
        ''' Gets the raw save name id.
        ''' </summary>
        Public ReadOnly Property SaveGameName As Byte
            Get
                Return buffer.SaveGameName
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the raw save name id changed.
        ''' </summary>
        Public Function WithSaveGameName(value As Byte) As SaveGame
            Return Edit(Sub(b) b.SaveGameName = value)
        End Function

        ''' <summary>
        ''' Gets the current play area.
        ''' </summary>
        Public ReadOnly Property Area As PlayArea
            Get
                Return buffer.Area
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the current play area changed.
        ''' </summary>
        Public Function WithArea(value As PlayArea) As SaveGame
            Return Edit(Sub(b) b.Area = value)
        End Function

        ''' <summary>
        ''' Gets the current room/event.
        ''' </summary>
        Public ReadOnly Property Room As Byte
            Get
                Return buffer.Room
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the current room/event changed.
        ''' </summary>
        Public Function WithRoom(value As Byte) As SaveGame
            Return Edit(Sub(b) b.Room = value)
        End Function

        ''' <summary>
        ''' Gets the player character.
        ''' </summary>
        Public ReadOnly Property Character As PlayerCharacter
            Get
                Return buffer.Character
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with the player character changed.
        ''' </summary>
        Public Function WithCharacter(value As PlayerCharacter) As SaveGame
            Return Edit(Sub(b) b.Character = value)
        End Function

        ''' <summary>
        ''' Gets Jill's equipped weapon.
        ''' </summary>
        Public ReadOnly Property JillsWeapon As ItemID
            Get
                Return buffer.JillsWeapon
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with Jill's equipped weapon changed.
        ''' </summary>
        Public Function WithJillsWeapon(value As ItemID) As SaveGame
            Return Edit(Sub(b) b.JillsWeapon = value)
        End Function

        ''' <summary>
        ''' Gets whether Jill's sidepack is enabled.
        ''' </summary>
        Public ReadOnly Property JillSidepackEnabled As Boolean
            Get
                Return buffer.JillSidepackEnabled
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with whether Jill's sidepack is enabled changed.
        ''' </summary>
        Public Function WithJillSidepackEnabled(value As Boolean) As SaveGame
            Return Edit(Sub(b) b.JillSidepackEnabled = value)
        End Function

        ''' <summary>
        ''' Gets Carlos's equipped weapon.
        ''' </summary>
        Public ReadOnly Property CarlosWeapon As ItemID
            Get
                Return buffer.CarlosWeapon
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with Carlos's equipped weapon changed.
        ''' </summary>
        Public Function WithCarlosWeapon(value As ItemID) As SaveGame
            Return Edit(Sub(b) b.CarlosWeapon = value)
        End Function

        ''' <summary>
        ''' Gets whether Carlos's sidepack is enabled.
        ''' </summary>
        Public ReadOnly Property CarlosSidepackEnabled As Boolean
            Get
                Return buffer.CarlosSidepackEnabled
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with whether Carlos's sidepack is enabled changed.
        ''' </summary>
        Public Function WithCarlosSidepackEnabled(value As Boolean) As SaveGame
            Return Edit(Sub(b) b.CarlosSidepackEnabled = value)
        End Function

        ''' <summary>
        ''' Gets Jill's outfit.
        ''' </summary>
        Public ReadOnly Property Outfit As JillOutfit
            Get
                Return buffer.Outfit
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with Jill's outfit changed.
        ''' </summary>
        Public Function WithOutfit(value As JillOutfit) As SaveGame
            Return Edit(Sub(b) b.Outfit = value)
        End Function

        ''' <summary>
        ''' Gets whether the player is poisoned.
        ''' </summary>
        Public ReadOnly Property Poisoned As Boolean
            Get
                Return buffer.Poisoned
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with whether the player is poisoned changed.
        ''' </summary>
        Public Function WithPoisoned(value As Boolean) As SaveGame
            Return Edit(Sub(b) b.Poisoned = value)
        End Function

        ''' <summary>
        ''' Gets Jill's inventory.
        ''' </summary>
        Public ReadOnly Property JillsInventory As Inventory
            Get
                Return Inventory.FromMutable(buffer.JillsInventory)
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with Jill's inventory replaced.
        ''' </summary>
        ''' <exception cref="ArgumentException">Thrown for the wrong slot count or an item ID above 0x85.</exception>
        Public Function WithJillsInventory(value As Inventory) As SaveGame
            If value Is Nothing Then Throw New ArgumentNullException(NameOf(value))
            Return Edit(Sub(b) b.JillsInventory = value.ToMutable())
        End Function

        ''' <summary>
        ''' Returns a new save with Jill's inventory changed by <paramref name="update"/>,
        ''' e.g. <c>save.WithJillsInventory(Function(inv) inv.WithItem(0, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen))</c>.
        ''' </summary>
        Public Function WithJillsInventory(update As Func(Of Inventory, Inventory)) As SaveGame
            If update Is Nothing Then Throw New ArgumentNullException(NameOf(update))
            Return WithJillsInventory(update(JillsInventory))
        End Function

        ''' <summary>
        ''' Gets Jill's item box.
        ''' </summary>
        Public ReadOnly Property JillsItemBox As Inventory
            Get
                Return Inventory.FromMutable(buffer.JillsItemBox)
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with Jill's item box replaced.
        ''' </summary>
        ''' <exception cref="ArgumentException">Thrown for the wrong slot count or an item ID above 0x85.</exception>
        Public Function WithJillsItemBox(value As Inventory) As SaveGame
            If value Is Nothing Then Throw New ArgumentNullException(NameOf(value))
            Return Edit(Sub(b) b.JillsItemBox = value.ToMutable())
        End Function

        ''' <summary>
        ''' Returns a new save with Jill's item box changed by <paramref name="update"/>,
        ''' e.g. <c>save.WithJillsItemBox(Function(inv) inv.WithItem(0, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen))</c>.
        ''' </summary>
        Public Function WithJillsItemBox(update As Func(Of Inventory, Inventory)) As SaveGame
            If update Is Nothing Then Throw New ArgumentNullException(NameOf(update))
            Return WithJillsItemBox(update(JillsItemBox))
        End Function

        ''' <summary>
        ''' Gets Carlos's inventory.
        ''' </summary>
        Public ReadOnly Property CarlosInventory As Inventory
            Get
                Return Inventory.FromMutable(buffer.CarlosInventory)
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with Carlos's inventory replaced.
        ''' </summary>
        ''' <exception cref="ArgumentException">Thrown for the wrong slot count or an item ID above 0x85.</exception>
        Public Function WithCarlosInventory(value As Inventory) As SaveGame
            If value Is Nothing Then Throw New ArgumentNullException(NameOf(value))
            Return Edit(Sub(b) b.CarlosInventory = value.ToMutable())
        End Function

        ''' <summary>
        ''' Returns a new save with Carlos's inventory changed by <paramref name="update"/>,
        ''' e.g. <c>save.WithCarlosInventory(Function(inv) inv.WithItem(0, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen))</c>.
        ''' </summary>
        Public Function WithCarlosInventory(update As Func(Of Inventory, Inventory)) As SaveGame
            If update Is Nothing Then Throw New ArgumentNullException(NameOf(update))
            Return WithCarlosInventory(update(CarlosInventory))
        End Function

        ''' <summary>
        ''' Gets Carlos's item box.
        ''' </summary>
        Public ReadOnly Property CarlosItemBox As Inventory
            Get
                Return Inventory.FromMutable(buffer.CarlosItemBox)
            End Get
        End Property

        ''' <summary>
        ''' Returns a new save with Carlos's item box replaced.
        ''' </summary>
        ''' <exception cref="ArgumentException">Thrown for the wrong slot count or an item ID above 0x85.</exception>
        Public Function WithCarlosItemBox(value As Inventory) As SaveGame
            If value Is Nothing Then Throw New ArgumentNullException(NameOf(value))
            Return Edit(Sub(b) b.CarlosItemBox = value.ToMutable())
        End Function

        ''' <summary>
        ''' Returns a new save with Carlos's item box changed by <paramref name="update"/>,
        ''' e.g. <c>save.WithCarlosItemBox(Function(inv) inv.WithItem(0, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen))</c>.
        ''' </summary>
        Public Function WithCarlosItemBox(update As Func(Of Inventory, Inventory)) As SaveGame
            If update Is Nothing Then Throw New ArgumentNullException(NameOf(update))
            Return WithCarlosItemBox(update(CarlosItemBox))
        End Function

        ''' <summary>
        ''' Value equality: the same save data (the file is not compared).
        ''' </summary>
        Public Overloads Function Equals(other As SaveGame) As Boolean Implements IEquatable(Of SaveGame).Equals
            Return other IsNot Nothing AndAlso buffer.ToBytes().SequenceEqual(other.buffer.ToBytes())
        End Function

        Public Overrides Function Equals(obj As Object) As Boolean
            Return Equals(TryCast(obj, SaveGame))
        End Function

        Public Overrides Function GetHashCode() As Integer
            Dim h As New HashCode()
            h.AddBytes(buffer.ToBytes())
            Return h.ToHashCode()
        End Function
    End Class
End Namespace
