using Microsoft.Data.SqlClient;

public class GameStore
{ 
   private SqlConnection BaglantiAc(string baglantiMetni){
    SqlConnection baglanti = new SqlConnection(baglantiMetni);
    baglanti.Open();
    return baglanti;
   }

public Oyun oyunBaslat(string baglantiMetni,int playerId){
   using  var baglanti = BaglantiAc(baglantiMetni);//acilan sql baglantisi veriliyor 
   using var islem = baglanti.BeginTransaction();
   string sql = "INSERT INTO dbo.Games (PlayerId) OUTPUT INSERTED.GameId VALUES (@PlayerId)";
     using var komut = new SqlCommand(sql,baglanti,islem);//sql komutunun hangi baglantida acilacagi veriliyor 

var parametre = komut.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int);
parametre.Value = playerId;//sql komutundaki parametrenin ne oldugu veriliyor 
   int yeniOyunId = (int)komut.ExecuteScalar()!;//tek bir output inserted oldugu icin execute scalar kullaniliyor ve donen deger int oldugu icin int e cast ediliyor
    
Oyun oyun = new Oyun(); 
oyun.oyunId = yeniOyunId;
oyun.playerId = playerId;


kartCek(baglanti, yeniOyunId, true, false,islem);//oyun baslatildiktan sonra ilk kart cekiliyor
kartCek(baglanti, yeniOyunId, false, false,islem);
kartCek(baglanti, yeniOyunId, true, true,islem);
kartCek(baglanti, yeniOyunId, false, false,islem);//oyun baslatildiktan sonra oto 4. kart cekiliyor


string sql2 = """
    SELECT g.Score, g.Status1, g.CreatedAt,
           (
               SELECT COALESCE(SUM(c.CardValue), 0)
               FROM dbo.GamesCards AS gc
               JOIN dbo.Cards AS c ON c.CardId = gc.CardId
               WHERE gc.GamesId = g.GameId
                 AND gc.IsDealer = 1
                 AND gc.IsFaceDown = 0
           ) AS MasaGorunenSkoru
    FROM dbo.Games AS g
    WHERE g.GameId = @GameId;
    """;

using var komut2 = new SqlCommand(sql2,baglanti,islem);

 var parametre2 = komut2.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
parametre2.Value = oyun.oyunId;

using (var okuyucu2 = komut2.ExecuteReader())
{
    if (!okuyucu2.Read())
        throw new InvalidOperationException("Yeni oluşturulan oyun bulunamadı.");

    oyun.Score = (int)okuyucu2["Score"];
    oyun.Status1 = (string)okuyucu2["Status1"];
    oyun.CreatedAt = (DateTime)okuyucu2["CreatedAt"];
    oyun.MasaGorunenSkoru = (int)okuyucu2["MasaGorunenSkoru"];
}
islem.Commit();
return oyun;
}

