# Baskı Planlayıcısı API — üretim imajı.
# Derleme bağlamı depo kökü olmalı (samples/ klasörü imaja kopyalanır):
#   docker build -f backend/Dockerfile -t baski-planlayici-api .

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY backend/global.json backend/BaskiPlanlayici.sln backend/
COPY backend/src/BaskiPlanlayici.Domain/BaskiPlanlayici.Domain.csproj backend/src/BaskiPlanlayici.Domain/
COPY backend/src/BaskiPlanlayici.Application/BaskiPlanlayici.Application.csproj backend/src/BaskiPlanlayici.Application/
COPY backend/src/BaskiPlanlayici.Infrastructure/BaskiPlanlayici.Infrastructure.csproj backend/src/BaskiPlanlayici.Infrastructure/
COPY backend/src/BaskiPlanlayici.Api/BaskiPlanlayici.Api.csproj backend/src/BaskiPlanlayici.Api/
RUN dotnet restore backend/src/BaskiPlanlayici.Api/BaskiPlanlayici.Api.csproj
COPY backend/src backend/src
COPY samples samples
RUN dotnet publish backend/src/BaskiPlanlayici.Api/BaskiPlanlayici.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
# Render gibi izole (sandbox) ortamlarda .NET'in W^X bellek koruması açılışta çökmeye (çıkış kodu 139) yol açabiliyor.
ENV DOTNET_EnableWriteXorExecute=0
# Küçük (512 MB) sunucular için daha az bellek kullanan iş istasyonu çöp toplayıcısı.
ENV DOTNET_gcServer=0
USER $APP_UID
# Render, Railway vb. dinlenecek portu PORT değişkeniyle verir; verilmezse 8080 kullanılır.
EXPOSE 8080
ENTRYPOINT ["dotnet", "BaskiPlanlayici.Api.dll"]
