var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/api/games",oyunistegi);


List<Oyun> oyunistegi()
{
    GameStore depo = new GameStore();

    string baglantiMetni = builder.Configuration.GetConnectionString("Mini21")
        ?? throw new InvalidOperationException("Mini21 bağlantı ayarı bulunamadı.");

    List<Oyun> oyunlar = depo.OyunlariGetir(baglantiMetni);
    return oyunlar;
}

app.Run();
