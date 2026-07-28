# syntax=docker/dockerfile:1

# ---------------------------------------------------------------------------
# build asamasi
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Once yalnizca proje dosyalarini kopyala. Kaynak kod degistiginde bu katman
# cache'ten gelir ve restore tekrar calismaz — build suresini ciddi kisaltir.
COPY Blog.Domain/Blog.Domain.csproj                 Blog.Domain/
COPY Blog.Application/Blog.Application.csproj       Blog.Application/
COPY Blog.Infrastructure/Blog.Infrastructure.csproj Blog.Infrastructure/
COPY Blog.WebUI/Blog.WebUI.csproj                   Blog.WebUI/

# Yalnizca WebUI restore ediliyor; ProjectReference zinciri uzerinden
# Application, Infrastructure ve Domain de gelir. Test projeleri kasitli olarak
# disarida — image'a girmiyorlar, CI'da ayrica kosuluyorlar.
RUN dotnet restore Blog.WebUI/Blog.WebUI.csproj

COPY Blog.Domain/         Blog.Domain/
COPY Blog.Application/    Blog.Application/
COPY Blog.Infrastructure/ Blog.Infrastructure/
COPY Blog.WebUI/          Blog.WebUI/

RUN dotnet publish Blog.WebUI/Blog.WebUI.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------------------------------------------------------------------------
# runtime asamasi
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# .NET 8+ imajlarinda hazir tanimli root olmayan kullanici.
USER $APP_UID

# Bu imajlarda varsayilan olarak 8080 dinlenir; acikca yaziyoruz ki
# compose'daki port eslemesi okunurken belirsizlik olmasin.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Blog.WebUI.dll"]
