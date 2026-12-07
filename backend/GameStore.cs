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
   string sql = "INSERT INTO dbo.Games (PlayerId) OUTPUT INSERTED.GameId VALUES (@PlayerId)";
     using var komut = new SqlCommand(sql,baglanti);//sql komutunun hangi baglantida acilacagi veriliyor 

var parametre = komut.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int);
parametre.Value = playerId;//sql komutundaki parametrenin ne oldugu veriliyor 
   int yeniOyunId = (int)komut.ExecuteScalar()!;//tek bir output inserted oldugu icin execute scalar kullaniliyor ve donen deger int oldugu icin int e cast ediliyor
    
Oyun oyun = new Oyun(); 
oyun.oyunId = yeniOyunId;
oyun.playerId = playerId;

string sql2 = "SELECT Score, Status1, CreatedAt FROM dbo.Games WHERE GameId = @GameId";
using var komut2 = new SqlCommand(sql2,baglanti);

 var parametre2 = komut2.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
parametre2.Value = oyun.oyunId;

using var okuyucu2 = komut2.ExecuteReader();

if (!okuyucu2.Read())
{
    throw new InvalidOperationException("Yeni oluşturulan oyun bulunamadı.");
}
oyun.Score = (int)okuyucu2["Score"];
oyun.Status1 = (string)okuyucu2["Status1"];
oyun.CreatedAt = (DateTime)okuyucu2["CreatedAt"];

return oyun;
}

/*
public oyun oyunBitir(string baglantiMetni){
    // status guncellenicek son kez 
}

public oyun oyunDurdur(string baglantiMetni){

}
*/
   
   public bool kartCek(string baglantiMetni,int gameId){
// games score guncellenicek gamescards eklemeler olucak guncelleme yok 
using var baglanti = BaglantiAc(baglantiMetni);
using var islem = baglanti.BeginTransaction();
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
string sql ="select coalesce(max(DrawOrder),0) from dbo.GamesCards where GamesId=@GameId";
using var komut = new SqlCommand(sql,baglanti,islem);
var parametre = komut.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
parametre.Value = gameId;
int maxDrawOrder = (int)komut.ExecuteScalar()!;

string sql3 = "INSERT INTO dbo.GamesCards (GamesId, CardId, DrawOrder) VALUES (@GameId, @CardId, @DrawOrder)";
using var komut3 = new SqlCommand(sql3, baglanti,islem);
var parametre1 = komut3.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
parametre1.Value = gameId;
var parametre2 = komut3.Parameters.Add("@CardId", System.Data.SqlDbType.Int);
parametre2.Value = cardId;
var parametre3 = komut3.Parameters.Add("@DrawOrder", System.Data.SqlDbType.Int);
parametre3.Value = maxDrawOrder + 1;
if(komut3.ExecuteNonQuery() == 0)
{
    throw new InvalidOperationException("Oyun kartı eklenemedi. Oyun bulunamadı.");
   
}
//oyunkontrolu yapilacak score 21 ise oyun bitirilecek score 21 den buyuk ise oyun durdurulacak
islem.Commit();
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
    public bool OyunDurdur(string baglantiMetni,int PlayerId,int GameId){ 
     using var baglanti = BaglantiAc(baglantiMetni);
     string sql = "UPDATE dbo.Games SET Status1 = 'Stopped' WHERE GameId = @GameId AND PlayerId = @PlayerId AND Status1 in ('Playing')";
     using var komut = new SqlCommand(sql, baglanti);
     var parametre1 = komut.Parameters.Add("@GameId", System.Data.SqlDbType.Int);
     parametre1.Value = GameId;
     var parametre2 = komut.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int);
     parametre2.Value = PlayerId; 
     int etkilenenSatirSayisi = komut.ExecuteNonQuery();
     return etkilenenSatirSayisi ==1;
    }
}