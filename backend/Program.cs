var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/api/games",oyunistegi);
app.MapPost("/api/games", oyunbaslat);
app.MapPost("/api/games/{gameId}/stop", oyunDurdurIstegi);
app.MapPost("/api/games/{gameId}/draw-card",kartcek);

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
       
        bool sonuc = oyundeposu.OyunDurdur(baglanti,5,gameId);
        if(sonuc){
           return Results.Ok("Oyun durduruldu.");
        }
         return Results.Conflict("Bu oyuncu için durdurulabilecek aktif oyun bulunamadı.");
}
IResult kartcek(int gameId){
var oyundeposu= depo();
string baglanti =baglantiMetni();
bool sonuc =oyundeposu.kartCek(baglanti,gameId);
if(sonuc){
    return Results.Ok("Kart çekildi.");
}
return Results.Conflict("Kart çekilebilecek aktif oyun bulunamadı.");
}

app.Run();
