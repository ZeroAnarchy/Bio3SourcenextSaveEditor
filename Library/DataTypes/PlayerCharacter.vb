Imports System.ComponentModel

''' <summary>
''' Defines the player character types available in the game.
''' </summary>
Public Enum PlayerCharacter As Byte
    ''' <summary>
    ''' Jill Valentine, Normal Outfit
    ''' </summary>
    <Description("Jill Valentine, Normal Outfit")>
    Jill_NormalClothes = &H0
    ''' <summary>
    ''' Jill Valentine, Normal Outfit with sidepack
    ''' </summary>
    <Description("Jill Valentine, Normal Outfit with sidepack")>
    Jill_SidepackClothes = &H1
    ''' <summary>
    ''' Jill Valentine, Biker Outfit
    ''' </summary>
    <Description("Jill Valentine, Biker Outfit")>
    Jill_Biker = &H2
    ''' <summary>
    ''' Jill Valentine, STARS Outfit
    ''' </summary>
    <Description("Jill Valentine, STARS Outfit")>
    Jill_STARS = &H3
    ''' <summary>
    ''' Jill Valentine, Disco Outfit
    ''' </summary>
    <Description("Jill Valentine, Disco Outfit")>
    Jill_Disco = &H4
    ''' <summary>
    ''' Jill Valentine, Miniskirt Outfit
    ''' </summary>
    <Description("Jill Valentine, Miniskirt Outfit")>
    Jill_Miniskirt = &H5
    ''' <summary>
    ''' Jill Valentine, Dino Crisis Outfit
    ''' </summary>
    <Description("Jill Valentine, Dino Crisis Outfit")>
    Jill_ReginaDinoCrisis = &H6
    ''' <summary>
    ''' Jill Valentine, Another Normal Outfit
    ''' </summary>
    <Description("Jill Valentine, Another Normal Outfit")>
    Jill_AnotherNormal = &H7

    ''' <summary>
    ''' Carlos Oliveira
    ''' </summary>
    <Description("Carlos Oliveira")>
    Carlos = &H8
    ''' <summary>
    ''' Mikhail Victor
    ''' </summary>
    <Description("Mikhail Victor")>
    Mikhail = &H9
    ''' <summary>
    ''' Nicholai Ginovaef
    ''' </summary>
    <Description("Nicholai Ginovaef")>
    Nicholai = &HA
    ''' <summary>
    ''' Brad Vickers
    ''' </summary>
    <Description("Brad Vickers")>
    BradVickers = &HB
    ''' <summary>
    ''' Dario Rosso
    ''' </summary>
    <Description("Dario Rosso")>
    DarioRosso = &HC
    ''' <summary>
    ''' Tofu (From RE2)
    ''' </summary>
    <Description("Tofu (From RE2)")>
    Tofu = &HF
End Enum