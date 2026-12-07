Imports System.IO

''' <summary>
''' Represents a RE3 (Sourcenext) save file: one <c>.bio3</c> file holds a single save slot.
''' This is the mutable model: properties change the save in place until <see cref="Save"/> is called.
''' For an immutable alternative with the same behaviour see <see cref="Immutable.SaveGame"/>.
''' </summary>
''' <remarks>
''' Offsets follow "A guide to Resident Evil 3: Nemesis hex editing" by "Shockproof" Jamo Koivisto
''' (GameFAQs). That guide documents the original PC version, where BU00.SAV holds 15 slots after
''' an 0x2000 byte table of contents and addresses refer to slot 1. A Sourcenext .bio3 file has no
''' table of contents, so every offset is the guide's address minus 0x2000
''' (e.g. guide 0x2208 = difficulty = 0x0208 here). The layout itself lives in <c>SaveBuffer</c>.
''' </remarks>
Public Class SaveGame
    Private ReadOnly _file As FileInfo
    Private ReadOnly buffer As SaveBuffer

    ''' <summary>
    ''' The smallest data length that contains every field this class reads or writes.
    ''' </summary>
    Public Const MinimumDataLength As Integer = SaveBuffer.MinimumDataLength

    ''' <summary>
    ''' Gets the file info of the save game.
    ''' </summary>
    Public ReadOnly Property File As FileInfo
        Get
            Return _file
        End Get
    End Property

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SaveGame"/> class from a file.
    ''' </summary>
    ''' <exception cref="InvalidDataException">Thrown when the file is too small to be a save.</exception>
    Public Sub New(file As FileInfo)
        Me.New(IO.File.ReadAllBytes(file.FullName), file)
    End Sub

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SaveGame"/> class from a file path.
    ''' </summary>
    ''' <exception cref="InvalidDataException">Thrown when the file is too small to be a save.</exception>
    Public Sub New(filePath As String)
        Me.New(New FileInfo(filePath))
    End Sub

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SaveGame"/> class from save data and a file path.
    ''' The array is copied.
    ''' </summary>
    ''' <exception cref="InvalidDataException">Thrown when the data is too small to be a save.</exception>
    Public Sub New(data As Byte(), filePath As String)
        Me.New(data, New FileInfo(filePath))
    End Sub

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SaveGame"/> class from save data and file info.
    ''' The array is copied.
    ''' </summary>
    ''' <exception cref="InvalidDataException">Thrown when the data is too small to be a save.</exception>
    Public Sub New(data As Byte(), fileInfo As FileInfo)
        _file = fileInfo
        buffer = New SaveBuffer(data)
    End Sub

    ''' <summary>
    ''' Saves the modified save data back to the file.
    ''' </summary>
    Public Sub Save()
        IO.File.WriteAllBytes(_file.FullName, buffer.ToBytes())
    End Sub

    ''' <summary>
    ''' Gets a copy of the current (possibly modified) save data, exactly as <see cref="Save"/> would write it.
    ''' </summary>
    Public Function ToBytes() As Byte()
        Return buffer.ToBytes()
    End Function

    ''' <summary>
    ''' Gets or sets the raw elapsed-time counter of the save game.
    ''' </summary>
    ''' <remarks>The unit of this counter is not documented, only that 0 resets the clock.</remarks>
    Public Property Time As UInteger
        Get
            Return buffer.Time
        End Get
        Set(value As UInteger)
            buffer.Time = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the health of the player character (Jill or Carlos). Normal maximum is 200 (0x00C8).
    ''' </summary>
    ''' <exception cref="ArgumentOutOfRangeException">Thrown when set to a negative value (the game treats that as dead).</exception>
    Public Property Health As Short
        Get
            Return buffer.Health
        End Get
        Set(value As Short)
            buffer.Health = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the difficulty mode. True = easy, false = hard.
    ''' </summary>
    Public Property Difficulty As Boolean
        Get
            Return buffer.Difficulty
        End Get
        Set(value As Boolean)
            buffer.Difficulty = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the X and Y coordinates of the player.
    ''' </summary>
    Public Property XYCoordinates As KeyValuePair(Of Short, Short)
        Get
            Return buffer.XYCoordinates
        End Get
        Set(value As KeyValuePair(Of Short, Short))
            buffer.XYCoordinates = value
        End Set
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
    ''' Gets or sets the number of epilogues unlocked. Set to 8 to unlock all (the game must still be finished once).
    ''' </summary>
    ''' <exception cref="ArgumentOutOfRangeException">Thrown when set above 8.</exception>
    Public Property EpiloguesUnlocked As Byte
        Get
            Return buffer.EpiloguesUnlocked
        End Get
        Set(value As Byte)
            buffer.EpiloguesUnlocked = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the number of saves made.
    ''' </summary>
    Public Property NumOfSaves As Byte
        Get
            Return buffer.NumOfSaves
        End Get
        Set(value As Byte)
            buffer.NumOfSaves = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the raw name id of the save game (warehouse, alley, ...).
    ''' </summary>
    ''' <remarks>Still a TODO: for research.</remarks>
    Public Property SaveGameName As Byte
        Get
            Return buffer.SaveGameName
        End Get
        Set(value As Byte)
            buffer.SaveGameName = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the current play area.
    ''' </summary>
    Public Property Area As PlayArea
        Get
            Return buffer.Area
        End Get
        Set(value As PlayArea)
            buffer.Area = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the current room/event.
    ''' </summary>
    ''' <remarks>Still a TODO: for research.</remarks>
    Public Property Room As Byte
        Get
            Return buffer.Room
        End Get
        Set(value As Byte)
            buffer.Room = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the player character.
    ''' </summary>
    ''' <remarks>
    ''' <see cref="Outfit"/> is more reliable in setting Jill's outfit since it seems
    ''' to override the values <see cref="PlayerCharacter.Jill_NormalClothes"/> until <see cref="PlayerCharacter.Jill_AnotherNormal"/> set here.
    ''' </remarks>
    Public Property Character As PlayerCharacter
        Get
            Return buffer.Character
        End Get
        Set(value As PlayerCharacter)
            buffer.Character = value
        End Set
    End Property

    ''' <summary>
    ''' Unlocks all maps. Only the two documented map bytes (0x03FF and 0x0403) are written.
    ''' </summary>
    Public Sub UnlockAllMaps()
        buffer.UnlockAllMaps()
    End Sub

    ''' <summary>
    ''' Unlocks all files, optionally making Jill's Diary available as well.
    ''' </summary>
    ''' <param name="JillsDiary">Set to True if you wish to unlock Jill's diary.</param>
    Public Sub UnlockAllFiles(Optional ByVal JillsDiary As Boolean = False)
        buffer.UnlockAllFiles(JillsDiary)
    End Sub

    ''' <summary>
    ''' Gets or sets Jill's inventory. The getter returns a detached copy: assign it back to apply changes.
    ''' </summary>
    ''' <exception cref="ArgumentException">Thrown by the setter for the wrong slot count or an item ID above 0x85.</exception>
    Public Property JillsInventory As Inventory
        Get
            Return buffer.JillsInventory
        End Get
        Set(value As Inventory)
            buffer.JillsInventory = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets Jill's item box. The getter returns a detached copy: assign it back to apply changes.
    ''' </summary>
    ''' <exception cref="ArgumentException">Thrown by the setter for the wrong slot count or an item ID above 0x85.</exception>
    Public Property JillsItemBox As Inventory
        Get
            Return buffer.JillsItemBox
        End Get
        Set(value As Inventory)
            buffer.JillsItemBox = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the weapon Jill has equipped.
    ''' </summary>
    Public Property JillsWeapon As ItemID
        Get
            Return buffer.JillsWeapon
        End Get
        Set(value As ItemID)
            buffer.JillsWeapon = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets whether Jill's sidepack is enabled.
    ''' </summary>
    Public Property JillSidepackEnabled As Boolean
        Get
            Return buffer.JillSidepackEnabled
        End Get
        Set(value As Boolean)
            buffer.JillSidepackEnabled = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets Carlos's inventory. The getter returns a detached copy: assign it back to apply changes.
    ''' </summary>
    ''' <exception cref="ArgumentException">Thrown by the setter for the wrong slot count or an item ID above 0x85.</exception>
    Public Property CarlosInventory As Inventory
        Get
            Return buffer.CarlosInventory
        End Get
        Set(value As Inventory)
            buffer.CarlosInventory = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets Carlos's item box. The getter returns a detached copy: assign it back to apply changes.
    ''' </summary>
    ''' <exception cref="ArgumentException">Thrown by the setter for the wrong slot count or an item ID above 0x85.</exception>
    Public Property CarlosItemBox As Inventory
        Get
            Return buffer.CarlosItemBox
        End Get
        Set(value As Inventory)
            buffer.CarlosItemBox = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the weapon Carlos has equipped.
    ''' </summary>
    Public Property CarlosWeapon As ItemID
        Get
            Return buffer.CarlosWeapon
        End Get
        Set(value As ItemID)
            buffer.CarlosWeapon = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets whether Carlos's sidepack is enabled.
    ''' </summary>
    Public Property CarlosSidepackEnabled As Boolean
        Get
            Return buffer.CarlosSidepackEnabled
        End Get
        Set(value As Boolean)
            buffer.CarlosSidepackEnabled = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets whether Carlos's sidepack is enabled.
    ''' </summary>
    <Obsolete("Use CarlosSidepackEnabled, which matches JillSidepackEnabled.")>
    Public Property CarlosSidepack As Boolean
        Get
            Return CarlosSidepackEnabled
        End Get
        Set(value As Boolean)
            CarlosSidepackEnabled = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets Jill's outfit. Prefer this over <see cref="Character"/> for Jill's appearance.
    ''' </summary>
    Public Property Outfit As JillOutfit
        Get
            Return buffer.Outfit
        End Get
        Set(value As JillOutfit)
            buffer.Outfit = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets whether the player is poisoned.
    ''' </summary>
    Public Property Poisoned As Boolean
        Get
            Return buffer.Poisoned
        End Get
        Set(value As Boolean)
            buffer.Poisoned = value
        End Set
    End Property

    ''' <summary>
    ''' Gets the inner buffer; used by the immutable model to convert between the two.
    ''' </summary>
    Friend Function CloneBuffer() As SaveBuffer
        Return buffer.Clone()
    End Function
End Class