/*
public oyun oyunBitir(string baglantiMetni){
    // status guncellenicek son kez 
}

public oyun oyunDurdur(string baglantiMetni){

}
*/
private bool MasayiOynat(SqlConnection baglanti, int gameId, SqlTransaction islem){
    string sql="update dbo.GamesCards set IsFaceDown=0 where GamesId=@GameId and IsDealer=1 and IsFaceDown=1";
    using var komut = new SqlCommand(sql,baglanti,islem);
    var parametre = komut.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
    parametre.Value = gameId;
    int acilanKartSayisi = komut.ExecuteNonQuery(); 
if(acilanKartSayisi !=1)
    throw new InvalidOperationException("Masa kartı açılamadı. Oyun bulunamadı veya masa kartı zaten açıktı.");

string sqlMasaScore = """
    SELECT COALESCE(SUM(c.CardValue), 0)
    FROM dbo.GamesCards AS gc
    JOIN dbo.Cards AS c ON c.CardId = gc.CardId
    WHERE gc.GamesId = @GameId AND gc.IsDealer = 1
    """;
    using var komut2=new SqlCommand(sqlMasaScore,baglanti,islem);
    var parametre2 = komut2.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
    parametre2.Value = gameId;

       

 int MasaScoreVer(){
    return (int)komut2.ExecuteScalar()!;
}
 int masaPuani = MasaScoreVer();
        if(masaPuani == 0)
        throw new InvalidOperationException("Oyun bulunamadı.");
while(masaPuani < 17){
    bool cekildi=kartCek(baglanti, gameId, true, false,islem);
     if (!cekildi){
return false;
     }
        
        masaPuani = MasaScoreVer();
}
string sql3 = """
    UPDATE dbo.Games
    SET Status1 = CASE
        WHEN @masaPuani > 21 THEN 'Won'
        WHEN @masaPuani = Score THEN 'Draw'
        WHEN @masaPuani < Score THEN 'Won'
        ELSE 'Lost'
    END
    WHERE GameId = @GameId AND Status1 = 'Playing'
    """;
    using var komut3 = new SqlCommand(sql3, baglanti, islem);
    komut3.Parameters.Add("@masaPuani", System.Data.SqlDbType.Int).Value = masaPuani;
    komut3.Parameters.Add("@GameId", System.Data.SqlDbType.Int).Value = gameId;
    int etkilenenSatirSayisi = komut3.ExecuteNonQuery();
    if (etkilenenSatirSayisi == 0)
        throw new InvalidOperationException("Oyun güncellenemedi. Oyun bulunamadı veya zaten tamamlanmış.");
    
return true;
}
   public bool PlayerKartCek(string baglantiMetni,int gameId,int playerId){
    using var baglanti = BaglantiAc(baglantiMetni);
    using var islem = baglanti.BeginTransaction();
    string sql="""
                   select Status1 from dbo.Games with (UPDLOCK) where GameId=@GameId and PlayerId=@PlayerId
                   """;
                   using var komut=new SqlCommand(sql,baglanti,islem);
                   komut.Parameters.Add("@GameId", System.Data.SqlDbType.Int).Value = gameId;
                   komut.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int).Value = playerId;
                   string? durum = komut.ExecuteScalar() as string;

                   if (durum != "Playing")
                   {
                       islem.Rollback();
                       return false;
                   }
    bool cekildi = kartCek(baglanti, gameId, false, false,islem);
    if (!cekildi)
        return false;

