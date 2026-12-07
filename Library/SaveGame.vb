Imports System.IO

''' <summary>
''' Represents a RE3 (Sourcenext) save file: one <c>.bio3</c> file holds a single save slot.
''' </summary>
''' <remarks>
''' Offsets follow "A guide to Resident Evil 3: Nemesis hex editing" by "Shockproof" Jamo Koivisto
''' (GameFAQs). That guide documents the original PC version, where BU00.SAV holds 15 slots after
''' an 0x2000 byte table of contents and addresses refer to slot 1. A Sourcenext .bio3 file has no
''' table of contents, so every offset here is the guide's address minus 0x2000
''' (e.g. guide 0x2208 = difficulty = 0x0208 here).
''' </remarks>
Public Class SaveGame
    Private ReadOnly _file As IO.FileInfo
    Private bytes() As Byte

    Private Const InventorySlots As Integer = 10
    Private Const ItemBoxSlots As Integer = 63
    Private Const ItemSize As Integer = 4

    ' Offsets (guide address - 0x2000).
    Private Const OffsetTime As Integer = &H200
    Private Const OffsetDifficulty As Integer = &H208
    Private Const OffsetX As Integer = &H20E
    Private Const OffsetY As Integer = &H212
    Private Const OffsetHealth As Integer = &H214
    Private Const OffsetEpilogues As Integer = &H216
    Private Const OffsetNumOfSaves As Integer = &H218
    Private Const OffsetPoison As Integer = &H21A
    Private Const OffsetSaveName As Integer = &H21B
    Private Const OffsetArea As Integer = &H24E
    Private Const OffsetRoom As Integer = &H250
    Private Const OffsetCharacter As Integer = &H25E
    Private Const OffsetMaps1 As Integer = &H3FF
    Private Const OffsetMaps2 As Integer = &H403
    Private Const OffsetFilesStart As Integer = &H404
    Private Const OffsetFilesEnd As Integer = &H409
    Private Const OffsetJillInventory As Integer = &H40C
    Private Const OffsetJillItemBox As Integer = &H434
    Private Const OffsetJillWeapon As Integer = &H535
    Private Const OffsetJillSidepack As Integer = &H536
    Private Const OffsetCarlosInventory As Integer = &H54C
    Private Const OffsetCarlosItemBox As Integer = &H574
    Private Const OffsetCarlosWeapon As Integer = &H675
    Private Const OffsetCarlosSidepack As Integer = &H676
    Private Const OffsetJillOutfit As Integer = &H8D4

    ''' <summary>
    ''' The smallest data length that contains every field this class reads or writes.
    ''' </summary>
    Public Const MinimumDataLength As Integer = OffsetJillOutfit + 1

    ''' <summary>
    ''' Gets the file info of the save game.
    ''' </summary>
    ''' <returns>A <see cref="FileInfo"/> object representing the save file.</returns>
    Public ReadOnly Property File As FileInfo
        Get
            Return _file
        End Get
    End Property

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SaveGame"/> class from a file.
    ''' </summary>
    ''' <param name="file">The save file.</param>
    Public Sub New(file As IO.FileInfo)
        _file = file
        LoadSaveData()
    End Sub

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SaveGame"/> class from a file path.
    ''' </summary>
    ''' <param name="filePath">The path to the save file.</param>
    Public Sub New(filePath As String)
        _file = New IO.FileInfo(filePath)
        LoadSaveData()
    End Sub

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SaveGame"/> class from a byte array and file path.
    ''' </summary>
    ''' <param name="data">The byte array containing the save data.</param>
    ''' <param name="filePath">The path to the save file.</param>
    Public Sub New(data As Byte(), filePath As String)
        _file = New IO.FileInfo(filePath)
        LoadSaveData(data:=data)
    End Sub

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SaveGame"/> class from a byte array and file info.
    ''' </summary>
    ''' <param name="data">The byte array containing the save data.</param>
    ''' <param name="fileInfo">The file info for the save file.</param>
    Public Sub New(data As Byte(), fileInfo As FileInfo)
        _file = fileInfo
        LoadSaveData(data:=data)
    End Sub

    ''' <summary>
    ''' Loads the save data from the file.
    ''' </summary>
    ''' <exception cref="InvalidDataException">Thrown when the file is too small to be a save.</exception>
    Private Sub LoadSaveData()
        ' Load the save data from the file into the bytes array
        LoadSaveData(IO.File.ReadAllBytes(_file.FullName))
    End Sub

    ''' <summary>
    ''' Loads the save data from a byte array.
    ''' </summary>
    ''' <param name="data">The byte array containing the save data.</param>
    ''' <exception cref="InvalidDataException">Thrown when the data is too small to be a save.</exception>
    Private Sub LoadSaveData(data As Byte())
        If data Is Nothing Then Throw New ArgumentNullException(NameOf(data))
        If data.Length < MinimumDataLength Then
            Throw New InvalidDataException($"Not a valid RE3 save: expected at least {MinimumDataLength} bytes but got {data.Length}.")
        End If
        ' Work on a copy so the caller's array is never modified behind their back.
        bytes = CType(data.Clone(), Byte())
    End Sub

    ''' <summary>
    ''' Saves the modified save data back to the file.
    ''' </summary>
    Public Sub Save()
        ' Save the bytes array back to the file
        IO.File.WriteAllBytes(_file.FullName, bytes)
    End Sub

    ''' <summary>
    ''' Gets a copy of the current (possibly modified) save data, exactly as <see cref="Save"/> would write it.
    ''' </summary>
    Public Function ToBytes() As Byte()
        Return CType(bytes.Clone(), Byte())
    End Function

    ''' <summary>
    ''' Gets or sets the raw elapsed-time counter of the save game.
    ''' </summary>
    ''' <returns>The raw 32-bit counter; set to 0 to reset the clock.</returns>
    ''' <remarks>The unit of this counter is not documented, only that 0 resets the clock.</remarks>
    Public Property Time As UInteger
        Get
            ' offset 0x0200, 4 bytes, little endian
            Return BitConverter.ToUInt32(bytes, OffsetTime)
        End Get
        Set(value As UInteger)
            BitConverter.GetBytes(value).CopyTo(bytes, OffsetTime)
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the health of the player character (Jill or Carlos).
    ''' </summary>
    ''' <returns>The health as a signed 16-bit value. Normal maximum is 200 (0x00C8).</returns>
    ''' <exception cref="ArgumentOutOfRangeException">Thrown when set to a negative value.</exception>
    ''' <remarks>
    ''' The game treats negative values as dead, and the character then cannot interact with anything,
    ''' so only 0 to 32767 (0x7FFF) can be set.
    ''' </remarks>
    Public Property Health As Short
        Get
            ' offset 0x0214, 16 bit little endian, 0000-FF7F
            Return BitConverter.ToInt16(bytes, OffsetHealth)
        End Get
        Set(value As Short)
            If value < 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(value), value, "Health cannot be negative; the game treats that as dead.")
            End If
            BitConverter.GetBytes(value).CopyTo(bytes, OffsetHealth)
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the difficulty mode of the save game.
    ''' </summary>
    ''' <returns>True if the difficulty is set to easy mode; false if hard mode.</returns>
    Public Property Difficulty As Boolean
        Get
            ' offset 0x0208, 1 byte
            ' 1 = easy mode
            ' 0 = hard mode
            Return bytes(OffsetDifficulty) = 1
        End Get
        Set(value As Boolean)
            bytes(OffsetDifficulty) = If(value, CByte(1), CByte(0))
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the X and Y coordinates of the player in the save game.
    ''' </summary>
    ''' <returns>A <see cref="KeyValuePair(Of Short, Short)"/> representing the X and Y coordinates.</returns>
    Public Property XYCoordinates As KeyValuePair(Of Short, Short)
        Get
            ' offset 0x020E = X coordinates, 0000-FFFF
            ' offset 0x0212 = Y coordinates, 0000-FFFF
            ' both 16 bit values
            Dim x As Short = BitConverter.ToInt16(bytes, OffsetX)
            Dim y As Short = BitConverter.ToInt16(bytes, OffsetY)
            Return New KeyValuePair(Of Short, Short)(x, y)
        End Get
        Set(value As KeyValuePair(Of Short, Short))
            ' offset 0x020E = X coordinates, 0000-FFFF
            BitConverter.GetBytes(value.Key).CopyTo(bytes, OffsetX)
            ' offset 0x0212 = Y coordinates, 0000-FFFF
            BitConverter.GetBytes(value.Value).CopyTo(bytes, OffsetY)
        End Set
    End Property

    ''' <summary>
    ''' Gets the X coordinate of the player in the save game.
    ''' </summary>
    ''' <returns>The X coordinate as a <see cref="Short"/>.</returns>
    Public ReadOnly Property XCoordinate As Short
        Get
            Return XYCoordinates.Key
        End Get
    End Property

    ''' <summary>
    ''' Gets the Y coordinate of the player in the save game.
    ''' </summary>
    ''' <returns>The Y coordinate as a <see cref="Short"/>.</returns>
    Public ReadOnly Property YCoordinate As Short
        Get
            Return XYCoordinates.Value
        End Get
    End Property

    ''' <summary>
    ''' Gets or sets the number of epilogues unlocked in the save game.
    ''' </summary>
    ''' <returns>The number of epilogues unlocked as a <see cref="Byte"/>.</returns>
    ''' <remarks>Set to 08 to unlock all epilogues, but the game still needs to be finished at least once.</remarks>
    Public Property EpiloguesUnlocked As Byte
        Get
            ' 0x0216, 1 byte
            ' 08 = unlocked all epilogues
            ' basically, how many epilogues have been unlocked
            Return bytes(OffsetEpilogues)
        End Get
        Set(value As Byte)
            If value > &H8 Then
                Throw New ArgumentOutOfRangeException(NameOf(value), "EpiloguesUnlocked cannot be greater than 8.")
            End If
            bytes(OffsetEpilogues) = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the number of saves made in the save game.
    ''' </summary>
    ''' <returns>The number of saves made as a <see cref="Byte"/>.</returns>
    Public Property NumOfSaves As Byte
        Get
            ' 0x0218 1 byte
            ' number of saves made, 00-FF
            Return bytes(OffsetNumOfSaves)
        End Get
        Set(value As Byte)
            bytes(OffsetNumOfSaves) = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the name of the save game.
    ''' </summary>
    ''' <returns>The name of the save game as a <see cref="Byte"/>.</returns>
    ''' <remarks>Still a TODO: for research.</remarks>
    Public Property SaveGameName As Byte
        Get
            '0x021B = name of savegame (warehouse, alley, etc.)
            'todo: which value shows which name
            ' 8-bit 00-ff value
            Return bytes(OffsetSaveName)
        End Get
        Set(value As Byte)
            bytes(OffsetSaveName) = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the current play area in the save game.
    ''' </summary>
    ''' <returns>The current play area as a <see cref="PlayArea"/>.</returns>
    Public Property Area As PlayArea
        Get
            ' 0x024E = current play area
            ' 0x00 - 0x06 (see PlayArea enum)
            Return CType(bytes(OffsetArea), PlayArea)
        End Get
        Set(value As PlayArea)
            bytes(OffsetArea) = CByte(value)
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the current room/event in the save game.
    ''' </summary>
    ''' <returns>The current room/event as a <see cref="Byte"/>.</returns>
    ''' <remarks>Still a TODO: for research.</remarks>
    Public Property Room As Byte
        Get
            ' 0x0250 &H0-&H20 mostly work
            ' todo: still need more research
            Return bytes(OffsetRoom)
        End Get
        Set(value As Byte)
            bytes(OffsetRoom) = value
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the player character in the save game.
    ''' </summary>
    ''' <returns>The player character as a <see cref="PlayerCharacter"/>.</returns>
    ''' <remarks>
    ''' <see cref="Outfit"/> is more reliable in setting Jill's outfit since it seems
    ''' to override the values <see cref="PlayerCharacter.Jill_NormalClothes"/> until <see cref="PlayerCharacter.Jill_AnotherNormal"/> set here.
    ''' </remarks>
    Public Property Character As PlayerCharacter
        Get
            ' 0x025E 00-0F based on enum
            ' basically the character being played
            Return CType(bytes(OffsetCharacter), PlayerCharacter)
        End Get
        Set(value As PlayerCharacter)
            bytes(OffsetCharacter) = CByte(value)
        End Set
    End Property

    ''' <summary>
    ''' Unlocks all maps in the save game.
    ''' </summary>
    ''' <remarks>
    ''' The guide lists only 0x03FF and 0x0403 as map flags, so only those two bytes are written.
    ''' The bytes between them (0x0400-0x0402) are left untouched because they are not documented
    ''' as map data and are 0 in the sample save.
    ''' </remarks>
    Public Sub UnlockAllMaps()
        bytes(OffsetMaps1) = &HFF
        bytes(OffsetMaps2) = &HFF
    End Sub

    ''' <summary>
    ''' Unlocks all files in the game, optionally setting if Jill's Diary is
    ''' available as well.
    ''' </summary>
    ''' <param name="JillsDiary">Set to True if you wish to unlock Jill's diary.</param>
    Public Sub UnlockAllFiles(Optional ByVal JillsDiary As Boolean = False)
        ' 0x0404 until 0x409 -> if set to FF, all files are unlocked
        ' if JillsDiary = true, 0x0408 = 1E and 0x0409 = 00
        For i As Integer = OffsetFilesStart To OffsetFilesEnd
            If JillsDiary AndAlso i = OffsetFilesStart + 4 Then
                bytes(i) = &H1E
            ElseIf JillsDiary AndAlso i = OffsetFilesStart + 5 Then
                bytes(i) = &H0
            Else
                bytes(i) = &HFF
            End If
        Next
    End Sub

    ''' <summary>
    ''' Gets or sets the inventory of Jill in the save game.
    ''' </summary>
    ''' <returns>The inventory of Jill as an <see cref="Inventory"/>.</returns>
    Public Property JillsInventory As Inventory
        Get
            Return ReadInventory(OffsetJillInventory, InventorySlots)
        End Get
        Set(value As Inventory)
            WriteInventory(value, OffsetJillInventory, InventorySlots, "Jill inventory")
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the item box of Jill in the save game.
    ''' </summary>
    ''' <returns>The item box of Jill as an <see cref="Inventory"/>.</returns>
    Public Property JillsItemBox As Inventory
        Get
            Return ReadInventory(OffsetJillItemBox, ItemBoxSlots)
        End Get
        Set(value As Inventory)
            WriteInventory(value, OffsetJillItemBox, ItemBoxSlots, "Jill item box")
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the current weapon of Jill in the save game.
    ''' </summary>
    ''' <returns>The current weapon of Jill as an <see cref="ItemID"/>.</returns>
    Public Property JillsWeapon As ItemID
        Get
            ' 0x0535 = Jill's current weapon
            Return CType(bytes(OffsetJillWeapon), ItemID)
        End Get
        Set(value As ItemID)
            bytes(OffsetJillWeapon) = CByte(value)
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets whether Jill's sidepack is enabled in the save game.
    ''' </summary>
    ''' <returns>True if Jill's sidepack is enabled; otherwise, false.</returns>
    Public Property JillSidepackEnabled As Boolean
        Get
            ' 0x0536 = Sidepack status
            ' enabled: 0A
            ' disabled: 08
            Return bytes(OffsetJillSidepack) = &HA
        End Get
        Set(value As Boolean)
            bytes(OffsetJillSidepack) = If(value, CByte(&HA), CByte(&H8))
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the inventory of Carlos in the save game.
    ''' </summary>
    ''' <returns>The inventory of Carlos as an <see cref="Inventory"/>.</returns>
    Public Property CarlosInventory As Inventory
        Get
            Return ReadInventory(OffsetCarlosInventory, InventorySlots)
        End Get
        Set(value As Inventory)
            WriteInventory(value, OffsetCarlosInventory, InventorySlots, "Carlos inventory")
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the item box of Carlos in the save game.
    ''' </summary>
    ''' <returns>The item box of Carlos as an <see cref="Inventory"/>.</returns>
    Public Property CarlosItemBox As Inventory
        Get
            Return ReadInventory(OffsetCarlosItemBox, ItemBoxSlots)
        End Get
        Set(value As Inventory)
            WriteInventory(value, OffsetCarlosItemBox, ItemBoxSlots, "Carlos item box")
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets the current weapon of Carlos in the save game.
    ''' </summary>
    ''' <returns>The current weapon of Carlos as an <see cref="ItemID"/>.</returns>
    Public Property CarlosWeapon As ItemID
        Get
            ' 0x0675 = Carlos's current weapon
            Return CType(bytes(OffsetCarlosWeapon), ItemID)
        End Get
        Set(value As ItemID)
            bytes(OffsetCarlosWeapon) = CByte(value)
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets whether Carlos's sidepack is enabled in the save game.
    ''' </summary>
    ''' <returns>True if Carlos's sidepack is enabled; otherwise, false.</returns>
    Public Property CarlosSidepackEnabled As Boolean
        Get
            ' 0x0676 = Sidepack status
            ' enabled: 0A
            ' disabled: 08
            Return bytes(OffsetCarlosSidepack) = &HA
        End Get
        Set(value As Boolean)
            bytes(OffsetCarlosSidepack) = If(value, CByte(&HA), CByte(&H8))
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets Jill's outfit in the save game.
    ''' </summary>
    ''' <returns>The outfit of Jill as a <see cref="JillOutfit"/>.</returns>
    ''' <remarks>
    ''' You should select Jill's outfit here instead of <see cref="Character"/>.
    '''  The value here might override Jill's appearance set on <see cref="Character"/>.
    ''' </remarks>
    Public Property Outfit As JillOutfit
        Get
            ' 0x08D4, 1 byte, 00-07 based on enum
            Return CType(bytes(OffsetJillOutfit), JillOutfit)
        End Get
        Set(value As JillOutfit)
            bytes(OffsetJillOutfit) = CByte(value)
        End Set
    End Property

    ''' <summary>
    ''' Gets or sets whether the player is poisoned in the save game.
    ''' </summary>
    ''' <returns>True if the player is poisoned; otherwise, false.</returns>
    Public Property Poisoned As Boolean
        Get
            ' 0x021A, 1 byte
            ' 8F = poisoned
            ' 00 = normal health
            Return bytes(OffsetPoison) = &H8F
        End Get
        Set(value As Boolean)
            bytes(OffsetPoison) = If(value, CByte(&H8F), CByte(&H0))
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
    ''' Reads <paramref name="slots"/> item slots starting at <paramref name="offset"/> into a detached <see cref="Inventory"/>.
    ''' </summary>
    Private Function ReadInventory(offset As Integer, slots As Integer) As Inventory
        Dim data(slots * ItemSize - 1) As Byte
        Array.Copy(bytes, offset, data, 0, data.Length)
        Return New Inventory(data)
    End Function

    ''' <summary>
    ''' Writes an <see cref="Inventory"/> back into the save buffer after validating it.
    ''' </summary>
    ''' <exception cref="ArgumentException">Thrown when the inventory has the wrong size or contains an item ID the game cannot handle.</exception>
    Private Sub WriteInventory(value As Inventory, offset As Integer, slots As Integer, label As String)
        If value Is Nothing Then Throw New ArgumentNullException(NameOf(value))
        If value.Size <> slots Then
            Throw New ArgumentException($"{label} must have {slots} slots but has {value.Size}.", NameOf(value))
        End If
        If Not value.IsValid Then
            Throw New ArgumentException($"{label} contains an item ID above 0x85, which crashes the game.", NameOf(value))
        End If
        Array.Copy(value.ToBytes(), 0, bytes, offset, slots * ItemSize)
    End Sub
End Class
