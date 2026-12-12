public class Oyun{
    //oyun ici update ve degismeyen seyler burada
    public int oyunId {get; set;}
    public int playerId {get; set;}
    public int Score {get; set;}
    public string Status1 {get; set;}
    public DateTime CreatedAt {get; set;}
    public string isim {get; set;}
    public DateTime KayitTarihi {get; set;}
    public int MasaGorunenSkoru { get; set; }
    public List<KartCekisi> Kartlar { get; set; } = new List<KartCekisi>();
}

/*
oyun.oyunId = oyunid;
oyun.Score = skor;
oyun.Status1 = durum;
oyun.isim = isim;
oyun.KayitTarihi = kayitTarihi;
oyun.playerId = playerid;
*/