string sql2="""
                 select Score from dbo.Games with (UPDLOCK) where GameId=@GameId and PlayerId=@PlayerId
                 """;
                 using var komut2=new SqlCommand(sql2,baglanti,islem);
                 komut2.Parameters.Add("@GameId", System.Data.SqlDbType.Int).Value = gameId;
                 komut2.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int).Value = playerId;
                 int playerScore = (int)komut2.ExecuteScalar()!;

                 if(playerScore > 21){
                    string sql3="""
                    update dbo.Games set Status1='Lost' where GameId=@GameId and PlayerId=@PlayerId and Status1='Playing'
                    """;
                    using var komut3 = new SqlCommand(sql3, baglanti, islem);
                    komut3.Parameters.Add("@GameId", System.Data.SqlDbType.Int).Value = gameId;
                    komut3.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int).Value = playerId;
                  if (komut3.ExecuteNonQuery() != 1)
{
    throw new InvalidOperationException("Oyun sonucu güncellenemedi.");
}
                 }
                 else if(playerScore == 21){
                    bool masayiOynatildi = MasayiOynat(baglanti, gameId, islem);
                    if (!masayiOynatildi)
                    {
                        islem.Rollback();
                        return false;
                    }
                 }
                 

    islem.Commit();
    return true;
   }
  public bool kartCek(SqlConnection baglanti, int gameId, bool isDealer,
                    bool isFaceDown, SqlTransaction islem){
// games score guncellenicek gamescards eklemeler olucak guncelleme yok 
string durumSql = """
    SELECT Status1
    FROM dbo.Games WITH (UPDLOCK)
    WHERE GameId = @GameId;
    """;

using var durumKomutu = new SqlCommand(durumSql, baglanti, islem);
durumKomutu.Parameters.Add("@GameId", System.Data.SqlDbType.Int).Value = gameId;

string? durum = durumKomutu.ExecuteScalar() as string;

if (durum != "Playing")
{
    return false;
}
string sql2="select top (1) CardId,CardValue from dbo.Cards order by newid()";
using var komut2 = new SqlCommand(sql2,baglanti,islem);
int cardId;
int cardValue;

using (var okuyucu = komut2.ExecuteReader())
{
    if (!okuyucu.Read())
        throw new InvalidOperationException("Çekilecek kart bulunamadı.");

    cardId = (int)okuyucu["CardId"];
    cardValue = (int)okuyucu["CardValue"];
}
if(!isDealer ){
string sql4 = "UPDATE dbo.Games SET Score = Score + @CardValue WHERE GameId = @GameId and Status1 in ('Playing')";
using var komut4 = new SqlCommand(sql4, baglanti,islem);
var parametre4 = komut4.Parameters.Add("@CardValue", System.Data.SqlDbType.Int);
parametre4.Value = cardValue;
var parametre5 = komut4.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
parametre5.Value = gameId;
if(komut4.ExecuteNonQuery() == 0)
{
    return false;
}
}

string sql ="select coalesce(max(DrawOrder),0) from dbo.GamesCards where GamesId=@GameId";
using var komut = new SqlCommand(sql,baglanti,islem);
var parametre = komut.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
parametre.Value = gameId;

int maxDrawOrder = (int)komut.ExecuteScalar()!;

string sql3 = "INSERT INTO dbo.GamesCards (GamesId, CardId, DrawOrder, IsDealer, IsFaceDown) VALUES (@GameId, @CardId, @DrawOrder, @IsDealer, @IsFaceDown)";
using var komut3 = new SqlCommand(sql3, baglanti,islem);
var parametre11 = komut3.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
parametre11.Value = gameId;
var parametre2 = komut3.Parameters.Add("@CardId", System.Data.SqlDbType.Int);
parametre2.Value = cardId;
var parametre3 = komut3.Parameters.Add("@DrawOrder", System.Data.SqlDbType.Int);
parametre3.Value = maxDrawOrder + 1;
komut3.Parameters.Add("@IsDealer", System.Data.SqlDbType.Bit).Value = isDealer;
komut3.Parameters.Add("@IsFaceDown", System.Data.SqlDbType.Bit).Value = isFaceDown;
if(komut3.ExecuteNonQuery() == 0)
{
    throw new InvalidOperationException("Oyun kartı eklenemedi. Oyun bulunamadı.");
   
}
//oyunkontrolu yapilacak score 21 ise oyun bitirilecek score 21 den buyuk ise oyun durdurulacak

return true;
} 
     public List<Oyun> OyunlariGetir(string baglantiMetni,int playerId)
    {
       
    using  var baglanti = BaglantiAc(baglantiMetni);
        
        string sql = "SELECT g.GameId, g.PlayerId, p.isim, g.Score, g.Status1, g.CreatedAt FROM dbo.Games  AS g INNER JOIN dbo.players AS p ON p.id = g.PlayerId where g.PlayerId=@PlayerId ORDER BY g.CreatedAt DESC, g.GameId DESC";
     using var komut = new SqlCommand(sql, baglanti);
    var parametre = komut.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int);
    parametre.Value = playerId;
     using var okuyucu = komut.ExecuteReader();
    List<Oyun> oyunlar = new List<Oyun>();
     while (okuyucu.Read()){
       
int oyunid=(int)okuyucu["GameId"];
int skor=(int)okuyucu["Score"];
string durum=(string)okuyucu["Status1"]; 
string isim=(string)okuyucu["isim"];
DateTime kayitTarihi = (DateTime)okuyucu["CreatedAt"];
int playerid=(int)okuyucu["PlayerId"];
Oyun oyun = new Oyun();
oyun.oyunId = oyunid;
oyun.Score = skor;
oyun.Status1 = durum;
oyun.isim = isim;
oyun.KayitTarihi = kayitTarihi;
oyun.playerId = playerid;

oyunlar.Add(oyun);
     }
     return oyunlar;
    }
    public bool OyunDurdur(string baglantiMetni, int playerId, int gameId){ 
     using var baglanti = BaglantiAc(baglantiMetni);
     using var islem= baglanti.BeginTransaction();
   string sql = """
    SELECT Status1
    FROM dbo.Games WITH (UPDLOCK)
    WHERE GameId = @GameId AND PlayerId = @PlayerId
    """;

using var komut = new SqlCommand(sql, baglanti, islem);
komut.Parameters.Add("@GameId", System.Data.SqlDbType.Int).Value = gameId;
komut.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int).Value = playerId;

