var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/api/games",oyunistegi);
app.MapPost("/api/games", oyunbaslat);
app.MapPost("/api/games/{gameId}/stop", oyunDurdurIstegi);
app.MapPost("/api/games/{gameId}/draw-card",PlayerKartCek);
app.MapGet("/api/games/{gameId}/detaygetir",OyunDetayGetir);

IResult OyunDetayGetir(int gameId)
{
    var oyundeposu = depo();
    string baglanti = baglantiMetni();

    Oyun? oyunDetay = oyundeposu.OyunDetayGetir(baglanti, gameId, 4);

    if (oyunDetay == null)
        return Results.NotFound("Oyun bulunamadı.");

    return Results.Ok(oyunDetay);
}

GameStore depo(){
    GameStore deposu=new GameStore();
    return deposu;
}
string baglantiMetni(){
    string baglantiMetni = builder.Configuration.GetConnectionString("Mini21")
        ?? throw new InvalidOperationException("Mini21 bağlantı ayarı bulunamadı.");
    return baglantiMetni;
}
List<Oyun> oyunistegi()
{
    var oyundeposu= depo();
   string baglanti = baglantiMetni();

    List<Oyun> oyunlar = oyundeposu.OyunlariGetir(baglanti,4);
    
    return oyunlar;
}
Oyun oyunbaslat(){
    var oyundeposu= depo();
   string baglanti = baglantiMetni();
       
        return oyundeposu.oyunBaslat(baglanti,4);
}
IResult oyunDurdurIstegi(int gameId){
var oyundeposu= depo();
   string baglanti = baglantiMetni();
       
        bool sonuc = oyundeposu.OyunDurdur(baglanti,4,gameId);
        if(sonuc){
           return Results.Ok("Oyun durduruldu.");
        }
         return Results.Conflict("Bu oyuncu için durdurulabilecek aktif oyun bulunamadı.");
}
IResult PlayerKartCek(int gameId)
{
    var oyundeposu = depo();
    string baglanti = baglantiMetni();

    bool cekildi = oyundeposu.PlayerKartCek(baglanti, gameId, 4);

    if (!cekildi)
        return Results.Conflict("Kart çekilebilecek aktif oyun bulunamadı.");

    return Results.Ok("Kart çekildi.");
}

app.Run();
 