using Microsoft.Data.SqlClient;

public class GameStore
{ 
   private SqlConnection BaglantiAc(string baglantiMetni){
    SqlConnection baglanti = new SqlConnection(baglantiMetni);
    baglanti.Open();
    return baglanti;
   }

public Oyun oyunBaslat(string baglantiMetni,int playerId){
   using  var baglanti = BaglantiAc(baglantiMetni);
string sql = "INSERT INTO dbo.Games (PlayerId) OUTPUT INSERTED.GameId VALUES (@PlayerId)";
     using var komut = new SqlCommand(sql,baglanti);

var parametre = komut.Parameters.Add("@PlayerId", System.Data.SqlDbType.Int);
parametre.Value = playerId;
   int yeniOyunId = (int)komut.ExecuteScalar()!;
    
    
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
public oyun kartCek(string baglantiMetni){
// games score guncellenicek gamescards eklemeler olucak guncelleme yok 
}
public oyun oyunDurdur(string baglantiMetni){

}
*/
   
     public List<Oyun> OyunlariGetir(string baglantiMetni)
    {
       
    using  var baglanti = BaglantiAc(baglantiMetni);
        
        string sql = "SELECT g.GameId, g.PlayerId, p.isim, g.Score, g.Status1, g.CreatedAt FROM dbo.Games AS g INNER JOIN dbo.players AS p ON p.id = g.PlayerId ORDER BY g.CreatedAt DESC, g.GameId DESC";
     using var komut = new SqlCommand(sql, baglanti);
     using var okuyucu = komut.ExecuteReader();
    List<Oyun> oyunlar = new List<Oyun>();
     while (okuyucu.Read()){
       
int oyunid=(int)okuyucu["GameId"];
int skor=(int)okuyucu["Score"];
string durum=(string)okuyucu["Status1"]; 
string isim=(string)okuyucu["isim"];
DateTime kayitTarihi=(DateTime)okuyucu["CreatedAt"];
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
}