string? durum = komut.ExecuteScalar() as string;

if (durum != "Playing")
{
    islem.Rollback();
    return false;
}
     bool masayiOynatildi = MasayiOynat(baglanti, gameId, islem);
     if (!masayiOynatildi)
     {
         islem.Rollback();
         return false;
     }
     islem.Commit();
     return true;
    }
    public Oyun? OyunDetayGetir(string baglantiMetni, int gameId, int playerId){
        using var baglanti= BaglantiAc(baglantiMetni);
        string sql = """
        SELECT 
    g.GameId,
    g.PlayerId,
    g.Score,
    g.Status1,
    g.CreatedAt,
    p.isim,
    gc.GameCardId,
    gc.DrawOrder,
    gc.IsDealer,
    gc.IsFaceDown,
    c.CardId,
    c.CardName,
    c.CardValue,
    c.ImagePath,
    (
        SELECT COALESCE(SUM(c2.CardValue), 0)
        FROM dbo.GamesCards AS gc2
        INNER JOIN dbo.Cards AS c2 ON c2.CardId = gc2.CardId
        WHERE gc2.GamesId = g.GameId
          AND gc2.IsDealer = 1
          AND gc2.IsFaceDown = 0
    ) AS MasaGorunenSkoru
FROM dbo.Games AS g
INNER JOIN dbo.Players AS p ON p.id = g.PlayerId
INNER JOIN dbo.GamesCards AS gc ON gc.GamesId = g.GameId
INNER JOIN dbo.Cards AS c ON c.CardId = gc.CardId
WHERE g.GameId = @GameId AND g.PlayerId = @PlayerId
ORDER BY gc.DrawOrder
""";
        using var komut = new SqlCommand(sql,baglanti);
        komut.Parameters.Add("@GameId", System.Data.SqlDbType.Int).Value = gameId;
        komut.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int).Value = playerId;
       using var okuyucu = komut.ExecuteReader();
Oyun? oyun=null;
while (okuyucu.Read())
{
    if(oyun==null){
        oyun=new Oyun();
        oyun.oyunId = (int)okuyucu["GameId"];
        oyun.playerId = (int)okuyucu["PlayerId"];
        oyun.Score = (int)okuyucu["Score"];
        oyun.Status1 = (string)okuyucu["Status1"];
        oyun.isim = (string)okuyucu["isim"];
       oyun.KayitTarihi = (DateTime)okuyucu["CreatedAt"];
        oyun.MasaGorunenSkoru = (int)okuyucu["MasaGorunenSkoru"];
    }
    KartCekisi kart = new KartCekisi();
    kart.GameCardId = (int)okuyucu["GameCardId"];
    kart.GameId = (int)okuyucu["GameId"];
    kart.DrawOrder = (int)okuyucu["DrawOrder"];
    kart.IsDealer = (bool)okuyucu["IsDealer"];
    kart.IsFaceDown = (bool)okuyucu["IsFaceDown"];
    if(kart.IsFaceDown==true){
kart.CardId=null;
kart.CardName=null;
kart.CardValue=null;
kart.ImagePath=null;
    }
    else{
 kart.CardId = (int)okuyucu["CardId"];
    kart.CardName = okuyucu["CardName"] as string;
    kart.CardValue = okuyucu["CardValue"] as int?;
    kart.ImagePath = okuyucu["ImagePath"] as string;
    }
   
    oyun.Kartlar.Add(kart);
}
return oyun;
    }
}