using Microsoft.Data.SqlClient;

public class GameStore
{
    public static async Task<int> OyununSayisiniGetirAsync(string baglantiMetni)
    {
        using SqlConnection baglanti = new SqlConnection(baglantiMetni);
        await baglanti.OpenAsync();

        const string sql = """
            SELECT *
            FROM dbo.Games
            ORDER BY GameId DESC
            """;

        using var komut = new SqlCommand(sql, baglanti);
        using var okuyucu = await komut.ExecuteReaderAsync();

        int sayi = 0;
        while (await okuyucu.ReadAsync())
        {
            sayi++;
        }

        return sayi;
    }
   
     public List<Oyun> OyunlariGetir(string baglantiMetni)
    {
       using SqlConnection baglanti = new SqlConnection(baglantiMetni);
       baglanti.Open();
       string sql = "SELECT * FROM dbo.Games ORDER BY GameId DESC";
     using SqlCommand komut = new SqlCommand(sql, baglanti);
     using var okuyucu = komut.ExecuteReader();
    List<Oyun> oyunlar = new List<Oyun>();
     while (okuyucu.Read()){
       
int oyunid=(int)okuyucu["GameId"];
int skor=(int)okuyucu["Score"];
string durum=(string)okuyucu["Status1"]; 
Oyun oyun = new Oyun();
oyun.oyunId = oyunid;
oyun.skor = skor;
oyun.durum = durum;

oyunlar.Add(oyun);
     }return oyunlar;
    }
}