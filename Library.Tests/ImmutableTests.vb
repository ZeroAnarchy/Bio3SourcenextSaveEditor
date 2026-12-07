Imports System.IO
Imports Library
Imports MutableSave = Library.SaveGame
Imports ImmutableSave = Library.Immutable.SaveGame
Imports ImmutableInv = Library.Immutable.Inventory

''' <summary>
''' The immutable model must never change after creation and must produce the same bytes as the mutable one.
''' </summary>
Public Class ImmutableTests
    Private Shared ReadOnly SamplePath As String = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.bio3")

    Private Shared Function Sample() As ImmutableSave
        Return New ImmutableSave(SamplePath)
    End Function

    Private Shared ReadOnly NewItem As New Item(ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen)

    ''' <summary>One edit expressed in both models.</summary>
    Private Shared Function Edits() As List(Of (Name As String, Mutable As Action(Of MutableSave), Immutable As Func(Of ImmutableSave, ImmutableSave)))
        Dim list As New List(Of (String, Action(Of MutableSave), Func(Of ImmutableSave, ImmutableSave)))
        list.Add(("Time", Sub(m) m.Time = 0, Function(i) i.WithTime(0)))
        list.Add(("Health", Sub(m) m.Health = 200, Function(i) i.WithHealth(200)))
        list.Add(("Difficulty", Sub(m) m.Difficulty = True, Function(i) i.WithDifficulty(True)))
        list.Add(("XY", Sub(m) m.XYCoordinates = New KeyValuePair(Of Short, Short)(-1234, 4321), Function(i) i.WithXYCoordinates(-1234, 4321)))
        list.Add(("Epilogues", Sub(m) m.EpiloguesUnlocked = 8, Function(i) i.WithEpiloguesUnlocked(8)))
        list.Add(("NumOfSaves", Sub(m) m.NumOfSaves = 99, Function(i) i.WithNumOfSaves(99)))
        list.Add(("SaveGameName", Sub(m) m.SaveGameName = 3, Function(i) i.WithSaveGameName(3)))
        list.Add(("Area", Sub(m) m.Area = PlayArea.Uptown, Function(i) i.WithArea(PlayArea.Uptown)))
        list.Add(("Room", Sub(m) m.Room = 15, Function(i) i.WithRoom(15)))
        list.Add(("Character", Sub(m) m.Character = PlayerCharacter.Carlos, Function(i) i.WithCharacter(PlayerCharacter.Carlos)))
        list.Add(("Maps", Sub(m) m.UnlockAllMaps(), Function(i) i.WithAllMapsUnlocked()))
        list.Add(("Files", Sub(m) m.UnlockAllFiles(), Function(i) i.WithAllFilesUnlocked()))
        list.Add(("FilesDiary", Sub(m) m.UnlockAllFiles(True), Function(i) i.WithAllFilesUnlocked(True)))
        list.Add(("JillsWeapon", Sub(m) m.JillsWeapon = ItemID.Handgun, Function(i) i.WithJillsWeapon(ItemID.Handgun)))
        list.Add(("JillSidepack", Sub(m) m.JillSidepackEnabled = False, Function(i) i.WithJillSidepackEnabled(False)))
        list.Add(("CarlosWeapon", Sub(m) m.CarlosWeapon = ItemID.Shotgun, Function(i) i.WithCarlosWeapon(ItemID.Shotgun)))
        list.Add(("CarlosSidepack", Sub(m) m.CarlosSidepackEnabled = True, Function(i) i.WithCarlosSidepackEnabled(True)))
        list.Add(("Outfit", Sub(m) m.Outfit = JillOutfit.Disco, Function(i) i.WithOutfit(JillOutfit.Disco)))
        list.Add(("Poisoned", Sub(m) m.Poisoned = True, Function(i) i.WithPoisoned(True)))
        list.Add(("JillsInventory",
                  Sub(m)
                      Dim inv = m.JillsInventory
                      inv.SetItem(1, NewItem)
                      m.JillsInventory = inv
                  End Sub,
                  Function(i) i.WithJillsInventory(Function(inv) inv.WithItem(1, NewItem))))
        list.Add(("JillsItemBox",
                  Sub(m)
                      Dim inv = m.JillsItemBox
                      inv.SetItem(62, NewItem)
                      m.JillsItemBox = inv
                  End Sub,
                  Function(i) i.WithJillsItemBox(Function(inv) inv.WithItem(62, NewItem))))
        list.Add(("CarlosInventory",
                  Sub(m)
                      Dim inv = m.CarlosInventory
                      inv.SetItem(9, NewItem)
                      m.CarlosInventory = inv
                  End Sub,
                  Function(i) i.WithCarlosInventory(Function(inv) inv.WithItem(9, NewItem))))
        list.Add(("CarlosItemBox",
                  Sub(m)
                      Dim inv = m.CarlosItemBox
                      inv.SetItem(0, NewItem)
                      m.CarlosItemBox = inv
                  End Sub,
                  Function(i) i.WithCarlosItemBox(Function(inv) inv.WithItem(0, NewItem))))
        Return list.Select(Function(t) (t.Item1, t.Item2, t.Item3)).ToList()
    End Function

    <Fact>
    Public Sub EveryEdit_GivesSameBytesAsMutableModel()
        For Each edit In Edits()
            Dim m As New MutableSave(SamplePath)
            edit.Mutable(m)
            Dim i = edit.Immutable(Sample())
            Assert.True(m.ToBytes().SequenceEqual(i.ToBytes()), $"Edit '{edit.Name}' differs between mutable and immutable models.")
        Next
    End Sub

    <Fact>
    Public Sub EveryEdit_LeavesOriginalUntouched()
        Dim original = Sample()
        Dim before = original.ToBytes()
        For Each edit In Edits()
            edit.Immutable(original)
        Next
        Assert.Equal(before, original.ToBytes())
    End Sub

    <Fact>
    Public Sub EveryEdit_ChangesBytes_AndReadsBack()
        ' guards against a With... method silently doing nothing
        Dim original = Sample()
        For Each edit In Edits()
            Dim changed = edit.Immutable(original)
            Assert.False(original.ToBytes().SequenceEqual(changed.ToBytes()), $"Edit '{edit.Name}' did not change anything.")
        Next
        Assert.Equal(CShort(200), original.WithHealth(200).Health)
        Assert.Equal(CShort(999), original.Health)
        Assert.Equal(PlayerCharacter.Carlos, original.WithCharacter(PlayerCharacter.Carlos).Character)
        Assert.True(original.WithPoisoned(True).Poisoned)
        Assert.False(original.Poisoned)
        Assert.Equal(NewItem.ID, original.WithJillsInventory(Function(inv) inv.WithItem(1, NewItem)).JillsInventory(1).ID)
        Assert.Equal(CShort(-1234), original.WithXYCoordinates(-1234, 4321).XCoordinate)
        Assert.Equal(CShort(4321), original.WithXYCoordinates(-1234, 4321).YCoordinate)
    End Sub

    <Fact>
    Public Sub Chaining_Works()
        Dim result = Sample().WithHealth(200).WithPoisoned(True).WithOutfit(JillOutfit.STARS).WithJillsWeapon(ItemID.Handgun)
        Assert.Equal(CShort(200), result.Health)
        Assert.True(result.Poisoned)
        Assert.Equal(JillOutfit.STARS, result.Outfit)
        Assert.Equal(ItemID.Handgun, result.JillsWeapon)
        Assert.Equal(CShort(999), Sample().Health)
    End Sub

    <Fact>
    Public Sub LoadThenSave_IsByteIdentical()
        Dim tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") & ".bio3")
        Try
            Dim s = Sample().WithFile(New FileInfo(tmp))
            s.Save()
            Assert.Equal(File.ReadAllBytes(SamplePath), File.ReadAllBytes(tmp))
        Finally
            If File.Exists(tmp) Then File.Delete(tmp)
        End Try
    End Sub

    <Fact>
    Public Sub Validation_MatchesMutableModel()
        Assert.Throws(Of ArgumentOutOfRangeException)(Function() Sample().WithHealth(-1))
        Assert.Throws(Of ArgumentOutOfRangeException)(Function() Sample().WithEpiloguesUnlocked(9))
        Assert.Throws(Of InvalidDataException)(Function() New ImmutableSave(New Byte(99) {}, "x.bio3"))
        Assert.Throws(Of ArgumentException)(Function() Sample().WithJillsInventory(Function(inv) inv.WithItem(0, New Item(New Byte() {&H86, 0, 0, 0}))))
        ' item box passed where an inventory is expected
        Assert.Throws(Of ArgumentException)(Function() Sample().WithJillsInventory(Sample().JillsItemBox))
    End Sub

    <Fact>
    Public Sub Equality_IsByValue()
        Assert.True(Sample().Equals(Sample()))
        Assert.Equal(Sample().GetHashCode(), Sample().GetHashCode())
        Assert.False(Sample().Equals(Sample().WithHealth(1)))
        Assert.True(Sample().WithHealth(1).Equals(Sample().WithHealth(1)))
    End Sub

    <Fact>
    Public Sub ConvertingBetweenModels_KeepsData()
        Dim viaMutable = ImmutableSave.FromMutable(Sample().ToMutable())
        Assert.True(Sample().Equals(viaMutable))
        Dim m = New MutableSave(SamplePath)
        m.Health = 5
        Assert.Equal(CShort(5), ImmutableSave.FromMutable(m).Health)
        ' the immutable copy is independent of later changes to the mutable one
        Dim snapshot = ImmutableSave.FromMutable(m)
        m.Health = 6
        Assert.Equal(CShort(5), snapshot.Health)
    End Sub

    <Fact>
    Public Sub Inventory_WithItem_LeavesSourceUntouched()
        Dim inv = Sample().JillsInventory
        Dim changed = inv.WithItem(0, NewItem)
        Assert.NotEqual(NewItem.ID, inv(0).ID)
        Assert.Equal(NewItem.ID, changed(0).ID)
        Assert.Equal(inv.Size, changed.Size)
    End Sub

    <Fact>
    Public Sub Inventory_ItemsAreCopies()
        Dim inv = Sample().JillsInventory
        Dim arr = inv.Items.ToArray()
        arr(0).ID = ItemID.Empty
        Assert.NotEqual(ItemID.Empty, inv(0).ID)
        Assert.Throws(Of NotSupportedException)(Sub() CType(inv.Items, IList(Of Item))(0) = NewItem)
    End Sub

    <Fact>
    Public Sub Inventory_WithItemVariants()
        Dim inv = New ImmutableInv(New Byte(7) {})
        Assert.Equal(ItemID.Handgun, inv.WithItem(1, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen)(1).ID)
        Assert.Equal(CByte(7), inv.WithItem(0, Function(i) i.WithAmmo(7))(0).Ammo)
        Assert.Equal(ItemID.Empty, inv.WithItem(0, NewItem).WithoutItem(0)(0).ID)
        Assert.Equal(inv.WithItem(0, NewItem), inv.WithItem(0, NewItem))
        Assert.NotEqual(inv, inv.WithItem(0, NewItem))
    End Sub

    <Fact>
    Public Sub Inventory_Guards()
        Dim inv = New ImmutableInv(New Byte(7) {})
        Assert.Throws(Of ArgumentOutOfRangeException)(Function() inv(2))
        Assert.Throws(Of ArgumentOutOfRangeException)(Function() inv.WithItem(-1, NewItem))
        Assert.Throws(Of ArgumentException)(Function() inv.WithItems(New Item(2) {}))
        Assert.Equal(2, inv.WithItems(New Item(1) {}).Size)
    End Sub

    <Fact>
    Public Sub Item_WithMethods_DoNotMutate()
        Dim item = NewItem
        Dim other = item.WithID(ItemID.Shotgun).WithAmmo(3).WithAttribute(ItemAttribute.NoAmmoDisplay)
        Assert.Equal(ItemID.Handgun, item.ID)
        Assert.Equal(CByte(15), item.Ammo)
        Assert.Equal(ItemID.Shotgun, other.ID)
        Assert.Equal(CByte(3), other.Ammo)
        Assert.Equal(ItemAttribute.NoAmmoDisplay, other.Attribute)
    End Sub

    <Fact>
    Public Sub NullArguments_ThrowWithParamName()
        ' VB ignores [CallerArgumentExpression], so the name must be passed explicitly.
        Dim inv = New ImmutableInv(New Byte(7) {})
        Assert.Equal("update", Assert.Throws(Of ArgumentNullException)(Function() inv.WithItem(0, CType(Nothing, Func(Of Item, Item)))).ParamName)
        Assert.Equal("value", Assert.Throws(Of ArgumentNullException)(Function() Sample().WithJillsInventory(CType(Nothing, ImmutableInv))).ParamName)
        Assert.Equal("data", Assert.Throws(Of ArgumentNullException)(Function() New MutableSave(CType(Nothing, Byte()), "x.bio3")).ParamName)
        Assert.Equal("Items", Assert.Throws(Of ArgumentNullException)(Function() New Inventory(CType(Nothing, Byte()))).ParamName)
    End Sub
End Class
