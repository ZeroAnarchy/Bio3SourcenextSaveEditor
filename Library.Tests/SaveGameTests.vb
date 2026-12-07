Imports System.IO
Imports Library

''' <summary>
''' Tests against a real Sourcenext save (TestData/sample.bio3).
''' Offsets come from the Shockproof JAMO guide minus 0x2000.
''' </summary>
Public Class SaveGameTests
    Private Shared ReadOnly SamplePath As String = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.bio3")

    Private Shared Function LoadSample() As SaveGame
        Return New SaveGame(SamplePath)
    End Function

    Private Shared Function SampleBytes() As Byte()
        Return File.ReadAllBytes(SamplePath)
    End Function

    ''' <summary>Returns the offsets at which two buffers differ.</summary>
    Private Shared Function DiffOffsets(a As Byte(), b As Byte()) As List(Of Integer)
        Assert.Equal(a.Length, b.Length)
        Dim result As New List(Of Integer)
        For i = 0 To a.Length - 1
            If a(i) <> b(i) Then result.Add(i)
        Next
        Return result
    End Function

    ''' <summary>Saves <paramref name="sg"/> to a temp file and returns the written bytes.</summary>
    Private Shared Function SavedBytes(sg As SaveGame) As Byte()
        Dim tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") & ".bio3")
        Try
            Dim copy = New SaveGame(sg.ToBytes(), tmp)
            copy.Save()
            Return File.ReadAllBytes(tmp)
        Finally
            If File.Exists(tmp) Then File.Delete(tmp)
        End Try
    End Function

    <Fact>
    Public Sub Sample_ReadsExpectedValues()
        Dim sg = LoadSample()
        Assert.False(sg.Difficulty) ' hard
        Assert.Equal(CShort(999), sg.Health)
        Assert.Equal(CByte(14), sg.NumOfSaves)
        Assert.Equal(CByte(0), sg.EpiloguesUnlocked)
        Assert.False(sg.Poisoned)
        Assert.Equal(PlayArea.DeadFactory, sg.Area)
        Assert.Equal(PlayerCharacter.Jill_SidepackClothes, sg.Character)
        Assert.Equal(JillOutfit.Normal, sg.Outfit)
        Assert.Equal(ItemID.Magnum, sg.JillsWeapon)
        Assert.True(sg.JillSidepackEnabled)
        Assert.False(sg.CarlosSidepackEnabled)
        Assert.Equal(CUInt(&H7763D), sg.Time)
    End Sub

    <Fact>
    Public Sub Sample_InventoriesHaveExpectedShape()
        Dim sg = LoadSample()
        Assert.Equal(10, sg.JillsInventory.Size)
        Assert.Equal(63, sg.JillsItemBox.Size)
        Assert.Equal(10, sg.CarlosInventory.Size)
        Assert.Equal(63, sg.CarlosItemBox.Size)

        ' Jill slot 3 is "0A 01 03 00": M66 rocket launcher, infinite ammo (green).
        Dim item = sg.JillsInventory.GetItems()(2)
        Assert.Equal(CType(&HA, ItemID), item.ID)
        Assert.Equal(ItemAttribute.AmmoDisplayInfiniteGreen, item.Attribute)
        Assert.All(sg.JillsInventory.GetItems(), Sub(i) Assert.True(i.IsValid))
        Assert.True(sg.CarlosItemBox.IsValid)
    End Sub

    <Fact>
    Public Sub Sample_ContainsAttributeValuesNotInEnum()
        ' The real save has the M4A1 (auto) with attribute 0x17, which the guide does not list.
        ' It must survive a round trip untouched.
        Dim sg = LoadSample()
        Dim first = sg.JillsInventory.GetItems()(0)
        Assert.Equal(CType(&HF, ItemID), first.ID)
        Assert.Equal(CByte(&H17), CByte(first.Attribute))
        Assert.False([Enum].IsDefined(GetType(ItemAttribute), first.Attribute))
    End Sub

    <Fact>
    Public Sub LoadThenSave_IsByteIdentical()
        Assert.Equal(SampleBytes(), SavedBytes(LoadSample()))
    End Sub

    <Fact>
    Public Sub InventoryRoundTrip_DoesNotChangeBytes()
        Dim sg = LoadSample()
        sg.JillsInventory = sg.JillsInventory
        sg.JillsItemBox = sg.JillsItemBox
        sg.CarlosInventory = sg.CarlosInventory
        sg.CarlosItemBox = sg.CarlosItemBox
        Assert.Equal(SampleBytes(), SavedBytes(sg))
    End Sub

    <Fact>
    Public Sub SetHealth_OnlyTouchesItsTwoBytes()
        Dim sg = LoadSample()
        sg.Health = 200
        Assert.Equal(New Integer() {&H214, &H215}, DiffOffsets(SampleBytes(), SavedBytes(sg)).ToArray())
        Assert.Equal(CShort(200), sg.Health)
    End Sub

    <Fact>
    Public Sub SetHealth_Negative_Throws()
        Assert.Throws(Of ArgumentOutOfRangeException)(Sub() LoadSample().Health = -1)
    End Sub

    <Fact>
    Public Sub SetTime_Zero_ResetsClockOnly()
        Dim sg = LoadSample()
        sg.Time = 0
        Assert.Equal(New Integer() {&H200, &H201, &H202}, DiffOffsets(SampleBytes(), SavedBytes(sg)).ToArray())
    End Sub

    <Fact>
    Public Sub UnlockAllMaps_OnlyWritesDocumentedBytes()
        Dim sg = LoadSample()
        sg.UnlockAllMaps()
        Dim saved = SavedBytes(sg)
        Assert.Equal(&HFF, saved(&H3FF))
        Assert.Equal(&HFF, saved(&H403))
        Assert.All(DiffOffsets(SampleBytes(), saved), Sub(o) Assert.True(o = &H3FF OrElse o = &H403))
    End Sub

    <Fact>
    Public Sub UnlockAllFiles_WithJillsDiary()
        Dim sg = LoadSample()
        sg.UnlockAllFiles(JillsDiary:=True)
        Dim saved = SavedBytes(sg)
        Assert.Equal(New Byte() {&HFF, &HFF, &HFF, &HFF, &H1E, 0}, saved.Skip(&H404).Take(6).ToArray())
    End Sub

    <Fact>
    Public Sub Poisoned_RoundTrips()
        Dim sg = LoadSample()
        sg.Poisoned = True
        Assert.Equal(&H8F, SavedBytes(sg)(&H21A))
        sg.Poisoned = False
        Assert.Equal(0, SavedBytes(sg)(&H21A))
    End Sub

    <Fact>
    Public Sub Sidepack_UsesDocumentedValues()
        Dim sg = LoadSample()
        sg.CarlosSidepackEnabled = True
        sg.JillSidepackEnabled = False
        Dim saved = SavedBytes(sg)
        Assert.Equal(&HA, saved(&H676))
        Assert.Equal(&H8, saved(&H536))
    End Sub

    <Fact>
    Public Sub Epilogues_AboveEight_Throws()
        Assert.Throws(Of ArgumentOutOfRangeException)(Sub() LoadSample().EpiloguesUnlocked = 9)
    End Sub

    <Fact>
    Public Sub WritingInventory_WithUnknownItemId_Throws()
        Dim sg = LoadSample()
        Dim inv = sg.JillsInventory
        inv.SetItem(0, New Byte() {&H86, 0, 0, 0})
        Assert.False(inv.IsValid)
        Assert.Throws(Of ArgumentException)(Sub() sg.JillsInventory = inv)
    End Sub

    <Fact>
    Public Sub WritingInventory_WithWrongSize_Throws()
        Dim sg = LoadSample()
        Assert.Throws(Of ArgumentException)(Sub() sg.JillsInventory = sg.JillsItemBox)
        Assert.Throws(Of ArgumentException)(Sub() sg.JillsItemBox = sg.JillsInventory)
    End Sub

    <Fact>
    Public Sub TooSmallData_Throws()
        Assert.Throws(Of InvalidDataException)(Function() New SaveGame(New Byte(99) {}, "x.bio3"))
    End Sub

    <Fact>
    Public Sub Constructor_DoesNotAliasCallerArray()
        Dim data = SampleBytes()
        Dim sg = New SaveGame(data, "x.bio3")
        data(&H214) = 0
        data(&H215) = 0
        Assert.Equal(CShort(999), sg.Health)
    End Sub
End Class
