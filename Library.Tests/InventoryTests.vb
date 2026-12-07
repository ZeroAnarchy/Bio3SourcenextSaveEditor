Imports Library

Public Class InventoryTests
    <Fact>
    Public Sub ItemArrayConstructor_KeepsItsSize()
        ' Regression: the Item() constructor used to leave the size at 10, so a 63 slot
        ' item box serialised to 40 bytes and SetItems rejected a correct array.
        Dim items(62) As Item
        Dim inv As New Inventory(items)
        Assert.Equal(63, inv.Size)
        Assert.Equal(63 * 4, inv.ToBytes().Length)
        Assert.True(inv.SetItems(New Item(62) {}))
    End Sub

    <Fact>
    Public Sub ByteConstructor_RoundTrips()
        Dim data As Byte() = {1, 2, 3, 0, 4, 5, 6, 0}
        Assert.Equal(data, New Inventory(data).ToBytes())
    End Sub

    <Fact>
    Public Sub ByteConstructor_RejectsPartialSlot()
        Assert.Throws(Of ArgumentException)(Function() New Inventory(New Byte(5) {}))
    End Sub

    <Fact>
    Public Sub GetItems_ReturnsCopy()
        Dim inv As New Inventory(New Byte(7) {})
        Dim items = inv.GetItems()
        items(0).ID = ItemID.Handgun
        Assert.Equal(ItemID.Empty, inv.GetItems()(0).ID)
    End Sub

    <Fact>
    Public Sub SetItem_OutOfRange_ThrowsWithParamName()
        Dim inv As New Inventory(New Byte(7) {})
        Dim ex = Assert.Throws(Of ArgumentOutOfRangeException)(Sub() inv.SetItem(2, New Item(ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen)))
        Assert.Equal("index", ex.ParamName)
        Assert.Throws(Of ArgumentOutOfRangeException)(Sub() inv.SetItem(-1, New Byte() {0, 0, 0, 0}))
    End Sub

    <Fact>
    Public Sub SetItem_ByProperties_WritesFourBytes()
        Dim inv As New Inventory(New Byte(7) {})
        inv.SetItem(1, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen)
        Assert.Equal(New Byte() {0, 0, 0, 0, 3, 15, 1, 0}, inv.ToBytes())
    End Sub

    <Fact>
    Public Sub Item_KeepsNonZeroFourthByte()
        Assert.Equal(New Byte() {1, 2, 3, 9}, New Item(New Byte() {1, 2, 3, 9}).ToBytes())
    End Sub

    <Theory>
    <InlineData(CByte(0), True)>
    <InlineData(CByte(&H85), True)>
    <InlineData(CByte(&H86), False)>
    <InlineData(CByte(&HFF), False)>
    Public Sub Item_IsValid_MatchesGuideRange(id As Byte, expected As Boolean)
        Assert.Equal(expected, New Item(New Byte() {id, 0, 0, 0}).IsValid)
    End Sub
End Class
