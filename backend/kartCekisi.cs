public class KartCekisi{
    public int GameCardId {get; set;}
    public int GameId {get; set;}
    public int? CardId {get; set;}
    public int DrawOrder {get; set;}
    public string? CardName {get; set;}
    public string? ImagePath {get; set;}
public int? CardValue { get; set; }
public bool IsDealer { get; set; }
public bool IsFaceDown { get; set; }
}